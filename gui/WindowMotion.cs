using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace Mirror;

internal static class WindowMotion
{
    internal delegate void EventCallback(nint hook, uint kind, nint window, int obj, int child, uint thread, uint time);
    [DllImport("user32", SetLastError = true)]
    internal static extern nint SetWinEventHook(uint first, uint last, nint module, EventCallback fn, uint pid, uint thread, uint flags);
    [DllImport("user32")] internal static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32")] internal static extern bool IsWindowArranged(nint hwnd);
    [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(nint window, out uint pid);
    [DllImport("user32")] static extern nint BeginDeferWindowPos(int count);
    [DllImport("user32")] static extern nint DeferWindowPos(nint batch, nint hwnd, nint after, int x, int y, int width, int height, uint flags);
    [DllImport("user32")] static extern bool EndDeferWindowPos(nint batch);

    internal readonly record struct Target(nint Handle, int X, int Y, int W, int H)
    {
        public Target Shift(int dx, int dy) => this with { X = X + dx, Y = Y + dy };
        public bool Matches() => Native.GetWindowRect(Handle, out var r) &&
            r.L == X && r.T == Y && r.R - X == W && r.B - Y == H;
    }

    // All members are desktop-level HWNDs. Keep activation, size during drag, and z-order intact.
    internal static bool Commit(ReadOnlySpan<Target> group, bool moveOnly)
    {
        if (group.IsEmpty) return true;
        uint flags = 0x214u | (moveOnly ? 1u : 0u);
        var batch = BeginDeferWindowPos(group.Length);
        foreach (var t in group)
        {
            if (batch == 0) break;
            batch = DeferWindowPos(batch, t.Handle, 0, t.X, t.Y, t.W, t.H, flags);
        }
        if (batch != 0 && EndDeferWindowPos(batch)) return true;
        bool ok = true;
        foreach (var t in group) ok &= Native.SetWindowPos(t.Handle, 0, t.X, t.Y, t.W, t.H, flags);
        return ok;
    }
}

public sealed partial class Session
{
    readonly List<WindowMotion.Target> placements = new(4);
    WindowMotion.EventCallback? callback;
    nint locationHook, moveHook, minimizeHook;
    bool minimized, restoring;
    long restoreStarted;
    void Minimize()
    {
        if (hwnd==0 || stopping || Native.IsIconic(hwnd)) return;
        if (Native.ShowWindowAsync(hwnd,6))
        {
            minimized=true; restoreStarted=0;
            HidePanels();
        }
    }
    void HidePanels()
    {
        EndFlights();
        rotationNote?.Hide();
        outline?.Hide(); title?.Hide(); bar?.Hide(); overlay?.Hide(); captionEdge?.Hide(); toolEdge?.Hide();
    }
    bool WaitForRestore(nint h, Native.Rect bounds)
    {
        if (!minimized) return false;
        long now = Environment.TickCount64;
        if (restoreStarted == 0) restoreStarted = now;
        var elapsed = now - restoreStarted;
        // Do not add a presentation delay after SDL has repainted.
        if (elapsed < 500 && (bounds.R <= bounds.L || bounds.B <= bounds.T ||
            GetPropW(h,"Veyra.AwaitingRestore") != 0 || Native.IsIconic(h)))
        {
            tick.Interval = TimeSpan.FromMilliseconds(16);
            return true;
        }
        tick.Interval = TimeSpan.FromMilliseconds(locationHook == 0 ? 40 : 300);
        minimized = false;
        restoring = true;
        last = DateTime.Now;
        return false;
    }
    bool nativeMove, queued, disposed, following;
    DateTime nextWarning;
    int nativeOffsetX, nativeOffsetY;
    bool hasOffset;
    void Watch()
    {
        callback ??= WindowEvent;
        uint pid = (uint)process.Id;
        if (locationHook == 0) locationHook = WindowMotion.SetWinEventHook(0x800B, 0x800B, 0, callback, pid, 0, 0);
        if (minimizeHook == 0) minimizeHook = WindowMotion.SetWinEventHook(0x16,0x17,0,callback,pid,0,0);
        if (moveHook == 0) moveHook = WindowMotion.SetWinEventHook(0xA, 0xB, 0, callback, pid, 0, 0);
        tick.Interval = TimeSpan.FromMilliseconds(locationHook == 0 ? 40 : 300);
    }
    // Out-of-context hooks run on the registering UI thread. Never reposition from the callback.
    void WindowEvent(nint hook, uint kind, nint h, int obj, int child, uint thread, uint time)
    {
        if (disposed || h != hwnd || h == 0 || obj != 0 || child != 0) return;
        if (kind == 0x16)
        {
            minimized = true;
            restoreStarted = 0;
        }
        if (kind == 0x17 && minimized) { restoreStarted = 0; }
        if (kind == 0xA)
        {
            nativeMove = true;
            hasOffset = false;
            if (bar?.IsVisible == true && Native.GetWindowRect(hwnd, out var screenRect) &&
                Native.GetWindowRect(new WindowInteropHelper(bar).Handle, out var barRect))
            {
                nativeOffsetX = barRect.L - screenRect.L;
                nativeOffsetY = barRect.T - screenRect.T;
                hasOffset = true;
            }
        }
        if (kind == 0xB) { nativeMove = false; last = DateTime.Now; }
        QueueAlignment();
    }
    void QueueAlignment()
    {
        if (disposed || queued) return;
        queued = true;
        main.Dispatcher.InvokeAsync(() => { queued = false; Follow(); }, nativeMove ? DispatcherPriority.Send : DispatcherPriority.Input);
    }
    void EndTracking()
    {
        disposed = true;
        tick.Stop();
        if (locationHook != 0) WindowMotion.UnhookWinEvent(locationHook);
        if (moveHook != 0) WindowMotion.UnhookWinEvent(moveHook);
        if (minimizeHook != 0) WindowMotion.UnhookWinEvent(minimizeHook);
        locationHook = moveHook = minimizeHook = 0;
    }
    void ResetPanels()
    {
        detaching = true;
        try
        {
            ClearEdges();
            rotationNote?.Close(); rotationNote=null;
            outline?.Close(); outline=null;
            title?.Close(); bar?.Close(); overlay?.Close();
        }
        finally
        {
            title = bar = overlay = null; name = null; tools.Clear();
            detaching = false;
        }
    }
    void Stage(Window w, int x, int y, int width, int height)
    {
        var interop = new WindowInteropHelper(w);
        if (!w.IsVisible)
        {
            var handle = interop.EnsureHandle();
            Native.SetWindowPos(handle, 0, x, y, width, height, 0x214);
            w.Show();
        }
        var target = new WindowMotion.Target(interop.Handle, x, y, width, height);
        if (!target.Matches()) placements.Add(target);
    }
    internal static nint CaptionPoint(Native.Point p) => (p.X & 0xffff) | (p.Y << 16);

    void Drag()
    {
        if (disposed || stopping || nativeMove || fullscreen || hwnd == 0 ||
            WindowMotion.GetWindowThreadProcessId(hwnd, out var owner) == 0 || owner != (uint)process.Id ||
            !Native.GetCursorPos(out var p)) return;

        // Start the system move loop on the SDL window, never on its WPF satellites.
        last = DateTime.Now;
        Native.SetForegroundWindow(hwnd);
        Native.PostMessage(hwnd, 0x00A1, 2, CaptionPoint(p)); // WM_NCLBUTTONDOWN, HTCAPTION
    }
}
