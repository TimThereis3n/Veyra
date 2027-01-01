using System.Windows.Shell;
using System.Windows.Automation;
using System.Windows.Shapes;
using Microsoft.Win32;
using Path = System.IO.Path;
namespace Mirror;

public partial class Main : Window
{
    readonly Preferences s = App.Settings;
    Profile P => s.Current;
    Engine engine = Engine.Locate(App.Settings.Engine);
    readonly Grid root = new();
    readonly StackPanel area = Stack();
    readonly ScrollViewer content = new() { VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly Grid nav = new();
    readonly TextBlock status = Txt("", 14, "Green");
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(4) };
    readonly string[] titles = ["设备管理", "投屏配置", "录制管理", "配置方案", "运行日志", "快捷键", "设置"];
    readonly string[] icons = ["device", "tune", "rec", "layers", "log", "key", "gear"];
    readonly List<(string Time, string Key, string Detail, string Raw)> logs = new();
    string DisplayLog() => string.Join(Environment.NewLine, logs.Select(l => $"{l.Time} {T(l.Key)} {l.Detail}".TrimEnd()));
    // Export only timestamps and localized event categories. Details and stderr
    // can contain user paths, device IDs, host names or wireless addresses.
    internal string ShareLog() => string.Join(Environment.NewLine,
        logs.Select(l => $"{l.Time} {T(l.Key)}"));
    string RawLog() => string.Join(Environment.NewLine, logs.Select(l => $"{l.Time} {(l.Raw.Length > 0 ? l.Raw : T(l.Key))} {l.Detail}".TrimEnd()));
    readonly TextBox logBox = new()
    {
        IsReadOnly = true,
        VerticalContentAlignment = VerticalAlignment.Top,
        FontFamily = new("Consolas, Microsoft YaHei UI"),
        TextWrapping = TextWrapping.Wrap,
        AcceptsReturn = true,
        Height = 420,
        VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };
    List<Device> devices = [];
    internal Device? selected;
    int page;
    bool refreshing, closed;
    string hint = "正在检测设备…";
    DateTime lastStatus;
    Button? theme, record, play, copy;
    readonly Dictionary<string, Session> sessions = new();
    Session? Active => selected != null ? sessions.GetValueOrDefault(selected.Serial) : null;

    UIElement headerView = null!;
    public Main()
    {
        Title = "Veyra"; MinWidth = 520; MinHeight = 480;
        Width = Math.Clamp(s.Width, 520, SystemParameters.VirtualScreenWidth);
        Height = Math.Clamp(s.Height, 480, SystemParameters.VirtualScreenHeight);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        if (s.Left is double x && s.Top is double y && System.Windows.Forms.Screen.AllScreens.Any(m =>
        {
            var a = m.WorkingArea; var scale = System.Windows.Media.VisualTreeHelper.GetDpi(this).DpiScaleX;
            return a.Contains((int)((x + 80) * scale), (int)((y + 20) * scale));
        }))
        {
            WindowStartupLocation = WindowStartupLocation.Manual; Left = x; Top = y;
        }
        Chrome(this);
        root.Ref(Panel.BackgroundProperty, "Bg"); Content = root;
        foreach (var h in new[] { 48, 0, 76 }) root.RowDefinitions.Add(new() { Height = h == 0 ? new(1, GridUnitType.Star) : new(h) });
        root.ColumnDefinitions.Add(new() { Width = new(196) }); root.ColumnDefinitions.Add(new());
        void Put(UIElement el, int row, int col, int rs = 1, int cs = 1)
        {
            Grid.SetRow(el, row); Grid.SetColumn(el, col); Grid.SetRowSpan(el, rs); Grid.SetColumnSpan(el, cs); root.Children.Add(el);
        }
        Put(headerView = Header(), 0, 0, 1, 2);
        var side = Box(nav, "Side", 0); side.BorderThickness = new(0, 0, 1, 0);
        Put(side, 1, 0, 2);
        content.Content = area; area.Margin = new(32, 0, 32, 0); var body = new DockPanel();
        DockPanel.SetDock(configHead, Dock.Top);
        body.Children.Add(configHead); body.Children.Add(content); Put(body, 1, 1);
        content.ScrollChanged += (_, _) => SyncSections();
        Put(Footer(), 2, 1);
        StateChanged += (_, _) =>
        {
            root.Margin = WindowState == WindowState.Maximized ? new(8) : new(0);
            UpdateWindowButton();
        };
        SourceInitialized += (_, _) => Native.Caption(this);
        Closing += (_, e) =>
        {
            if (!closed && !quitting && s.CloseToTray && tray?.Visible == true)
            {
                e.Cancel=true;
                Dispatcher.InvokeAsync(HideDashboard);
                return;
            }
            if (!closed && BlockLeaving()) { e.Cancel = true; return; }
            if (!RestoreBounds.IsEmpty) { s.Width = RestoreBounds.Width; s.Height = RestoreBounds.Height; s.Left = RestoreBounds.Left; s.Top = RestoreBounds.Top; }
            if (closed) { e.Cancel = sessions.Count > 0; return; }
            if (sessions.Count > 0 && !ConfirmExit()) { e.Cancel=true; return; }
            closed = true; timer.Stop();
            if (sessions.Count > 0)
            {
                e.Cancel = true;
                Notice("正在结束投屏并保存录制…");
            }
            foreach (var session in sessions.Values.ToArray()) session.Stop(true);
            Save();
        };
        timer.Tick += async (_, _) => await Refresh();
        Loaded += async (_, _) => { if (!App.Testing) { SetupTray(); timer.Start(); await Refresh(true); } };
        PreviewKeyDown += (_, e) => { if (e.Key == Key.F5) { _ = Refresh(true); e.Handled = true; } };
        if (App.Testing) Sample();
        LayoutFor(Width);
        SizeChanged += (_, e) => { if (e.WidthChanged) LayoutFor(e.NewSize.Width); };
        var clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        clock.Tick += (_, _) => { if (page == 0 && elapsed != null && Active is { } live) elapsed.Text = live.Elapsed; };
        Closed += (_, _) => { clock.Stop(); DisposeTray(); }; clock.Start();
    }
    internal void Sample()
    {
        selected = new("DEMO0001", "device", "Pixel 9") { Version = "16", Resolution = "1080 × 2424", Battery = "95" }; devices = [selected]; hint = "设备就绪";
    }
    Button windowButton = null!;
    void UpdateWindowButton()
    {
        bool max = WindowState == WindowState.Maximized;
        var text = max ? "向下还原" : "最大化";
        windowButton.Content = UI.Icon(max ? "restore" : "max", 15);
        windowButton.ToolTip = T(text);
        Label(windowButton, text);
    }
    Image brand = null!;
    static BitmapImage BrandImage() => new(new Uri("pack://application:,,,/Brand/veyra-horizontal-" +
        (App.Dark ? "dark" : "light") + ".png"));
    UIElement Header()
    {
        Button Cmd(string icon, string name, Action a)
        {
            var b = Btn("", icon, a, true, name); b.Width = 46; b.Height = 38; b.Padding = new(0); b.Content = UI.Icon(icon, 15);
            if (icon == "close") b.Tag = "Close";
            return b;
        }
        theme = Cmd("sun", "主题", () => { s.Theme = s.Theme switch { "跟随系统" => "浅色", "浅色" => "深色", _ => "跟随系统" }; ApplyTheme(); });
        ThemeIcon();
        var controls = H(theme, Box(null, "Edge", 0, 0).WithHeight(16),
            Cmd("min", "最小化", () => WindowState = WindowState.Minimized),
            windowButton = Cmd("max", "最大化", () => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized),
            Cmd("close", "关闭", Close));
        UpdateWindowButton();
        ((Border)controls.Children[1]).Width = 1;
        WindowChrome.SetIsHitTestVisibleInChrome(controls, true);
        brand = new Image { Source = BrandImage(), Width = 102, Height = 24, HorizontalAlignment = HorizontalAlignment.Left, SnapsToDevicePixels = true };
        RenderOptions.SetBitmapScalingMode(brand, BitmapScalingMode.HighQuality);
        AutomationProperties.SetName(brand, "Veyra");
        var git = Cmd("github","GitHub 项目主页", () =>
        {
            try { Process.Start(new ProcessStartInfo("https://github.com/TimThereis3n/Veyra") { UseShellExecute = true }); }
            catch (Exception ex) { Error(ex.Message); }
        });
        git.Content = UI.Icon("github",19,true);
        git.Fg("Muted");
        WindowChrome.SetIsHitTestVisibleInChrome(git,true);
        var divider = Rule().WithHeight(18); divider.Width = 1;
        var header = Box(Columns((-1, H(brand.Gap(18),divider.Gap(14),git)), (0,new Border()), (-1, controls)), "Side", 0);
        header.BorderThickness = new(0, 0, 0, 1); return header;
    }
    internal void ThemeIcon()
    {
        if (brand != null) brand.Source = BrandImage();
        theme!.Content = UI.Icon(App.Dark ? "moon" : "sun"); theme.ToolTip = Chinese ? $"主题 · {s.Theme}（点击切换）" : $"Theme · {T(s.Theme)} (click to switch)";
    }
    void ApplyTheme()
    {
        App.Theme(); ThemeIcon(); Save(); Native.Caption(this); Render(page);
    }
    readonly Ellipse indicator = new() { Height = 7 };
    UIElement Footer()
    {
        copy = Btn("复制命令", "copy", () =>
        {
            if (selected == null) return;
            static string Quote(string arg) => "'" + arg.Replace("'", "''") + "'";
            Copy("& " + Quote(engine.Exe) + " " + string.Join(" ", (draft ?? Active?.Profile ?? P).Args(selected.Serial).Select(Quote)));
            Notice("已复制 PowerShell 命令");
        }, true, "复制当前配置的 PowerShell 投屏命令").Fg("Muted");
        record = Btn("录制投屏", "rec", () => LaunchOrStop(true)).WithHeight(39);
        play = Primary(Btn("开始投屏", "play", () => LaunchOrStop(false))).WithHeight(39); play.Width = 142;
        var actions = H(record, play.Gap(8));
        var foot = Box(Columns((0, Columns((7, indicator.Ref(Shape.FillProperty, "Green")), (0, status.Gap(8)))), (-1, actions)).Gap(14, 0, 14), "Paper", 0);
        foot.BorderThickness = new(0, 1, 0, 0); return foot;
    }
    void UpdateActions()
    {
        bool running = Active != null;
        play!.IsEnabled = !Dirty && (running || selected?.Ready == true);
        record!.IsEnabled = !Dirty && selected?.Ready == true && !running;
        copy!.IsEnabled = selected?.Ready == true;
        var text = running ? Active!.Recording ? "结束录制" : "结束投屏" : "开始投屏";
        play.Content = H(UI.Icon(running ? "max" : "play", 16), Txt(text, 15, null, true).Gap(8));
        Label(play, text);
        if (DateTime.Now > lastStatus) Notice(checkingConnection ? hint : running ? Active!.Recording ? "正在录制" : "投屏中" : hint, false);
    }
    public void Notice(string text, bool temporary = true)
    {
        status.Text = T(text); status.ToolTip = status.Text;
        var color = temporary || selected?.Ready == true ? "Green" : "Muted";
        status.Ref(TextBlock.ForegroundProperty, color);
        indicator.Ref(Shape.FillProperty, color);
        lastStatus = temporary ? DateTime.Now.AddSeconds(4) : DateTime.MinValue;
    }
    public void Log(string msg, string detail = "", string raw = "")
    {
        if (closed || string.IsNullOrWhiteSpace(msg)) return;
        if (!English.ContainsKey(msg))
        {
            raw = msg;
            if (msg.Contains("ERROR", StringComparison.OrdinalIgnoreCase)) msg = "错误";
            else if (msg.Contains("Stream ended:"))
            {
                msg = msg.Contains("ended: video") ? "视频流已结束" :
                      msg.Contains("ended: audio") ? "音频流已结束" : "控制通道已结束";
            }
            else if (msg.Contains("WARN")) msg = "警告";
            else if (msg.Contains("Display: YUV420P"))
            {
                var values = System.Text.RegularExpressions.Regex.Matches(msg, @"=(\d+)");
                detail = "YUV420P · " + string.Join(" / ", values.Select(v => v.Groups[1].Value));
                msg = "画面色彩";
            }
            else if (msg.Contains("Renderer:")) { detail = msg.Split("Renderer:").Last().Trim(); msg = "渲染器"; }
            else if (msg.Contains("Texture:") || msg.Contains("Video size:"))
            {
                detail = System.Text.RegularExpressions.Regex.Match(msg, @"\d+\s*x\s*\d+").Value; msg = "视频尺寸";
            }
            else if (msg.Contains("Device:")) msg = "设备已连接";
            else if (msg.Contains("audio disabled", StringComparison.OrdinalIgnoreCase)) msg = "音频已禁用";
            else if (msg.Contains("failed", StringComparison.OrdinalIgnoreCase)) msg = "连接失败";
            else msg = "引擎消息";
        }
        logs.Add(($"[{DateTime.Now:HH:mm:ss}]", msg, detail, raw));
        if (logs.Count > 500) logs.RemoveAt(0);
        if (page == 4) { logBox.Text = DisplayLog(); logBox.ScrollToEnd(); }
    }
    public void Error(string message)
    {
        if (!English.ContainsKey(message))
        {
            var key = message.StartsWith("截图失败") ? "截图失败" : message.StartsWith("保存设置失败") ? "保存设置失败" : "操作失败，详情见运行日志";
            Log(key, raw: message); message = key;
        }
        else Log(message);
        Notice(message); status.Ref(TextBlock.ForegroundProperty, "Error"); indicator.Ref(Shape.FillProperty, "Error");
    }
    void Save() { try { s.Save(); } catch (Exception e) { Error("保存设置失败 " + e.Message); } }
    async Task Refresh(bool manual = false)
    {
        if (closed || App.Testing) return;
        if (refreshing)
        {
            if (manual)
            {
                while (refreshing && !closed) await Task.Delay(100);
                if (!closed) await Refresh(true);
            }
            return;
        }
        refreshing = true;
        var source = engine;
        var before = selected?.Serial; var oldActive = Active;
        try
        {
            if (!source.Valid) throw new IOException("请在设置中选择投屏引擎目录");
            var list = await Connection.ReadStable(selected?.Ready == true ? before : null,
                () => source.Adb("devices", "-l"), Connection.Record, Task.Delay);
            if (source != engine || closed || before != selected?.Serial) return;
            if (Active != null && !list.Any(d => d.Serial == before && d.Ready))
            {
                // The mirroring process owns the session lifetime. A missing adb
                // entry alone must not orphan it or switch to another device.
                ConnectionStatus("正在复检设备连接");
                return;
            }
            if (checkingConnection && list.Any(d => d.Serial == before && d.Ready))
            {
                Log("设备连接已恢复");
                Connection.Record("adb-online");
            }
            checkingConnection = false;
            if (source != engine || closed) return;
            var next = list.FirstOrDefault(d => d.Serial == selected?.Serial) ?? list.FirstOrDefault(d => d.Ready) ?? list.FirstOrDefault();
            if (next?.Ready == true)
            {
                if (!manual && selected?.Serial == next.Serial && selected.Version != null && DateTime.Now.Subtract(lastInspect).TotalSeconds < 45)
                {
                    next.Version = selected.Version; next.Battery = selected.Battery; next.Market = selected.Market; next.Resolution = selected.Resolution; next.Charging = selected.Charging;
                }
                else try { await source.Inspect(next); lastInspect = DateTime.Now; } catch (Exception ex) { Log(ex.Message); }
            }
            if (source != engine || closed) return;
            if (before != selected?.Serial) return;
            var changed = manual || !list.SequenceEqual(devices) || selected != next || hint.StartsWith("正在") || hint.StartsWith("ADB");
            devices = list;
            if (draft == null) selected = next;
            else if (next?.Serial == before) selected = next;
            if (page == 1 && draft == null && (before != selected?.Serial || oldActive != Active)) Render(1);
            hint = next == null ? "未检测到设备" : next.Ready ? "设备就绪" : next.Status;
            if (changed) { Log(hint, next?.Model == "Android 设备" ? "" : next?.Model ?? ""); if (page == 0) UpdateBanner(); }
        }
        catch (Exception ex)
        {
            if (source != engine || closed || before != selected?.Serial) return;
            var msg = source.Valid ? "ADB 异常，详情见运行日志" : ex.Message;
            if (Active != null)
            {
                ConnectionStatus("正在复检设备连接");
                return;
            }
            checkingConnection = false;
            if (hint != msg || manual) Log(ex.Message);
            if (draft == null) selected = null; devices = []; if (page == 1 && draft == null && before != null) Render(1); hint = msg; if (page == 0) UpdateBanner();
        }
        finally { refreshing = false; UpdateActions(); }
    }
    DateTime lastInspect;
    internal void ShowPage(int index)
    {
        if (BlockLeaving()) return;
        draft = null;
        Render(index == 3 ? 1 : index);
    }
    bool Compact => tier == 0;
    int tier = -1;
    internal void LayoutFor(double width)
    {
        var target = width < 700 ? 0 : width < 880 ? 1 : 2;
        if (target == tier) return;
        tier = target;
        root.ColumnDefinitions[0].Width = new(Compact ? 62 : tier == 1 ? 162 : 186);
        var pad = Compact ? 14 : tier == 1 ? 20 : 30;
        area.Margin = new(pad, 0, pad, 16);
        play!.Width = Compact ? 110 : 142; play.Padding = new(5, 0, 5, 0); record!.Padding = Compact ? new(6, 0, 6, 0) : new(13, 0, 13, 0);
        Render(page);
    }
    void Render(int index)
    {
        syncPicture = null;
        page = index; nav.Children.Clear(); area.Children.Clear(); content.ScrollToTop();
        var top = Stack().Gap(Compact ? 7 : 10, 12, Compact ? 7 : 10);
        for (int j = 0; j < titles.Length; j++)
        {
            if (j == 3) continue;
            var k = j; bool active = k == page;
            var b = Btn("", null, () => ShowPage(k), true, titles[k]).WithHeight(43);
            b.HorizontalContentAlignment = HorizontalAlignment.Stretch; b.Padding = new(0);
            var line = Box(null, active ? "Green" : "Side", 2, 0).WithHeight(20); if (!active) line.Opacity = 0;
            b.Content = Columns((3, line), (32, UI.Icon(icons[k], 19).Gap(11)), (0, Txt(titles[k], 14, null, active).Gap(13)),
                (-1, Txt(k == 6 && tier == 2 ? (App.Version.Contains("-beta.") ? "β" + App.Version.Split(".")[^1] : "v" + App.Version) : "", 13, "Muted").Gap(r: 12)));
            if (Compact) { b.Content = UI.Icon(icons[k], 20); b.HorizontalContentAlignment = HorizontalAlignment.Center; }
            if (active) b.Bg("Sel").Fg("Green");
            if (k == 6) { b.VerticalAlignment = VerticalAlignment.Bottom; nav.Children.Add(b.Gap(Compact ? 7 : 10, 0, Compact ? 7 : 10, 8)); }
            else { if (k == 4) top.Children.Add(Rule().Gap(9, 6, 9, 8)); top.Children.Add(b.Gap(b: 4)); }
        }
        nav.Children.Add(top);
        configHead.Children.Clear();
        configHead.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
        sections.Clear();
        var heading = Columns((0, Txt(index == 0 ? "我的设备" : titles[index], 24, null, true)), (-1, index == 0 ? H(
            Btn("刷新", "refresh", () => _ = Refresh(true)), Btn("无线连接", "wifi", Wireless).Gap(10)) : H())).WithHeight(Compact ? 54 : 64);
        if (index == 1)
        {
            configHead.Margin = new(area.Margin.Left,0,area.Margin.Right,10);
            configHead.Children.Add(heading);
        }
        else Add(heading);
        switch (page)
        {
            case 0: Home(); break;
            case 1: Advanced(); break;
            case 2: Recordings(); break;
            case 4:
                logBox.Text = DisplayLog();
                var actions = new WrapPanel();
                var summary = Btn("复制日志摘要","copy",()=>Copy(ShareLog()));
                summary.ToolTip=T("仅包含时间和事件类型");
                actions.Children.Add(summary.Gap(r:8,b:8));
                actions.Children.Add(Btn("复制原始日志", null, () => Copy(RawLog())).Gap(r: 8, b: 8));
                actions.Children.Add(Btn("清空", null, () => { logs.Clear(); logBox.Clear(); }).Gap(b: 8));
                Add(actions); Add(logBox); break;
            case 5: Shortcuts(); break;
            case 6: Options(); break;
        }
        UpdateActions();
    }
    void Add(UIElement el) => area.Children.Add(el);
    void Heading(string title) => Add(Txt(title, 17, null, true).WithHeight(24).Gap(t: Compact ? 12 : 21, b: Compact ? 9 : 15));
    void UpdateBanner() { var pos = content.VerticalOffset; Render(0); content.ScrollToVerticalOffset(pos); }
}
