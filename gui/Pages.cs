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
            catch (Exception ex) { msg.Text = T(English.ContainsKey(ex.Message) ? ex.Message : "操作失败，请查看运行日志"); Log(ex.Message); }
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
            catch (TimeoutException) { throw new Exception("连接超时，请核对设备地址并检查 Wi-Fi 连接"); }
            catch (IOException ex) { result = ex.Message; }
            Log("设备消息", addr, result);
            string? error = WirelessForm.ConnectError(result);
            if (error != null) throw new Exception(error);
            var target = await Connection.ReadStable(addr, () => source.Adb("devices", "-l"), Connection.Record, Task.Delay);
            var online = target.FirstOrDefault(d => d.Serial == addr && d.Ready);
            if (online == null) throw new Exception("请在手机上确认调试授权，然后刷新设备列表");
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
            var files = Directory.Exists(s.Folder) ? new DirectoryInfo(s.Folder).EnumerateFiles().Where(f => (f.Name.StartsWith("Veyra_", StringComparison.OrdinalIgnoreCase) || f.Name.StartsWith("scrcpy_", StringComparison.OrdinalIgnoreCase)) && f.Extension is ".mkv" or ".mp4" or ".png").OrderByDescending(f => f.LastWriteTime).Take(30).ToList() : [];
            if (files.Count == 0) Add(Txt("暂无录制视频或截图。连接设备后，点击“录制投屏”即可开始录制。", 14, "Muted"));
            foreach (var f in files) Add(Columns((0, Txt(f.Name)), (-1, Txt($"{f.Length / 1048576d:F1} MB", 13, "Muted"))).WithHeight(38));
        }
        catch (Exception e) { Error(e.Message); }
    }
    void Presets()
    {
        TextBox input = null!;
        TextBox NewName() => input = new TextBox { MaxLength = 30, Width = 390 };

        Add(Columns((0, Txt(T("当前方案") + " · " + ProfileLabel(s.Name), 16, null, true)), (-1, Btn("另存当前配置", "layers", () => Dialog("方案名称", Stack(NewName()), "保存", () =>
        {
            string name = input.Text.Trim();
            if (name.Length == 0 || s.Profiles.ContainsKey(name) || name == "自定义") throw new Exception("请输入未使用的方案名称");
            s.Saved[name] = P with { }; Save(); ShowPage(3); return Task.FromResult(true);
        })))));
        foreach (var (name, p) in s.Profiles)
        {
            var detail = Txt($"{T(p.Size)}   ·   {T(p.Fps)}   ·   {T(p.Rate)}", 13, "Muted");
            var line = H();
            if (s.Saved.ContainsKey(name)) line.Children.Add(Btn("删除", null, () =>
            {
                if (Confirm(this, Chinese ? $"删除方案「{name}」？" : $"Delete profile “{name}”?", "删除方案")) { s.Saved.Remove(name); Save(); ShowPage(3); }
            }, true));
            var use = Btn(Active == null ? "应用" : "编辑", null, () =>
            {
                if (Active != null) BeginEdit(p);
                else { s.Current = p with { }; Save(); ShowPage(1); }
            });
            use.IsEnabled = Active?.Recording != true;
            line.Children.Add(use);
            if (Compact) detail.Visibility = Visibility.Collapsed;
            Add(Columns((0, Txt(ProfileLabel(name))), (-1, detail.Gap(r: 20)), (-1, line)).WithHeight(62)); Add(Rule());
        }
    }
    void Shortcuts()
    {
        foreach (var pair in new[] { "全屏切换|F11", "旋转设备|Alt + R", "返回|Alt + B", "主页|Alt + H", "最近任务|Alt + S", "音量|Alt + ↑ / ↓", "电源|Alt + P", "关闭实体屏幕|Alt + O", "点亮实体屏幕|Alt + Shift + O", "恢复投屏画面|Alt + Shift + R", "关闭投屏|Alt + Q" })
        {
            var a = pair.Split('|'); Add(Columns((0, Txt(a[0])), (-1, Txt(a[1], 14, "Green", true))).WithHeight(48)); Add(Rule());
        }
        Add(Txt("投屏快捷键使用左 Alt 键。在主窗口按 F5 可刷新设备列表。", 13, "Muted").Gap(t: 12));
    }
    void Options()
    {
        Heading("外观");
        var language = Select(["英文", "简体中文"], Chinese ? "简体中文" : "英文", v => LanguageChanged(v == "英文" ? "en" : "zh-CN"));
        Add(Group(Row("语言", language), Row("外观主题", Select(["跟随系统", "浅色", "深色"], s.Theme, v => { s.Theme = v; ApplyTheme(); })),
            Row("投屏窗口样式", Select(["精简标题栏", "无边框"], s.Borderless ? "无边框" : "精简标题栏", v => { s.Borderless = v == "无边框"; Save(); })),
            Row("记住标题栏折叠状态", Switch(s.RememberTitle, v => { s.RememberTitle = v; if (!v) { s.TitleFold = false; s.SnappedFold = true; } Save(); }))));
        Heading("投屏工具栏");
        Add(Group(
            Row("显示工具栏", Switch(s.Toolbar, v => { s.Toolbar = v; Save(); foreach (var live in sessions.Values) live.ToolbarChanged(v); })),
            Row("工具栏位置", Select(["左侧", "右侧", "顶部", "底部"], s.Dock, v => { s.Dock = v; Save(); })),
            Row("记住工具栏折叠状态", Switch(s.RememberToolbar, v => { s.RememberToolbar = v; if (!v) s.ToolFold = false; Save(); })),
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
