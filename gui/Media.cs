using Microsoft.Win32;

namespace Mirror;

internal sealed record Destination(string Path, string Temporary, DateTime? Previous)
{
    internal static Destination Create(string path)
    {
        var temp = System.IO.Path.Combine(System.IO.Path.GetDirectoryName(path)!,
            "Veyra_pending_" + Guid.NewGuid().ToString("N") + System.IO.Path.GetExtension(path));
        return new(path,temp,File.Exists(path) ? File.GetLastWriteTimeUtc(path) : null);
    }

    internal void Finish()
    {
        if (new FileInfo(Temporary).Length == 0) throw new IOException();
        if (Previous.HasValue && File.Exists(Path) && File.GetLastWriteTimeUtc(Path) != Previous.Value)
            throw new IOException(T("文件已更改，请重新选择保存位置"));
        File.Move(Temporary,Path,Previous.HasValue);
    }
}

public partial class Main
{
    internal Destination? ChooseOutput(bool video, string? source = null)
    {
        var ext = source == null ? "png" : System.IO.Path.GetExtension(source).TrimStart('.');
        var dialog = new SaveFileDialog {
            Title = T(video ? "保存录制视频" : "保存截图"),
            FileName = $"Veyra_{DateTime.Now:yyyyMMdd_HHmmss_fff}.{ext}",
            DefaultExt = "."+ext, Filter = $"{ext.ToUpperInvariant()} (*.{ext})|*.{ext}",
            AddExtension=true, OverwritePrompt=true, CheckPathExists=true,
            InitialDirectory=Directory.Exists(s.Folder) ? s.Folder : Environment.GetFolderPath(Environment.SpecialFolder.MyVideos)
        };
        try
        {
            while ((IsVisible && IsActive ? dialog.ShowDialog(this) : dialog.ShowDialog()) == true)
            {
                if (string.Equals(System.IO.Path.GetExtension(dialog.FileName),"."+ext,StringComparison.OrdinalIgnoreCase))
                    return Destination.Create(dialog.FileName);
                MessageBox.Show(T("保存失败")+" · *."+ext,"Veyra",MessageBoxButton.OK,MessageBoxImage.Warning);
            }
        }
        catch (Exception ex) { MediaError(ex.Message); }
        return null;
    }
    internal void MediaError(string detail)
    {
        Log("保存失败",raw:detail);
        Error("保存失败");
        if (!App.Testing) MessageBox.Show(T("保存失败")+"\n"+detail,"Veyra",MessageBoxButton.OK,MessageBoxImage.Warning);
    }
    internal void CompleteMedia(Destination file,bool video)
    {
        try
        {
            file.Finish();
        }
        catch (Exception ex) { MediaError(ex.Message+"\n"+file.Temporary); return; }
        MediaSaved(file.Path,video);
    }
    readonly System.Threading.SemaphoreSlim recordingDialogs = new(1);
    internal async Task FinishRecording(string source)
    {
        await recordingDialogs.WaitAsync();
        try
        {
            if (new FileInfo(source).Length == 0) throw new IOException(T("录制未正常完成"));
            var output = ChooseOutput(true,source);
            if (output == null || string.Equals(source,output.Path,StringComparison.OrdinalIgnoreCase))
            {
                MediaSaved(source,true,false);
                return;
            }
            await Task.Run(() =>
            {
                if (string.Equals(System.IO.Path.GetPathRoot(source),System.IO.Path.GetPathRoot(output.Path),StringComparison.OrdinalIgnoreCase))
                    (output with { Temporary = source }).Finish();
                else
                {
                    File.Copy(source,output.Temporary);
                    output.Finish();
                    File.Delete(source);
                }
            });
            MediaSaved(output.Path,true);
        }
        catch (Exception ex) { MediaError(ex.Message+"\n"+source); }
        finally { recordingDialogs.Release(); }
    }
    void MediaSaved(string path,bool video,bool updateFolder=true)
    {
        try
        {
            if (updateFolder) s.Folder = System.IO.Path.GetDirectoryName(path)!;
            s.RecentMedia = s.RecentMedia.Prepend(path).Distinct(StringComparer.OrdinalIgnoreCase).Take(30).ToList();
            Save();
            if (page==2 && !closed) Render(2);
            var text = video ? "视频已保存" : "已保存截图";
            Log(text,path); Notice(text);
            if (!App.Testing && tray?.Visible==true)
                tray.ShowBalloonTip(3000,T(text),path,System.Windows.Forms.ToolTipIcon.Info);
        }
        catch (Exception ex) { Log(ex.Message); }
    }
}
