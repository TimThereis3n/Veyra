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
        var note = Txt("开发者选项 → 无线调试 → IP 地址和端口", 13, "Muted");
        note.TextWrapping = TextWrapping.Wrap;
        status.TextWrapping = TextWrapping.Wrap;
        Label(address, "连接地址");
        var hint = Txt("192.168.1.100:37123", 14, "Muted").Gap(11);
        hint.IsHitTestVisible = false;
        hint.Opacity = .8;
        System.Windows.Automation.AutomationProperties.SetHelpText(address, note.Text + "  " + hint.Text);
        address.TextChanged += (_, _) => hint.Visibility =
            address.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        var field = new Grid { Children = { address, hint } };
        var list = new ScrollViewer { Content = choices, MaxHeight = 145, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        Body = Stack(Columns((0, status.Gap(r: 8)), (-1, refresh)), list,
            Txt("连接地址", 14, "Text", true).Gap(t: 16, b: 7), field, note.Gap(t: 9));
        Body.Loaded += async (_,_) => { if (!App.Testing) await Discover(); };
    }

    public string Address
    {
        get
        {
            string text = address.Text.Trim();
            if (!Regex.IsMatch(text, @"^(?:[a-zA-Z0-9][a-zA-Z0-9.\-]*|\[[0-9A-Fa-f:]+\])(?::[0-9]{1,5})?$"))
                throw new Exception("地址格式有误。请检查 IP 地址和端口。");
            int colon = text.LastIndexOf(':');
            if (colon <= text.LastIndexOf(']')) return text + ":5555";
            if (int.Parse(text[(colon+1)..]) is 0 or > 65535) throw new Exception("地址格式有误。请检查 IP 地址和端口。");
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
            return "授权失败。请先通过 ADB 配对，再使用“无线调试”页面的地址连接。";
        if (s.Contains("refused") || s.Contains("10061")) return "连接被拒绝。请确认无线调试已开启，并核对连接端口。配对端口不能用于连接。";
        if (s.Contains("timed out") || s.Contains("10060") || s.Contains("unreachable"))
            return "连接超时。请检查设备地址和 Wi-Fi 连接。";
        return "连接失败。请检查配对状态，并核对“无线调试”页面的 IP 地址和端口。";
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
        status.Text = T(endpoints.Length == 0 ? "未发现设备" :
            endpoints.Length == 1 ? "已发现设备" : "选择设备地址");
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
