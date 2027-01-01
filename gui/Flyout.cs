using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using Forms = System.Windows.Forms;

namespace Mirror;

internal sealed class Flyout : Window
{
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    readonly DispatcherTimer timer = new() { Interval=TimeSpan.FromMilliseconds(32) };
    readonly bool tray;
    nint foreground;
    int outside;
    bool down;
    internal bool Choosing;
    internal Button? Toggle;
    bool OnToggle()
    {
        if (Toggle is not { IsVisible:true } b || !Native.GetCursorPos(out var p)) return false;
        var point = b.PointFromScreen(new Point(p.X,p.Y));
        return new Rect(b.RenderSize).Contains(point);
    }

    internal Flyout(bool fromTray)
    {
        tray=fromTray;
        Style=(Style)Application.Current.Resources["Base"];
        WindowStyle=WindowStyle.None;
        ResizeMode=ResizeMode.NoResize;
        ShowInTaskbar=false;
        ShowActivated=!tray;
        Topmost=true;
        AllowsTransparency=true;
        Background=Brushes.Transparent;
        SizeToContent=SizeToContent.WidthAndHeight;
        Opacity=0;
        PreviewKeyDown += (_,e)=>
        {
            if (e.Key==Key.Escape && !Choosing) { e.Handled=true; Close(); }
            if (e.Key is Key.Down or Key.Up)
            {
                (Keyboard.FocusedElement as UIElement ?? this).MoveFocus(new TraversalRequest(
                    e.Key==Key.Down ? FocusNavigationDirection.Next : FocusNavigationDirection.Previous));
                e.Handled=true;
            }
        };
        KeyboardNavigation.SetTabNavigation(this, KeyboardNavigationMode.Cycle);
        Closed += (_,_)=>timer.Stop();
        timer.Tick += (_,_)=>CheckPointer();
    }

    void CheckPointer()
    {
        if (Choosing || OnToggle()) return;
        if (!Native.GetCursorPos(out var p) || !Native.GetWindowRect(new WindowInteropHelper(this).Handle,out var r)) return;
        bool inside=p.X>=r.L && p.X<r.R && p.Y>=r.T && p.Y<r.B;
        bool pressed=GetAsyncKeyState(1)<0 || GetAsyncKeyState(2)<0;
        if (inside) outside=0; else outside++;
        if (GetAsyncKeyState(27)<0 || (!inside && pressed && !down) ||
            (tray && outside>22 && foreground!=GetForegroundWindow()) || (!tray && outside>20 && !IsActive))
            Close();
        down=pressed;
    }

    internal void Display(int x,int y,bool left=false)
    {
        var screen=Forms.Screen.FromPoint(new System.Drawing.Point(x,y)).WorkingArea;
        var handle=new WindowInteropHelper(this).EnsureHandle();
        if (tray)
        {
            // Keep Explorer's notification overflow panel in the foreground.
            HwndSource.FromHwnd(handle)!.AddHook(NoActivation);
            foreground=GetForegroundWindow();
        }
        Native.SetWindowPos(handle,0,x,y,0,0,0x15);
        Show();
        var dpi=VisualTreeHelper.GetDpi(this);
        int width=(int)Math.Ceiling(ActualWidth*dpi.DpiScaleX);
        int height=(int)Math.Ceiling(ActualHeight*dpi.DpiScaleY);
        int px=tray ? x-16 : left ? x-width-6 : x+6;
        if (!tray && !left && px+width>screen.Right) px=x-width-48;
        px=Math.Clamp(px,screen.Left,Math.Max(screen.Left,screen.Right-width-5));
        int py=tray ? (y-height-6<screen.Top ? y+6 : y-height-6) : y-height/2;
        py=Math.Clamp(py,screen.Top,Math.Max(screen.Top,screen.Bottom-height));
        Native.SetWindowPos(handle,0,px,py,0,0,0x15);
        if (!tray)
        {
            Native.SetForegroundWindow(handle);
            Activate();
            Deactivated += (_,_)=>Dispatcher.InvokeAsync(()=>{ if (IsVisible && !IsActive && !Choosing && !OnToggle()) Close(); });
        }
        Opacity=1;
        if (SystemParameters.ClientAreaAnimation)
            BeginAnimation(OpacityProperty,new DoubleAnimation(0,1,TimeSpan.FromMilliseconds(100)));
        timer.Start();
    }
    static nint NoActivation(nint h,int msg,nint wp,nint lp,ref bool handled)
    {
        if (msg==0x21) { handled=true; return 3; }
        return 0;
    }
}

public sealed partial class Session
{
    Flyout? moreMenu;
    void OpenTools(Window barWindow)
    {
        if (moreMenu!=null) { moreMenu.Close(); return; }
        var menu = moreMenu = new Flyout(false);
        new WindowInteropHelper(menu).Owner = new WindowInteropHelper(barWindow).Handle;
        menu.Closed += (_,_)=>{ moreMenu=null; last=DateTime.Now; };
        menu.Content=ToolsBody(menu.Close);
        var button=menu.Toggle=tools["more"];
        var origin=button.PointToScreen(new Point(s.Dock=="右侧" ? 0 : button.ActualWidth,button.ActualHeight/2));
        menu.Display((int)origin.X,(int)origin.Y,s.Dock=="右侧");
    }
    internal Border ToolsBody(Action close)
    {
        var list=Stack();
        var dismiss=Btn("","close",close,true,"关闭菜单");
        dismiss.Width=32; dismiss.Height=30; dismiss.Padding=new(0); dismiss.Content=Icon("close",14);
        list.Children.Add(Columns((0,Txt("更多操作",14,"Text",true).Gap(12)),(-1,dismiss)).Gap(t:3,b:4));
        void Item(string text,string icon,Action action,bool enabled=true,string? extra=null,bool selected=false)
        {
            var b=Btn(text,null,()=>
            {
                close();
                if (!disposed && !stopping) action();
            },true);
            var label=Txt("",14); label.Text=text;
            b.Content=Columns((26,Icon(icon,16)),(0,label),(-1,Txt(extra??"",12,"Muted")));
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            b.IsEnabled=enabled;
            if (selected) b.Bg("Sel").Fg("Green");
            list.Children.Add(b.WithHeight(37));
        }
        void Line()=>list.Children.Add(Rule().Gap(8,5,8,5));
        Line();
        Item(T("刷新视频流"),"refresh",()=>Shortcut(82,0x13,true),true,"Alt + Shift + R");
        Item(T("重新投屏"),"play",()=>{ if (!main.BlockLeaving()) Restart(null,false); else main.Dashboard(); },!recording);
        if (engine.Enhanced || App.Testing)
        {
            Line();
            var mode=Select(Picture.Names,Picture.NameOf(s),v=>{
                if (v==Picture.Custom && s.CustomPicture==null) return;
                main.SetPicture(v); close();
            },Picture.Display);
            mode.Width=136; Label(mode,"画面方案");
            mode.DropDownClosed+=(_,_)=>{ if (moreMenu!=null) moreMenu.Choosing=false; };
            mode.DropDownOpened+=(_,_)=>{
                if (moreMenu!=null) moreMenu.Choosing=true;
                if (mode.ItemContainerGenerator.ContainerFromIndex(mode.Items.Count-1) is ComboBoxItem item)
                    item.IsEnabled=s.CustomPicture!=null || Picture.NameOf(s)==Picture.Custom;
            };
            list.Children.Add(Columns((0,Txt("画面方案",14,"Text")),(-1,mode)).WithHeight(55).Gap(12,0,8));
        }
        Line();
        Item(T("工具栏设置"),"gear",main.ShowControls);
        var body=Box(list.Gap(6,6,6,6),"Paper",12);
        body.Width=294; return body;
    }
}
