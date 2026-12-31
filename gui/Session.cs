using System.Runtime.InteropServices;
using System.Windows.Interop;
namespace Mirror;

public partial class Main
{
    void LaunchOrStop(bool recording)
    {
        if (BlockLeaving()) return;
        if (Active != null) { Active.Stop(); Notice("正在结束投屏…"); return; }
        if (selected?.Ready == true) StartSession(selected, P with { }, recording);
    }
    void StartSession(Device d, Profile profile, bool recording, Native.Rect? place = null, Profile? fallback = null)
    {
        if (closed || sessions.ContainsKey(d.Serial)) return;
        try
        {
            var session = new Session(this, d, profile, engine, recording);
            session.Start(place, fallback);
            sessions.Add(d.Serial, session); Redraw(); if (!App.Testing) Notice(recording ? "正在启动录制…" : "正在启动投屏…");
        }
        catch (Exception ex) { Error(ex.Message); if (fallback != null) { s.Current = fallback; Save(); StartSession(d, fallback, false, place); } }
    }
    public void Ended(Session session, Device device, Profile profile, int code, bool? restart)
    {
        sessions.Remove(device.Serial);
        Connection.Record($"session-exit code={code} recording={session.Recording}");
        if (device.Serial == selected?.Serial) checkingConnection = false;
        if (closed) { if (sessions.Count == 0) Dispatcher.InvokeAsync(Close); return; }
        if (code == 0 && restart.HasValue)
        {
            var next = session.Next ?? profile;
            StartSession(device, next, restart.Value, session.Place, session.Next == null ? null : profile);
        }
        else if (code != 0 && session.Fallback is { } old && code != 2)
        {
            if (s.Current == profile) { s.Current = old; Save(); }
            StartSession(device, old, false, session.Place);
            Error("使用新配置投屏失败，已尝试恢复之前的配置");
        }
        else if (code != 0)
        {
            Error(code == 2 ? "投屏连接中断" : "投屏失败，请查看运行日志");
            if (!App.Testing) _ = Refresh(true);
        }
        else if (session.Recording) Notice("录制已结束");
        if (page == 2) Render(2); else Redraw();
    }
    public void ShowControls() { Show(); if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal; Activate(); ShowPage(6); }
    public void Persist() => Save();
}

public static class Native
{
    [StructLayout(LayoutKind.Sequential)] public struct Rect { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] public struct Point { public int X, Y; }
    [DllImport("user32")] public static extern bool GetWindowRect(nint h, out Rect r);
    [DllImport("user32")] public static extern bool IsIconic(nint h);
    [DllImport("user32")] public static extern bool GetCursorPos(out Point p);
    [DllImport("user32")] public static extern bool SetWindowPos(nint h, nint after, int x, int y, int w, int height, uint flags);
    [DllImport("user32")] public static extern bool PostMessage(nint h, uint msg, nint wp, nint lp);
    [DllImport("user32")] public static extern uint GetDpiForWindow(nint h);
    [DllImport("user32")] public static extern nint GetForegroundWindow();

    [DllImport("user32")] static extern void keybd_event(byte key, byte scan, uint flags, nuint extra);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("dwmapi")] static extern int DwmSetWindowAttribute(nint h, int attr, ref int v, int size);
    public static void Caption(Window w)
    {
        var h = new WindowInteropHelper(w).Handle;
        if (h != 0) Caption(h);
    }
    public static void Caption(nint h) { int v = App.Dark ? 1 : 0; DwmSetWindowAttribute(h, 20, ref v, 4); }
    [DllImport("user32")] public static extern bool ShowWindowAsync(nint h, int cmd);
    [DllImport("user32")] public static extern bool SetForegroundWindow(nint h);
    [DllImport("user32")] public static extern bool SetWindowTextW(nint h, [MarshalAs(UnmanagedType.LPWStr)] string title);
    [DllImport("user32")] public static extern bool IsZoomed(nint h);
    public static void Shortcut(nint h, byte key, byte scan, bool shift = false)
    {
        if (GetForegroundWindow() != h || GetAsyncKeyState(18) < 0 || GetAsyncKeyState(17) < 0 || GetAsyncKeyState(16) < 0)
            throw new InvalidOperationException("请点击投屏窗口，并松开 Ctrl、Alt 等修饰键");
        keybd_event(0xA4, 0x38, 0, 0);
        if (shift) keybd_event(0xA0, 0x2a, 0, 0);
        try { if (GetForegroundWindow() == h) { keybd_event(key, scan, 0, 0); keybd_event(key, scan, 2, 0); } }
        finally { if (shift) keybd_event(0xA0, 0x2a, 2, 0); keybd_event(0xA4, 0x38, 2, 0); }
    }
}

public sealed partial class Session(Main main, Device device, Profile profile, Engine engine, bool recording)
{
    readonly Preferences s = App.Settings;
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromMilliseconds(100) };
    readonly Process process = new();
    Window? bar;
    nint hwnd;
    bool pin = profile.Top, stopping, detaching;
    bool? restart;
    bool? dark;
    DateTime last = DateTime.Now;
    Native.Point previous;
    public bool Recording => recording;
    public Profile Profile => profile;
    public Profile? Next, Fallback;
    public Native.Rect? Place;
    public bool Busy => stopping || (!App.Testing && hwnd == 0);
    readonly Stopwatch duration = Stopwatch.StartNew();
    public string Elapsed => duration.Elapsed.ToString(@"hh\:mm\:ss");
    public void Restart(Profile? next, bool rec)
    {
        if (stopping) return;
        if (!App.Testing && hwnd != 0 && !fullscreen && !Native.IsIconic(hwnd) && Native.GetWindowRect(hwnd, out var r)) Place = r;
        Next = next; restart = rec; Stop();
    }
    public void Reveal()
    {
        if (hwnd == 0) return;
        if (Native.IsIconic(hwnd)) Native.ShowWindowAsync(hwnd, 9);
        Native.SetForegroundWindow(hwnd);
    }
    public void Start(Native.Rect? place, Profile? fallback)
    {
        Place = place; Fallback = fallback;
        if (App.Testing) return;
        string? file = recording ? s.Output("Veyra", s.Format.ToLowerInvariant()) : null;
        var args = profile.Args(device.Serial, file);
        args.Add("--window-title=" + device.Friendly);
        args.Add("--window-borderless");
        args.Add("--no-window-aspect-ratio-lock");
        if (place is { } rect && !profile.Full)
        {
            args.Add("--window-x=" + rect.L); args.Add("--window-y=" + rect.T);
            args.Add("--window-width=" + (rect.R - rect.L)); args.Add("--window-height=" + (rect.B - rect.T));
        }
        if (engine.Enhanced) args.Add("--hwdec=disabled");
        process.StartInfo = engine.StartInfo(engine.Client, args);
        if (engine.Enhanced) ConnectLive();
        if (engine.Client == "Veyra.Mirror.exe")
            process.StartInfo.Environment["SCRCPY_ICON_DIR"] = engine.Dir;
        process.EnableRaisingEvents = true;
        void Output(object sender, DataReceivedEventArgs e)
        {
            if (e.Data is not string line) return;
            main.Dispatcher.InvokeAsync(() =>
            {
                if (line.Contains("Stream ended: video")) Connection.Record("video-eof");
                else if (line.Contains("Stream ended: audio")) Connection.Record("audio-eof");
                else if (line.Contains("Stream ended: controller")) Connection.Record("control-eof");
                else if (line.Contains("Device disconnected")) Connection.Record("stream-disconnected");
                else if (line.Contains("Decoder error")) Connection.Record("decoder-error");
                else if (line.Contains("Demuxer error")) Connection.Record("demuxer-error");
                else if (line.Contains("Controller error")) Connection.Record("controller-error");
                else if (line.Contains("Recorder error")) Connection.Record("recorder-error");
                else if (line.Contains("ERROR")) Connection.Record("engine-error");
                main.Log(line);
            });
        }
        process.ErrorDataReceived += Output; process.OutputDataReceived += Output;
        process.Exited += (_, _) => main.Dispatcher.InvokeAsync(() =>
        {
            CloseLive(); EndTracking(); ResetPanels();
            Connection.Record($"session-stop requested={stopping} elapsed={Elapsed}");
            if (!stopping && process.ExitCode != 0) _ = main.DiagnoseExit(engine, device);
            main.Ended(this, device, profile, process.ExitCode, restart);
            process.Dispose();
        });
        try { process.Start(); }
        catch { CloseLive(); throw; }
        process.BeginErrorReadLine(); process.BeginOutputReadLine();
        Connection.Record(device.Link == "USB" ? "session-start usb" : "session-start wireless");
        main.Log("启动", $"{device.Model} {file}");
        tick.Tick += (_, _) => Follow(); tick.Start(); QueueAlignment();
    }
    public void Stop()
    {
        stopping = true;
        if (App.Testing) { main.Ended(this, device, profile, 0, restart); return; }
        try
        {
            if (!process.HasExited) process.CloseMainWindow();
        }
        catch (InvalidOperationException) { }
    }
    void Follow()
    {
        if (disposed || following) return;
        following = true;
        try
        {
            placements.Clear();
            FollowWindow();
            if (!WindowMotion.Commit(CollectionsMarshal.AsSpan(placements), false))
                throw new System.ComponentModel.Win32Exception("窗口位置暂时不可用");
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or ArgumentException)
        {
            if (!disposed && !process.HasExited)
            {
                hwnd = 0;
                if (DateTime.UtcNow > nextWarning)
                {
                    main.Log("窗口同步正在重试", raw: e.Message);
                    nextWarning = DateTime.UtcNow.AddSeconds(5);
                }
            }
        }
        finally { following = false; }
    }
    void FollowWindow()
    {
        if (process.HasExited) return;
        var h = hwnd;
        if (!nativeMove || h == 0)
        {
            process.Refresh();
            h = process.MainWindowHandle;
        }
        if (stopping) { if (h != 0) process.CloseMainWindow(); return; }
        if (h == 0 || Native.IsIconic(h) || !Native.GetWindowRect(h, out var r))
        {
            EndFlights(); title?.Hide(); bar?.Hide(); overlay?.Hide(); captionEdge?.Hide(); toolEdge?.Hide(); return;
        }

        if (nativeMove) EndFlights();
        if (hwnd != h)
        {
            ResetPanels();
            nativeMove = false;
            hwnd = h; Fallback = null; main.Redraw(); main.Notice(recording ? "正在录制" : "投屏中", false);
        }
        if (locationHook == 0 || moveHook == 0) Watch();
        var screen = System.Windows.Forms.Screen.FromHandle(h);
        var work = screen.WorkingArea; var bounds = screen.Bounds;
        double scale = Math.Max(1, Native.GetDpiForWindow(h) / 96d);
        int D(double n) => (int)Math.Round(n * scale);
        bool arranged = Native.IsZoomed(h) || (OperatingSystem.IsWindowsVersionAtLeast(10) && WindowMotion.IsWindowArranged(h));
        bool full = !arranged && r.L <= bounds.Left && r.T <= bounds.Top && r.R >= bounds.Right && r.B >= bounds.Bottom;
        if (full != fullscreen) { fullscreen = full; fullTitleOpen = false; PaintTools(); }
        snapped = arranged;
        int cap = s.Borderless || TitleFolded ? 0 : D(34);
        // Keep the caption inside the video bounds on first show and every reopen.
        if (!nativeMove && cap > 0 && !arranged && !full &&
            (r.T < work.Top || r.T > work.Bottom || r.R < work.Left + D(64) || r.L > work.Right - D(64)))
        {
            int width = r.R - r.L, height = r.B - r.T;
            int x0 = Math.Clamp(r.L, work.Left - width + D(64), work.Right - D(64));
            int y0 = Math.Clamp(r.T, work.Top, work.Bottom - D(32));
            placements.Add(new(h, x0, y0, width, height));
            r = new Native.Rect { L = x0, T = y0, R = x0 + width, B = y0 + height };
        }
        Native.GetCursorPos(out var pt);
        int top = Math.Max(full ? bounds.Top : work.Top, r.T);
        if (cap != 0)
        {
            title ??= TitleWindow();
            if (name!.Text != device.Friendly)
            {
                name.Text = device.Friendly; Native.SetWindowTextW(hwnd, name.Text);
            }
            Present(title, r.L, top, r.R - r.L, cap, true);
        }
        if (DateTime.UtcNow >= nextProbe && !polling) _ = Probe();
        if (locked)
        {
            overlay ??= LockWindow();
            Stage(overlay, r.L, r.T, r.R - r.L, r.B - r.T);
        }
        else overlay?.Hide();
        if ((pt.X != previous.X || pt.Y != previous.Y) && pt.X > r.L - D(90) && pt.X < r.R + D(90) && pt.Y >= r.T - cap - D(90) && pt.Y <= r.B + D(90)) last = DateTime.Now;
        previous = pt;
        bool horizontal = s.Dock is "顶部" or "底部";
        idleFold = !nativeMove && (fullscreen || s.HideIdle) && (DateTime.Now - last).TotalSeconds > s.Delay &&
            bar?.IsMouseOver != true && bar?.ContextMenu?.IsOpen != true;
        bool folded = !s.Toolbar || BarFolded || idleFold;
        bool showCapEdge = !s.Borderless && TitleFolded;
        bool shared = showCapEdge && folded && s.Toolbar && s.Dock == "顶部";
        if (toolbarToggle != null && toolbarToggle.Tag as bool? != folded)
        {
            toolbarToggle.Tag = folded;
            toolbarToggle.Bg(folded ? "Paper" : "Sel").Fg(folded ? "Text" : "Green");
            Describe(toolbarToggle, folded ? "展开工具栏" : "收起工具栏");
        }
        if (showCapEdge) ShowEdge(ref captionEdge, true, "顶部", r, scale, shared ? -1 : 0);
        else captionEdge?.Hide();
        if (cap == 0 && title != null && flights.TryGetValue(title, out var titleFlight) && titleFlight.Opening)
            EndFlight(title);
        if (cap == 0 && title?.IsVisible == true)
        {
            if (showCapEdge) Fly(title, captionEdge!, false);
            else title.Hide();
        }
        if (folded && s.Toolbar)
        {
            var area = r;
            area.T += cap;
            ShowEdge(ref toolEdge, false, s.Dock, area, scale, shared ? 1 : 0);
        }
        else toolEdge?.Hide();
        if (!showCapEdge && !(folded && s.Toolbar))
        {
            hoverTimer.Stop();
            hoverTimer.Tick -= PollEdges;
        }
        if (folded)
        {
            if (bar != null && flights.TryGetValue(bar, out var barFlight) && barFlight.Opening) EndFlight(bar);
            if (bar?.IsVisible == true)
            {
                if (s.Toolbar) Fly(bar, toolEdge!, false);
                else bar.Hide();
            }
            return;
        }
        if (dock != s.Dock || dark != App.Dark)
        {
            if (bar != null) EndFlight(bar);
            detaching = true; bar?.Close(); bar = null; detaching = false;
            dock = s.Dock; dark = App.Dark;
        }
        if (bar == null) bar = MakeBar();
        int length = Math.Min(D(644), (horizontal ? work.Width : work.Height) - 10);
        int w = horizontal ? length : D(44), heightBar = horizontal ? D(44) : length, gap = D(8);
        int x = (r.L + r.R - w) / 2, y = (r.T + r.B - heightBar) / 2;
        if (nativeMove && hasOffset)
        {
            Present(bar, r.L + nativeOffsetX, r.T + nativeOffsetY, w, heightBar, horizontal);
            return;
        }
        if (horizontal)
        {
            int above = top - heightBar - gap, below = r.B + gap;
            y = s.Dock == "顶部" ? (above >= work.Top ? above : r.T + cap + gap)
                : (below + heightBar <= work.Bottom ? below : r.B - heightBar - gap);
        }
        else
        {
            int left = r.L - w - gap, right = r.R + gap;
            x = s.Dock == "右侧" ? (right + w <= work.Right ? right : r.R - w - gap)
                : (left >= work.Left ? left : r.L + gap);
        }
        Present(bar, Math.Clamp(x, work.Left, work.Right - w), Math.Clamp(y, work.Top, work.Bottom - heightBar), w, heightBar, horizontal);
    }

    Window? title, overlay;
    TextBlock? name;
    bool fullscreen, locked, polling, screenOff = profile.Control && profile.ScreenOff;
    string? dock;
    DateTime nextProbe;
    internal static bool IsLocked(string policy)
    {
        var m = System.Text.RegularExpressions.Regex.Match(policy, @"(?is)KeyguardServiceDelegate.{0,450}?\bshowing\s*=\s*(true|false)");
        return m.Success && m.Groups[1].Value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }
    async Task Probe()
    {
        polling = true;
        try
        {
            var data = await engine.Adb("-s", device.Serial, "shell", "dumpsys window policy | grep -A 14 KeyguardServiceDelegate");
            locked = IsLocked(data);
            if (locked && screenOff) { screenOff = false; PaintTools(); }
        }
        catch { locked = false; }
        finally { nextProbe = DateTime.UtcNow.AddMilliseconds(locked ? 650 : 2200); polling = false; }
    }
    Window PanelWindow(string caption, FrameworkElement body, double width, double height)
    {
        var w = new Window
        {
            Title = T(caption),
            Style = (Style)Application.Current.Resources["Base"],
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            ShowActivated = false,
            ShowInTaskbar = false,
            ResizeMode = ResizeMode.NoResize,
            Width = width,
            Height = height,
            Background = Brushes.Transparent,
            Content = body
        };
        if (hwnd != 0) new WindowInteropHelper(w).Owner = hwnd;
        w.SourceInitialized += (_, _) => HwndSource.FromHwnd(new WindowInteropHelper(w).Handle)?.AddHook(PreventActivation);
        static nint PreventActivation(nint handle, int msg, nint wp, nint lp, ref bool handled)
        {
            if (msg == 0x21) { handled = true; return 3; }
            return 0;
        }
        return w;
    }
    internal Window TitleWindow()
    {
        name = Txt(device.Friendly, 13, null, true);
        Button Control(string glyph, string tip, Action action)
        {
            var b = Btn("", glyph, action, true, tip); b.Content = Icon(glyph, 14);
            if (glyph == "close") b.Tag = "Close";
            b.Width = 33; b.Height = 30; b.Padding = new(0); return b;
        }
        void Zoom()
        {
            Native.PostMessage(hwnd, 0x100, 122, 0x570001);
            Native.PostMessage(hwnd, 0x101, 122, unchecked((int)0xc0570001));
        }
        var drag = Columns((22, Txt("●", 11, "Green")), (0, name)).Gap(12);
        drag.Background = Brushes.Transparent;
        drag.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ClickCount == 2) { Zoom(); return; }
            Drag();
        };
        toolbarToggle = Control("toolbar", "展开工具栏", () => FoldTools(s.Toolbar && !BarFolded && !idleFold));
        var fold = Control("down", "收起标题栏", () => FoldTitle(true));
        fold.Content = Arrow(270);
        var buttons = H(toolbarToggle, fold, Control("min", "最小化", () => Native.ShowWindowAsync(hwnd, 6)),
            zoomButton = Control(fullscreen ? "exitFull" : "full", fullscreen ? "退出全屏  F11" : "进入全屏  F11", Zoom), Control("close", "结束投屏", Stop));
        var frame = Box(Columns((0, drag), (-1, buttons)));
        frame.CornerRadius = new(10, 10, 0, 0);
        return PanelWindow("投屏标题栏", frame, 320, 34);
    }
    internal Window LockWindow()
    {
        var body = Stack(Icon("lock", 33), Txt("手机已锁定", 18, null, true).Gap(t: 16),
            Txt("请在手机上解锁，投屏将自动恢复。", 13, "Muted").Gap(t: 8),
            Btn("重新检测", "refresh", () => nextProbe = DateTime.MinValue).Gap(t: 20));
        foreach (FrameworkElement el in body.Children) el.HorizontalAlignment = HorizontalAlignment.Center;
        return PanelWindow("手机已锁定", Box(new Viewbox { StretchDirection = System.Windows.Controls.StretchDirection.DownOnly, Child = body }, "Bg", 0, 0), 300, 500);
    }
    readonly Dictionary<string, Button> tools = new();
    public void SetPin(bool value)
    {
        if (!App.Testing && !Native.SetWindowPos(hwnd, value ? -1 : -2, 0, 0, 0, 0, 0x13)) { main.Error("置顶操作失败"); return; }
        pin = profile.Top = value; main.SyncPin(this, value); PaintTools(); main.Notice(value ? "投屏窗口已置顶" : "已取消窗口置顶");
    }
    Button? zoomButton;
    void PaintTools()
    {
        if (zoomButton != null)
        {
            zoomButton.Content = Icon(fullscreen ? "exitFull" : "full", 14);
            Describe(zoomButton, fullscreen ? "退出全屏  F11" : "进入全屏  F11");
        }
        void Mark(string key, bool on, string text)
        {
            if (!tools.TryGetValue(key, out var b)) return;
            b.Content = Icon(key == "full" && on ? "exitFull" : key, 19, on && key == "pin");
            if (on) b.Bg("Sel").Fg("Green");
            else { b.Background = Brushes.Transparent; b.Fg(key == "rec" ? "Error" : "Text"); }
            if (b.IsEnabled) Describe(b, text);
        }
        Mark("pin", pin, pin ? "取消投屏窗口置顶|恢复普通窗口层级" : "将投屏窗口置顶|让手机画面始终显示在其他普通窗口上方");
        Mark("full", fullscreen, fullscreen ? "退出全屏  F11" : "进入全屏  F11");
        Mark("display", screenOff, screenOff ? "点亮手机屏幕  Alt + Shift + O" : "息屏投屏  Alt + O|关闭实体屏幕，电脑继续投屏。此操作不会锁定手机。");
        Mark("rec", recording, recording ? "停止录制|需要重新投屏" : "开始录制|需要重新投屏");
    }
    static void Describe(Button b, string text)
    {
        var parts = text.Split('|'); Label(b, parts[0]);
        var tips = Stack(Txt(parts[0], 13, null, true));
        if (parts.Length > 1)
        {
            var note = Txt(parts[1], 12, "Muted"); note.TextWrapping = TextWrapping.Wrap; note.MaxWidth = 206;
            tips.Children.Add(note.Gap(t: 5));
        }
        b.ToolTip = tips;
    }
    void Shortcut(byte key, byte scan, bool shift = false)
    {
        Reveal(); Native.Shortcut(hwnd, key, scan, shift);
    }
    internal Window MakeBar()
    {
        tools.Clear();
        bool horizontal = s.Dock is "顶部" or "底部";
        var panel = Stack();
        if (horizontal) panel.Orientation = Orientation.Horizontal;
        var window = PanelWindow("投屏工具栏", Box(new Viewbox { Child = panel }, "Paper", 12), horizontal ? 644 : 44, horizontal ? 44 : 644);
        window.Tag = s.Dock;
        void Run(Action action)
        {
            try { if (!App.Testing && !process.HasExited && !stopping) action(); }
            catch (Exception ex) { main.Error(ex.Message); }
        }
        void Tool(string icon, string tip, Action action, bool enabled = true)
        {
            var b = Btn("", icon, () => Run(action), true);
            b.Padding = new(0); b.Width = b.Height = 40; b.IsEnabled = enabled;
            b.Content = Icon(icon, 19);
            Describe(b, enabled ? tip : tip.Split('|')[0] + "|仅观看，启用设备控制后可用");
            panel.Children.Add(b); tools[icon] = b;
        }
        void Line()
        {
            var l = Box(null, "Line", 0, 0); l.Width = horizontal ? 1 : 22; l.Height = horizontal ? 22 : 1;
            panel.Children.Add(l.Gap(5, 5, 5, 5));
        }
        Tool("pin", "窗口置顶", () => SetPin(!pin));
        Tool("full", "全屏", () => { Native.PostMessage(hwnd, 0x100, 122, 0x570001); Native.PostMessage(hwnd, 0x101, 122, unchecked((int)0xc0570001)); });
        Tool("rotate", "旋转手机屏幕  Alt + R", () => Shortcut(82, 0x13), profile.Control);
        Line();
        Tool("cam", "截取手机画面|保存到录制管理中的目录", async () =>
        {
            try { var path = s.Output("Veyra", "png"); await engine.Capture(device, path); main.Log("已保存截图", path); main.Notice("已保存截图"); System.Media.SystemSounds.Asterisk.Play(); }
            catch (Exception ex) { main.Error(ex.Message); }
        });
        Tool("rec", "录制", () =>
        {
            if (main.BlockLeaving()) { main.Activate(); return; }
            if (Confirm(window, "开始或停止录制时需要重新投屏，画面会短暂中断。是否继续？", "录制")) Restart(null, !recording);
        });
        Line();
        void Key(string icon, string tip, int key) => Tool(icon, tip, async () =>
        {
            try
            {
                await engine.Adb("-s", device.Serial, "shell", "input", "keyevent", key.ToString());
                if (key == 26) { screenOff = false; nextProbe = DateTime.MinValue; PaintTools(); }
            }
            catch (Exception ex) { main.Error(ex.Message); }
        }, profile.Control);
        Key("plus", "音量增加", 24); Key("minus", "音量降低", 25);
        Tool("display", "息屏投屏", () => { Shortcut(79, 0x18, screenOff); screenOff = !screenOff; PaintTools(); }, profile.Control);
        Key("power", "锁定或唤醒手机|模拟手机电源键，可能需要在手机上解锁", 26); Line();
        Key("back", "返回  Alt + B", 4); Key("home", "主页  Alt + H", 3); Key("max", "最近任务  Alt + S", 187); Line();
        window.MouseLeftButtonDown += (_, e) => { if (e.OriginalSource is not Button) Drag(); };
        var menu = new ContextMenu { Padding = new(5) }.Bg("Paper").Fg("Text");
        void Item(string text, Action action, bool enabled = true)
        {
            var item = new MenuItem { Header = T(text), IsEnabled = enabled }.Fg("Text");
            item.Click += (_, _) => Run(action); menu.Items.Add(item);
        }
        Item("恢复投屏画面    Alt + Shift + R", () => Shortcut(82, 0x13, true));
        Item("重新投屏", () => { if (!main.BlockLeaving()) Restart(null, false); }, !recording);
        Item("点亮手机屏幕", () => { Shortcut(79, 0x18, true); screenOff = false; PaintTools(); }, profile.Control);
        if (engine.Enhanced || App.Testing)
        {
            var modes = new MenuItem { Header = T("画面模式") }.Fg("Text");
            modes.Resources[SystemColors.MenuBrushKey] = UI.Brush("Paper");
            modes.Resources[SystemColors.MenuTextBrushKey] = UI.Brush("Text");
            modes.Resources[SystemColors.MenuHighlightBrushKey] = UI.Brush("Sel");
            foreach (string name in Picture.Names)
            {
                var choice = new MenuItem { Header = T(name), Tag = name }.Bg("Paper").Fg("Text");
                choice.Click += (_, _) => Run(() => main.SetPicture(name));
                modes.Items.Add(choice);
            }
            menu.Opened += (_, _) =>
            {
                foreach (MenuItem choice in modes.Items)
                {
                    choice.IsChecked = (string)choice.Tag == Picture.NameOf(s);
                    choice.IsEnabled = (string)choice.Tag != Picture.Custom || s.CustomPicture != null || choice.IsChecked;
                }
            };
            menu.Items.Add(modes);
        }
        Item("收起工具栏", () => FoldTools(true));
        Item("工具栏设置", main.ShowControls);
        Tool("more", "更多操作", () => { menu.PlacementTarget = tools["more"]; menu.IsOpen = true; });
        Tool("right", "收起工具栏", () => FoldTools(true));
        tools["right"].Content = Arrow(Angle(s.Dock) + 180);
        window.ContextMenu = menu;
        window.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { FoldTools(true); } };
        window.Closing += (_, e) => { if (!App.Testing && !stopping && !detaching && !process.HasExited) { e.Cancel = true; FoldTools(true); } };
        PaintTools(); return window;
    }
}
