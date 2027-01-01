using Forms = System.Windows.Forms;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using System.Threading;

namespace Mirror;

public partial class App
{
    EventWaitHandle? activation;
    RegisteredWaitHandle? listener;
    bool FirstInstance()
    {
        activation = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Veyra.Dashboard.1", out bool first);
        if (!first) { activation.Set(); return false; }
        listener = ThreadPool.RegisterWaitForSingleObject(activation, (_,_) =>
            Dispatcher.InvokeAsync(() => (MainWindow as Main)?.Dashboard()),null,Timeout.Infinite,false);
        return true;
    }
}

public partial class Main
{
    Forms.NotifyIcon? tray;
    System.Drawing.Icon? trayIcon;
    Window? menuWindow;
    bool quitting;

    void SetupTray()
    {
        try
        {
            using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/Veyra.ico")).Stream;
            trayIcon = new System.Drawing.Icon(stream,32,32);
            tray = new Forms.NotifyIcon { Icon=trayIcon, Text="Veyra", Visible=true };
            tray.MouseUp += (_,e) =>
            {
                if (closed || !NativeEnabled(new WindowInteropHelper(this).Handle)) return;
                if (e.Button == Forms.MouseButtons.Left) Dashboard();
                if (e.Button == Forms.MouseButtons.Right) OpenTray();
            };
        }
        catch (Exception ex) { DisposeTray(); Log(ex.Message); }
    }
    [System.Runtime.InteropServices.DllImport("user32",EntryPoint="IsWindowEnabled")]
    static extern bool NativeEnabled(nint hwnd);
    void DisposeTray()
    {
        menuWindow?.Close();
        tray?.Dispose(); tray=null;
        trayIcon?.Dispose(); trayIcon=null;
    }
    internal void Dashboard()
    {
        if (closed) return;
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState=WindowState.Normal;
        Activate();
    }
    void HideDashboard()
    {
        if (tray == null || closed) return;
        Hide();
    }
    void QuitApp()
    {
        if (Dirty) Dashboard();
        quitting=true;
        try { Close(); } finally { quitting=false; }
    }
    bool ConfirmExit()
    {
        int count = sessions.Count, recording = sessions.Values.Count(a=>a.Recording);
        string prompt = Chinese ? $"退出将结束全部投屏（{count} 个）" + (recording>0 ? $"，并保存正在录制的视频（{recording} 个）" : "") + "。是否退出？"
            : $"Exit Veyra and stop {count} mirroring session{(count==1?"":"s")}" +
              (recording>0 ? $" and save {recording} recording{(recording==1?"":"s")}" : "") + "?";
        return Confirm(this,prompt,"退出 Veyra");
    }
    Border TrayBody(Action dismiss)
    {
        var session = Active;
        var target = selected;
        var label = session == null ? target?.Status ?? "未检测到设备" : session.Recording ? "录制中" : "投屏中";
        var color = session?.Recording == true ? "Error" : target?.Ready == true ? "Green" : "Muted";
        var title = Txt("",14,"Text",true);
        title.Text = target?.Friendly ?? "Veyra"; title.ToolTip=title.Text;
        var time = Txt(session?.Elapsed ?? T(target?.Link ?? ""),12,"Muted");
        if (session != null)
        {
            var pulse = new DispatcherTimer { Interval=TimeSpan.FromSeconds(1) };
            pulse.Tick += (_,_) => time.Text=session.Elapsed;
            time.Loaded += (_,_)=>pulse.Start();
            time.Unloaded += (_,_)=>pulse.Stop();
        }
        var mark = new Image { Source=BitmapFrame.Create(new Uri("pack://application:,,,/Veyra.ico"),
            BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad).Decoder!.Frames.MaxBy(f=>f.PixelWidth),Width=32,Height=32 };
        RenderOptions.SetBitmapScalingMode(mark,BitmapScalingMode.HighQuality);
        var list = Stack(Columns((44,mark),(0,Stack(title,Columns((0,Txt("●  "+T(label),12,color)),(-1,time)).Gap(t:4)))).Gap(10,10,10,8));
        void Line() => list.Children.Add(Rule().Gap(8,5,8,5));
        void Item(string icon,string name,Action action,bool enabled=true,bool danger=false)
        {
            var btn = Btn(name,null,() =>
            {
                dismiss();
                if (closed) return;
                if (session != null && (icon is "cam" or "rec" or "max" or "device") &&
                    !sessions.ContainsValue(session)) return;
                action();
            },true);
            btn.Content = Columns((30,UI.Icon(icon,17)),(0,Txt(name)));
            btn.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            btn.IsEnabled=enabled;
            if (danger) btn.Fg("Error");
            list.Children.Add(btn.WithHeight(37));
        }
        Line();
        Item("toolbar","控制面板",Dashboard);
        if (session != null) Item("device","显示投屏窗口",session.Reveal,!session.Busy);
        if (devices.Count > 1) Item("layers","切换设备",()=>{ Dashboard(); if (!BlockLeaving()) ChooseDevice(); });
        Line();
        if (session != null)
        {
            Item("cam","截图",session.Capture,!session.Busy);
            Item("rec",session.Recording ? (Chinese ? "结束录制" : "Stop recording") : "开始录制",()=>session.ToggleRecording(this),!session.Busy,session.Recording);
            Item("max",Chinese ? "结束投屏" : "Stop mirroring",()=>{ if (Dirty) { Dashboard(); BlockLeaving(); } else session.Stop(); },!session.Busy);
        }
        else if (target?.Ready == true)
        {
            void Start(bool rec)
            {
                if (Dirty) { Dashboard(); BlockLeaving(); return; }
                if (selected?.Serial == target.Serial && Active == null) LaunchOrStop(rec);
            }
            Item("play",Chinese ? "开始投屏" : "Start mirroring",()=>Start(false));
            Item("rec",Chinese ? "录制投屏" : "Record screen",()=>Start(true));
        }
        else
        {
            Item("refresh","刷新设备列表",()=>_ = Refresh(true));
            Item("wifi","无线连接",()=>{ Dashboard(); if (!BlockLeaving()) Wireless(); });
        }
        Line();
        Item("gear","设置",ShowControls);
        Item("power","退出 Veyra",QuitApp);
        var body = Box(list.Gap(6,6,6,6),"Paper",14);
        body.Width=266;
        return body;
    }
    void OpenTray()
    {
        menuWindow?.Close();
        Native.GetCursorPos(out var pt);
        var menu = new Flyout(true);
        menuWindow=menu;
        menu.Content=TrayBody(menu.Close);
        menu.Closed+=(_,_)=>menuWindow=null;
        menu.Display(pt.X,pt.Y);
    }
}
