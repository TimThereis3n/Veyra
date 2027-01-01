global using static Mirror.UI;
global using System.Windows.Media.Imaging;
global using System.Windows.Input;
using System.Reflection;
using Microsoft.Win32;
using System.Windows.Automation;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Shell;
namespace Mirror;

public partial class App : Application
{
    public static string Version { get; } = typeof(App).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];
    public static bool Testing;
    public static Preferences Settings = null!;
    public static bool Dark;
    public static void Theme()
    {
        Dark = Settings.Theme == "深色" || Settings.Theme == "跟随系统" &&
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1) is 0;
        var keys = "Bg Side Paper Text Muted Line Edge Green On Sel Cover Hover Error Press".Split();
        var colors = (Dark ? "191c20 16191d 22262b f0f4f6 b1bdc6 343a41 47505a 4bdbb9 072820 163d38 123e39 39474b ff8888 72e4c8" :
                        "f6f8fa edf1f4 ffffff 171f29 546271 dce2e7 ccd4da 087965 ffffff d2eee7 d8f5ed e0ebe9 b62d35 066655").Split();
        for (int j = 0; j < keys.Length; j++) Current.Resources[keys[j]] = new SolidColorBrush(ColorOf(colors[j]));
        Current.Resources["Banner"] = new LinearGradientBrush
        {
            StartPoint = new(0, 0),
            EndPoint = new(1, .2),
            GradientStops = { new(Brush("Paper").Color, .35), new(Brush("Cover").Color, 1) }
        };
    }
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Testing = e.Args.Contains("--check") || e.Args.Contains("--preview");
        if (!Testing && !FirstInstance()) { Shutdown(); return; }
        Settings = Testing ? new() : Preferences.Load();
        ApplyLanguage(); Theme();
        if (e.Args.Contains("--check"))
        {
            try { Checks.Run(); Shutdown(0); }
            catch (Exception ex) { File.WriteAllText("failed.txt", ex.ToString()); Shutdown(1); }
            return;
        }
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow = new Main();
        SystemEvents.UserPreferenceChanged += Changed;
        if (SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast)
            new StartupMotion().Play(MainWindow);
        else MainWindow.Show();
    }
    void Changed(object sender, UserPreferenceChangedEventArgs args)
    {
        Dispatcher.InvokeAsync(() =>
        {
            if (MainWindow is not Main main) return;
            if (Settings.Theme == "跟随系统") { Theme(); main.ThemeIcon(); Native.Caption(main); }
            if (RefreshSystemLanguage()) main.RefreshLabels();
        });
    }
    protected override void OnExit(ExitEventArgs e) { listener?.Unregister(null); activation?.Dispose(); SystemEvents.UserPreferenceChanged -= Changed; base.OnExit(e); }
}

public static class UI
{
    static Dictionary<string, string> Paths = JsonSerializer.Deserialize<Dictionary<string, string>>(
        Application.GetResourceStream(new Uri("icons.json", UriKind.Relative)).Stream)!;
    public static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString("#" + hex);
    public static SolidColorBrush Brush(string key) => (SolidColorBrush)Application.Current.Resources[key];
    public static T Ref<T>(this T obj, DependencyProperty property, string key) where T : FrameworkElement
    {
        obj.SetResourceReference(property, key); return obj;
    }
    public static T Bg<T>(this T c, string key) where T : Control => c.Ref(Control.BackgroundProperty, key);
    public static T Fg<T>(this T c, string key) where T : Control => c.Ref(Control.ForegroundProperty, key);
    public static T Gap<T>(this T c, double l = 0, double t = 0, double r = 0, double b = 0) where T : FrameworkElement
    {
        c.Margin = new(l, t, r, b); return c;
    }
    public static TextBlock Txt(string text, double size = 14, string? color = null, bool bold = false)
    {
        var t = new TextBlock
        {
            Text = T(text),
            FontSize = size,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        if (color != null) t.Ref(TextBlock.ForegroundProperty, color);
        return t;
    }
    public static Viewbox Icon(string id, double size = 18, bool filled = false)
    {
        var p = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse(Paths[id]),
            StrokeThickness = id == "more" ? 3 : 1.65,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round
        };
        var bind = new Binding { Path = new PropertyPath(System.Windows.Documents.TextElement.ForegroundProperty), RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(Viewbox), 1) };
        if (id == "github") p.RenderTransform = new ScaleTransform(1.5,1.5);
        else p.SetBinding(System.Windows.Shapes.Shape.StrokeProperty, bind);
        if (filled || id == "play") p.SetBinding(System.Windows.Shapes.Shape.FillProperty, bind);
        return new Viewbox { Width = size, Height = size, Child = new Canvas { Width = 24, Height = 24, Children = { p } } };
    }
    public static StackPanel Stack(params UIElement[] content)
    {
        var s = new StackPanel(); foreach (var child in content) s.Children.Add(child); return s;
    }
    public static StackPanel H(params UIElement[] content)
    {
        var s = Stack(content); s.Orientation = Orientation.Horizontal; s.VerticalAlignment = VerticalAlignment.Center; return s;
    }
    public static Grid Columns(params (double width, UIElement el)[] items)
    {
        var g = new Grid();
        foreach (var (width, el) in items)
        {
            Grid.SetColumn(el, g.ColumnDefinitions.Count);
            g.ColumnDefinitions.Add(new() { Width = width < 0 ? GridLength.Auto : width == 0 ? new(1, GridUnitType.Star) : new(width) });
            g.Children.Add(el);
        }
        return g;
    }
    public static Border Box(UIElement? child, string color = "Paper", double radius = 10, double edge = 1) =>
        new Border { CornerRadius = new(radius), BorderThickness = new(edge), Child = child }
        .Ref(Border.BackgroundProperty, color).Ref(Border.BorderBrushProperty, "Line");
    public static Border Rule() => Box(null, "Line", 0, 0).WithHeight(1);
    public static T WithHeight<T>(this T e, double h) where T : FrameworkElement { e.Height = h; return e; }
    public static void Label(DependencyObject control, string title) => AutomationProperties.SetName(control, T(title));
    public static Button Btn(string title, string? icon, Action action, bool flat = false, string? tip = null)
    {
        var b = new Button { Content = icon == null ? Txt(title) : title == "" ? Icon(icon) : H(Icon(icon, 17).Gap(r: 8), Txt(title)) };
        if (flat) { b.Background = Brushes.Transparent; b.BorderThickness = new(0); }
        if (tip != null) b.ToolTip = T(tip);
        Label(b, tip ?? title);
        b.Click += (_, _) => action();
        return b;
    }
    public static Button Primary(Button b)
    {
        b.Tag = "Primary"; b.Bg("Green").Fg("On"); b.BorderThickness = new(0); b.FontWeight = FontWeights.SemiBold; return b;
    }
    public static ComboBox Select(IEnumerable<string> values, string value, Action<string> change, Func<string, string>? display = null)
    {
        var keys = values.ToArray();
        var c = new ComboBox { ItemsSource = keys.Select(display ?? T).ToArray(), SelectedIndex = Array.IndexOf(keys, value) };
        c.SelectionChanged += (_, _) => { if (c.SelectedIndex >= 0) change(keys[c.SelectedIndex]); };
        return c;
    }
    public static CheckBox Switch(bool value, Action<bool> change)
    {
        var c = new CheckBox { IsChecked = value, VerticalAlignment = VerticalAlignment.Center };
        c.Click += (_, _) => change(c.IsChecked == true); return c;
    }
    public static Grid Pair(string title, Control control)
    {
        Label(control, title);
        return Columns((0, Txt(title)), (-1, control));
    }
    public static Grid Row(string title, Control control) => Pair(title, control).WithHeight(62);
    public static Border Group(params UIElement[] rows)
    {
        var s = Stack();
        foreach (var row in rows) { if (s.Children.Count > 0) s.Children.Add(Rule()); s.Children.Add(row); }
        return Box(s.Gap(20, 0, 20));
    }
    public static void Chrome(Window w)
    {
        w.Style = (Style)Application.Current.Resources["Base"];
        w.Icon = BitmapFrame.Create(new Uri("pack://application:,,,/Veyra.ico"));
        WindowChrome.SetWindowChrome(w, new WindowChrome
        {
            CaptionHeight = 42,
            ResizeBorderThickness = new(5),
            GlassFrameThickness = new(0),
            UseAeroCaptionButtons = false
        });
    }
    public static void Copy(string text)
    {
        try { Clipboard.SetDataObject(text, true); } catch (Exception) { Confirm(Application.Current.MainWindow, "剪贴板不可用", "Veyra", false); }
    }
}
