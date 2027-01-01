using System.Windows.Interop;
using System.Windows.Media.Animation;

namespace Mirror;

public sealed partial class Session
{
    sealed record Flight(Window Layer, bool Opening);
    readonly Dictionary<Window,Flight> flights = new();

    void EndFlight(Window panel)
    {
        if (!flights.Remove(panel, out var flight)) return;
        panel.Opacity = 1;
        flight.Layer.Close();
    }
    void EndFlights()
    {
        foreach (var panel in flights.Keys.ToArray()) EndFlight(panel);
    }

    internal static Rect LineBounds(string side, Rect slot, double dpi)
    {
        var x = slot.X + slot.Width / 2;
        var y = slot.Y + slot.Height / 2;
        return side switch
        {
            "顶部" => new Rect(x-20*dpi, slot.Top+2*dpi, 40*dpi, 3*dpi),
            "底部" => new Rect(x-20*dpi, slot.Bottom-5*dpi, 40*dpi, 3*dpi),
            "左侧" => new Rect(slot.Left+2*dpi, y-20*dpi, 3*dpi, 40*dpi),
            _ => new Rect(slot.Right-5*dpi, y-20*dpi, 3*dpi, 40*dpi)
        };
    }

    // Render only the panel, never capture the desktop or the phone content.
    void Fly(Window panel, EdgeHandle edge, bool open, Native.Rect? destination = null)
    {
        if (flights.TryGetValue(panel, out var current) && current.Opening == open) return;
        var body = (FrameworkElement)panel.Content;
        EndFlight(panel);
        var handle = new WindowInteropHelper(panel).EnsureHandle();
        Native.Rect r = default;
        if (open)
        {
            r = destination ?? throw new ArgumentNullException(nameof(destination));
            if (panel.IsVisible) panel.Hide();
            Native.SetWindowPos(handle, 0, r.L, r.T, r.R-r.L, r.B-r.T, 0x214);
        }
        else if (!Native.GetWindowRect(handle, out r)) { panel.Hide(); return; }

        void RevealPanel()
        {
            if (disposed || stopping || (!App.Testing && process.HasExited)) return;
            panel.Show();
            Native.SetWindowPos(handle, 0, r.L, r.T, r.R-r.L, r.B-r.T, 0x214);
            if (!App.Testing) QueueAlignment();
        }
        if (edge.Slot.IsEmpty || r.R <= r.L || r.B <= r.T || !SystemParameters.ClientAreaAnimation || nativeMove)
        {
            if (open) RevealPanel(); else panel.Hide();
            return;
        }
        body.BeginAnimation(UIElement.OpacityProperty, null);
        body.RenderTransform = Transform.Identity;
        body.IsHitTestVisible = true;
        double dpi = Math.Max(1, Native.GetDpiForWindow(handle)/96d);
        if (open)
        {
            var size = new Size((r.R-r.L)/dpi, (r.B-r.T)/dpi);
            body.Measure(size);
            body.Arrange(new Rect(size));
        }
        else panel.UpdateLayout();
        var rect = new Rect(r.L, r.T, r.R-r.L, r.B-r.T);
        var line = LineBounds(edge.Side, edge.Slot, dpi);
        var bounds = Rect.Union(rect, line);
        int left = (int)Math.Floor(bounds.Left)-4, top = (int)Math.Floor(bounds.Top)-4;
        int w = (int)Math.Ceiling(bounds.Width)+10, h = (int)Math.Ceiling(bounds.Height)+10;
        var bitmap = new RenderTargetBitmap(r.R-r.L, r.B-r.T, 96*dpi, 96*dpi, PixelFormats.Pbgra32);
        bitmap.Render(body);
        bitmap.Freeze();
        var scale = new ScaleTransform();
        var move = new TranslateTransform();
        var image = new Image
        {
            Source = bitmap, Stretch = Stretch.Fill, Width = rect.Width/dpi, Height = rect.Height/dpi,
            RenderTransform = new TransformGroup { Children = { scale, move } }
        };
        var canvas = new Canvas { Children = { image }, IsHitTestVisible = false };
        var layer = PanelWindow(panel.Title, canvas, w/dpi, h/dpi);
        var id = new WindowInteropHelper(layer).EnsureHandle();
        SetWindowLongW(id, -20, GetWindowLongW(id, -20) | 0x08000020);
        Native.SetWindowPos(id, 0, left, top, w, h, 0x214);
        var flight = new Flight(layer, open);
        flights.Add(panel, flight);
        int duration = open ? 260 : 220;
        DoubleAnimation Travel(double small, double large) => new(open ? small : large, open ? large : small,
            TimeSpan.FromMilliseconds(duration))
        {
            EasingFunction = open ? new BackEase { Amplitude = .35, EasingMode = EasingMode.EaseOut }
                                  : new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        bool Active() => flights.GetValueOrDefault(panel) == flight;
        // WPF can present the base values for a frame before the animation clock starts.
        double sx = line.Width/rect.Width, sy = line.Height/rect.Height;
        double x0 = (line.X-left)/dpi, y0 = (line.Y-top)/dpi;
        double x1 = (rect.X-left)/dpi, y1 = (rect.Y-top)/dpi;
        scale.ScaleX = open ? sx : 1;
        scale.ScaleY = open ? sy : 1;
        move.X = open ? x0 : x1;
        move.Y = open ? y0 : y1;
        image.Opacity = open ? 0 : 1;

        void Begin(object? sender, EventArgs args)
        {
            layer.ContentRendered -= Begin;
            if (!Active()) return;
            // Keep the real window until the matching first frame has rendered.
            if (!open) panel.Hide();
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, Travel(sx,1));
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, Travel(sy,1));
            move.BeginAnimation(TranslateTransform.XProperty, Travel(x0,x1));
            move.BeginAnimation(TranslateTransform.YProperty, Travel(y0,y1));
            var fade = Travel(0,1);
            fade.EasingFunction = new CubicEase { EasingMode = open ? EasingMode.EaseOut : EasingMode.EaseIn };
            fade.Completed += (_,_) =>
            {
                if (!Active()) return;
                if (!open)
                {
                    EndFlight(panel);
                    // Resolve the latest fold, dock and minimize state before showing the line.
                    if (!App.Testing) QueueAlignment();
                    return;
                }
                // Leave the final frame in place until the real panel has repainted.
                RevealPanel();
                var retire = Tween(1, 0, 65);
                retire.Completed += (_,_) => { if (Active()) EndFlight(panel); };
                image.BeginAnimation(UIElement.OpacityProperty, retire);
            };
            image.BeginAnimation(UIElement.OpacityProperty, fade);
        }
        layer.ContentRendered += Begin;
        layer.Show();
    }
}
