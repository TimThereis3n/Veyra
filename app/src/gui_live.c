#include "common.h"
#include "screen.h"
#include "control_msg.h"
#include "android/input.h"
#include "util/log.h"
#include <windows.h>
#include <math.h>

// One GUI session per process. All reads and gesture updates use the SDL thread.
static const volatile uint32_t *settings;
static volatile LONG *rotation_ack;
static uint32_t picture;
static AVFrame *scratch;
static struct {
    bool active, continuous;
    float x, y, origin_y, from, target;
    uint64_t start, end, next;
    struct sc_position pos;
    enum sc_orientation orientation;
    SDL_FRect rect;
} swipe;

static void
finish(struct sc_screen *screen) {
    if (!swipe.active) return;
    struct sc_control_msg msg = {
        .type = SC_CONTROL_MSG_TYPE_INJECT_TOUCH_EVENT,
        .inject_touch_event = {
            .action = AMOTION_EVENT_ACTION_UP,
            .pointer_id = SC_POINTER_ID_GENERIC_FINGER,
            .position = swipe.pos,
        },
    };
    if (sc_controller_push_msg(screen->controller, &msg)) swipe.active = false;
}

static bool
touch(struct sc_screen *screen, int action, float y) {
    struct sc_point p = sc_screen_convert_window_to_frame_coords(screen, swipe.x, y);
    p.x = CLAMP(p.x, 0, screen->frame_size.width - 1);
    p.y = CLAMP(p.y, 0, screen->frame_size.height - 1);
    struct sc_control_msg msg = {
        .type = SC_CONTROL_MSG_TYPE_INJECT_TOUCH_EVENT,
        .inject_touch_event = {
            .action = action, .pointer_id = SC_POINTER_ID_GENERIC_FINGER,
            .position = {screen->frame_size, p}, .pressure = 1.f,
        },
    };
    if (!sc_controller_push_msg(screen->controller, &msg)) return false;
    swipe.pos = msg.inject_touch_event.position;
    swipe.y = y;
    return true;
}

static void
advance(struct sc_screen *s, uint64_t now) {
    if (!swipe.active) return;
    if (settings[1] || s->paused || s->disconnected || s->orientation != swipe.orientation
            || s->frame_size.width != swipe.pos.screen_size.width
            || s->frame_size.height != swipe.pos.screen_size.height
            || memcmp(&swipe.rect, &s->rect, sizeof(s->rect))) {
        finish(s);
        return;
    }
    if (now < swipe.next) return;
    if (now <= swipe.start) return;
    float t = MIN(1.f, (float) (now - swipe.start) / (swipe.end - swipe.start));
    // Keep a single notch suitable for pagers. Brake harder on merged inputs.
    float brake = swipe.continuous ? .94f : .58f;
    float y = swipe.from + (swipe.target - swipe.from) * t * (1.f + brake * (1.f-t));
    if (!touch(s, AMOTION_EVENT_ACTION_MOVE, y) || t >= 1) finish(s);
    swipe.next = now + 8;
}

static bool
wheel(struct sc_screen *s, const SDL_MouseWheelEvent *e) {
    if (settings[1] || !e->y || !s->controller || !s->im.mp || s->im.mp->relative_mode
            || s->paused || s->camera || s->disconnected || !s->video) return false;
    float x, y;
    if (SDL_GetMouseState(&x, &y) || s->im.mouse_buttons_state ||
            !sc_screen_content_contains(s, x, y)) return true;
    if (!s->frame_size.width || !s->frame_size.height) return true;
    float density = SDL_GetWindowPixelDensity(s->window);
    if (density <= 0) return true;
    float top = s->rect.y / density, h = s->rect.h / density;
    float delta = h * .135f * CLAMP(e->y, -2.f, 2.f);
    uint64_t now = SDL_GetTicks();
    if (swipe.active && ((swipe.target - swipe.y) * delta <= 0
            || fabsf(x - swipe.x) > h * .12f || fabsf(y - swipe.origin_y) > h * .12f)) {
        finish(s);
    }
    bool continuing = swipe.active;
    float base = continuing ? swipe.y : y;
    float pending = swipe.active ? swipe.target - base : 0;
    // Bound the distance still to travel after the user's last wheel event.
    float limit = h * (continuing ? .24f : .27f);
    float target = CLAMP(base + CLAMP(pending + delta, -limit, limit), top+1, top+h-1);
    if (fabsf(target-base) < .024f*h) {
        if (swipe.active) return true;
        // Very small trackpad deltas must not turn into accidental taps.
        target = CLAMP(base + copysignf(.045f*h,delta), top+1, top+h-1);
        if (fabsf(target-base) < .024f*h) return true;
    }
    if (!swipe.active) {
        swipe.x = x;
        swipe.origin_y = y;
        swipe.rect = s->rect;
        swipe.orientation = s->orientation;
        if (!touch(s, AMOTION_EVENT_ACTION_DOWN, y)) return true;
        swipe.active = true;
        // Cross touch slop immediately, including if focus changes mid-gesture.
        if (!touch(s, AMOTION_EVENT_ACTION_MOVE, y + (target-y)*.18f)) {
            finish(s);
            return true;
        }
    }
    swipe.from = swipe.y;
    swipe.target = target;
    swipe.start = now;
    swipe.continuous = continuing;
    swipe.end = now + (continuing ? 115 : 150);
    // Even if events arrive faster than the movement clock, keep its deadline.
    if (!continuing) swipe.next = now + 8;
    return true;
}

static uint8_t lut[3][256];
static void
build_lut(uint32_t v) {
    int brightness = (v & 255) - 100;
    int contrast = (v >> 8) & 255;
    int saturation = (v >> 16) & 255;
    int warmth = ((v >> 24) - 100);
    for (int i = 0; i < 256; ++i) {
        int luma = 128 + (i - 128)*contrast/100 + brightness;
        int chroma = 128 + (i - 128)*saturation/100;
        lut[0][i] = CLAMP(luma, 0, 255);
        lut[1][i] = CLAMP(chroma - warmth/4, 0, 255);
        lut[2][i] = CLAMP(chroma + warmth/5, 0, 255);
    }
}

const AVFrame *
sc_live_picture(const AVFrame *src) {
    if (!settings || src->format != AV_PIX_FMT_YUV420P) return src;
    static bool logged;
    if (!logged) {
        LOGI("Display: YUV420P matrix=%d range=%d primaries=%d transfer=%d",
             src->colorspace, src->color_range, src->color_primaries, src->color_trc);
        logged = true;
    }
    if (picture == 0x64646464) return src;
    if (!scratch) scratch = av_frame_alloc();
    if (!scratch) return src;
    if (scratch->width != src->width || scratch->height != src->height || !scratch->data[0]) {
        av_frame_unref(scratch);
        scratch->format = src->format;
        scratch->width = src->width;
        scratch->height = src->height;
        if (av_frame_get_buffer(scratch, 32) < 0) return src;
    }
    scratch->colorspace = src->colorspace;
    scratch->color_range = src->color_range;
    for (int p=0; p<3; ++p) {
        int w = p ? (src->width+1)/2 : src->width;
        int h = p ? (src->height+1)/2 : src->height;
        for (int y=0; y<h; ++y) {
            const uint8_t *in = src->data[p] + y * src->linesize[p];
            uint8_t *out = scratch->data[p] + y * scratch->linesize[p];
            for (int x=0; x<w; ++x) out[x] = lut[p][in[x]];
        }
    }
    return scratch;
}

void sc_live_redraw(struct sc_screen *s);
void sc_live_init(void) {
    const char *key = getenv("SCRCPY_GUI_LIVE");
    if (!key) return;
    bool direct = getenv("VEYRA_LIVE_ROTATE") != NULL;
    DWORD access = direct ? FILE_MAP_WRITE : FILE_MAP_READ;
    HANDLE map = OpenFileMappingA(access, FALSE, key);
    if (!map) return;
    void *view = MapViewOfFile(map, access, 0, 0, direct ? 16 : 8);
    settings = view;
    if (view && direct) {
        rotation_ack = (volatile LONG *)view + 3;
        InterlockedExchange(rotation_ack, 1); // Ready. Request IDs start at 2.
    }
    CloseHandle(map);
    if (settings) build_lut(picture = settings[0]);
}

// Consume each toolbar request once, on the same thread as Alt+R.
static void
live_rotate(struct sc_screen *s) {
    if (!rotation_ack) return;
    LONG id = (LONG) settings[2];
    if (id < 2 || *rotation_ack == id || *rotation_ack == -id) return;
    struct sc_control_msg msg = {.type = SC_CONTROL_MSG_TYPE_ROTATE_DEVICE};
    bool queued = s->video && !s->paused && !s->camera && !s->disconnected
               && s->controller && sc_controller_push_msg(s->controller, &msg);
    InterlockedExchange(rotation_ack, queued ? id : -id);
}

bool sc_motion_tick(struct sc_screen *s);

bool sc_live_wait(struct sc_screen *s, SDL_Event *event) {
    if (!settings) {
        // A failed live-settings mapping must not strand a transparent window.
        while (sc_motion_tick(s)) {
            if (SDL_WaitEventTimeout(event, 8)) return true;
        }
        return SDL_WaitEvent(event);
    }
    for (;;) {
        live_rotate(s);
        uint32_t value = settings[0];
        if (picture != value) {
            build_lut(picture = value);
            sc_live_redraw(s);
        }
        advance(s, SDL_GetTicks());
        bool animating = sc_motion_tick(s);
        if (!SDL_WaitEventTimeout(event, (animating || swipe.active) ? 8 : 24)) continue;
        if (event->type == SDL_EVENT_MOUSE_WHEEL && wheel(s, &event->wheel)) continue;
        if (swipe.active) {
            switch (event->type) {
                case SDL_EVENT_MOUSE_MOTION: continue;
                case SDL_EVENT_MOUSE_BUTTON_DOWN:
                case SDL_EVENT_FINGER_DOWN:
                case SDL_EVENT_WINDOW_FOCUS_LOST:
                case SDL_EVENT_WINDOW_MINIMIZED:
                case SDL_EVENT_KEY_DOWN:
                    finish(s);
            }
        }
        return true;
    }
}

void sc_live_close(struct sc_screen *s) {
    if (settings) {
        finish(s);
        rotation_ack = NULL;
        UnmapViewOfFile((const void *)settings);
        settings = NULL;
        av_frame_free(&scratch);
    }
}
