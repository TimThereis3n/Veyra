#include <SDL3/SDL.h>
#include <assert.h>
static Uint32 mouse(float *x,float *y) { *x=220; *y=710; return 0; }
#define SDL_GetMouseState mouse
#define SDL_GetWindowPixelDensity(w) 1.f
#include "gui_live.c"
#include "gui_motion.h"

static void check_motion(void) {
    assert(SDL_Init(SDL_INIT_VIDEO));
    struct sc_screen view = {.video = true};
    assert(SDL_CreateWindowAndRenderer("Veyra test", 260, 560,
        SDL_WINDOW_HIDDEN | SDL_WINDOW_BORDERLESS, &view.window, &view.renderer));
    _putenv_s("VEYRA_MOTION","1");
    motion_prepare(&view);
    assert(motion.phase == WAIT_FRAME && SDL_GetWindowOpacity(view.window) == 0);
    HWND hwnd = motion.hwnd;
    RECT before, after;
    assert(GetWindowRect(hwnd, &before));
    for (int i = 0; i < 2; ++i) {
        motion.phase = i ? LEAVING : ENTERING;
        assert(motion_target(&view));
        assert(SDL_SetRenderDrawColor(view.renderer, 12, 165, 140, 255));
        assert(SDL_RenderClear(view.renderer));
        if (i) {
            SDL_FRect right = {130, 0, 130, 560};
            assert(SDL_SetRenderDrawColor(view.renderer, 252, 165, 140, 255));
            assert(SDL_RenderFillRect(view.renderer, &right));
        }
        assert(SDL_SetRenderTarget(view.renderer, NULL));
        if (i) {
            if (strcmp(SDL_GetRendererName(view.renderer), "software")) {
                motion_soften(&view, 2.f);
                assert(motion.soft && !SDL_GetRenderTarget(view.renderer));
                assert(motion.soft->w == motion.w && motion.soft->h == motion.h);
                for (int j = 0; j <= 2; ++j) {
                    POINT corners[4];
                    assert(motion_render(&view, j*.5f, corners));
                    SDL_Surface *pixels = SDL_RenderReadPixels(view.renderer, NULL);
                    assert(pixels);
                    int distinct = 0, previous = -1, center = 0;
                    for (int x = 115; x <= 145; ++x) {
                        Uint8 red, green, blue, alpha;
                        assert(SDL_ReadSurfacePixel(pixels,x,280,&red,&green,&blue,&alpha));
                        assert(abs(green-165) < 6);
                        if (x == 128) center = red;
                        if (red > previous) distinct++;
                        previous = red;
                    }
                    printf("Exit frame %d: %d gradients, red=%d\n", j, distinct, center);
                    assert(j == 0 ? center < 20 : distinct >= 13);
                    if (j == 1) assert(center > 35 && center < 82);
                    if (j == 2) assert(center > 85);
                    SDL_DestroySurface(pixels);
                }
            }
        }
        assert(motion_draw(&view, .5f));
        float alpha = SDL_GetWindowOpacity(view.window);
        assert(alpha > 0 && alpha < 1);
    }
    motion_clear(view.window, true);
    assert(!GetPropW(hwnd, MOTION_PROP) && SDL_GetWindowOpacity(view.window) == 1);
    assert(GetWindowRect(hwnd, &after) && EqualRect(&before, &after));
    assert(SetPropW(hwnd, L"Veyra.CornerRadius", (HANDLE) 13));
    HRGN actual = CreateRectRgn(0,0,0,0);
    int w = after.right - after.left, h = after.bottom - after.top;
    for (int i = 1; i <= 2; ++i) {
        viewer_corners(&view, 100 * i);
        assert(GetWindowRgn(hwnd, actual) != ERROR);
        assert(PtInRegion(actual,w/2,h/2) && !PtInRegion(actual,0,0)
            && !PtInRegion(actual,w-1,0) && !PtInRegion(actual,0,h-1)
            && !PtInRegion(actual,w-1,h-1));
        assert(SetWindowRgn(hwnd,NULL,TRUE));
    }
    DeleteObject(actual);
    assert(turn_begin(view.window, 1000));
    turn_target(560,260);
    turn_step(1180);
    assert(GetWindowRect(hwnd,&after));
    assert(after.right-after.left > 260 && after.right-after.left < 560);
    turn_step(1360);
    assert(GetWindowRect(hwnd,&after) && after.right-after.left==560 && after.bottom-after.top==260);
    turn_step(1600);
    assert(turn.alpha==255 && !turn.reveal);
    turn_mask(view.renderer);
    turn.ready=true;
    turn_step(1700);
    turn_step(1755);
    assert(turn.alpha>=127 && turn.alpha<=128);
    turn_step(1810);
    assert(!turn.active && !GetPropW(hwnd,L"Veyra.Turning"));
    printf("Rotation: midpoint, bounds, delayed upload, fade and cleanup passed.\n");
    printf("Motion test passed with %s: opacity, projection, restored bounds.\n",
           SDL_GetRendererName(view.renderer));
    SDL_DestroyRenderer(view.renderer);
    SDL_DestroyWindow(view.window);
    SDL_Quit();
}

static int down, up, moves, last_y, rotations;
bool sc_controller_push_msg(struct sc_controller *controller,const struct sc_control_msg *msg) {
    if (msg->type == SC_CONTROL_MSG_TYPE_ROTATE_DEVICE) {
        ++rotations;
        return rotations != 2;
    }
    assert(msg->type==SC_CONTROL_MSG_TYPE_INJECT_TOUCH_EVENT);
    assert(msg->inject_touch_event.pointer_id==SC_POINTER_ID_GENERIC_FINGER);
    assert(msg->inject_touch_event.position.point.x==220);
    last_y=msg->inject_touch_event.position.point.y;
    if(msg->inject_touch_event.action==AMOTION_EVENT_ACTION_DOWN) {down++;assert(last_y==710);}
    else if(msg->inject_touch_event.action==AMOTION_EVENT_ACTION_UP) up++;
    else moves++;
    return true;
}
struct sc_point sc_screen_convert_window_to_frame_coords(struct sc_screen *s,float x,float y) {return (struct sc_point){x,y};}
bool sc_screen_content_contains(struct sc_screen *s,float x,float y){return true;}
void sc_live_redraw(struct sc_screen *s){}
bool sc_motion_tick(struct sc_screen *s) { return false; }
int main(void) {
    char name[64];
    snprintf(name,sizeof name,"Local\\scrcpy-test-%lu",GetCurrentProcessId());
    HANDLE map=CreateFileMappingA(INVALID_HANDLE_VALUE,NULL,PAGE_READWRITE,0,16,name);
    uint32_t *p=MapViewOfFile(map,FILE_MAP_WRITE,0,0,16);
    assert(p);
    p[0]=0x64646464;
    _putenv_s("SCRCPY_GUI_LIVE",name);
    _putenv_s("VEYRA_LIVE_ROTATE","1");
    sc_live_init();
    assert(settings && picture==p[0]);
    struct sc_mouse_processor mp={0};
    struct sc_screen s={.frame_size={450,1000},.rect={0,0,450,1000},.video=true,.im={.mp=&mp}};
    s.controller=(void*)&s;
    assert(p[3]==1);
    p[2]=2;
    live_rotate(&s);
    live_rotate(&s);
    assert(p[3]==2 && rotations==1);
    p[2]=3;
    live_rotate(&s);
    live_rotate(&s);
    assert((int32_t)p[3]==-3 && rotations==2);
    s.paused=true;
    p[2]=4;
    live_rotate(&s);
    s.paused=false;
    live_rotate(&s);
    assert((int32_t)p[3]==-4 && rotations==2);
    p[2]=5;
    live_rotate(&s);
    assert(p[3]==5 && rotations==3 && p[0]==picture && p[1]==0);
    puts("Direct rotation: send, deduplication, refusal, pause and recovery passed.");
    SDL_MouseWheelEvent e={.y=-1};
    assert(wheel(&s,&e));
    uint64_t start=swipe.start;
    for(int i=1;i<=20;i++) advance(&s,start+8*i);
    assert(!swipe.active && down==1 && up==1 && moves>=18 && last_y==575);
    assert(wheel(&s,&e) && down==2);
    uint64_t deadline=swipe.next;
    for(int i=0;i<60;i++) assert(wheel(&s,&e) && swipe.next==deadline);
    assert(down==2 && swipe.continuous);
    assert(swipe.from-swipe.target <= 240.01f && swipe.end-swipe.start==115);
    advance(&s,swipe.start+16);
    assert(last_y<680 && swipe.active);
    advance(&s,swipe.end-16);
    assert(fabsf(last_y-swipe.target)<9);
    e.y=1;
    assert(wheel(&s,&e) && down==3 && up==2);
    p[1]=1;
    advance(&s,swipe.end);
    assert(!swipe.active && up==3 && !wheel(&s,&e));
    AVFrame *frame=av_frame_alloc();
    frame->format=AV_PIX_FMT_YUV420P;
    frame->width=864;
    frame->height=1920;
    assert(av_frame_get_buffer(frame,32)==0);
    for(int i=0;i<3;i++) memset(frame->data[i],80+20*i,frame->linesize[i]*(i?960:1920));
    assert(sc_live_picture(frame)==frame);
    build_lut(picture=0x64006464);
    const AVFrame *out=sc_live_picture(frame);
    assert(out!=frame && out->data[1][0]==128 && out->data[2][0]==128 && frame->data[1][0]==100);
    // Low blue light shifts the blue-difference channel downward. The
    // input frame shared with the recording pipeline must remain untouched.
    build_lut(picture=0x94646462);
    out=sc_live_picture(frame);
    assert(out->data[0][0]==78 && out->data[1][0]==88 && out->data[2][0]==129);
    assert(frame->data[0][0]==80 && frame->data[1][0]==100 && frame->data[2][0]==120);
    build_lut(picture=0x8c646e78);
    out=sc_live_picture(frame);
    assert(out->data[0][0]==96 && out->data[1][0]==90 && out->data[2][0]==128);
    uint64_t then=SDL_GetTicks();
    for(int i=0;i<160;i++) sc_live_picture(frame);
    printf("Live tests passed: mapped settings, scroll, merge, reverse, native fallback, source unchanged. 864x1920 YUV %.2f ms/frame\n",(SDL_GetTicks()-then)/160.);
    av_frame_free(&frame);
    sc_live_close(&s);
    UnmapViewOfFile(p);
    CloseHandle(map);
    check_motion();
    return 0;
}
