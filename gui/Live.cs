using System.IO.MemoryMappedFiles;

namespace Mirror;

// Presets share the same atomic preview update as the four manual controls.
public sealed record Picture(int Brightness, int Contrast, int Saturation, int Warmth)
{
    internal const string Custom = "自定义";
    internal static readonly Dictionary<string, Picture> Modes = new()
    {
        ["标准"] = new(100, 100, 100, 0),
        ["低蓝光"] = new(98, 100, 100, 48),
        ["柔和护眼"] = new(91, 95, 88, 24),
        ["夜间"] = new(74, 94, 85, 56),
        ["纸质阅读"] = new(95, 102, 15, 24),
        ["鲜艳"] = new(100, 106, 118, 0)
    };
    internal static string[] Names => [.. Modes.Keys, .. App.Settings.Pictures.Keys, Custom];
    internal static string Display(string key) => App.Settings.Pictures.ContainsKey(key) ? key : T(key);
    internal static Picture Read(Preferences p) => new(p.Brightness, p.Contrast, p.Saturation, p.Warmth);
    internal static string NameOf(Preferences p)
    {
        var current = Read(p);
        if (p.SelectedPicture is string key && p.Pictures.GetValueOrDefault(key) == current) return key;
        return p.Pictures.FirstOrDefault(pair => pair.Value == current).Key ?? Modes.FirstOrDefault(pair => pair.Value == current).Key ?? Custom;
    }
    internal static void Apply(Preferences p, string name)
    {
        if (NameOf(p) == Custom) p.CustomPicture = Read(p);
        var next = name == Custom ? p.CustomPicture ?? Read(p) : p.Pictures.GetValueOrDefault(name) ?? Modes[name];
        p.SelectedPicture = name;
        p.Brightness = Math.Clamp(next.Brightness, 50, 150);
        p.Contrast = Math.Clamp(next.Contrast, 50, 150);
        p.Saturation = Math.Clamp(next.Saturation, 0, 200);
        p.Warmth = Math.Clamp(next.Warmth, -100, 100);
    }
}

public sealed partial class Session
{
    MemoryMappedFile? mapping;
    MemoryMappedViewAccessor? live;

    void ConnectLive()
    {
        var key = @"Local\scrcpy-" + Guid.NewGuid().ToString("N");
        // Existing picture and wheel settings occupy the first eight bytes.
        // Request and acknowledgement are separate aligned, single-writer words.
        mapping = MemoryMappedFile.CreateNew(key, 16);
        live = mapping.CreateViewAccessor(0, 16);
        process.StartInfo.Environment["VEYRA_LIVE_ROTATE"] = "1";
        UpdateLive();
        process.StartInfo.Environment["SCRCPY_GUI_LIVE"] = key;
    }

    internal static uint Pack(Preferences p) =>
        (uint)Math.Clamp(p.Brightness, 50, 150) | (uint)Math.Clamp(p.Contrast, 50, 150) << 8 |
        (uint)Math.Clamp(p.Saturation, 0, 200) << 16 | (uint)Math.Clamp(100 + p.Warmth, 0, 200) << 24;
    internal void UpdateLive()
    {
        live?.Write(0, Pack(s));
        live?.Write(4, s.NativeWheel ? 1 : 0);
    }
    void CloseLive()
    {
        live?.Dispose(); live = null;
        mapping?.Dispose(); mapping = null;
    }
}

public partial class Main
{
    DispatcherTimer? saveLive;
    void LiveChanged()
    {
        foreach (var session in sessions.Values) session.UpdateLive();
        if (saveLive == null)
        {
            saveLive = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
            saveLive.Tick += (_, _) => { saveLive.Stop(); Save(); };
        }
        saveLive.Stop();
        saveLive.Start();
    }
    Action? syncPicture;
    internal void SetPicture(string name)
    {
        Picture.Apply(s, name);
        if (page == 1) syncPicture?.Invoke();
        LiveChanged();
    }
    internal void LiveControls()
    {
        if (!engine.Enhanced && !App.Testing)
        {
            var explanation = Txt("当前引擎不支持实时画面调节和智能触控。请在设置中选择 Veyra 自带的投屏引擎目录。",13,"Muted");
            explanation.TextWrapping = TextWrapping.Wrap; Add(explanation.Gap(t:15)); return;
        }
        bool syncing = false;
        var mode = Select(Picture.Names, Picture.NameOf(s), v =>
        {
            if (!syncing) SetPicture(v);
        },Picture.Display);
        mode.DropDownOpened += (_, _) =>
        {
            if (mode.ItemContainerGenerator.ContainerFromIndex(Picture.Names.Length - 1) is ComboBoxItem item)
                item.IsEnabled = s.CustomPicture != null || Picture.NameOf(s) == Picture.Custom;
        };
        Label(mode, "画面模式");
        if (Compact) mode.Width = 148;
        void SyncMode()
        {
            syncing = true;
            mode.SelectedIndex = Array.IndexOf(Picture.Names, Picture.NameOf(s));
            syncing = false;
        }
        var reload = new List<Action>();
        Grid Adjust(string name, Func<int> read, int low, int high, Action<int> write)
        {
            var value = new TextBox
            {
                Height = 30, Width = 49, FontSize = 13, Padding = new Thickness(3,0,5,0),
                TextAlignment = TextAlignment.Right, MaxLength = 5, ToolTip = $"{low} – {high}",
                VerticalAlignment = VerticalAlignment.Center
            };
            Label(value, name);
            InputMethod.SetIsInputMethodEnabled(value, false);
            var slider = new Slider
            {
                Minimum = low, Maximum = high, Value = read(), TickFrequency = 1,
                IsSnapToTickEnabled = true, IsMoveToPointEnabled = true,
                VerticalAlignment = VerticalAlignment.Center
            }.Fg("Green");
            Label(slider, name);
            bool updating = false;
            int original = (int)slider.Value;
            void ShowValue()
            {
                updating = true;
                value.Text = ((int)slider.Value).ToString();
                updating = false;
            }
            void Commit()
            {
                if (int.TryParse(value.Text, out int number))
                    slider.Value = Math.Clamp(number, low, high);
                else slider.Value = original;
                ShowValue();
                original = (int)slider.Value;
            }
            ShowValue();
            value.GotKeyboardFocus += (_, _) =>
            {
                original = (int)slider.Value;
                value.SelectAll();
            };
            value.PreviewMouseLeftButtonDown += (_, e) =>
            {
                if (!value.IsKeyboardFocusWithin) { value.Focus(); e.Handled = true; }
            };
            value.TextChanged += (_, _) =>
            {
                if (updating || !int.TryParse(value.Text, out int n) || n < low || n > high) return;
                updating = true;
                slider.Value = n;
                updating = false;
            };
            value.LostKeyboardFocus += (_, _) => Commit();
            value.PreviewKeyDown += (_, e) =>
            {
                if (e.Key == Key.Escape) { slider.Value = original; ShowValue(); }
                else if (e.Key == Key.Enter) Commit();
                else if (e.Key is Key.Up or Key.Down)
                {
                    slider.Value = Math.Clamp(slider.Value + (e.Key == Key.Up ? 1 : -1), low, high);
                    ShowValue();
                }
                else return;
                value.SelectAll();
                e.Handled = true;
            };
            slider.ValueChanged += (_, _) =>
            {
                if (syncing) return;
                if (!updating) ShowValue();
                write((int)slider.Value);
                if (Picture.NameOf(s) == Picture.Custom) s.CustomPicture = Picture.Read(s);
                SyncMode();
                LiveChanged();
            };
            reload.Add(() => { slider.Value = read(); original = (int)slider.Value; ShowValue(); });
            var unit = Txt(low < 0 ? "" : "%", 12, "Muted");
            unit.Width = 16;
            return Columns((Compact ? 92 : 130, Txt(name)), (0, slider), (-1, H(value, unit.Gap(3)).Gap(10))).WithHeight(46);
        }
        var wheel = Select(["智能触控","原生滚轮"], s.NativeWheel ? "原生滚轮" : "智能触控",
            v => { s.NativeWheel = v == "原生滚轮"; LiveChanged(); });
        if (Compact) wheel.Width = 148;
        Section("画面设置",ProfileRow("画面方案",mode,s.Pictures,()=>Picture.Read(s),()=>s.SelectedPicture ?? Picture.NameOf(s),
            key=>s.SelectedPicture=key,()=>Details(null)));
        Add(Columns((0,Txt("画面设置",17,null,true)),(-1,Btn("恢复默认","refresh",()=>SetPicture("标准"),true).Fg("Green"))).WithHeight(56));
        Add(Group(
            Adjust("亮度", () => s.Brightness, 50, 150, v => s.Brightness = v),
            Adjust("对比度", () => s.Contrast, 50, 150, v => s.Contrast = v),
            Adjust("饱和度", () => s.Saturation, 0, 200, v => s.Saturation = v),
            Adjust("色温", () => s.Warmth, -100, 100, v => s.Warmth = v)));
        syncPicture = () =>
        {
            syncing = true;
            foreach (var refresh in reload) refresh();
            SyncMode();
        };
        Section("鼠标设置",Txt("鼠标设置",17,null,true));
        Add(Group(Row("滚轮模式", wheel)).Gap(t: 10));
    }
}
