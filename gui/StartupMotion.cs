using System.Windows.Media.Animation;
using System.Xml.Linq;
using Shape = System.Windows.Shapes.Path;

namespace Mirror;

internal sealed class StartupMotion : Window
{
    readonly Canvas logo = new() { Width = 345, Height = 84, RenderTransformOrigin = new(.5, .5) };
    readonly Canvas word = new() { Width = 410, Height = 132 };
    readonly List<Shape> wings = [];
    readonly RectangleGeometry reveal = new();

    internal StartupMotion()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ShowInTaskbar = false;
        ShowActivated = false;
        IsHitTestVisible = false;
        Width = 440;
        Height = 188;
        Content = logo;
        logo.Effect = new System.Windows.Media.Effects.DropShadowEffect
            { BlurRadius = 18, ShadowDepth = 3, Opacity = .35 };
        // Both themes use the original brand paths, including the outlined lettering.
        var theme = App.Dark ? "dark" : "light";
        using var stream = typeof(StartupMotion).Assembly.GetManifestResourceStream(
            $"veyra-horizontal-{theme}.svg")!;
        var svg = XDocument.Load(stream);
        var outlines = new Canvas();
        word.Children.Add(outlines);
        foreach (var path in svg.Descendants().Where(n => n.Name.LocalName == "path"))
        {
            var shape = new Shape {
                Data = Geometry.Parse(path.Attribute("d")!.Value),
                Fill = (Brush)new BrushConverter().ConvertFromString(path.Attribute("fill")!.Value)!
            };
            if (string.IsNullOrEmpty((string?)path.Attribute("class")))
            {
                // Place all outlines behind the fill, leaving the letterforms intact.
                outlines.Children.Add(new Shape {
                    Data = shape.Data, Stroke = App.Dark ? Brushes.Black : Brushes.White,
                    StrokeThickness = 2 * 1.5 / .55, StrokeLineJoin = PenLineJoin.Round
                });
                word.Children.Add(shape);
            }
            else { wings.Add(shape); logo.Children.Add(shape); }
        }
        word.Clip = reveal;
        logo.Children.Add(word);
        Draw(0);
    }

    internal void Draw(double ms)
    {
        double Phase(double start, double length) => Math.Clamp((ms - start) / length, 0, 1);
        double Out(double start, double length) => 1 - Math.Pow(1 - Phase(start, length), 3);
        double left = Out(120, 360), right = Out(240, 380), text = Out(360, 350);
        double exit = Phase(810, 240);
        exit *= exit * (3 - 2 * exit);
        logo.Opacity = 1 - exit;
        logo.RenderTransform = new TransformGroup { Children = {
            new ScaleTransform(1 - .09 * exit, 1 - .09 * exit), new TranslateTransform(124 * (1 - text), 0)
        }};
        void Wing(int i, double opacity, double size, double angle, double y = 0)
        {
            var matrix = Matrix.Identity;
            matrix.Translate(0, y);
            matrix.ScaleAt(size, size, 185, 225);
            matrix.RotateAt(angle, 185, 225);
            matrix.Scale(.24, .24);
            wings[i].RenderTransform = new MatrixTransform(matrix);
            wings[i].Opacity = opacity;
        }
        Wing(0, left, .65 + .35 * left, -48 * (1 - left));
        Wing(1, right, right, 0);
        Wing(2, right, 1, 54 * (1 - right), 70 * (1 - right));
        word.RenderTransform = new MatrixTransform(.55, 0, 0, .55, 119 - 20 * (1 - text), 6);
        word.Opacity = text;
        reveal.Rect = new Rect(-4, -4, 418 * text, 140);
    }

    internal void Play(Window main)
    {
        var clock = new Stopwatch();
        bool shown = false;
        var fallback = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1350) };
        void Render(object? sender, EventArgs args)
        {
            double ms = clock.Elapsed.TotalMilliseconds;
            Draw(ms);
            if (ms >= 900 && !shown)
            {
                shown = true;
                main.Opacity = 0;
                main.Show();
                main.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)) {
                    EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                    FillBehavior = FillBehavior.Stop
                });
                main.Opacity = 1;
            }
            if (ms >= 1050) Close();
        }
        Closed += (_, _) =>
        {
            fallback.Stop();
            CompositionTarget.Rendering -= Render;
        };
        // Continue startup if the desktop compositor is suspended.
        fallback.Tick += (_, _) =>
        {
            if (!shown) main.Show();
            Close();
        };
        Show();
        clock.Start();
        fallback.Start();
        CompositionTarget.Rendering += Render;
    }
}
