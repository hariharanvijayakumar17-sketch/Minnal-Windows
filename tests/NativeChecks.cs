using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Windows.Forms;
using Minnal;
class NativeChecks {
 static void Verify(bool condition,string name){
    if(!condition)throw new Exception("FAIL "+name);
    Console.WriteLine("PASS "+name);
 }
 [STAThread]static int Main(string[] args){
    if(args.Length!=1 || args[0]!="--isolated-practice")return 2;
    try{Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{Desktop.SetProcessDPIAware();}
    Application.EnableVisualStyles();
    int code=1;
    using(var f=new Form{Size=new Size(160,90),StartPosition=FormStartPosition.Manual,Location=new Point(0,0)}){
        f.Shown+=async delegate{
            try{
                using(var app=Process.Start("Minnal.exe","--practice")){
                    try{
                        await Task.Delay(1750);app.Refresh();
                        var t=Desktop.Identify(app.MainWindowHandle);
                        Verify(t!=null&&t.Pid==app.Id,"practice window");
                        f.Hide();
                        var token=new CancellationTokenSource(25000).Token;
                        await Desktop.Activate(t,token);await Task.Delay(400);
                        using(var frame=Desktop.Capture(t,1024)){
                            var s=await Task.Run(()=>Desktop.Resolve(t,frame.Bounds,"Start"));
                            Verify(s!=null&&s.IsPoint,"UI Automation label");
                            await Desktop.Execute(t,frame,s,1,token);
                        }
                        await Task.Delay(300);
                        using(var frame=Desktop.Capture(t,1024)){
                            Verify(!await Task.Run(()=>Desktop.BlockedField(false)),"focus safety check");
                            await Desktop.Execute(t,frame,Step.Local("type Hello Minnal"),1,token);
                        }
                        await Task.Delay(450);
                        var ok=await Task.Run(delegate{
                            var root=AutomationElement.FromHandle(t.Handle);
                            var match=root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,"Typed 12 characters"));
                            return match!=null;
                        });
                        Verify(ok,"clicked and typed into dedicated practice window");
                        using(var frame=Desktop.Capture(t,1024)){
                            var start=await Task.Run(()=>Desktop.Resolve(t,frame.Bounds,"Mint square"));
                            Verify(start!=null,"drag handle");
                            start.action="drag";start.x2=690;start.y2=start.y;
                            await Desktop.Execute(t,frame,start,1,token);
                            await Task.Delay(350);
                            var end=await Task.Run(()=>Desktop.Resolve(t,frame.Bounds,"Mint square"));
                            Verify(end!=null&&end.x>550,"actual mouse drag");
                        }
                        var chosen=Apps.Match(Desktop.Windows(),t.Name);
                        Verify(chosen.Same(t),"unique open-window resolution");
                        Verify(await Task.Run(()=>Desktop.EditableField())||!await Task.Run(()=>Desktop.BlockedField(false)),"focus guard remains available");
                        Verify(await Desktop.CloseApp(t,token),"reviewed graceful close verified");
                        code=0;
                    }finally{if(!app.HasExited)app.CloseMainWindow();}
                }
            }catch(Exception e){Console.Error.WriteLine(e.ToString());}
            f.Close();
        };
        Application.Run(f);
    }
    return code;
 }
}
