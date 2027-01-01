// SPDX-License-Identifier: Apache-2.0
// Windows GUI only. All rendering and window changes run on the SDL thread.
#ifndef SC_GUI_MOTION_H
#define SC_GUI_MOTION_H
#include <windows.h>
#include <math.h>

#define MOTION_PROP L"Veyra.Transition"
#define SKIP_EXIT_PROP L"Veyra.SkipExit"
enum phase { IDLE, WAIT_FRAME, ENTERING, LEAVING };
static struct {
    enum phase phase;
    HWND hwnd;
    SDL_Texture *scene;
    SDL_Texture *soft;
    Uint64 start, next;
    int w, h;
    bool clipped;
} motion;

// A region belongs to the video window. Recheck it after SDL or Windows
// changes the window style, even if the dimensions have not changed.
static void
viewer_corners(struct sc_screen *s, Uint64 now) {
    static Uint64 next;
    static HWND last;
    static int last_radius = -1;
    if (!s->window || now < next || motion.phase != IDLE) return;
    next = now + 16;
    HWND window = SDL_GetPointerProperty(SDL_GetWindowProperties(s->window),
                                         SDL_PROP_WINDOW_WIN32_HWND_POINTER, NULL);
    if (!window || IsIconic(window)) return;
    uintptr_t request = (uintptr_t) GetPropW(window, L"Veyra.CornerRadius");
    if (!request || request > 512) return;
    int radius = (int) request - 1;
    if (!radius && last == window && last_radius == 0) return;
    RECT rect;
    if (!GetWindowRect(window, &rect)) return;
    int w = rect.right - rect.left, h = rect.bottom - rect.top;
    if (w <= 0 || h <= 0) return;
    HRGN desired = NULL;
    if (radius) {
        desired = CreateRoundRectRgn(0, 0, w + 1, h + 1, 2 * radius, 2 * radius);
        if (!desired) return;
        HRGN actual = CreateRectRgn(0, 0, 0, 0);
        bool same = actual && GetWindowRgn(window, actual) != ERROR
                 && EqualRgn(actual, desired);
        if (actual) DeleteObject(actual);
        if (same) {
            last = window;
            last_radius = radius;
            DeleteObject(desired);
            return;
        }
    }
    if (SetWindowRgn(window, desired, TRUE)) {
        last = window;
        last_radius = radius;
    } else if (desired) DeleteObject(desired);
}

static float
smooth(float t) {
    return t * t * (3.f - 2.f * t);
}

// The actual frame dimensions trigger the transition, never a rotate request.
// A valid upload and a finished resize are both required before revealing video.
static struct {
    HWND hwnd;
    RECT from, to;
    Uint64 start, next, reveal;
    bool active, ready, resize;
    Uint8 alpha;
} turn;

static void
turn_clear(void) {
    if (turn.hwnd) {
        RemovePropW(turn.hwnd, L"Veyra.Turning");
        RemovePropW(turn.hwnd, L"Veyra.TurnWidth");
        RemovePropW(turn.hwnd, L"Veyra.TurnHeight");
    }
    turn = (typeof(turn)) {0};
}

static bool
turn_begin(SDL_Window *window, Uint64 now) {
    HWND hwnd = SDL_GetPointerProperty(SDL_GetWindowProperties(window),
                                      SDL_PROP_WINDOW_WIN32_HWND_POINTER, NULL);
    RECT r;
    if (!hwnd || !GetWindowRect(hwnd, &r) || IsIconic(hwnd)) return false;
    turn_clear();
    turn = (typeof(turn)) {.hwnd=hwnd, .from=r, .to=r, .start=now,
                          .active=true, .alpha=255};
    SetPropW(hwnd, L"Veyra.Turning", (HANDLE)1);
    return true;
}

static void
turn_target(int w, int h) {
    MONITORINFO info = {.cbSize=sizeof(info)};
    RECT r = turn.from;
    int x = (r.left+r.right-w)/2, y = (r.top+r.bottom-h)/2;
    if (GetMonitorInfoW(MonitorFromWindow(turn.hwnd, MONITOR_DEFAULTTONEAREST), &info)) {
        RECT a = info.rcWork;
        if (x+w > a.right) x = a.right-w;
        if (y+h > a.bottom) y = a.bottom-h;
        if (x < a.left) x = a.left;
        if (y < a.top) y = a.top;
    }
    turn.to = (RECT){x,y,x+w,y+h};
    SetPropW(turn.hwnd,L"Veyra.TurnWidth",(HANDLE)(intptr_t)w);
    SetPropW(turn.hwnd,L"Veyra.TurnHeight",(HANDLE)(intptr_t)h);
    turn.resize = true;
}

static void
turn_step(Uint64 now) {
    turn.next = now + 12;
    float t = fminf(1.f, (now-turn.start)/360.f);
    if (turn.resize) {
        float wave = sinf(3.14159265f*t);
        float k = smooth(t) - .013f*sinf(12.5663706f*t)*wave*wave;
        SetPropW(turn.hwnd,L"Veyra.Turning",(HANDLE)(intptr_t)(1+lroundf(k*1000)));
        RECT a = turn.from, b = turn.to;
        int x = a.left+lroundf((b.left-a.left)*k);
        int y = a.top+lroundf((b.top-a.top)*k);
        int right = a.right+lroundf((b.right-a.right)*k);
        int bottom = a.bottom+lroundf((b.bottom-a.bottom)*k);
        if (!SetWindowPos(turn.hwnd,NULL,x,y,right-x,bottom-y,
                          SWP_NOZORDER|SWP_NOACTIVATE|SWP_NOOWNERZORDER) || t>=1)
            turn.resize = false;
    }
    if (t<1 || !turn.ready) return;
    if (!turn.reveal) turn.reveal = now;
    float fade = fminf(1.f,(now-turn.reveal)/110.f);
    turn.alpha = (Uint8)lroundf(255*(1-smooth(fade)));
    if (fade>=1) turn_clear();
}

static void
turn_mask(SDL_Renderer *renderer) {
    SDL_BlendMode blend;
    SDL_GetRenderDrawBlendMode(renderer,&blend);
    SDL_SetRenderDrawBlendMode(renderer,SDL_BLENDMODE_BLEND);
    SDL_SetRenderDrawColor(renderer,82,88,92,turn.alpha);
    SDL_RenderFillRect(renderer,NULL);
    SDL_SetRenderDrawBlendMode(renderer,blend);
}

static void
motion_clear(SDL_Window *window, bool restore) {
    if (motion.clipped) SetWindowRgn(motion.hwnd, NULL, TRUE);
    if (restore) SDL_SetWindowOpacity(window, 1.f);
    RemovePropW(motion.hwnd, MOTION_PROP);
    if (motion.scene) SDL_DestroyTexture(motion.scene);
    if (motion.soft) SDL_DestroyTexture(motion.soft);
    motion = (typeof(motion)) {0};
}

static void
motion_prepare(struct sc_screen *s) {
    const char *mode = getenv("VEYRA_MOTION");
    if (!mode || strcmp(mode, "1") || !s->video ||
            (SDL_GetWindowFlags(s->window) & SDL_WINDOW_FULLSCREEN)) return;
    motion.hwnd = SDL_GetPointerProperty(SDL_GetWindowProperties(s->window),
                                        SDL_PROP_WINDOW_WIN32_HWND_POINTER, NULL);
    if (!motion.hwnd || !SetPropW(motion.hwnd, MOTION_PROP, (HANDLE)1)) return;
    if (!SDL_SetWindowOpacity(s->window, 0.f)) {
        motion_clear(s->window, true);
        return;
    }
    motion.phase = WAIT_FRAME;
    motion.start = SDL_GetTicks();
}

// Render to a temporary GPU target only during transitions. No desktop readback.
static bool
motion_target(struct sc_screen *s) {
    int w, h;
    if (!SDL_GetRenderOutputSize(s->renderer, &w, &h) || w < 32 || h < 32
            || IsIconic(motion.hwnd) || (SDL_GetWindowFlags(s->window) & SDL_WINDOW_FULLSCREEN)) return false;
    if (!motion.scene) {
        motion.w = w;
        motion.h = h;
        motion.scene = SDL_CreateTexture(s->renderer, SDL_PIXELFORMAT_XRGB8888,
                                         SDL_TEXTUREACCESS_TARGET, w, h);
        if (!motion.scene || !SDL_SetTextureBlendMode(motion.scene, SDL_BLENDMODE_NONE))
            return false;
    }
    return w == motion.w && h == motion.h && SDL_SetRenderTarget(s->renderer, motion.scene);
}

// Separable Gaussian on the last frame only. Normalize each incremental
// blend by the weight accumulated so far. Extend the edge texels to avoid
// dark borders. All targets stay at the native output resolution.
static bool
motion_pass(SDL_Renderer *renderer, SDL_Texture *src, SDL_Texture *dst,
            bool horizontal, float sigma) {
    if (!SDL_SetRenderTarget(renderer, dst)) return false;
    bool ok = SDL_RenderTexture(renderer, src, NULL, NULL)
           && SDL_SetTextureBlendMode(src, SDL_BLENDMODE_BLEND);
    float total = 1;
    int radius = (int) ceilf(3 * sigma);
    for (int d = 1; ok && d <= radius; ++d) {
        float weight = expf(-.5f * d*d / (sigma*sigma));
        for (int sign = -1; ok && sign <= 1; sign += 2) {
            total += weight;
            SDL_FRect rect = {0, 0, motion.w, motion.h};
            SDL_FRect edge = rect, pad = rect;
            if (horizontal) {
                rect.x = sign*d;
                edge.w = 1;
                pad.w = d;
                if (sign < 0) { edge.x = motion.w-1; pad.x = motion.w-d; }
            } else {
                rect.y = sign*d;
                edge.h = 1;
                pad.h = d;
                if (sign < 0) { edge.y = motion.h-1; pad.y = motion.h-d; }
            }
            ok = SDL_SetTextureAlphaModFloat(src, weight/total)
              && SDL_RenderTexture(renderer, src, NULL, &rect)
              && SDL_RenderTexture(renderer, src, &edge, &pad);
        }
    }
    SDL_SetTextureAlphaModFloat(src, 1);
    SDL_SetTextureBlendMode(src, SDL_BLENDMODE_NONE);
    return SDL_SetRenderTarget(renderer, NULL) && ok;
}

static void
motion_soften(struct sc_screen *s, float dpi) {
    SDL_Renderer *renderer = s->renderer;
    float sigma = fminf(2.8f * dpi, 10.f);
    if (sigma <= 0 || !strcmp(SDL_GetRendererName(renderer), "software")) return;
    SDL_Texture *temp = SDL_CreateTexture(renderer, SDL_PIXELFORMAT_XRGB8888,
        SDL_TEXTUREACCESS_TARGET, motion.w, motion.h);
    if (!temp) return;
    SDL_Texture *soft = SDL_CreateTexture(renderer, SDL_PIXELFORMAT_XRGB8888,
        SDL_TEXTUREACCESS_TARGET, motion.w, motion.h);
    if (soft && motion_pass(renderer, motion.scene, temp, true, sigma)
             && motion_pass(renderer, temp, soft, false, sigma)
             && SDL_SetTextureBlendMode(soft, SDL_BLENDMODE_BLEND)
             && SDL_SetTextureScaleMode(soft, SDL_SCALEMODE_LINEAR)) {
        motion.soft = soft;
    } else if (soft) {
        SDL_DestroyTexture(soft);
    }
    SDL_DestroyTexture(temp);
}

// Project both edges around the left hinge. Clip the HWND without changing
// its bounds, so Windows retains the original snap and restore rectangles.
static bool
motion_render(struct sc_screen *s, float t, POINT *corners) {
    SDL_Renderer *renderer = s->renderer;
    bool enter = motion.phase == ENTERING;
    float k = enter ? (1-t)*(1-t) : smooth(t);

    float angle = enter ? k * (14.f * 3.14159265f / 180.f) : 0;
    float scale = 1 - k * (enter ? .036f : .038f);
    float persp = 1 / (1 + sinf(angle)*scale/3.4f);
    float w = motion.w, h = motion.h;
    float dpi = SDL_GetWindowDisplayScale(s->window);
    float mid = h*.5f + fminf((enter ? 10 : 7)*dpi, h*.018f)*k;
    float l = enter ? 0 : w*(1-scale)*.5f;
    float r = l + w*scale*cosf(angle)*persp;
    float a = h*.5f*scale, b = a*persp;
    corners[0] = (POINT){l, mid-a};
    corners[1] = (POINT){r, mid-b};
    corners[2] = (POINT){r, mid+b};
    corners[3] = (POINT){l, mid+a};
    SDL_FColor white = {1,1,1,1};
    SDL_Vertex quad[] = {
        {{l,mid-a},white,{0,0}}, {{r,mid-b},white,{1,0}},
        {{r,mid+b},white,{1,1}}, {{l,mid+a},white,{0,1}},
    };
    int indices[] = {0,1,2,0,2,3};
    if (!SDL_RenderClear(renderer)
            || !SDL_RenderGeometry(renderer, motion.scene, quad, 4, indices, 6))
        return false;
    if (motion.soft) {
        // SDL_RenderGeometry reads vertex alpha, not texture modulation.
        for (int i = 0; i < 4; ++i) quad[i].color.a = k;
        SDL_RenderGeometry(renderer, motion.soft, quad, 4, indices, 6);
    }
    return true;
}

static bool
motion_draw(struct sc_screen *s, float t) {
    POINT corners[4];
    if (!motion_render(s, t, corners)) return false;
    float alpha = motion.phase == ENTERING ? smooth(fminf(1, t*280/185)) : 1-smooth(t);
    HRGN region = CreatePolygonRgn(corners, 4, WINDING);
    if (!region || !SetWindowRgn(motion.hwnd, region, FALSE)) {
        if (region) DeleteObject(region);
        return false;
    }
    motion.clipped = true;
    if (!SDL_RenderPresent(s->renderer)) return false;
    return SDL_SetWindowOpacity(s->window, alpha);
}
#endif
