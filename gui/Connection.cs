namespace Mirror;

internal static class Connection
{
    // Keep only diagnostic categories and times, never identifiers or raw adb output.
    internal static void Record(string category)
    {
        if (App.Testing) return;
        try
        {
            var dir = Preferences.SettingsDirectory;
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, "connection.log");
            if (new FileInfo(path) is { Exists: true, Length: > 131072 })
                File.Move(path, path + ".old", true);
            File.AppendAllText(path, $"{DateTimeOffset.Now:O} {category}{Environment.NewLine}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.WriteLine(ex); }
    }

    // Capture ADB visibility immediately after failure and again after any transient loss.
    internal static async Task<string> AfterExit(string serial, Func<Task<string>> query,
        Action<string> trace, Func<int, Task> delay)
    {
        bool recovered = false;
        try
        {
            var list = await ReadStable(serial, query, state =>
            {
                trace("post-exit " + state);
                recovered |= state == "adb-recovered";
            }, delay);
            var device = list.FirstOrDefault(d => d.Serial == serial);
            if (device?.Ready == true)
                return recovered ? "投屏结束后，ADB 连接已恢复" : "投屏结束后，ADB 设备仍在线";
            return device == null ? "投屏结束后，ADB 未检测到设备" : "投屏结束后，ADB 设备不可用";
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or System.ComponentModel.Win32Exception)
        {
            return "投屏结束后，ADB 检查失败";
        }
    }

    internal static async Task<List<Device>> ReadStable(string? serial, Func<Task<string>> query,
        Action<string> trace, Func<int,Task> wait)
    {
        for (int attempt = 0; ; ++attempt)
        {
            if (attempt > 0) await wait(attempt == 1 ? 350 : 850);
            try
            {
                var output = await query();
                if (!output.Contains("List of devices attached", StringComparison.Ordinal))
                    throw new IOException("ADB 异常，详情见运行日志");
                var list = Device.Parse(output);
                var current = list.FirstOrDefault(d => d.Serial == serial);
                if (serial == null || current?.Ready == true)
                {
                    if (attempt > 0) trace("adb-recovered");
                    return list;
                }
                trace("adb-" + (current?.State ?? "missing"));
                if (attempt == 2 || current?.State is not (null or "offline")) return list;
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or System.ComponentModel.Win32Exception)
            {
                trace("adb-" + ex.GetType().Name);
                if (attempt == 2 || serial == null || ex is TimeoutException) throw;
            }
        }
    }
}

public partial class Main
{
    internal async Task DiagnoseExit(Engine source, Device device)
    {
        var status = await Connection.AfterExit(device.Serial, () => source.Adb("devices", "-l"),
            Connection.Record, Task.Delay);
        Connection.Record((device.Link == "USB" ? "usb " : "wireless ") + status);
        if (!closed) Log(status);
    }

    bool checkingConnection;
    void ConnectionStatus(string key)
    {
        if (!checkingConnection || hint != key) Log(key);
        checkingConnection = true;
        hint = key;
    }
}
