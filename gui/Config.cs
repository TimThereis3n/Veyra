namespace Mirror;
public partial class Main
{
    TextBlock? elapsed;
    Grid Fact(string title, string value)
    {
        var text = Txt(value); text.ToolTip = text.Text; text.TextAlignment = TextAlignment.Right;
        return Columns((105, Txt(title, 14, "Muted")), (0, text)).WithHeight(42);
    }
    void Home()
    {
        Add(Banner());
        elapsed = null;
        if (selected is not { } d)
        {
            Heading("连接方式");
            Add(Group(Fact("USB", "连接数据线，并在手机上允许调试"), Fact("无线", "使用已配对设备的 IP 地址和端口")));
            return;
        }
        if (Active is { } a)
        {
            Heading("当前投屏");
            var p = a.Profile;
            elapsed = Txt(a.Elapsed, 14, "Green", true);
            Add(Group(Columns((0, Txt(T(a.Recording ? "录制中" : "投屏中") + (p.Control ? "" : "  ·  " + T("仅观看")), 14, "Green", true)), (-1, elapsed)).WithHeight(44),
                Columns((0, Txt($"{T(p.Size)}  ·  {T(p.Fps)}{(Chinese ? " 上限" : " max")}  ·  {T(p.Rate)}  ·  {T(p.Codec)}", 13, "Muted")), (-1, Btn("查看窗口", null, a.Reveal))).WithHeight(54)));
        }
        Heading("设备信息");
        var rename = Btn("修改名称", null, () =>
        {
            var input = new TextBox { Text = d.Friendly, MaxLength = 40 };
            Dialog("设备名称", Stack(input, Txt("留空恢复默认名称", 13, "Muted").Gap(t: 8)), "保存", () =>
            {
                string name = input.Text.Trim();
                if (name.Length == 0) s.Names.Remove(d.Serial); else s.Names[d.Serial] = name;
                Save(); UpdateBanner(); return Task.FromResult(true);
            });
        });
        var rows = new List<UIElement> { Columns((0, Txt(d.Model)), (-1, rename)).WithHeight(52) };
        if (!string.IsNullOrWhiteSpace(d.Resolution)) rows.Add(Fact("屏幕分辨率", d.Resolution));
        if (!string.IsNullOrWhiteSpace(d.Version)) rows.Add(Fact("系统版本", "Android " + d.Version));
        rows.Add(Fact("连接方式", d.Link));
        if (!string.IsNullOrEmpty(d.Battery)) rows.Add(Fact("电池", d.Battery + "%  " + T(d.Charging ?? "")));
        Add(Group(rows.ToArray()));
    }

    Profile? draft, original;
    Session? editingSession;
    string? draftProfile;
    Button? cancel, apply;

    internal bool Dirty => draft != null && draft != original;
    internal void BeginEdit(Profile? preset = null)
    {
        if (Active is not { } a || a.Recording || a.Busy || draft != null) return;
        editingSession = a;
        draftProfile = s.SelectedProfile;
        original = a.Profile with { };
        draft = (preset ?? original) with { };
        Render(1);
    }
    internal bool BlockLeaving()
    {
        if (!Dirty) return false;
        content.UpdateLayout();
        content.ScrollToVerticalOffset(Math.Max(0, apply!.TranslatePoint(new Point(),area).Y + apply.ActualHeight + 16 - content.ViewportHeight));
        _ = Warn(cancel!, apply, ++warning);
        return true;
    }
    int warning;
    async Task Warn(Button left, Button right, int generation)
    {
        // Each attempt restarts the pulse, including while a previous one is active.
        for (int i = 0; i < 4; i++)
        {
            if (generation != warning) return;
            foreach (var b in new[] { left, right })
            {
                b.ApplyTemplate();
                if (b.Template.FindName("frame", b) is not Border frame) continue;
                if (i % 2 == 0)
                {
                    frame.Background = new SolidColorBrush(ColorOf("C22D3C"));
                    ((TextBlock)b.Content).Foreground = Brushes.White;
                }
                else
                {
                    frame.ClearValue(Border.BackgroundProperty);
                    ((TextBlock)b.Content).ClearValue(TextBlock.ForegroundProperty);
                }
            }
            await Task.Delay(225);
        }
    }
    internal void Resolve(bool commit)
    {
        if (draft == null) return;
        var next = draft;
        var target = editingSession;
        if (commit && target == Active && target != null && (target.Recording || target.Busy))
        {
            Error("暂时无法应用更改，请稍后重试"); return;
        }
        draft = original = null; editingSession = null;
        if (commit)
        {
            s.SelectedProfile = draftProfile;
            s.Current = next with { }; Save();
            if (target != null && target == Active) target.Restart(next, false);
            else Notice("投屏已结束，配置将在下次投屏时生效");
        }
        Render(1);
    }
    void Advanced()
    {
        var a = Active;
        var p = draft ?? a?.Profile ?? P;
        bool locked = a != null && draft == null;

        string? Selected() => draft == null ? s.SelectedProfile : draftProfile;
        void SelectProfile(string? key)
        {
            if (draft == null) s.SelectedProfile = key;
            else draftProfile = key;
        }
        string Name() => Selected() is string key && s.Saved.GetValueOrDefault(key) == p ? key : s.Profiles.FirstOrDefault(k => k.Value == p).Key ?? "自定义";
        void RefreshForm()
        {
            var offset = content.VerticalOffset; Render(1); content.ScrollToVerticalOffset(offset);
        }
        var combo = Select(s.Profiles.Keys.Append("自定义"), Name(), v =>
        {
            if (!s.Profiles.TryGetValue(v, out var preset)) { RefreshForm(); return; }
            SelectProfile(v);
            if (draft != null) draft = preset with { };
            else { s.Current = preset with { }; Save(); }
            RefreshForm();
        }, ProfileLabel);
        void Changed()
        {
            if (draft == null) Save();
            RefreshForm();
        }
        Grid Setting(string label, Control control, Func<Profile, object> read, bool enabled = true, bool immediate = false)
        {
            var dot = Txt("●", 10, "Green").Gap(5);
            bool Diff() => draft != null && !Equals(read(p), read(original!));
            dot.Visibility = Diff() ? Visibility.Visible : Visibility.Collapsed;

            control.IsEnabled = enabled && (!locked || immediate);
            if (Compact && control is ComboBox) control.Width = 137;
            Label(control, label);
            return Columns((0, H(Txt(label), dot)), (-1, control)).WithHeight(50);
        }
        combo.IsEnabled = !locked;
        Section("投屏设置", ProfileRow("投屏方案",combo,s.Saved,()=>p with { },()=>Selected() ?? Name(),
            SelectProfile,()=>Details(p)));
        if (a != null || draft != null)
        {
            string note = draft != null ? (a == null ? "投屏已结束。应用更改后，新配置将在下次投屏时生效。" : "应用后将重新投屏") :
                a!.Recording ? "停止录制后可修改配置" : a.Busy ? "投屏正在切换…" : "修改配置后需要重新投屏";
            var button = Btn("修改配置", null, () => BeginEdit());
            button.Visibility = locked && !a!.Recording && !a.Busy ? Visibility.Visible : Visibility.Collapsed;
            Add(Box(Columns((0, Txt(note, 13, "Green")), (-1, button)).Gap(14, 8, 12, 8), "Sel", 8, 0).Gap(t: 12));
        }
        Heading("视频设置");
        Grid[] fields = [
            Setting("最长边", Select(["默认", "720 px", "1024 px", "1280 px", "1600 px", "1920 px", "2560 px", "3840 px"], p.Size, v => { p.Size = v; Changed(); }), x => x.Size),
            Setting("帧率上限", Select(["默认", "24 FPS", "30 FPS", "45 FPS", "60 FPS", "90 FPS", "120 FPS", "144 FPS"], p.Fps, v => { p.Fps = v; Changed(); }), x => x.Fps),
            Setting("视频码率", Select(["默认", "2 Mbps", "4 Mbps", "8 Mbps", "12 Mbps", "16 Mbps", "20 Mbps", "32 Mbps"], p.Rate, v => { p.Rate = v; Changed(); }), x => x.Rate),
            Setting("视频编码", Select(["默认", "H.264", "H.265", "AV1"], p.Codec, v => { p.Codec = v; Changed(); }), x => x.Codec)];
        if (tier == 2)
        {
            foreach (var field in fields) ((ComboBox)field.Children[1]).Width = Chinese ? 140 : 116;
            Grid Duo(int i) => Columns((0,fields[i]),(22,new Border()),(0,fields[i+1]));
            Add(Group(Duo(0),Duo(2)));
        }
        else Add(Group(fields));
        Heading("音频设置");
        Add(Group(Setting("音频转发", Switch(p.Audio, v => { p.Audio = v; Changed(); }), x => x.Audio)));
        Heading("设备控制");
        Add(Group(
            Setting("允许鼠标和键盘控制手机", Switch(p.Control, v => { p.Control = v; Changed(); }), x => x.Control),
            Setting("投屏时关闭手机屏幕", Switch(p.ScreenOff, v => { p.ScreenOff = v; Changed(); }), x => x.ScreenOff, p.Control),
            Setting("保持手机唤醒", Switch(p.Awake, v => { p.Awake = v; Changed(); }), x => x.Awake, p.Control),
            Setting("显示触摸位置", Switch(p.Touch, v => { p.Touch = v; Changed(); }), x => x.Touch, p.Control),
            Setting("自动同步剪贴板", Switch(p.Clipboard, v => { p.Clipboard = v; Changed(); }), x => x.Clipboard, p.Control)));
        if (!p.Control) Add(Txt("仅观看，无法通过电脑控制手机。", 13, "Muted").Gap(t: 8));
        Heading("窗口设置");
        Add(Group(Setting("启动时全屏", Switch(p.Full, v => { p.Full = v; Changed(); }), x => x.Full),
            Setting("投屏窗口置顶", Switch(p.Top, v =>
            {
                if (a != null && draft == null) a.SetPin(v); else { p.Top = v; Changed(); }
            }), x => x.Top, true, a?.Busy == false)));
        if (draft != null)
        {
            cancel = Btn("取消", null, () => Resolve(false));
            apply = Primary(Btn("应用更改", null, () => Resolve(true)));
            apply.IsEnabled = Dirty;
            Add(Columns((0, new Border()), (-1, H(cancel, apply.Gap(10)))).Gap(t: 16, b: 5));
        }
        else { copy!.HorizontalAlignment = HorizontalAlignment.Right; Add(copy.Gap(t: 8)); }
        LiveControls();
    }
    public void SyncPin(Session source, bool value)
    {
        if (source != Active) return;
        s.Current.Top = value; Save();
        if (draft != null && editingSession == source)
        {
            if (original!.Top == draft.Top) draft.Top = value;
            original.Top = value;
        }
        if (page == 1) Render(1);
    }
    public void Redraw()
    {
        if (page is 0 or 1 or 3) Render(page);
        else UpdateActions();
    }
}
