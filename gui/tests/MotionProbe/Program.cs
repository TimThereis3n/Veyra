using System.Windows.Interop;
namespace Mirror;
class Probe {
    [STAThread] static int Main(string[] args){
        if(args.Length>0){
            var win=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,ShowActivated=false};
            var id=new WindowInteropHelper(win).EnsureHandle();
            Console.WriteLine(id.ToInt64());Console.Out.Flush();
            Task.Run(()=>{Console.ReadLine();win.Dispatcher.InvokeAsync(()=>win.Dispatcher.InvokeShutdown());});
            Dispatcher.Run();return 0;
        }
        using var child=Process.Start(new ProcessStartInfo(Environment.ProcessPath!,"child"){
           UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardInput=true})!;
        var id2=(nint)long.Parse(child.StandardOutput.ReadLine()!);
        var panes=new List<Window>();
        nint Add(){
            var w=new Window{WindowStyle=WindowStyle.None,AllowsTransparency=true,ResizeMode=ResizeMode.NoResize};
            panes.Add(w);
            return new WindowInteropHelper(w){Owner=id2}.EnsureHandle();
        }
        var cap=Add();var dock=Add();var screen=Add();
        try{
            foreach(int dpi in new[]{96,144,216}){
                int Px(int n)=>(int)Math.Round(n*dpi/96d);
                foreach(var edge in new[]{(350,0),(-52,0),(0,-86),(0,710)}){
                    WindowMotion.Target[] start=[new(id2,0,0,Px(342),Px(702)),new(cap,0,-Px(34),Px(342),Px(34)),new(dock,Px(edge.Item1),Px(edge.Item2),Px(44),Px(604)),new(screen,0,0,Px(342),Px(702))];
                    if(!WindowMotion.Commit(start,false))throw new Exception("initial");
                    for(int i=1;i<=120;i++){
                        var group=start.Select(t=>t.Shift(i*163%2500-600,i*71%1400-150)).ToArray();
                        if(!WindowMotion.Commit(group,true))throw new Exception("move");
                        foreach(var t in group)if(!t.Matches()){
                            Native.GetWindowRect(t.Handle,out var actual);
                            throw new Exception($"frame {i}, {t}, actual {actual.L} {actual.T} {actual.R-actual.L} {actual.B-actual.T}");
                        }
                    }
                }
            }
            Console.WriteLine("1440 cross-process moves verified. 5760 window rects.");
        }finally{foreach(var w in panes)w.Close();child.StandardInput.WriteLine();child.WaitForExit(2500);}
        return 0;
    }
}
