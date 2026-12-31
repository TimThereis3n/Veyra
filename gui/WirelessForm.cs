using System.Text.RegularExpressions;

namespace Mirror;

internal sealed class WirelessForm
{
    readonly TextBox address = new() { MaxLength = 255, Height = 36 };
    readonly StackPanel choices = Stack();
    readonly TextBlock status = Txt("正在查找无线设备…", 13, "Muted");
    readonly Button refresh;
    readonly Engine engine;
    string? filled;
    bool busy;
    public FrameworkElement Body { get; }

    public WirelessForm(Engine source)
    {
        engine = source;
        refresh = Btn("刷新", "refresh", async () => await Discover());
        var note = Txt("也可输入手机“无线调试”主页显示的 IP 地址和端口。配对码弹窗中的端口仅用于配对。", 13, "Muted");
        note.TextWrapping = TextWrapping.Wrap;
        status.TextWrapping = TextWrapping.Wrap;
        Label(address, "连接地址");
        var list = new ScrollViewer { Content = choices, MaxHeight = 145, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Body = Stack(Columns((0, status.Gap(r: 8)), (-1, refresh)), list,
            Txt("连接地址", 14, null, true).Gap(t: 16, b: 7), address, note.Gap(t: 9));
        Body.Loaded += async (_,_) => { if (!App.Testing) await Discover(); };
    }

    public string Address
    {
        get
        {
            string text = address.Text.Trim();
            if (!Regex.IsMatch(text, @"^(?:[a-zA-Z0-9][a-zA-Z0-9.\-]*|\[[0-9A-Fa-f:]+\])(?::[0-9]{1,5})?$"))
                throw new Exception("请检查地址和端口");
            int colon = text.LastIndexOf(':');
            if (colon <= text.LastIndexOf(']')) return text + ":5555";
            if (int.Parse(text[(colon+1)..]) is 0 or > 65535) throw new Exception("请检查地址和端口");
            return text;
        }
    }

    internal static string[] Services(string result) => result.Split('\n')
        .Select(line => Regex.Match(line, @"^\s*\S+\s+_adb-tls-connect\._tcp\.?\s+(\S+:\d{1,5})\s*$"))
        .Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToArray();

    internal static string? ConnectError(string text)
    {
        var s = text.Trim().ToLowerInvariant();
        if (s.StartsWith("connected to ") || s.StartsWith("already connected to ")) return null;
        if (s.Contains("authenticat") || s.Contains("unauthorized"))
            return "设备未授权。请先通过 ADB 配对，再使用“无线调试”主页显示的地址连接";
        if (s.Contains("refused") || s.Contains("10061")) return "连接被拒绝，请确认已开启无线调试并核对手机上的端口";
        if (s.Contains("timed out") || s.Contains("10060") || s.Contains("unreachable"))
            return "连接超时，请核对设备地址并检查 Wi-Fi 连接";
        return "无线连接失败，请核对手机地址或从上方选择设备";
    }

    async Task Discover()
    {
        if (busy) return;
        busy = true;
        refresh.IsEnabled = false;
        status.Text = T("正在查找无线设备…");
        try { Populate(Services(await engine.Adb("mdns", "services"))); }
        catch (Exception e) when (e is IOException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            Populate([]);
            status.Text = T("自动发现不可用，请手动输入地址");
        }
        finally { busy = false; refresh.IsEnabled = true; }
    }

    internal void Populate(string[] endpoints)
    {
        choices.Children.Clear();
        status.Text = T(endpoints.Length == 0 ? "未发现设备，可刷新或手动输入" :
            endpoints.Length == 1 ? "发现无线调试地址" : "请选择手机上的连接地址");
        if (address.Text == filled || string.IsNullOrWhiteSpace(address.Text))
        {
            filled = endpoints.Length == 1 ? endpoints[0] : "";
            address.Text = filled;
        }
        foreach (var endpoint in endpoints)
        {
            var pick = Btn(endpoint, "wifi", () => { filled = address.Text = endpoint; address.Focus(); address.SelectAll(); });
            pick.HorizontalContentAlignment = HorizontalAlignment.Left;
            choices.Children.Add(pick.Gap(t: 6));
        }
    }
}
