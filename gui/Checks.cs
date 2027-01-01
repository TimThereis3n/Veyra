namespace Mirror;

static class Checks
{
    public static void Run()
    {
        static void Expect(bool condition, string description) { if (!condition) throw new Exception(description); }
        if (Directory.Exists(Path.Combine(AppContext.BaseDirectory, "scrcpy-win64-v5.2")))
        {
            var bundled = Engine.Locate("");
            Expect(bundled.Valid && bundled.Client == "Veyra.Mirror.exe" && File.Exists(Path.Combine(bundled.Dir, "Veyra.png")) && bundled.Dir == Path.Combine(AppContext.BaseDirectory, "scrcpy-win64-v5.2"), "portable engine discovery");
        }
        var migration = Path.Combine(Path.GetTempPath(), "Veyra-check-" + Guid.NewGuid().ToString("N"));
        var old = Path.Combine(migration, "ScrcpyGui", "settings.json");
        var current = Path.Combine(migration, "Veyra", "settings.json");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(old)!);
            File.WriteAllText(old, JsonSerializer.Serialize(new Preferences { Brightness = 80, Warmth = 10, Folder = "legacy" }));
            var imported = Preferences.LoadFrom(migration);
            Expect(imported.Brightness == 80 && imported.Warmth == 10 && imported.Folder == "legacy", "legacy import");
            Directory.CreateDirectory(Path.GetDirectoryName(current)!);
            File.WriteAllText(current, JsonSerializer.Serialize(new Preferences { Brightness = 114 }));
            Expect(Preferences.LoadFrom(migration).Brightness == 114, "current settings priority");
        }
        finally
        {
            File.Delete(old); File.Delete(current);
            foreach (var dir in new[] { Path.GetDirectoryName(old)!, Path.GetDirectoryName(current)!, migration })
                if (Directory.Exists(dir)) Directory.Delete(dir);
        }
        var list = Device.Parse("List of devices attached\nABC\tdevice product:abc model:Pixel_9 device:x\nDEF unauthorized\n192.168.1.1:5555 offline\n");
        Expect(list.Count == 3 && list[0].Model == "Pixel 9" && !list[1].Ready && list[2].Link == "无线", "device parsing");
        var p = new Profile { Audio = false, Control = false, ScreenOff = true, Awake = true };
        var a = p.Args("ABC", "C:\\录制 文件.mp4");
        Expect(a.Contains("--no-control") && a.Contains("--no-audio") && !a.Contains("--turn-screen-off") && !a.Contains("--stay-awake") && a.Last() == "--record=C:\\录制 文件.mp4", "args");
        Expect(Profile.Defaults()["原始默认"].Args("x").Count == 1, "default");
        var defaults = new Preferences();
        Expect(Session.Pack(defaults) == 0x64646464 && !defaults.NativeWheel, "neutral picture, smart wheel");
        Expect(Session.Pack(new Preferences { Saturation = 0, Warmth = -100 }) == 0x6464, "live settings encoding");
        Expect(Session.LineBounds("右侧", new Rect(50, 40, 32, 48), 1) == new Rect(77,44,3,40), "right edge endpoint");
        Expect(Session.LineBounds("顶部", new Rect(0,0,96,64),2) == new Rect(8,4,80,6), "title endpoint");
        Expect(defaults.Theme == "跟随系统" && defaults.Name == "均衡模式", "first start");
        defaults.Current.Audio = false;
        defaults.Pictures["Test"] = new(80,95,90,11);
        var saved = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(defaults))!;
        Picture.Apply(saved,"Test");
        Expect(Picture.NameOf(saved) == "Test" && saved.CloseToTray && saved.Current == defaults.Current, "isolated picture profile");
        Expect(defaults.Name == "自定义", "profile changes");
        var command = Engine.Locate("").StartInfo("scrcpy.exe", a);
        Expect(command.ArgumentList.SequenceEqual(a) && !command.UseShellExecute, "native argument boundaries");
        Expect(Session.IsLocked("KeyguardServiceDelegate\n showing=true\n secure=true") && !Session.IsLocked("showing=true") && !Session.IsLocked("KeyguardServiceDelegate\n showing=false"), "keyguard status");
        Expect(defaults.Language == "system" && JsonSerializer.Deserialize<Preferences>("{}")!.Language == "system", "system language on first launch");
        Expect(UseChinese("system",0x0804) && UseChinese("system",0x0404) && !UseChinese("system",0x0409)
            && !UseChinese("system",0x040c) && !UseChinese("en",0x0804) && UseChinese("zh-CN",0x0409),"Windows display language and overrides");
        var packed = (int)Session.CaptionPoint(new Native.Point { X = -1921, Y = -320 });
        Expect((short)packed == -1921 && (short)(packed >> 16) == -320, "signed caption coordinates");
        Expect(Session.CaptionPoint(new Native.Point { X = -1, Y = 42 }) == 0x002affff, "cross-monitor drag");
        var responses = new Queue<string>(["", "B device", "A device"]);
        var trace = new List<string>();
        const string header = "List of devices attached\n";
        var found = Connection.ReadStable("A", () => Task.FromResult(header + responses.Dequeue()),
            trace.Add, _ => Task.CompletedTask).GetAwaiter().GetResult();
        Expect(found.Single().Serial == "A" && trace.Last() == "adb-recovered", "transient device disappearance");
        int queries = 0;
        found = Connection.ReadStable("A", () => { queries++; return Task.FromResult(header); },
            trace.Add, _ => Task.CompletedTask).GetAwaiter().GetResult();
        Expect(queries == 3 && found.Count == 0, "confirmed disappearance");
        queries = 0;
        found = Connection.ReadStable("A", () => ++queries == 1 ? Task.FromException<string>(new IOException()) :
            Task.FromResult(header + "A device"), trace.Add, _ => Task.CompletedTask).GetAwaiter().GetResult();
        Expect(queries == 2 && found.Single().Ready, "adb command retry");
        string PostExit(params string[] replies)
        {
            var q = new Queue<string>(replies);
            return Connection.AfterExit("A", () => Task.FromResult(header + q.Dequeue()),
                trace.Add, _ => Task.CompletedTask).GetAwaiter().GetResult();
        }
        Expect(PostExit("A device") == "投屏结束后，ADB 设备仍在线" &&
               PostExit("A offline", "A device") == "投屏结束后，ADB 连接已恢复" &&
               PostExit("", "", "") == "投屏结束后，ADB 未检测到设备" &&
               PostExit("A unauthorized") == "投屏结束后，ADB 设备不可用", "post-exit diagnostics");
        var endpoints = WirelessForm.Services("List of discovered mdns services\nphone _adb-tls-pairing._tcp 192.168.1.8:41022\nphone\t_adb-tls-connect._tcp\t192.168.1.8:42345\r\nphone _adb-tls-connect._tcp. 192.168.1.8:42345");
        Expect(endpoints.SequenceEqual(new[]{"192.168.1.8:42345"}), "exclude pairing service");
        var form = new WirelessForm(Engine.Locate(""));
        bool emptyRejected = false;
        try { _ = form.Address; }
        catch (Exception e) when (English.ContainsKey(e.Message)) { emptyRejected = true; }
        Expect(emptyRejected, "wireless placeholder is never submitted");
        form.Populate(endpoints);
        Expect(form.Address == endpoints[0], "discovery fill");
        form.Populate(["192.168.1.8:43333"]);
        Expect(form.Address.EndsWith(":43333"), "refresh port");
        Expect(WirelessForm.ConnectError("already connected to 192.168.1.8:43333") == null &&
               WirelessForm.ConnectError("failed to authenticate") != null, "wireless results");
        var mediaDir=Directory.CreateTempSubdirectory("VeyraMedia");
        try
        {
            var target=Path.Combine(mediaDir.FullName,"test.png");
            var output=Destination.Create(target);
            File.WriteAllText(output.Temporary,"test");
            output.Finish();
            Expect(File.ReadAllText(target)=="test","media save");
            var raced=Destination.Create(target);
            File.WriteAllText(raced.Temporary,"second");
            File.SetLastWriteTimeUtc(target,DateTime.UtcNow.AddMinutes(-1));
            try { raced.Finish(); throw new Exception("changed file overwritten"); } catch (IOException) {}
            Expect(File.ReadAllText(target)=="test","media race");
        }
        finally { mediaDir.Delete(true); }
        var w = new Main();
        CheckStartup();
        Expect(w.Title == "Veyra" && w.Icon != null && App.Version == "1.0.0-beta.2", "brand");
        Expect(w.selected!.Friendly == "My Pixel 9", "model label");
        w.Log("设备消息", "DEMO0001 192.0.2.2:12345", @"C:\Users\Private\video.mp4");
        w.Log("ERROR Private");
        var safe = w.ShareLog();
        Expect(safe.Contains(T("设备消息")) && !safe.Contains("DEMO") &&
               !safe.Contains("192.0.") && !safe.Contains("Private"), "safe log export");
        var root = (FrameworkElement)w.Content;
        foreach (var theme in new[] { "浅色", "深色" })
        {
            App.Settings.Theme = theme; App.Theme(); w.ThemeIcon();
            var splash = new StartupMotion();
            splash.Draw(390);
            Snapshot((FrameworkElement)splash.Content, 345, 84, "-opening");
            splash.Draw(730);
            Snapshot((FrameworkElement)splash.Content, 345, 84, "-logo");
            splash.Close();
            var sample = new Session(w, new Device("sample", "device", "Demo"), new(), Engine.Locate(""), false);
            CheckEdges(sample);
            sample.CheckFlight();
            w.ShowPage(1);
            w.LayoutFor(800);
            Snapshot(root,800,1510,"-live");
            var sliders = FindSliders(root).ToArray();
            var combo = FindPictureMode(root) ?? throw new Exception("missing mode control");
            Expect(sliders.Length == 4, "live controls");
            sliders[2].Value = 70;
            Expect(App.Settings.Saturation == 70, "live saturation");
            var custom = Picture.Read(App.Settings);
            foreach (string mode in Picture.Modes.Keys)
            {
                combo.SelectedIndex = Array.IndexOf(Picture.Names, mode);
                if (mode == "低蓝光") Expect(Session.Pack(App.Settings) == 0x94646462, "low blue light encoding");
                Expect(Picture.Read(App.Settings) == Picture.Modes[mode] &&
                       sliders[3].Value == App.Settings.Warmth, "live preset " + mode);
            }
            var reload = JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(App.Settings))!;
            Picture.Apply(reload, Picture.Custom);
            Expect(Picture.Read(reload) == custom, "saved custom after relaunch");
            w.SetPicture(Picture.Custom);
            Expect(sliders[2].Value == 70, "return to custom");
            w.SetPicture("标准");
            Expect(Session.Pack(App.Settings) == 0x64646464, "reset all picture controls");
            sliders[2].Value = 100;
            var fields = FindInputs(root).Where(f => f.MaxLength == 5).ToArray();
            Expect(fields.Length == 4, "four picture editors");
            fields[0].Text = "83";
            fields[3].Text = "-12";
            Expect(sliders[0].Value == 83 && App.Settings.Warmth == -12, "typed picture values");
            fields[0].Text = "999";
            Expect(sliders[0].Value == 83, "out-of-range preview");
            sliders[0].Value = 100;
            sliders[3].Value = 0;
            Expect(fields[0].Text == "100" && fields[3].Text == "0", "slider updates picture editor");
            var bar = sample.MakeBar();
            var palette = (FrameworkElement)bar.Content;
            palette.Measure(new Size(48, 584)); palette.Arrange(new Rect(0, 0, 48, 584)); palette.UpdateLayout();
            var bmp = new RenderTargetBitmap(48, 584, 96, 96, PixelFormats.Pbgra32);
            bmp.Render(palette);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bmp));
            using (var stream = File.Create((App.Dark ? "dark" : "light") + "-toolbar.png")) encoder.Save(stream);
            bar.Close();
            var priorDock = App.Settings.Dock;
            foreach (var side in new[] {"右侧","底部","左侧","顶部"})
            {
                App.Settings.Dock=side;
                var compactBar=sample.MakeBar(true);
                var body=(FrameworkElement)compactBar.Content;
                if (side=="底部") sample.SetCollapseAngle(Session.ToolAngle(side,true));
                Snapshot(body,(int)compactBar.Width,(int)compactBar.Height,"-wrap-"+side);
                Expect(FindButtons(body).Count()==14,"wrapped toolbar "+side);
                sample.LayoutBar(.5,side is "顶部" or "底部");
                Snapshot(body,side is "顶部" or "底部" ? 480 : 64,side is "顶部" or "底部" ? 64 : 480,"-turn-"+side);
                compactBar.Close();
            }
            App.Settings.Dock=priorDock;
            foreach (var n in new[] { 0, 1, 2, 3, 4, 5, 6, 7 })
            {
                if (n == 7) w.selected = null; else w.Sample();
                w.ShowPage(n % 7);
                w.LayoutFor(520); root.Measure(new Size(520, 480));
                root.Arrange(new Rect(0, 0, 520, 480)); root.UpdateLayout();
                Expect(root.ActualWidth <= 520 && root.ActualHeight <= 480, "minimum size");
                if (n is 0 or 1 or 5 or 6) Snapshot(root, 520, 480, "compact" + n);
                w.LayoutFor(1000);
                root.Measure(new Size(1000, 710)); root.Arrange(new Rect(0, 0, 1000, 710)); root.UpdateLayout();
                var image = new RenderTargetBitmap(1000, 710, 96, 96, PixelFormats.Pbgra32);
                image.Render(root);
                var png = new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(image));
                using var f = File.Create((App.Dark ? "dark" : "light") + n + ".png"); png.Save(f);
            }
        }
        w.VerifyLanguage();
        App.Settings.Theme = "浅色"; App.Theme(); w.ThemeIcon();
        w.VerifyLanguage();
        w.RunScenarios();
        File.WriteAllText("passed.txt", "Media writes and overwrite protection, viewer frame, tray labels, independent picture profiles, detail views, keycaps, brand, startup handoff, settings import, device recheck, display modes, picture editors, hidden opening handoff, edge animation, dock directions, localization, native drag coordinates, device and lock parsing, CLI, themes, compact layouts, editing, cancel, restart and recording passed.");
    }
    static ComboBox? FindPictureMode(DependencyObject parent)
    {
        if (parent is ComboBox c && System.Windows.Automation.AutomationProperties.GetName(c) == T("画面方案")) return c;
        for (int i=0; i<VisualTreeHelper.GetChildrenCount(parent); i++)
            if (FindPictureMode(VisualTreeHelper.GetChild(parent, i)) is { } mode) return mode;
        return null;
    }
    static IEnumerable<Button> FindButtons(DependencyObject parent)
    {
        if (parent is Button button) { yield return button; yield break; }
        for (int i=0;i<VisualTreeHelper.GetChildrenCount(parent);++i)
            foreach (var child in FindButtons(VisualTreeHelper.GetChild(parent,i))) yield return child;
    }
    static IEnumerable<TextBox> FindInputs(DependencyObject parent)
    {
        if (parent is TextBox text) yield return text;
        for (int i=0; i<VisualTreeHelper.GetChildrenCount(parent); i++)
            foreach (var child in FindInputs(VisualTreeHelper.GetChild(parent,i))) yield return child;
    }
    static IEnumerable<Slider> FindSliders(DependencyObject parent)
    {
        if (parent is Slider slider) yield return slider;
        for (int i=0; i<VisualTreeHelper.GetChildrenCount(parent); i++)
            foreach (var child in FindSliders(VisualTreeHelper.GetChild(parent,i))) yield return child;
    }
    static void CheckStartup()
    {
        var splash = new StartupMotion();
        var target = new Window { Width = 64, Height = 64, ShowActivated = false, ShowInTaskbar = false };
        foreach (var window in new Window[] { splash, target })
        {
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Left = window.Top = -20000;
        }
        var frame = new DispatcherFrame();
        var watch = Stopwatch.StartNew();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
        timer.Tick += (_, _) =>
        {
            if (watch.ElapsedMilliseconds > 4000 ||
                (!splash.IsVisible && target.IsVisible && target.Opacity == 1))
                frame.Continue = false;
        };
        splash.Play(target);
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
        if (splash.IsVisible || !target.IsVisible || target.Opacity != 1)
            throw new Exception("Startup handoff failed");
        target.Close();
    }

    static void CheckEdges(Session live)
    {
        static void Settle()
        {
            var frame = new DispatcherFrame();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(235) };
            timer.Tick += (_, _) => { timer.Stop(); frame.Continue = false; };
            timer.Start();
            Dispatcher.PushFrame(frame);
        }
        var rect = new Native.Rect { L = -900, R = -60, T = 140, B = 1600 };
        foreach (double scale in new[] { 1d, 1.5, 2.25 })
        {
            var title = Session.EdgeRect(rect, "顶部", scale, -1);
            var tools = Session.EdgeRect(rect, "顶部", scale, 1);
            if (title.x + title.w >= tools.x) throw new Exception("overlapping top edges");
        }
        string[] sides = ["右侧", "底部", "左侧", "顶部", "顶部"];
        var handles = sides.Select((side,i) => new Session.EdgeHandle(live, i == 4, side)).ToArray();
        var row = H();
        foreach (var edge in handles)
        {
            var body = (Grid)edge.Panel.Content!;
            edge.Panel.Content = null;
            body.Width = edge.Panel.Width - 4;
            body.Height = edge.Panel.Height - 4;
            row.Children.Add(body);
        }
        using var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("edge-test",216,48) { WindowStyle = 0 });
        source.RootVisual = row; // Run WPF animation clocks without displaying a desktop window.
        foreach (bool open in new[]{false,true,false})
        {
            foreach (var handle in handles) handle.SetHot(open);
            Settle();
            Snapshot(row,216,48,open ? "-round" : "-lines");
            for (int i=0; i<handles.Length; i++)
            {
                var pill = (Border)((Grid)row.Children[i]).Children[0];
                if (Math.Abs(pill.CornerRadius.TopLeft - Math.Min(pill.ActualWidth, pill.ActualHeight) / 2) > .01 ||
                    Math.Max(pill.Width, pill.Height) != (open ? 28 : 40)) throw new Exception("edge shape");
                var angle = ((RotateTransform)((Viewbox)pill.Child).RenderTransform).Angle;
                if (angle != (i == 4 ? 90 : 90*i)) throw new Exception("wrong arrow");
                if (Math.Min(pill.Width,pill.Height) != (open ? 28 : 3)) throw new Exception($"edge animation {open} {pill.Width} {pill.Height}");
            }
        }
        var bottom = (Viewbox)((Border)((Grid)row.Children[1]).Children[0]).Child;
        foreach (bool inside in new[] {true,false})
        {
            handles[1].PointTo(Session.ToolAngle("底部",inside));
            if (((RotateTransform)bottom.RenderTransform).Angle != (inside ? 270 : 90))
                throw new Exception("Bottom edge direction");
        }
        foreach (var handle in handles) handle.Panel.Close();
        foreach (var panel in new[] { live.TitleWindow(), live.MakeBar() })
        {
            var body = (FrameworkElement)panel.Content;
            bool horizontal = panel.Height < panel.Width;
            source.RootVisual = body;
            foreach (bool open in new[] { true, false, true })
            {
                Session.AnimatePanel(panel, open, horizontal);
                Settle();
                if (body.IsHitTestVisible != open || body.Opacity != (open ? 1 : 0))
                    throw new Exception("panel transition failed");
            }
            source.RootVisual = null;
            panel.Close();
        }
    }
    public static void Snapshot(FrameworkElement element, int width, int height, string path)
    {
        element.Measure(new Size(width, height));
        element.Arrange(new Rect(0, 0, width, height)); element.UpdateLayout();
        var img = new RenderTargetBitmap(width, height, 96, 96, PixelFormats.Pbgra32);
        img.Render(element);
        var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(img));
        using var f = File.Create((App.Dark ? "dark" : "light") + path + ".png"); enc.Save(f);
    }
}





public partial class Main
{
    internal void VerifyLanguage()
    {
        void CheckText(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return;
            // Installation and output paths come from the user, even in English.
            if (value == engine.Dir || value == s.Folder) return;
            if (!Chinese && value.Any(c => c >= '\u4e00' && c <= '\u9fff')) throw new Exception("Untranslated: " + value);
            if (Chinese && English.Values.Contains(value)) throw new Exception("Stale translation: " + value);
        }
        void Inspect(DependencyObject view)
        {
            if (view is TextBlock text) CheckText(text.Text);
            if (view is ComboBox list) foreach (var item in list.Items) CheckText(item.ToString());
            if (view is FrameworkElement el)
            {
                CheckText(System.Windows.Automation.AutomationProperties.GetName(el));
                if (el.ToolTip is string tip) CheckText(tip);
                if (el.ToolTip is FrameworkElement panel) Inspect(panel);
            }
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(view); i++) Inspect(VisualTreeHelper.GetChild(view, i));
        }
        Sample(); LayoutFor(800);
        var originalArgs = P.Args(selected!.Serial);
        Log("设备就绪", "Pixel 9"); Log("ADB 异常，详情见运行日志");
        LaunchOrStop(false); var live = Active!;
        foreach (var code in new[] { "en", "zh-CN", "en" })
        {
            ShowPage(6);
            LanguageChanged(code);
            Checks.Snapshot(root, 1000, 1350, code + "-about");
            ShowPage(1);
            LayoutFor(1000);
            var groups = sections.Select(section=>SectionCards(section.Anchor).Count()).ToArray();
            if (!groups.SequenceEqual(new[]{5,2,1})) throw new Exception("Section groups " + string.Join(",",groups));
            Checks.Snapshot(root, 1000, 1660, code + "-picture");
            var note = live.RotationNote();
            Checks.Snapshot((FrameworkElement)note.Content,310,Chinese ? 34 : 52,code+"-rotation-failure");
            note.Close();
            var toolsBody = live.ToolsBody(()=>{});
            Checks.Snapshot(toolsBody,294,330,code+"-tools"); Inspect(toolsBody);
            var trayBody = TrayBody(()=>{});
            Checks.Snapshot(trayBody,266,380,code+"-tray"); Inspect(trayBody);
            foreach (var p in new Profile?[]{P,null})
            {
                var rows = Box(DetailRows(p));
                Checks.Snapshot(rows,400,p == null ? 160 : 490,code+(p == null ? "-color" : "-profile")); Inspect(rows);
            }
            LayoutFor(520);
            ShowPage(5); Checks.Snapshot(root,520,890,code+"-keys"); Inspect(root);
            ShowPage(1); Checks.Snapshot(root,520,1720,code+"-compact"); Inspect(root);
            LayoutFor(800);
            if (brand.TranslatePoint(new Point(), root).X > 24) throw new Exception("Brand header alignment");
            if (Active != live || !originalArgs.SequenceEqual(P.Args(selected!.Serial))) throw new Exception("Session changed");
            CheckText(DisplayLog());
            var wifi = new WirelessForm(engine);
            wifi.Populate([]);
            var wifiPanel = Box(wifi.Body, "Bg", 0, 0);
            Checks.Snapshot(wifiPanel, 416, 180, code+"-wifi-empty");
            Inspect(wifi.Body);
            wifi.Populate(["192.168.1.8:42345"]);
            Checks.Snapshot(wifiPanel,416,240,code+"-wifi");
            Inspect(wifi.Body);
            if (JsonSerializer.Deserialize<Preferences>(JsonSerializer.Serialize(s))!.Language != code) throw new Exception("Language preference");
            for (int i = 0; i < 7; i++)
            {
                ShowPage(i);
                Checks.Snapshot(root, 800, 640, code + i);
                Inspect(root);
            }
            foreach (var pane in new[] { live.TitleWindow(), live.MakeBar(), live.LockWindow() })
            {
                CheckText(pane.Title);
                var body = (FrameworkElement)pane.Content;
                body.Measure(new Size(pane.Width, pane.Height)); body.Arrange(new Rect(0, 0, pane.Width, pane.Height)); body.UpdateLayout();
                Inspect(body);
                if (pane.ContextMenu != null) foreach (MenuItem item in pane.ContextMenu.Items)
                {
                    CheckText(item.Header.ToString());
                    foreach (MenuItem choice in item.Items) CheckText(choice.Header.ToString());
                }
                pane.Close();
            }
        }
        live.Stop();
    }
    internal void RunScenarios()
    {
        void Check(bool ok, string msg) { if (!ok) throw new Exception(msg); }
        Sample(); LayoutFor(520); ShowPage(0);
        LaunchOrStop(false);
        Check(Active != null, "start");
        Checks.Snapshot(root, 520, 480, "running");
        var cap = Active!.TitleWindow(); Checks.Snapshot((FrameworkElement)cap.Content, 360, 34, "title"); cap.Close();
        var locked = Active.LockWindow(); Checks.Snapshot((FrameworkElement)locked.Content, 300, 460, "locked"); locked.Close();
        BeginEdit(new Profile { Fps = "90 FPS" });
        Checks.Snapshot(root, 520, 480, "editing");
        Check(Dirty && P.Fps == "60 FPS" && Active.Profile.Fps == "60 FPS", "isolation");
        ShowPage(0); ShowPage(6);
        Checks.Snapshot(root, 520, 480, "blocked");
        Check(page == 1 && Dirty && apply!.TranslatePoint(new Point(),content).Y + apply.ActualHeight <= content.ActualHeight && cancel!.TranslatePoint(new Point(),content).Y >= 0, "repeat navigation");
        Resolve(false);
        Check(!Dirty && Active.Profile.Fps == "60 FPS", "cancel");
        BeginEdit(new Profile { Fps = "90 FPS" }); Resolve(true);
        Check(!Dirty && Active?.Profile.Fps == "90 FPS" && P.Fps == "90 FPS", "apply");
        Active!.Stop(); LaunchOrStop(true); BeginEdit(new Profile());
        Check(Active!.Recording && draft == null, "recording");
        var trayView = TrayBody(()=>{});
        Checks.Snapshot(trayView,266,357,"-recording-tray");
        var actions = ((StackPanel)trayView.Child).Children.OfType<Button>()
            .Select(System.Windows.Automation.AutomationProperties.GetName).ToArray();
        Check(actions.Contains(Chinese ? "结束录制" : "Stop recording") &&
            actions.Contains(Chinese ? "结束投屏" : "Stop mirroring") &&
            !actions.Contains(T("开始录制")), "recording tray actions");
        Active.Stop(); ShowPage(6); Check(page == 6, "navigation");
    }
}

public sealed partial class Session
{
    [System.Runtime.InteropServices.DllImport("user32", CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern nint RemovePropW(nint handle,string key);
    internal void CheckFlight()
    {
        if (!App.Testing) throw new InvalidOperationException();
        var x = System.Windows.Forms.SystemInformation.VirtualScreen.Left - 3200;
        var y = System.Windows.Forms.SystemInformation.VirtualScreen.Top - 3200;
        var panel = App.Dark ? MakeBar() : TitleWindow();
        var edge = new EdgeHandle(this, !App.Dark, App.Dark ? "右侧" : "顶部");
        int w = App.Dark ? 44 : 320, h = App.Dark ? 644 : 34;
        edge.Slot = App.Dark ? new Rect(x-40,y+298,32,48) : new Rect(x+136,y,48,32);
        try
        {
            EdgeHandle? probe = null;
            try
            {
                var boundsForEdge = new Native.Rect { L=x, T=y, R=x+320, B=y+640 };
                void ShowLine() => ShowEdge(ref probe,!App.Dark,edge.Side,boundsForEdge,1,0);
                ShowLine();
                var first = probe!;
                first.SetHot(true);
                first.Panel.UpdateLayout();
                first.Hide();
                ShowLine();
                if (probe == first || probe!.HasShownButton || !probe.Panel.IsVisible)
                    throw new Exception("Reused stale edge button surface");
                var line = probe;
                ShowLine();
                if (line != probe) throw new Exception("Recreated visible edge");
            }
            finally
            {
                hoverTimer.Stop();
                hoverTimer.Tick -= PollEdges;
                probe?.Panel.Close();
            }
            Stage(panel,x,y,w,h);
            if (App.Dark) bar = panel; else title = panel;
            var target = new Native.Rect { L=x, T=y, R=x+320, B=y+640 };
            EdgeHandle? activeEdge = edge;
            void AlignLine() => ShowEdge(ref activeEdge,!App.Dark,edge.Side,target,1,0);
            foreach (var opening in new[]{false,true})
            {
                if (opening)
                {
                    if (App.Dark) { bar = panel; toolEdge = edge; } else { title = panel; captionEdge = edge; }
                    Present(panel, x, y, w, h, !App.Dark);
                    Present(panel, x, y, w, h, !App.Dark);
                    if (SystemParameters.ClientAreaAnimation &&
                        (panel.IsVisible || !flights.ContainsKey(panel)))
                        throw new Exception("Real panel shown before opening flight");
                }
                else
                {
                    AlignLine();
                    if (SystemParameters.ClientAreaAnimation && (!flights.ContainsKey(panel) || edge.Panel.IsVisible))
                        throw new Exception("Edge visible before collapse");
                }
                var frame = new DispatcherFrame();
                var watch = Stopwatch.StartNew();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(15) };
                timer.Tick += (_,_) =>
                {
                    if (!opening && flights.ContainsKey(panel))
                    {
                        AlignLine();
                        if (edge.Panel.IsVisible) throw new Exception("Edge visible during collapse");
                    }
                    if (flights.Count == 0 || watch.ElapsedMilliseconds > 2000) frame.Continue = false;
                };
                timer.Start();
                Dispatcher.PushFrame(frame);
                timer.Stop();
                if (!opening)
                {
                    AlignLine();
                    if (!edge.Panel.IsVisible) throw new Exception("Missing line after collapse");
                    edge.Hide();
                    hoverTimer.Stop();
                    hoverTimer.Tick -= PollEdges;
                }
                if (panel.IsVisible != opening || flights.Count != 0 || panel.Opacity != 1)
                    throw new Exception("Panel handoff failed " + opening);
            }
            minimized = true;
            HidePanels();
            var id = new System.Windows.Interop.WindowInteropHelper(panel).Handle;
            var bounds = new Native.Rect { L=x, T=y, R=x+w, B=y+h };
            if (panel.IsVisible) throw new Exception("early panel restore");
            SetPropW(id,"Veyra.AwaitingRestore",1);

            if (!WaitForRestore(id,bounds)) throw new Exception("restore before engine repaint");
            RemovePropW(id,"Veyra.AwaitingRestore");
            if (WaitForRestore(id,bounds)) throw new Exception("restore after repaint");
            Present(panel,x,y,w,h,!App.Dark);
            if (!panel.IsVisible || flights.Count != 0) throw new Exception("restore replayed edge animation");
            restoring = false;
            var originalOutline = s.Outline; var enabled=s.FrameEnabled;
            var originalRound = s.Rounded;
            try
            {
                hwnd=id; s.FrameEnabled=true; s.Outline="青绿"; s.Rounded=true;
                StyleViewer(bounds,1);
                if (outline?.IsVisible != true || shape.radius!=12 ||
                    (GetWindowLongW(new System.Windows.Interop.WindowInteropHelper(outline).Handle,-20)&0x20)==0)
                    throw new Exception("Viewer border hit testing");
                snapped=true; StyleViewer(bounds,1);
                if (outline.IsVisible || shape.radius!=0) throw new Exception("Snapped window shape");
            }
            finally
            {
                snapped=false;
                outline?.Close(); outline=null; hwnd=0;
                s.FrameEnabled=enabled; s.Outline=originalOutline; s.Rounded=originalRound;
            }
        }
        finally { EndFlights(); panel.Close(); edge.Panel.Close(); }
    }
}
