using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Minnal;

// Only run on a fresh Windows CI desktop, never on an active user's computer.
class RealTasks {
 static void Assert(bool condition,string name,Stopwatch watch){
    if(!condition)throw new Exception("FAIL "+name);
    Console.WriteLine("PASS "+name+" | "+watch.ElapsedMilliseconds+" ms elapsed");
 }
 static async Task Notepad(CancellationToken token){
    var watch=Stopwatch.StartNew();
    using(var p=Process.Start(System.IO.Path.Combine(Environment.SystemDirectory,"notepad.exe"))){
      try{
        Target t=null;
        for(int i=0;i<40&&t==null;i++){
          await Task.Delay(200,token);p.Refresh();
          t=Desktop.Identify(p.MainWindowHandle);
        }
        Assert(t!=null,"real Notepad launched",watch);
        await Desktop.Activate(t,token);
        await Task.Delay(300,token);
        watch.Restart();
        FieldEvidence before=null;
        for(int i=0;i<8&&before==null;i++){
            before=await AccessibilityLane.Read(()=>FieldEvidence.Read(t),1200,token,(FieldEvidence)null);
            if(before==null)await Task.Delay(100,token);
        }
        Assert(before!=null,"real Notepad focused field accessible",watch);
        const string literal="Minnal Windows verification 123";
        watch.Restart();
        using(var frame=Desktop.Capture(t,1024))
          await Desktop.Execute(t,frame,Step.Local("type "+literal),0,token);
        FieldEvidence after=null;
        for(int i=0;i<10;i++){
          await Task.Delay(60,token);
          after=await AccessibilityLane.Read(()=>FieldEvidence.Read(t),800,token,(FieldEvidence)null);
          if(FieldEvidence.Inserted(before,after,literal))break;
        }
        Assert(FieldEvidence.Inserted(before,after,literal),"real Notepad literal typed and independently read back",watch);
        Assert(!FieldEvidence.Inserted(before,after,"different value"),"incorrect success evidence rejected",watch);
        // Do not click a save/discard prompt. This process is created solely for the test.
      }finally {if(!p.HasExited){p.Kill();p.WaitForExit(3000);}}
    }
 }
 [STAThread]static int Main(string[] args){
    if(args.Length!=1||args[0]!="--disposable-windows-ci"||Environment.GetEnvironmentVariable("GITHUB_ACTIONS")!="true")return 2;
    try{Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{Desktop.SetProcessDPIAware();}
    Application.EnableVisualStyles();int exit=1;
    using(var f=new Form()){
      f.Shown+=async delegate{
        f.Hide();
        try{
          using(var cancel=new CancellationTokenSource(30000)){await Notepad(cancel.Token);}
          exit=0;
        }catch(Exception e){Console.Error.WriteLine(e);}
        finally{f.Close();}
      };
      Application.Run(f);
    }
    return exit;
 }
}
