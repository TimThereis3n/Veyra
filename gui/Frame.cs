using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Mirror;

public sealed partial class Session
{
    [DllImport("gdi32")] static extern nint CreateRoundRectRgn(int l,int t,int r,int b,int w,int h);
    [DllImport("gdi32")] static extern bool DeleteObject(nint obj);
    [DllImport("user32")] static extern int SetWindowRgn(nint window,nint region,bool paint);
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(nint window,int attr,ref int value,int size);
    internal static readonly IReadOnlyDictionary<string,string> FrameColors = new Dictionary<string,string>
    {
        ["青绿"]="26B59E", ["石墨黑"]="25292F", ["银灰"]="ABB6C0", ["白色"]="FFFFFF",
        ["红色"]="E5484D", ["橙色"]="F58231", ["黄色"]="F4C430", ["绿色"]="34B65C",
        ["蓝色"]="3984ED", ["靛色"]="484BB5", ["紫色"]="9367DD"
    };
    const int FrameWidth = 6;
    Window? outline;
    (nint handle,int width,int height,int radius) shape;
    internal void RefreshFrame() => QueueAlignment();

    void StyleViewer(Native.Rect bounds, double scale)
    {
        int width = bounds.R-bounds.L, height = bounds.B-bounds.T;
        if (width<=0 || height<=0 || GetPropW(hwnd,"Veyra.Transition") != 0) return;
        bool round = s.Rounded && !snapped && !fullscreen;
        int radius = round ? (int)Math.Round(12*scale) : 0;
        if (shape != (hwnd,width,height,radius))
        {
            // SDL owns the HWND and can replace its region on a resize.
            // The bundled viewer applies and verifies clipping in its own process.
            if (!App.Testing && engine.Client=="Veyra.Mirror.exe" &&
                SetPropW(hwnd,"Veyra.CornerRadius",radius+1))
                shape=(hwnd,width,height,radius);
            else
            {
                var region = round ? CreateRoundRectRgn(0,0,width+1,height+1,radius*2,radius*2) : 0;
                if ((!round || region!=0) && SetWindowRgn(hwnd,region,true)!=0)
                    shape=(hwnd,width,height,radius);
                else if (region!=0) DeleteObject(region);
            }
        }
        if (title?.Content is Border header) header.CornerRadius = new(round ? 12 : 0,round ? 12 : 0,0,0);
        if (overlay?.Content is Border cover) cover.CornerRadius = new(round ? 12 : 0);
        FrameColors.TryGetValue(s.Outline,out var color);
        if (!s.FrameEnabled || color==null || fullscreen || snapped) { outline?.Hide(); return; }
        if (outline==null)
        {
            outline=PanelWindow("投屏窗口",new Border { BorderThickness=new(FrameWidth), IsHitTestVisible=false },300,500);
            var id=new WindowInteropHelper(outline).EnsureHandle();
            SetWindowLongW(id,-20,GetWindowLongW(id,-20)|0x20|0x08000000);
        }
        var stroke=(Border)outline.Content;
        int pad=(int)Math.Round(FrameWidth*scale);
        stroke.BorderThickness=new(pad/scale);
        stroke.CornerRadius=new(round ? (radius + pad*.5)/scale : 0);
        if (stroke.Tag as string != color)
        {
            stroke.BorderBrush=new SolidColorBrush(ColorOf(color));
            stroke.Tag=color;
        }
        Stage(outline,bounds.L-pad,bounds.T-pad,width+2*pad,height+2*pad);
    }
}
