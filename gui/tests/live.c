#include <SDL3/SDL.h>
#include <assert.h>
static Uint32 mouse(float *x,float *y) { *x=220; *y=710; return 0; }
#define SDL_GetMouseState mouse
#define SDL_GetWindowPixelDensity(w) 1.f
#include "gui_live.c"

static int down, up, moves, last_y;
bool sc_controller_push_msg(struct sc_controller *controller,const struct sc_control_msg *msg) {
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
int main(void) {
    char name[64];
    snprintf(name,sizeof name,"Local\\scrcpy-test-%lu",GetCurrentProcessId());
    HANDLE map=CreateFileMappingA(INVALID_HANDLE_VALUE,NULL,PAGE_READWRITE,0,8,name);
    uint32_t *p=MapViewOfFile(map,FILE_MAP_WRITE,0,0,8);
    assert(p);
    p[0]=0x64646464;
    _putenv_s("SCRCPY_GUI_LIVE",name);
    sc_live_init();
    assert(settings && picture==p[0]);
    struct sc_mouse_processor mp={0};
    struct sc_screen s={.frame_size={450,1000},.rect={0,0,450,1000},.video=true,.im={.mp=&mp}};
    s.controller=(void*)&s;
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
    return 0;
}
