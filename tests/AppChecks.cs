using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Minnal;

// Disposable Windows runner only. All editor input is scoped to freshly created documents.
class AppChecks {
    [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll")]static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")]static extern IntPtr GetAncestor(IntPtr h,int type);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int size);
    static void DescribeCover(Target t){
        var b=Desktop.Area(t);
        for(int y=10;y<b.Height;y+=60)for(int x=10;x<b.Width;x+=60){
            var cover=GetAncestor(WindowFromPoint(new Point(b.X+x,b.Y+y)),2);
            if(cover==t.Handle)continue;
            var cls=new System.Text.StringBuilder(160);
            GetClassName(cover,cls,cls.Capacity);
            uint pid;GetWindowThreadProcessId(cover,out pid);
            using(var proc=Process.GetProcessById((int)pid))
                Console.WriteLine("Test surface {0} blocked at {1},{2} by class {3} in {4}. Same process {5}",b,x,y,cls,proc.ProcessName,pid==t.Pid);
            return;
        }
    }
    static async Task<Frame> Ready(Target t,CancellationToken token){
        // Wait out Windows startup notifications. Never send input through an overlay.
        for(int attempt=0;;attempt++){
            token.ThrowIfCancellationRequested();
            Desktop.Flush();
            try{return Desktop.Capture(t,1024);}
            catch(InvalidOperationException e){
                if(!e.Message.StartsWith("Another window covers"))throw;
                if(attempt==0||attempt==15)DescribeCover(t);
                if(attempt==15)throw;
            }
            await Task.Delay(600,token);
        }
    }
    static string Q(string text){return "\""+text+"\"";}
    static async Task Verify(string exe,bool editor){
        var id="Minnal"+Guid.NewGuid().ToString("N").Substring(0,9);
        string folder=Path.Combine(Path.GetTempPath(),id);
        Directory.CreateDirectory(folder);
        string profile=Path.Combine(folder,"profile");
        string a=id+"One",b=id+"Two";
        var suffix=editor?".cs":".html";
        string[] files=new[]{a,b}.Select(label=>Path.Combine(folder,label+suffix)).ToArray();
        foreach(string file in files)File.WriteAllText(file,editor?"// Isolated editor test":"<title>"+Path.GetFileNameWithoutExtension(file)+"</title><p>Test</p>");
        if(editor){
            Directory.CreateDirectory(Path.Combine(profile,"User"));
            File.WriteAllText(Path.Combine(profile,"User","settings.json"),"{\"workbench.startupEditor\":\"none\",\"telemetry.telemetryLevel\":\"off\",\"update.mode\":\"none\",\"window.restoreWindows\":\"none\",\"window.newWindowDimensions\":\"maximized\",\"workbench.editor.enablePreview\":false}");
        }
        string args=(editor?"--new-window --disable-extensions --skip-welcome --skip-release-notes --disable-experiments --disable-telemetry --user-data-dir ":"--no-first-run --no-default-browser-check --new-window --user-data-dir=")+Q(profile)+" "+String.Join(" ",files.Select(file=>Q(editor?file:new Uri(file).AbsoluteUri)));
        var expected=editor?"VS Code":"Browser";
        using(var process=Process.Start(exe,args)){
            Target t=null;
            try{
                for(int i=0;i<45 && t==null;i++){
                    await Task.Delay(500);
                    t=Desktop.Windows().FirstOrDefault(w=>Apps.Profile(w)==expected && w.Name.Contains(id));
                }
                if(t==null)throw new Exception("The isolated "+expected+" window did not appear.");
                await Task.Delay(2600);
                var token=new CancellationTokenSource(16000).Token;
                await Desktop.Activate(t,token);
                await Task.Delay(500);
                t=Desktop.Current();
                if(t==null||!t.Name.Contains(id)||Apps.Profile(t)!=expected)throw new Exception("Test window lost focus.");
                string destination=t.Name.Contains(a)?b:a;
                using(var frame=await Ready(t,token)){
                    if(editor && Environment.GetEnvironmentVariable("GITHUB_ACTIONS")=="true" && frame.Title.Contains(id))
                        frame.Image.Save("isolated-editor.png",System.Drawing.Imaging.ImageFormat.Png);
                    await Desktop.Execute(t,frame,Step.Local(editor?"next editor":"next tab"),0,token);
                }
                for(int i=0;i<20;i++){
                    await Task.Delay(200);
                    var now=Desktop.Current();
                    if(t.Same(now)&&now.Name.Contains(destination)){
                        Console.WriteLine("PASS "+expected+" tab navigation in an isolated profile");return;
                    }
                }
                var last=Desktop.Current();
                throw new Exception("No visible tab change in "+expected+". Same window "+t.Same(last)+", title unchanged "+(last!=null&&t.Name==last.Name)+".");
            }finally{
                if(t!=null&&t.Name.Contains(id)){
                    using(var isolated=Process.GetProcessById((int)t.Pid))
                        if(!isolated.HasExited)isolated.CloseMainWindow();
                }
            }
        }
    }
    [STAThread] static int Main(string[] args){
        if(args.Length!=3||args[0]!="--isolated-apps")return 2;
        try{Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{Desktop.SetProcessDPIAware();}
        Application.EnableVisualStyles();
        int code=1;
        using(var f=new Form()){
            f.Shown+=async delegate{
                try{f.Hide();
                    Cursor.Position=new Point(6,Screen.PrimaryScreen.WorkingArea.Bottom-6);
                    await Verify(args[2],true);
                    await Verify(args[1],false);
                    code=0;}
                catch(Exception ex){Console.Error.WriteLine(ex.ToString());}
                finally{f.Close();}
            };
            Application.Run(f);
        }
        return code;
    }
}
