global using System;
global using System.Collections.Generic;
global using System.IO;
global using System.Linq;
global using System.Diagnostics;
global using System.Text.Json;
global using System.Threading.Tasks;
global using System.Windows;
global using System.Windows.Controls;
global using System.Windows.Media;
global using System.Windows.Threading;
using System.Text.RegularExpressions;
using System.Threading;

namespace Mirror;

public record Profile
{
    public string Size { get; set; } = "1920 px";
    public string Fps { get; set; } = "60 FPS";
    public string Rate { get; set; } = "8 Mbps";
    public string Codec { get; set; } = "H.264";
    public bool Audio { get; set; } = true;
    public bool Control { get; set; } = true;
    public bool ScreenOff { get; set; }
    public bool Awake { get; set; }
    public bool Full { get; set; }
    public bool Top { get; set; }
    public bool Touch { get; set; }
    public bool Clipboard { get; set; } = true;


    public static Dictionary<string, Profile> Defaults() => new()
    {
        ["原始默认"] = new() { Size = "默认", Fps = "默认", Rate = "默认", Codec = "默认" },
        ["省流模式"] = new() { Size = "1024 px", Fps = "30 FPS", Rate = "2 Mbps" },
        ["均衡模式"] = new(),
        ["高清模式"] = new() { Size = "2560 px", Rate = "16 Mbps" },
        ["高帧率模式"] = new() { Fps = "120 FPS", Rate = "20 Mbps" },
        ["演示模式"] = new() { Touch = true, Full = true }
    };

    public List<string> Args(string serial, string? recording = null)
    {
        var args = new List<string> { "--serial=" + serial };
        void Add(string key, string val) { if (val != "默认") args.Add("--" + key + "=" + val); }
        Add("max-size", Size.Split(' ')[0]);
        Add("max-fps", Fps.Split(' ')[0]);
        Add("video-bit-rate", Rate.Replace(" Mbps", "M"));
        Add("video-codec", Codec.Replace(".", "").ToLowerInvariant());
        if (!Control) args.Add("--no-control");
        if (!Audio) args.Add("--no-audio");

        if (Control && ScreenOff) args.Add("--turn-screen-off");
        if (Control && Awake) args.Add("--stay-awake");
        if (Control && Touch) args.Add("--show-touches");
        if (Control && !Clipboard) args.Add("--no-clipboard-autosync");
        if (Full) args.Add("--fullscreen");
        if (Top) args.Add("--always-on-top");
        if (recording != null) args.Add("--record=" + recording);
        return args;
    }
}

public class Preferences
{
    public string Language { get; set; } = "system";
    public string Theme { get; set; } = "跟随系统";
    public string Engine { get; set; } = "";
    public string Folder { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "Veyra");
    public List<string> RecentMedia { get; set; } = new();
    public bool Rounded { get; set; } = true;
    public string Outline { get; set; } = "青绿";
    public bool FrameEnabled { get; set; }
    public string Format { get; set; } = "MP4";
    public double Width { get; set; } = 800;
    public double Height { get; set; } = 640;
    public double? Left { get; set; }
    public double? Top { get; set; }
    public bool Borderless { get; set; }
    public int Delay { get; set; } = 2;
    public Dictionary<string, string> Names { get; set; } = new();
    public string Dock { get; set; } = "右侧";
    public int Brightness { get; set; } = 100;
    public int Contrast { get; set; } = 100;
    public int Saturation { get; set; } = 100;
    public int Warmth { get; set; }
    public Picture? CustomPicture { get; set; }
    public bool NativeWheel { get; set; }
    public bool CloseToTray { get; set; } = true;
    public Dictionary<string, Picture> Pictures { get; set; } = new();
    public string? SelectedPicture { get; set; }
    public string? SelectedProfile { get; set; }
    public bool HideIdle { get; set; }
    public bool Toolbar { get; set; } = true;
    public Profile Current { get; set; } = new();
    public Dictionary<string, Profile> Saved { get; set; } = new();
    public Dictionary<string, Profile> Profiles => new(Profile.Defaults().Concat(Saved).DistinctBy(k => k.Key));
    public string Name => Profiles.FirstOrDefault(x => x.Value == Current).Key ?? "自定义";
    static string LocalData => Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
    internal static string SettingsDirectory => Path.Combine(LocalData, "Veyra");
    static string FileName => Path.Combine(SettingsDirectory, "settings.json");
    public static Preferences Load() => LoadFrom(LocalData);
    internal static Preferences LoadFrom(string root)
    {
        try
        {
            // Import only if Veyra has no settings yet. Never write to the old application.
            var file = Path.Combine(root, "Veyra", "settings.json");
            if (!File.Exists(file)) file = Path.Combine(root, "ScrcpyGui", "settings.json");
            if (!File.Exists(file)) return new();
            var json = File.ReadAllText(file);
            var s = JsonSerializer.Deserialize<Preferences>(json);
            if (s != null)
            {
                using var doc = JsonDocument.Parse(json);
                if (!doc.RootElement.TryGetProperty(nameof(FrameEnabled),out _) &&
                    doc.RootElement.TryGetProperty(nameof(Outline),out _)) s.FrameEnabled=s.Outline!="无";
                if (s.Outline=="无") s.Outline="青绿";
            }
            if (s?.Current != null && s.Saved != null && s.Pictures != null && s.Engine != null && s.Folder != null && s.Format is "MP4" or "MKV") return s;
        }
        catch (Exception ex) { Debug.WriteLine(ex); }
        return new();
    }
    public void Save()
    {
        if (App.Testing) return;
        Directory.CreateDirectory(Path.GetDirectoryName(FileName)!);
        File.WriteAllText(FileName + ".tmp", JsonSerializer.Serialize(this, new JsonSerializerOptions { IgnoreReadOnlyProperties = true, WriteIndented = true }));
        File.Move(FileName + ".tmp", FileName, true);
    }
}

public record Device(string Serial, string State, string Model)
{
    public string Friendly => App.Settings.Names.GetValueOrDefault(Serial) ??
        (Model == "Android 设备" ? T(Model) : "My " + (Model == "23113RKC6C" ? "Redmi K70" : string.IsNullOrWhiteSpace(Market) ? Model : Market));
    public string? Market, Resolution, Charging;
    public bool Ready => State == "device";
    public string Status => State switch { "device" => "已连接", "offline" => "离线", "unauthorized" => "等待授权", "authorizing" => "授权中", "recovery" => "恢复模式", "sideload" => "侧载模式", "bootloader" => "引导模式", _ => State };
    public string Link => Serial.Contains(':') || Serial.Contains("_adb-tls-") ? "无线" : "USB";
    public string? Version, Battery;
    public override string ToString() => $"{Model} · {Serial} · {T(Status)}";
    public static List<Device> Parse(string output)
    {
        var result = new List<Device>();
        foreach (var line in output.Split('\n'))
        {
            var m = Regex.Match(line, @"^(\S+)\s+(device|offline|unauthorized|recovery|sideload|bootloader|authorizing)\b");
            if (!m.Success) continue;
            var model = Regex.Match(line, @"\bmodel:(\S+)").Groups[1].Value.Replace('_', ' ');
            result.Add(new(m.Groups[1].Value, m.Groups[2].Value, model.Length > 0 ? model : "Android 设备"));
        }
        return result;
    }
}

public class Engine(string dir)
{
    public string Dir => dir;
    public string Client => File.Exists(Path.Combine(dir, "Veyra.Mirror.exe")) ? "Veyra.Mirror.exe" :
        File.Exists(Path.Combine(dir, "scrcpy-live.exe")) ? "scrcpy-live.exe" : "scrcpy.exe";
    public bool Enhanced => Client != "scrcpy.exe";
    public string Exe => Path.Combine(dir, "scrcpy.exe");
    public bool Valid => File.Exists(Exe) && File.Exists(Path.Combine(dir, "adb.exe")) && File.Exists(Path.Combine(dir, "scrcpy-server"));
    public static Engine Locate(string selected)
    {
        if (!string.IsNullOrEmpty(selected)) return new(selected);
        foreach (var path in new[] { AppContext.BaseDirectory, Path.Combine(AppContext.BaseDirectory, "scrcpy-win64-v5.2") })
            if (new Engine(path).Valid) return new(path);
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d?.Parent != null; d = d.Parent)
        {
            if (File.Exists(Path.Combine(d.FullName, "Veyra.csproj")))
                return new(Path.Combine(d.FullName, "obj", "engine", "scrcpy-win64-v5.2"));
        }
        return new(AppContext.BaseDirectory);
    }
    public ProcessStartInfo StartInfo(string file, IEnumerable<string> args)
    {
        var pi = new ProcessStartInfo(Path.Combine(dir, file))
        {
            WorkingDirectory = dir,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
        foreach (var arg in args) pi.ArgumentList.Add(arg);
        pi.Environment["ADB"] = Path.Combine(dir, "adb.exe");
        return pi;
    }
    public async Task<string> Adb(params string[] args)
    {
        using var p = Process.Start(StartInfo("adb.exe", args))!;
        var stdout = p.StandardOutput.ReadToEndAsync();
        var stderr = p.StandardError.ReadToEndAsync();
        using var timeout = new CancellationTokenSource(12000);
        try { await p.WaitForExitAsync(timeout.Token); }
        catch (OperationCanceledException) { if (!p.HasExited) p.Kill(); throw new TimeoutException("ADB 响应超时，请检查设备后重试。"); }
        var error = await stderr;
        if (p.ExitCode != 0) throw new IOException(error.Trim());
        return (await stdout).Trim();
    }
    public async Task Inspect(Device device)
    {
        var output = await Adb("-s", device.Serial, "shell", "getprop ro.build.version.release; getprop ro.product.marketname; wm size; dumpsys battery");
        device.Market = output.Split('\n').ElementAtOrDefault(1)?.Trim();
        device.Resolution = Regex.Match(output, @"Physical size:\s*(\d+x\d+)").Groups[1].Value.Replace("x", " × ");
        device.Charging = Regex.IsMatch(output, @"powered:\s*true") ? "已接电源" : "";
        device.Version = output.Split('\n')[0].Trim();
        device.Battery = Regex.Match(output, @"level:\s*(\d+)").Groups[1].Value;
    }
    public async Task<byte[]> Capture(Device device)
    {
        using var p = Process.Start(StartInfo("adb.exe", ["-s", device.Serial, "exec-out", "screencap", "-p"]))!;
        using var timeout = new CancellationTokenSource(15000);
        var err = p.StandardError.ReadToEndAsync();
        using var data = new MemoryStream();
        try
        {
            await p.StandardOutput.BaseStream.CopyToAsync(data, timeout.Token);
            await p.WaitForExitAsync(timeout.Token);
        }
        catch { if (!p.HasExited) p.Kill(); throw; }
        if (p.ExitCode != 0 || data.Length < 8 || data.GetBuffer()[0] != 137) throw new IOException("截图失败 " + await err);
        return data.ToArray();
    }
}
