using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media.Animation;

namespace Mirror;

public sealed partial class Session
{
    bool? normalFold, snappedFold, manualFold;
    bool snapped, fullTitleOpen, idleFold;
    Button? toolbarToggle;
    EdgeHandle? captionEdge, toolEdge;
    readonly DispatcherTimer hoverTimer = new(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(32) };

    bool TitleFolded => fullscreen ? !fullTitleOpen : snapped
        ? snappedFold ?? true : normalFold ?? false;
    bool BarFolded => manualFold ?? false;
    void FoldTitle(bool fold)
    {
        if (fullscreen) fullTitleOpen = !fold;
        else if (snapped) snappedFold = fold;
        else normalFold = fold;
        QueueAlignment();
    }
    internal void ToolbarChanged(bool enabled)
    {
        if (enabled) FoldTools(false);
        else QueueAlignment();
    }
    void FoldTools(bool fold)
    {
        bool enable = !s.Toolbar;
        s.Toolbar = true;
        manualFold = fold;
        idleFold = false;
        last = DateTime.Now;
        if (enable) main.Persist();
        if (enable) main.Redraw();
        QueueAlignment();
    }

    internal static int Angle(string side) => side switch { "左侧" => 180, "顶部" => 270, "底部" => 90, _ => 0 };
    static Viewbox Arrow(int angle)
    {
        var icon = Icon("right", 19);
        icon.RenderTransformOrigin = new(.5, .5);
        icon.RenderTransform = new RotateTransform(angle);
        return icon;
    }
    static DoubleAnimation Tween(double from, double to, int ms) => new(from, to,
        TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? ms : 0))
    { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } };

    // Only animate the visual inside its HWND. Never move or resize the SDL owner.
    internal static void AnimatePanel(Window panel, bool open, bool horizontal)
    {
        var body = (FrameworkElement)panel.Content;
        if (!open && !body.IsHitTestVisible) return;
        body.IsHitTestVisible = open;
        body.RenderTransformOrigin = new(.5, .5);
        var scale = new ScaleTransform();
        var offset = new TranslateTransform();
        var motion = new TransformGroup { Children = { scale, offset } };
        body.RenderTransform = motion;
        double shift = (panel.Tag as string) switch
        {
            "顶部" => 12, "左侧" => 12, "右侧" => -12, "底部" => -12, _ => -8
        };
        offset.BeginAnimation(horizontal ? TranslateTransform.YProperty : TranslateTransform.XProperty,
            Tween(open ? shift : 0, open ? 0 : shift, 160));
        var axis = horizontal ? ScaleTransform.ScaleXProperty : ScaleTransform.ScaleYProperty;
        scale.BeginAnimation(axis, Tween(open ? .65 : 1, open ? 1 : .65, 160));
        var fade = Tween(open ? 0 : body.Opacity, open ? 1 : 0, 160);
        if (!open) fade.Completed += (_, _) =>
        {
            if (body.RenderTransform == motion && panel.IsVisible) panel.Hide();
        };
        body.BeginAnimation(UIElement.OpacityProperty, fade);
    }
    void Present(Window w, int x, int y, int width, int height, bool horizontal)
    {
        if (flights.TryGetValue(w, out var pending))
        {
            if (pending.Opening) return;
            EndFlight(w);
        }
        var edge = w == title ? captionEdge : toolEdge;
        bool opening = !w.IsVisible || !((FrameworkElement)w.Content).IsHitTestVisible;
        if (opening && restoring)
        {
            var body = (FrameworkElement)w.Content;
            body.RenderTransform = Transform.Identity;
            body.IsHitTestVisible = true;
            body.BeginAnimation(UIElement.OpacityProperty,null);
            body.Opacity = 1;
            Stage(w,x,y,width,height);
            return;
        }
        if (opening && edge != null && !edge.Slot.IsEmpty)
        {
            // Keep the actual HWND hidden until the animation reaches its destination.
            Fly(w, edge, true, new Native.Rect { L = x, T = y, R = x + width, B = y + height });
            edge.Slot = Rect.Empty;
            return;
        }
        if (opening) AnimatePanel(w, true, horizontal);
        Stage(w, x, y, width, height);
    }

    [DllImport("user32")] static extern int GetWindowLongW(nint h, int index);
    [DllImport("user32")] static extern int SetWindowLongW(nint h, int index, int value);
    [DllImport("user32")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32")] static extern nint WindowFromPoint(Native.Point p);

    internal sealed class EdgeHandle
    {
        internal Rect Slot = Rect.Empty;
        internal readonly Window Panel;
        readonly Border pill;
        readonly Viewbox icon;
        readonly SolidColorBrush fill = new(Color.FromRgb(38, 181, 158));
        readonly bool horizontal, caption;
        readonly Session session;
        internal bool HasShownButton { get; private set; }
        bool hot;
        Native.Point? start;
        internal readonly string Side;
        internal EdgeHandle(Session owner, bool isCaption, string side)
        {
            session = owner;
            caption = isCaption;
            Side = side;
            horizontal = side is "顶部" or "底部";
            icon = Arrow(caption ? 90 : Angle(side));
            icon.Opacity = 0;
            System.Windows.Documents.TextElement.SetForeground(icon, Brushes.White);
            var name = caption ? "展开标题栏" : "展开工具栏";
            pill = new Border
            {
                Width = horizontal ? 40 : 3, Height = horizontal ? 3 : 40,
                CornerRadius = new(1.5), Background = fill, Child = icon,
                Cursor = Cursors.Hand, ToolTip = T(name),
                HorizontalAlignment = horizontal ? HorizontalAlignment.Center : side == "左侧" ? HorizontalAlignment.Left : HorizontalAlignment.Right,
                VerticalAlignment = !horizontal ? VerticalAlignment.Center : side == "顶部" ? VerticalAlignment.Top : VerticalAlignment.Bottom
            };
            // A fixed oversized radius makes WPF taper the ends into an ellipse.
            pill.SizeChanged += (_, e) => pill.CornerRadius =
                new(Math.Min(e.NewSize.Width, e.NewSize.Height) / 2);
            var host = new Grid { Margin = new Thickness(2), Children = { pill } };
            Panel = owner.PanelWindow(name, host, horizontal ? 48 : 32, horizontal ? 32 : 48);
            Panel.SourceInitialized += (_, _) => ClickThrough(true);
            pill.MouseLeftButtonDown += (_, e) =>
            {
                if (!hot || !Native.GetCursorPos(out var pt)) return;
                e.Handled = true;
                if (pill.CaptureMouse()) start = pt;
            };
            pill.LostMouseCapture += (_, _) => start = null;
            pill.MouseMove += (_, _) =>
            {
                if (start is not { } p || !Native.GetCursorPos(out var pt)) return;
                if (Math.Abs(pt.X - p.X) + Math.Abs(pt.Y - p.Y) < 6) return;
                pill.ReleaseMouseCapture();
                owner.Drag();
            };
            pill.MouseLeftButtonUp += (_, e) =>
            {
                if (start == null) return;
                e.Handled = true;
                pill.ReleaseMouseCapture();
                if (caption) owner.FoldTitle(false); else owner.FoldTools(false);
            };
        }
        void ClickThrough(bool pass)
        {
            var h = new WindowInteropHelper(Panel).Handle;
            int style = GetWindowLongW(h, -20);
            SetWindowLongW(h, -20, pass ? style | 0x20 : style & ~0x20);
        }
        internal void PointTo(int angle)
        {
            if (icon.RenderTransform is RotateTransform turn && turn.Angle != angle)
                icon.RenderTransform = new RotateTransform(angle);
        }
        internal void SetHot(bool value)
        {
            if (hot == value) return;
            hot = value;
            HasShownButton |= value;
            if (new WindowInteropHelper(Panel).Handle != 0) ClickThrough(!hot);
            pill.BeginAnimation(FrameworkElement.WidthProperty, Tween(pill.Width, hot ? 28 : horizontal ? 40 : 3, 135));
            pill.BeginAnimation(FrameworkElement.HeightProperty, Tween(pill.Height, hot ? 28 : horizontal ? 3 : 40, 135));
            icon.BeginAnimation(UIElement.OpacityProperty, Tween(icon.Opacity, hot ? 1 : 0, 135));
            fill.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(hot ? Color.FromRgb(8,121,101) : Color.FromRgb(38,181,158),
                TimeSpan.FromMilliseconds(SystemParameters.ClientAreaAnimation ? 135 : 0)));
        }
        Native.Point? holdAt;
        internal void ResetLine()
        {
            if (Native.GetCursorPos(out var p)) holdAt=p;
            hot=false;
            if (new WindowInteropHelper(Panel).Handle!=0) ClickThrough(true);
            pill.BeginAnimation(FrameworkElement.WidthProperty,null);
            pill.BeginAnimation(FrameworkElement.HeightProperty,null);
            icon.BeginAnimation(UIElement.OpacityProperty,null);
            fill.BeginAnimation(SolidColorBrush.ColorProperty,null);
            pill.CornerRadius=new(1.5);
        }
        internal void Poll(Native.Point pt, bool down)
        {
            if (!Panel.IsVisible || start.HasValue) return;
            var source=caption ? session.title : session.bar;
            if (source!=null && session.flights.ContainsKey(source)) { holdAt=pt; return; }
            if (holdAt is { } p && p.X==pt.X && p.Y==pt.Y) return;
            holdAt=null;
            var handle = new WindowInteropHelper(Panel).Handle;
            if (!Native.GetWindowRect(handle, out var r)) return;
            bool inside = pt.X >= r.L && pt.X < r.R && pt.Y >= r.T && pt.Y < r.B;
            bool near = inside && (hot || Side switch
            {
                "顶部" => pt.Y - r.T < (r.B-r.T)/2,
                "底部" => r.B - pt.Y <= (r.B-r.T)/2,
                "左侧" => pt.X - r.L < (r.R-r.L)/2,
                _ => r.R - pt.X <= (r.R-r.L)/2
            });
            var target = near ? WindowFromPoint(pt) : 0;
            SetHot(!down && near && (target == handle || target == session.hwnd));
            double opacity = session.fullscreen && !hot ? 0 : 1;
            if (Panel.Opacity != opacity) Panel.Opacity = opacity;
        }
        internal void Hide()
        {
            if (!Panel.IsVisible) return;
            Panel.Hide();
            ResetLine();
        }
    }

    void PollEdges(object? sender, EventArgs e)
    {
        if (disposed || nativeMove || !Native.GetCursorPos(out var p)) return;
        bool down = GetAsyncKeyState(1) < 0 || GetAsyncKeyState(2) < 0;
        captionEdge?.Poll(p, down);
        toolEdge?.Poll(p, down);
    }
    void ClearEdges()
    {
        EndFlights();
        hoverTimer.Stop();
        hoverTimer.Tick -= PollEdges;
        captionEdge?.Panel.Close(); toolEdge?.Panel.Close();
        captionEdge = toolEdge = null;
        toolbarToggle = zoomButton = null;
    }
    internal static (int x,int y,int w,int h) EdgeRect(Native.Rect r, string side, double scale, int split)
    {
        bool across = side is "顶部" or "底部";
        int D(int v) => (int)Math.Round(v * scale);
        int w = D(across ? 48 : 32), h = D(across ? 32 : 48);
        int x = side == "左侧" ? r.L : side == "右侧" ? r.R-w : (r.L+r.R-w)/2 + split * D(29);
        int y = side == "顶部" ? r.T : side == "底部" ? r.B-h : (r.T+r.B-h)/2;
        return (x,y,w,h);
    }
    void ShowEdge(ref EdgeHandle? edge, bool caption, string side, Native.Rect r, double scale, int split, int? openAngle = null)
    {
        // A hidden layered HWND can present its last composited (round) frame
        // before WPF repaints the line. Keep the slot for opening, but never
        // reuse that surface for a subsequent collapse.
        if (edge != null && (edge.Side != side || (!edge.Panel.IsVisible && edge.HasShownButton)))
        {
            edge.Panel.Close();
            edge = null;
        }
        edge ??= new EdgeHandle(this, caption, side);
        if (openAngle is int angle) edge.PointTo(angle);
        var t = EdgeRect(r, side, scale, split);
        // Fly needs the target geometry, not a visible window. Keep the line
        // hidden through both the real panel and the animation layer.
        edge.Slot = new Rect(t.x, t.y, t.w, t.h);
        var source = caption ? title : bar;
        if (source != null)
        {
            if (flights.TryGetValue(source,out var flight) && flight.Opening) EndFlight(source);
            if (source.IsVisible) Fly(source,edge,false);
            if (flights.ContainsKey(source)) return;
        }
        if (!edge.Panel.IsVisible) { edge.ResetLine(); edge.Panel.Opacity = fullscreen ? 0 : 1; }
        Stage(edge.Panel, t.x, t.y, t.w, t.h);
        if (!hoverTimer.IsEnabled)
        {
            hoverTimer.Tick += PollEdges;
            hoverTimer.Start();
        }
    }
}
