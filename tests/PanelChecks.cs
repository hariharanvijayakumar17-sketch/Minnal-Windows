using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Windows.Automation;
using Minnal;
class PanelChecks {
    static MainPanel f;
    static T Get<T>(string name){return (T)typeof(MainPanel).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(f);}
    static void Call(string name){typeof(MainPanel).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(f,null);}
    static void Press(string name){var button=Get<Button>(name);if(!button.Enabled)throw new Exception("Button unavailable "+name+" / "+Result());button.PerformClick();}
    static string Result(){return Get<TextBox>("result").Text;}
    static async Task Until(Func<bool> condition){
        var t=Stopwatch.StartNew();while(!condition()){
            if(t.ElapsedMilliseconds>12000)throw new Exception("Timeout / "+Result());
            await Task.Delay(75);
        }
    }
    static void Pass(bool condition,string line){if(!condition)throw new Exception("FAIL "+line+" / "+Result());Console.WriteLine("PASS "+line);}
    static async Task<bool> Has(Target target,string name){
        return await Task.Run(delegate{
            var root=AutomationElement.FromHandle(target.Handle);
            return root.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,name))!=null;
        });
    }
    static void Shot(Form window,string name){
        if(window.Visible)using(var b=new Bitmap(window.Width,window.Height)){
            window.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(name+".png");
        }
    }
    [STAThread] static int Main(string[] args){
        // Practice relaunches the current executable. Mirror the app entry point inside this test host.
        if(args.Length==1&&args[0]=="--practice"){MainPanel.Main(args);return 0;}
        if(args.Length!=1||args[0]!="--isolated-practice")return 2;
        try{Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4));}catch{Desktop.SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        int exit=1;
        using(f=new MainPanel()){
            f.Shown+=async delegate{
                Process practice=null;
                try{
                    await Task.Delay(400);
                    Pass(f.Visible&&Get<bool>("stopHot"),"main panel and F8");
                    Shot(f,"command");
                    Call("Fold");await Task.Delay(300);
                    var ribbon=Get<Ribbon>("ribbon");
                    Pass(ribbon.Visible&&!f.Visible,"glass command bar");Shot(ribbon,"bar");
                    Call("Expand");await Task.Delay(250);
                    Press("lab");
                    await Until(()=>Get<TextBox>("prompt").Text.Contains("Hello Minnal"));
                    var target=(Target)Get<ComboBox>("windows").SelectedItem;
                    Pass(target.Name.Contains("Minnal Practice"),"practice selected");
                    practice=Process.GetProcessById((int)target.Pid);
                    var mode=Get<ComboBox>("mode");var input=Get<TextBox>("prompt");
                    mode.SelectedIndex=2;
                    Press("run");
                    await Until(()=>f.Visible&&Get<Button>("run").Enabled);
                    Pass(Get<Button>("next").Enabled&&Get<Step>("pending").action=="click","initial plan review");Shot(f,"review");
                    Press("next");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(await Has(target,"Typed 12 characters"),"end-to-end Auto click and type");
                    Pass(Get<int>("verifiedInputs")==1,"end-to-end independent typed text readback");
                    Call("Expand");input.Text="verify text Typed 12 characters";Press("run");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(Result().Contains("Exact visible label verified"),"end-to-end explicit verification");
                    Call("Expand");input.Text="verify text Impossible value never shown";Press("run");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(Result().Contains("Verification failed"),"end-to-end failed verification not reported as success");
                    Call("Expand");mode.SelectedIndex=0;input.Text="point to Start";Press("run");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(Get<GuideLayer>("layer").Visible&&!Get<Button>("apply").Enabled,"on-screen guide without input");
                    Call("Cancel");
                    Pass(!Get<GuideLayer>("layer").Visible&&Get<Step>("pending")==null,"stop clears guide");
                    mode.SelectedIndex=1;input.Text="type Test";Press("run");Call("Cancel");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(!Get<Button>("apply").Enabled&&await Has(target,"Typed 12 characters"),"cancel prevents pending text");
                    input.Text="split clip";Press("run");
                    Pass(Result().Contains("CapCut Desktop"),"CapCut shortcut guard");
                    input.Text="switch to Minnal Practice then format document";Press("run");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(Result().Contains("unavailable") && !Get<Button>("apply").Enabled,"cross-window profile mismatch blocked");
                    input.Text="switch to Minnal Practice then click Start";Press("run");
                    await Until(()=>Get<Button>("run").Enabled);
                    Pass(Get<Button>("apply").Enabled && Get<Step>("pending").action=="click","switch window and review");
                    Call("Cancel");
                    using(var draft=new Draft("def add(a,b):\n    return a+b")){
                        draft.Show(f);await Task.Delay(150);draft.Close();
                        Pass(draft.Edited.Contains("return a+b"),"code draft editor");
                    }
                    var options=new Options{GoogleKey="non-credential",Save=true,Instructions="Keep replies short"};
                    options.Store();
                    try{
                        var read=Options.Read();
                        Pass(read.GoogleKey==options.GoogleKey&&read.Instructions==options.Instructions,"DPAPI settings round trip");
                    }finally{options.Save=false;options.Store();}
                    exit=0;
                }catch(Exception e){Console.Error.WriteLine(e.ToString());}
                finally{
                    if(practice!=null){if(!practice.HasExited)practice.CloseMainWindow();practice.Dispose();}
                    f.Close();
                }
            };
            Application.Run(f);
        }
        return exit;
    }
}
