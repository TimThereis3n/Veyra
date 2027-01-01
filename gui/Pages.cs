using Microsoft.Win32;
using System.Text.RegularExpressions;
using System.Windows.Shapes;
using Path = System.IO.Path;
namespace Mirror;
public partial class Main
{
    Border Banner()
    {
        var g = new Grid { ClipToBounds = true };
        var waves = new Canvas { Width = 355, HorizontalAlignment = HorizontalAlignment.Right, Opacity = .21 };
        for (int j = 0; j < 26; j++) waves.Children.Add(new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse($"M{j * 6} 160 Q{125 + j * 4} {90 - j * 5} 245 {120 - j * 5} T405 {5 - j * 4}"),
            StrokeThickness = .7
        }.Ref(Shape.StrokeProperty, "Green"));
        g.Children.Add(waves);
        var phone = new Canvas { Width = 66, Height = 147, Clip = new RectangleGeometry(new(0, 0, 66, 147), 10, 10) };
        string[] shapes = ["M0 0H340V740H0Z", "M-50 220Q250 520 360 55V750H0Z", "M-10 550C78 318 245 544 350 185V750H0Z", "M-20 575C103 370 266 600 360 328V750H0Z", "M-10 686Q55 496 259 553Q321 575 395 467V750H0Z"];
        string[] colors = ["052337 12767e 49e7ca", "a0fff1 24cdb0 096374 072c45", "e2ffdf 74e9c4 01a99f 023959", "1d7573 063549 0b1e38", "8affdf 1ac3bb 126282 091a36"];
        for (int j = 0; j < shapes.Length; j++)
        {
            var fill = new LinearGradientBrush { EndPoint = new(j % 2 == 0 ? .25 : 1, 1) };
            var c = colors[j].Split(); for (int i = 0; i < c.Length; i++) fill.GradientStops.Add(new(ColorOf(c[i]), (double)i / (c.Length - 1)));
            phone.Children.Add(new System.Windows.Shapes.Path { Data = Geometry.Parse(shapes[j]), Fill = fill, RenderTransform = new ScaleTransform(.194, .199) });
        }
        phone.Children.Add(new Ellipse { Width = 4, Height = 4, Fill = Brushes.Black }.Gap(31, 3));
        var frame = new Border
        {
            Child = phone,
            CornerRadius = new(13),
            BorderThickness = new(3),
            BorderBrush = new SolidColorBrush(ColorOf("181e21")),
            Width = 72,
            Height = 153,
            VerticalAlignment = VerticalAlignment.Top,
            HorizontalAlignment = HorizontalAlignment.Left
        };
        var phoneSlot = new Canvas(); phoneSlot.Children.Add(frame.Gap(27, 16)); g.Children.Add(phoneSlot);
        var d = selected;
        var title = Txt(engine.Valid ? "连接 Android 设备" : "设置投屏引擎路径", 20, null, true);
        if (d != null) title.Text = d.Friendly;
        title.MaxWidth = Compact ? 195 : tier == 1 ? 170 : 245; title.ToolTip = title.Text;
        var name = H(title);
        var info = Stack(name); info.VerticalAlignment = VerticalAlignment.Center;
        if (d != null)
        {
            if (Compact) info.Children.Add(Txt("●  " + T(d.Status), 12, d.Ready ? "Green" : "Error").Gap(t: 3)); else name.Children.Add(Txt("●  " + T(d.Status), 13, d.Ready ? "Green" : "Error").Gap(10));
            var meta = H(Txt("Android " + d.Version, 13, "Muted"), Txt("   |   ", 13, "Muted"), UI.Icon(d.Link == "USB" ? "usb" : "wifi", 16), Txt(" " + T(d.Link), 13, "Muted"));
            if (!string.IsNullOrEmpty(d.Battery)) { meta.Children.Add(Txt("   |   ", 13, "Muted")); meta.Children.Add(UI.Icon("bat", 17)); meta.Children.Add(Txt(" " + d.Battery + "%", 13, "Muted")); }
            info.Children.Add(d.Ready ? meta.Gap(t: 7, b: 4) : Txt(d.State == "unauthorized" ? "请解锁手机并允许 USB 调试" : "请重新连接设备，或在手机上检查调试授权", 13, "Muted").Gap(t: 6));
            var sn = Txt("SN  " + d.Serial, 13, "Muted"); sn.FontFamily = new("Consolas"); sn.MaxWidth = Compact ? 164 : 220; sn.ToolTip = d.Serial;
            var c = Btn("", "copy", () => Copy(d.Serial), true, "复制序列号").WithHeight(22); c.Padding = new(6, 0, 6, 0); c.Content = UI.Icon("copy", 14);
            info.Children.Add(H(sn, c));
        }
        else
        {
            var note = Txt(engine.Valid ? "开启 USB 调试并连接数据线，在手机上允许调试。" : "选择包含 scrcpy.exe、adb.exe 和 scrcpy-server 的目录。", 13, "Muted");
            note.TextWrapping = TextWrapping.Wrap; info.Children.Add(note.Gap(t: 8));
        }
        var action = Btn("", null, () => { if (!engine.Valid) ShowPage(6); else if (d == null) _ = Refresh(true); else ChooseDevice(); }, false, "设备操作");
        action.Content = d == null ? Txt(engine.Valid ? "重新检测" : "打开设置") : H(Txt("切换设备"), UI.Icon("down", 15).Gap(8));
        action.VerticalAlignment = VerticalAlignment.Center;
        if (Compact) { phoneSlot.Visibility = Visibility.Collapsed; action.Padding = new(8, 0, 8, 0); }
        g.Children.Add(Columns((0, info), (-1, action)).Gap(Compact ? 14 : 114, 0, Compact ? 12 : 18));
        return Box(g, "Banner").WithHeight(132);
    }
    void Dialog(string title, FrameworkElement body, string action, Func<Task<bool>> accept)
    {
        var w = new Window
        {
            Title = T(title),
            Owner = this,
            Width = 460,
            SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Style = (Style)Application.Current.Resources["Base"]
        };
        var msg = Txt("", 13, "Error"); msg.TextWrapping = TextWrapping.Wrap;
        var cancel = Btn("取消", null, w.Close); cancel.IsCancel = true;
        var ok = Primary(Btn(action, null, () => { })); ok.IsDefault = true;
        ok.Click += async (_, _) =>
        {
            ok.IsEnabled = false;
            try { if (await accept()) w.Close(); }
            catch (Exception ex) { msg.Text = T(English.ContainsKey(ex.Message) ? ex.Message : "操作失败，详情见运行日志"); Log(ex.Message); }
            finally { ok.IsEnabled = true; }
        };
        var buttons = H(cancel, ok.Gap(10)); buttons.HorizontalAlignment = HorizontalAlignment.Right;
        w.Content = Stack(Txt(title, 18, null, true).Gap(b: 16), body, msg.Gap(t: 10, b: 10), buttons).Gap(22, 20, 22, 22);
        w.Loaded += (_, _) => body.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        w.ShowDialog();
    }
    void ChooseDevice()
    {
        var choices = devices.ToArray(); if (choices.Length == 0) return;
        var c = Select(choices.Select(x => x.ToString()), selected!.ToString(), _ => { }); c.Width = 390;
        Dialog("切换设备", Stack(c), "确定", () =>
        {
            selected = choices[c.SelectedIndex]; hint = selected.Ready ? "设备就绪" : selected.Status; lastInspect = DateTime.MinValue; ShowPage(0); _ = Refresh(true); return Task.FromResult(true);
        });
    }
    void Wireless()
    {
        var form = new WirelessForm(engine);
        Dialog("无线连接", form.Body, "连接", async () =>
        {
            string addr = form.Address;
            if (App.Testing) return true;
            var source = engine;
            string result;
            try { result = await source.Adb("connect", addr); }
            catch (TimeoutException) { throw new Exception("连接超时。请检查设备地址和 Wi-Fi 连接。"); }
            catch (IOException ex) { result = ex.Message; }
            Log("设备消息", addr, result);
            string? error = WirelessForm.ConnectError(result);
            if (error != null) throw new Exception(error);
            var target = await Connection.ReadStable(addr, () => source.Adb("devices", "-l"), Connection.Record, Task.Delay);
            var online = target.FirstOrDefault(d => d.Serial == addr && d.Ready);
            if (online == null) throw new Exception("请在手机上允许调试，然后刷新设备列表。");
            if (closed || source != engine || !form.Body.IsLoaded) return true;
            devices = target;
            selected = online;
            lastInspect = DateTime.MinValue;
            await Refresh(true);
            ShowPage(0);
            return true;
        });
    }
    string? Folder(string title)
    {
        var picker = new OpenFolderDialog { Title = T(title) }; return picker.ShowDialog(this) == true ? picker.FolderName : null;
    }
    Grid FolderRow(string value, Action pick)
    {
        var path = Txt(value, 13, "Muted"); path.ToolTip = value;
        return Columns((0, path), (-1, Btn("选择目录", null, pick))).WithHeight(62);
    }
    void Recordings()
    {
        Add(Group(FolderRow(s.Folder, () => { if (Folder("录制与截图目录") is string d) { s.Folder = d; Save(); ShowPage(2); } }),
            Row("录制格式", Select(["MP4", "MKV"], s.Format, v => { s.Format = v; Save(); }))));
        var open = Btn("打开保存目录", null, () =>
        {
            try { Directory.CreateDirectory(s.Folder); Process.Start(new ProcessStartInfo(s.Folder) { UseShellExecute = true }); } catch (Exception e) { Error(e.Message); }
        });
        Add(Columns((0, Txt("最近录制与截图", 17, null, true)), (-1, open)).WithHeight(72));
        try
        {
            var existing = Directory.Exists(s.Folder) ? new DirectoryInfo(s.Folder).EnumerateFiles().Where(f => (f.Name.StartsWith("Veyra_", StringComparison.OrdinalIgnoreCase) || f.Name.StartsWith("scrcpy_", StringComparison.OrdinalIgnoreCase)) && f.Extension is ".mkv" or ".mp4" or ".png") : Enumerable.Empty<FileInfo>();
            var files = existing.Concat(s.RecentMedia.Select(x=>new FileInfo(x)).Where(f=>f.Exists))
                .DistinctBy(f=>f.FullName,StringComparer.OrdinalIgnoreCase).OrderByDescending(f=>f.LastWriteTime).Take(30).ToList();
            if (files.Count == 0) Add(Txt("暂无录制视频或截图", 14, "Muted"));
            foreach (var f in files)
            {
                var text = Txt(""); text.Text = f.Name; text.ToolTip = f.FullName;
                Add(Columns((0,text),(-1,Txt($"{f.Length / 1048576d:F1} MB",13,"Muted"))).WithHeight(38));
            }
        }
        catch (Exception e) { Error(e.Message); }
    }
    void Shortcuts()
    {
        Grid Keys(string icon, string label, params string[] keys)
        {
            var row = H();
            foreach (var key in keys)
            {
                if (row.Children.Count > 0) row.Children.Add(Txt("+", 12, "Muted").Gap(6,0,6));
                var cap = Box(Txt(key, 13, "Text", true).Gap(9,3,9,4), "Bg", 5);
                cap.BorderThickness = new(1,1,1,2);
                row.Children.Add(cap);
            }
            return Columns((30,UI.Icon(icon,17)),(0,Txt(label)),(-1,row)).WithHeight(44);
        }
        Heading("主窗口");
        Add(Group(Keys("refresh","刷新设备列表","F5")));
        Heading("投屏窗口");
        const string alt = "左 Alt";
        Add(Group(Keys("full","全屏切换","F11"), Keys("rotate","旋转设备",alt,"R"),
            Keys("back","返回",alt,"B"), Keys("home","主页",alt,"H"), Keys("max","最近任务",alt,"S"),
            Keys("plus","音量增加",alt,"↑"), Keys("minus","音量降低",alt,"↓"), Keys("phonePower","电源",alt,"P"),
            Keys("display","关闭实体屏幕",alt,"O"), Keys("display","点亮实体屏幕",alt,"Shift","O"),
            Keys("refresh","刷新视频流",alt,"Shift","R"), Keys("close","关闭投屏",alt,"Q")));
    }
    void Options()
    {
        Heading("外观");
        var language = Select(["跟随系统","英文","简体中文"],
            s.Language switch { "en"=>"英文", "zh-CN"=>"简体中文", _=>"跟随系统" },
            v=>LanguageChanged(v switch { "英文"=>"en", "简体中文"=>"zh-CN", _=>"system" }));
        Add(Group(Row("语言", language), Row("外观主题", Select(["跟随系统", "浅色", "深色"], s.Theme, v => { s.Theme = v; ApplyTheme(); }))));
        Heading("投屏窗口");
        void UpdateFrame() { Save(); foreach (var live in sessions.Values) live.RefreshFrame(); }
        var color=Select(Session.FrameColors.Keys.ToArray(),s.Outline,v=>{s.Outline=v; UpdateFrame();});
        color.IsEnabled=s.FrameEnabled;
        Add(Group(Row("标题栏", Select(["精简标题栏","隐藏"], s.Borderless ? "隐藏" : "精简标题栏",v=>{ s.Borderless=v=="隐藏"; UpdateFrame(); })),
            Row("圆角",Switch(s.Rounded,v=>{s.Rounded=v; UpdateFrame();})),
            Row("窗口边框",Switch(s.FrameEnabled,v=>{s.FrameEnabled=color.IsEnabled=v; UpdateFrame();})),
            Row("边框颜色",color)));
        Heading("窗口行为");
        var close = Select(["隐藏到系统托盘","退出 Veyra"], s.CloseToTray ? "隐藏到系统托盘" : "退出 Veyra",
            v => { s.CloseToTray = v == "隐藏到系统托盘"; Save(); });
        Add(Group(Compact ? Stack(Txt("关闭主窗口时"),close.Gap(t:6)).Gap(t:10,b:10) : Row("关闭主窗口时", close)));
        Heading("投屏工具栏");
        Add(Group(
            Row("显示工具栏", Switch(s.Toolbar, v => { s.Toolbar = v; Save(); foreach (var live in sessions.Values) live.ToolbarChanged(v); })),
            Row("工具栏位置", Select(["左侧", "右侧", "顶部", "底部"], s.Dock, v => { s.Dock = v; Save(); })),
            Row("闲置时收起工具栏", Switch(s.HideIdle, v => { s.HideIdle = v; Save(); })),
            Row("收起延迟", Select(["1 秒", "2 秒", "3 秒", "5 秒"], s.Delay + " 秒", v => { s.Delay = v[0] - '0'; Save(); }))));
        Heading("投屏引擎目录");
        Add(Group(FolderRow(engine.Dir, () =>
        {
            if (sessions.Count > 0) { Notice("请先结束所有投屏"); return; }
            if (Folder("选择投屏引擎目录") is not string path) return;
            var next = new Engine(path); if (!next.Valid) { Error("目录缺少 scrcpy.exe、adb.exe 或 scrcpy-server"); return; }
            s.Engine = path; engine = next; Save(); ShowPage(6); _ = Refresh(true);
        })));
        Heading("关于"); Add(Group(Fact("Veyra", App.Version), Fact("基于 scrcpy", "5.2"), Fact("FFmpeg", "9.1 · LGPL 2.1+")));
    }
}
