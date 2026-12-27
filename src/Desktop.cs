using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace Minnal {
 internal static class Desktop {
    [StructLayout(LayoutKind.Sequential)]struct Last {public uint size,stamp;}
    [DllImport("user32.dll")]static extern bool GetLastInputInfo(ref Last input);
    [DllImport("dwmapi.dll")]static extern int DwmFlush();
    public static uint Stamp(){
        var last=new Last{size=8};
        if(!GetLastInputInfo(ref last))throw new InvalidOperationException("User input monitoring unavailable.");
        return last.stamp;
    }
    public static void Flush(){try{DwmFlush();}catch{}}
    public static Point Pointer(){return Cursor.Position;}
    public static void Still(Target t,uint stamp){
        Check(t);
        if(stamp!=Stamp())throw new InvalidOperationException("You took control. Review the screen before you resume.");
    }
    const string U="user32.dll";
    static readonly int self=Process.GetCurrentProcess().Id;
    [StructLayout(LayoutKind.Sequential)]struct Rect { public int left,top,right,bottom; }
    [StructLayout(LayoutKind.Sequential)]struct GuiInfo {
        public int size,flags; public IntPtr active,focus,capture,menu,move,caret; public Rect caretRect;
    }
    [StructLayout(LayoutKind.Sequential)]struct Input { public uint type; public Payload data; }
    [StructLayout(LayoutKind.Explicit)]struct Payload {
        [FieldOffset(0)]public Mouse mouse;
        [FieldOffset(0)]public Key key;
    }
    [StructLayout(LayoutKind.Sequential)]struct Mouse {public int x,y,delta;public uint flags,time;public UIntPtr extra;}
    [StructLayout(LayoutKind.Sequential)]struct Key { public ushort vk,scan;public uint flags,time;public UIntPtr extra;}
    delegate bool Visitor(IntPtr h,IntPtr unused);
    [DllImport(U)]static extern bool EnumWindows(Visitor v,IntPtr data);
    [DllImport(U)]static extern bool IsWindowVisible(IntPtr h);
    [DllImport(U)]static extern bool IsIconic(IntPtr h);
    [DllImport(U)]static extern bool ShowWindow(IntPtr h,int option);
    [DllImport(U)]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport(U)]static extern bool GetGUIThreadInfo(uint id,ref GuiInfo info);
    [DllImport(U)]static extern bool GetClientRect(IntPtr h,out Rect r);
    [DllImport(U)]static extern bool ClientToScreen(IntPtr h,ref Point p);
    [DllImport(U)]static extern IntPtr WindowFromPoint(Point p);
    [DllImport(U)]static extern IntPtr GetAncestor(IntPtr h,int type);
    [DllImport(U)]static extern bool SetForegroundWindow(IntPtr h);
    [DllImport(U)]static extern bool PostMessage(IntPtr h,uint msg,IntPtr w,IntPtr l);
    [DllImport(U)]static extern IntPtr GetForegroundWindow();
    [DllImport(U)]static extern short GetAsyncKeyState(int vk);
    [DllImport(U)]static extern uint SendInput(uint count,Input[] values,int size);
    [DllImport(U,EntryPoint="MapVirtualKeyW")]static extern uint MapVirtualKey(uint code,uint mapType);
    [DllImport(U)]static extern bool SetCursorPos(int x,int y);
    [DllImport(U)]public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
    [DllImport(U)]public static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport(U)]public static extern bool SetProcessDPIAware();
    [DllImport(U)]public static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,System.Text.StringBuilder name,int size);
    public static Target Identify(IntPtr h) {
        uint pid;GetWindowThreadProcessId(h,out pid);
        if(pid==0 || pid==self || !IsWindowVisible(h))return null;
        var name=new System.Text.StringBuilder(220);GetWindowText(h,name,220);
        if(name.Length==0 || name.ToString()=="Program Manager")return null;
        string proc;
        try {using(var process=Process.GetProcessById((int)pid))proc=process.ProcessName.ToLowerInvariant();}
        catch{return null;}
        if(new[]{"cmd","powershell","pwsh","windowsterminal","conhost","keepass","keepassxc","1password","bitwarden","credentialuibroker","logonui","consent"}.Contains(proc))return null;
        return new Target{Handle=h,Pid=pid,ProcessName=proc,Name=proc+"  /  "+name};
    }
    public static Target Current(){return Identify(GetForegroundWindow());}
    public static List<Target> Windows() {
        var list=new List<Target>();
        EnumWindows(delegate(IntPtr h,IntPtr data){var t=Identify(h);if(t!=null)list.Add(t);return true;},IntPtr.Zero);
        return list;
    }
    static void Check(Target t) {
        uint pid;GetWindowThreadProcessId(t.Handle,out pid);
        if(pid!=t.Pid || GetForegroundWindow()!=t.Handle || IsIconic(t.Handle))throw new InvalidOperationException("Focus changed. Select the window again.");
    }
    public static async Task Activate(Target t,CancellationToken token) {
        var present=Identify(t.Handle);
        if(present==null || present.Pid!=t.Pid)throw new InvalidOperationException("Window closed. Choose another window.");
        token.ThrowIfCancellationRequested();
        if(IsIconic(t.Handle))ShowWindow(t.Handle,9);
        if(GetForegroundWindow()!=t.Handle){SetForegroundWindow(t.Handle);await Task.Delay(135,token);}
        else await Task.Delay(35,token);
        Check(t);
    }
    internal static IntPtr Focus(Target t) {
        uint pid;var info=new GuiInfo{size=Marshal.SizeOf(typeof(GuiInfo))};
        return GetGUIThreadInfo(GetWindowThreadProcessId(t.Handle,out pid),ref info)?info.focus:IntPtr.Zero;
    }
    static bool Owned(Target t,Point pt){return GetAncestor(WindowFromPoint(pt),2)==t.Handle;}
    public static Rectangle Area(Target t) {
        Rect r; Point origin=Point.Empty;
        if(!GetClientRect(t.Handle,out r)|| !ClientToScreen(t.Handle,ref origin)||r.right<64||r.bottom<50||r.right*(long)r.bottom>18000000)
            throw new InvalidOperationException("Resize the selected window and retry.");
        var b=new Rectangle(origin,new Size(r.right,r.bottom));
        if(!Screen.AllScreens.Any(screen=>screen.Bounds.Contains(b)))throw new InvalidOperationException("Keep the whole window on one monitor.");
        return b;
    }
    public static void Pin(Pins pins,Target t,bool first) {
        Check(t);var pt=Pointer();if(!Owned(t,pt))throw new InvalidOperationException("Position the cursor on the app.");
        pins.Set(t,Area(t),pt,first);
    }
    public static Frame Capture(Target t,int max) {
        Check(t);var b=Area(t);
        for(int y=10;y<b.Height;y+=60)for(int x=10;x<b.Width;x+=60)
            if(!Owned(t,new Point(b.X+x,b.Y+y)))throw new InvalidOperationException("Another window covers the target. Move it aside.");
        using(var raw=new Bitmap(b.Width,b.Height,PixelFormat.Format24bppRgb)){
            using(var g=Graphics.FromImage(raw))g.CopyFromScreen(b.Location,Point.Empty,b.Size);
            Check(t);
            double scale=Math.Min(1.0,(double)max/Math.Max(b.Width,b.Height));
            var small=new Bitmap((int)Math.Round(b.Width*scale),(int)Math.Round(b.Height*scale),PixelFormat.Format24bppRgb);
            using(var g=Graphics.FromImage(small)){
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
                g.DrawImage(raw,new Rectangle(Point.Empty,small.Size));
            }
            var active=Current();
            if(active==null || active.Handle!=t.Handle){small.Dispose();throw new InvalidOperationException("Window changed during capture.");}
            return new Frame{Bounds=b,Image=small,Focus=Focus(t),Title=active.Name};
        }
    }
    // Resolve a unique exact name locally. No accessibility tree is uploaded.
    public static Step Resolve(Target t,Rectangle area,string label){
        var root=AutomationElement.FromHandle(t.Handle);
        AutomationElementCollection matches;
        using(NavigationCache().Activate())
            matches=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,label,PropertyConditionFlags.IgnoreCase));
        Step found=null;
        foreach(AutomationElement element in matches){
            var c=element.Cached;
            if(c.ProcessId!=(int)t.Pid||!c.IsEnabled||c.IsOffscreen||c.IsPassword)continue;
            var b=c.BoundingRectangle;
            if(b.IsEmpty||b.Width<2||b.Height<2)continue;
            var center=new Point((int)(b.Left+b.Width/2),(int)(b.Top+b.Height/2));
            if(!area.Contains(center))continue; // Final hit test runs with the assistant hidden.
            int nx=(int)Math.Round(1000.0*(center.X-area.X)/(area.Width-1)),ny=(int)Math.Round(1000.0*(center.Y-area.Y)/(area.Height-1));
            if(found!=null && (Math.Abs(found.x.Value-nx)>3||Math.Abs(found.y.Value-ny)>3))return null;
            found=new Step{action="click",label=label,x=nx,y=ny,reason="Matched a Windows control by name."};
        }
        return found;
    }
    static CacheRequest NavigationCache(){
        var cache=new CacheRequest{TreeScope=TreeScope.Element};
        foreach(var property in new[]{AutomationElement.ProcessIdProperty,AutomationElement.NameProperty,
          AutomationElement.IsEnabledProperty,AutomationElement.IsOffscreenProperty,AutomationElement.IsPasswordProperty,AutomationElement.BoundingRectangleProperty})
            cache.Add(property);
        return cache;
    }
    public static string ControlHints(Target t,Rectangle area){
        // No editable content, passwords, document text or hidden controls. This only runs for a shared window.
        var root=AutomationElement.FromHandle(t.Handle);
        var filter=new OrCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.MenuItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.TabItem),
            new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ToolBar));
        var labels=new List<string>();
        AutomationElementCollection items;
        using(NavigationCache().Activate())items=root.FindAll(TreeScope.Descendants,filter);
        foreach(AutomationElement el in items){
            var c=el.Cached;
            if(c.ProcessId!=(int)t.Pid||c.IsPassword||c.IsOffscreen||!c.IsEnabled||!Step.Clean(c.Name,64))continue;
            var b=c.BoundingRectangle;if(b.IsEmpty)continue;
            var center=new Point((int)(b.Left+b.Width/2),(int)(b.Top+b.Height/2));
            if(!area.Contains(center))continue;
            labels.Add(c.Name+" ["+(int)Math.Round((center.X-area.X)*1000.0/(area.Width-1))+","+(int)Math.Round((center.Y-area.Y)*1000.0/(area.Height-1))+"]");
            if(labels.Count>=40)break;
        }
        return String.Join(" | ",labels.Distinct());
    }
    public static bool BlockedField(bool editing){
        var f=AutomationElement.FocusedElement;
        if(f==null||f.Current.IsPassword||(editing&&f.Current.ControlType==ControlType.Edit))return true;
        string cls=(f.Current.ClassName??"").ToLowerInvariant();
        string name=(f.Current.Name??"").ToLowerInvariant();
        return cls.Contains("xterm")||cls.Contains("consolewindow")||name=="terminal"||name.StartsWith("terminal ")||name.StartsWith("terminal,");
    }
    [DllImport(U,CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr h,System.Text.StringBuilder name,int size);
    [DllImport(U,EntryPoint="GetWindowLongW")]static extern int GetWindowLong(IntPtr h,int index);
    [DllImport(U,CharSet=CharSet.Unicode)]static extern IntPtr SendMessageTimeout(IntPtr h,uint msg,IntPtr w,System.Text.StringBuilder l,uint flags,uint timeout,out IntPtr result);
    internal static FieldEvidence NativeField(Target t){
        if(t==null||!t.Same(Current()))return null;
        var h=Focus(t);if(h==IntPtr.Zero||GetAncestor(h,2)!=t.Handle)return null;
        uint pid;GetWindowThreadProcessId(h,out pid);
        if(pid!=t.Pid||!IsWindowVisible(h))return null;
        var cls=new System.Text.StringBuilder(128);GetClassName(h,cls,cls.Capacity);
        var name=cls.ToString();
        // Standard Edit or WinForms Edit only, never terminals or arbitrary controls.
        if(!name.Equals("Edit",StringComparison.OrdinalIgnoreCase)&&!name.StartsWith("WindowsForms10.EDIT.",StringComparison.OrdinalIgnoreCase))return null;
        int style=GetWindowLong(h,-16);
        if((style&0x20)!=0||(style&0x800)!=0)return null; // ES_PASSWORD / ES_READONLY
        var value=new System.Text.StringBuilder(4098);IntPtr result;
        if(SendMessageTimeout(h,0x000D,(IntPtr)value.Capacity,value,2,200,out result)==IntPtr.Zero||result.ToInt64()>4096)return null;
        if(Focus(t)!=h||!t.Same(Current()))return null;
        return new FieldEvidence{Identity="native:"+t.Pid+":"+h,Value=value.ToString()};
    }
    public static bool EditableField(){
        var f=AutomationElement.FocusedElement;
        if(f==null||f.Current.IsPassword||!f.Current.IsEnabled)return false;
        object value;return f.TryGetCurrentPattern(ValuePattern.Pattern,out value)&&!((ValuePattern)value).Current.IsReadOnly;
    }
    static Input KeyEvent(ushort vk,ushort scan,uint flags){
        // Some editors dispatch shortcuts by their physical key. Leave Unicode packets unchanged.
        if(vk!=0 && scan==0 && (flags&4)==0)scan=(ushort)(MapVirtualKey(vk,0)&255);
        return new Input{type=1,data=new Payload{key=new Key{vk=vk,scan=scan,flags=flags}}};
    }
    static Input MouseEvent(uint flags,int delta){return new Input{type=0,data=new Payload{mouse=new Mouse{flags=flags,delta=delta}}};}
    static ushort Code(string s){
        switch(s){
            case "alt":return 18;case "ctrl":return 17;case "shift":return 16;case "enter":return 13;case "tab":return 9;
            case "escape":return 27;case "pageup":return 33;case "pagedown":return 34;case "end":return 35;case "home":return 36;
            case "left":return 37;case "up":return 38;case "right":return 39;case "down":return 40;
            case "0":return 48;case "1":return 49;case "2":return 50;
            case "f3":return 114;case "f5":return 116;case "slash":return 191;case "backslash":return 220;case "bracketleft":return 219;case "bracketright":return 221;
            case "space":return 32;case "c":case "d":case "r":case "m":case "j":case "k":case "b":case "z":case "i":case "o":case "x":case "a":case "f":case "l":case "t":return (ushort)Char.ToUpperInvariant(s[0]);
            default:if(s.Length==1&&s[0]>='a'&&s[0]<='z')return (ushort)Char.ToUpperInvariant(s[0]);throw new InvalidOperationException("Unsupported key.");
        }
    }
    static void Send(Target t,Input[] inputs,CancellationToken token) {
        token.ThrowIfCancellationRequested();
        Check(t);
        foreach(int key in new[]{16,17,18,91,92,119,1,2})
            if(GetAsyncKeyState(key)<0)throw new InvalidOperationException("Release held keys and mouse buttons first.");
        if(SendInput((uint)inputs.Length,inputs,Marshal.SizeOf(typeof(Input)))!=inputs.Length)
            throw new InvalidOperationException("Windows blocked input. Check the target manually.");
    }
    static void Place(Target t,Point pt){
        if(!Owned(t,pt)||!SetCursorPos(pt.X,pt.Y)||!Owned(t,pt)||Pointer()!=pt)throw new InvalidOperationException("Target moved or was covered.");
    }
    static void LeftUp(){
        SendInput(1,new[]{MouseEvent(4,0)},Marshal.SizeOf(typeof(Input)));
    }
    public static async Task Execute(Target t,Frame frame,Step s,int pace,CancellationToken token) {
        Check(t);
        if(Area(t)!=frame.Bounds)throw new InvalidOperationException("Window moved. Try again.");
        if(s.IsPoint||s.action=="scroll"){
            var b=frame.Bounds;
            var pt=new Point(b.Left+Step.Pixel(s.IsPoint?s.x.Value:500,b.Width),b.Top+Step.Pixel(s.IsPoint?s.y.Value:500,b.Height));
            token.ThrowIfCancellationRequested();
            if(s.Annotation)throw new InvalidOperationException("Annotation only.");
            Place(t,pt);
            if(s.action=="move")return;
            if(s.action=="drag"){
                Point end=new Point(b.Left+Step.Pixel(s.x2.Value,b.Width),b.Top+Step.Pixel(s.y2.Value,b.Height));
                if(!Owned(t,end))throw new InvalidOperationException("Drag destination covered.");
                Send(t,new[]{MouseEvent(2,0)},token);
                try{
                    int segments=pace==0?10:pace==1?18:28;
                    var prev=pt;
                    uint last=Stamp();
                    for(int i=1;i<=segments;i++){
                        await Task.Delay(i==1?65:14,token);Still(t,last);
                        if(Pointer()!=prev||Area(t)!=b)throw new InvalidOperationException("Drag interrupted.");
                        var next=new Point(pt.X+(end.X-pt.X)*i/segments,pt.Y+(end.Y-pt.Y)*i/segments);
                        Place(t,next);prev=next;last=Stamp();
                    }
                }finally{LeftUp();}
                return;
            }
            if(s.action=="scroll"){Send(t,new[]{MouseEvent(0x800,s.text=="down"?-360:360)},token);return;}
            if(s.action=="right"){Send(t,new[]{MouseEvent(8,0),MouseEvent(16,0)},token);return;}
            if(s.action!="click"&&s.action!="double")throw new InvalidOperationException("Unknown pointer action.");
            var click=new[]{MouseEvent(2,0),MouseEvent(4,0)};
            Send(t,s.action=="double"?click.Concat(click).ToArray():click,token);return;
        }
        if(frame.Focus==IntPtr.Zero || frame.Focus!=Focus(t)) throw new InvalidOperationException("Input focus changed. Select the field and retry.");
        var list=new List<Input>();
        if(s.action=="type" && Step.Clean(s.text,500)){
            foreach(char c in s.text){list.Add(KeyEvent(0,c,4));list.Add(KeyEvent(0,c,6));}
        }else if(s.action=="shortcut"||(s.action=="key" && Step.AllowedKey(s.text))||(s.action=="edit"&&t.Editor&&Recipe.Edits.ContainsKey(s.text))){
            string chord=s.action=="shortcut"?Apps.Chord(t,s.text):s.action=="edit"?Recipe.Edits[s.text]:s.text;
            var codes=chord.Split('+').Select(Code).ToList();
            foreach(var k in codes)list.Add(KeyEvent(k,0,(uint)(k>=33&&k<=40?1:0)));
            codes.Reverse();foreach(var k in codes)list.Add(KeyEvent(k,0,(uint)(k>=33&&k<=40?3:2)));
        }else throw new InvalidOperationException("No supported action.");
        if(s.action=="type"&&pace!=0){
            int pos=0;
            while(pos<list.Count){
                int length=Math.Min(pace==1?28:10,list.Count-pos);
                if(pos+length<list.Count && Char.IsHighSurrogate(s.text[(pos+length)/2-1]))length+=2;
                if(frame.Focus!=Focus(t))throw new InvalidOperationException("Typing paused because focus changed.");
                Send(t,list.GetRange(pos,length).ToArray(),token);pos+=length;
                if(pos<list.Count){uint last=Stamp();await Task.Delay(pace==1?22:52,token);Still(t,last);}
            }
        }else Send(t,list.ToArray(),token);
    }
    public static void Dictate(IntPtr h) {
        if(GetForegroundWindow()!=h)return;
        Input[] keys={KeyEvent(91,0,1),KeyEvent(72,0,0),KeyEvent(72,0,2),KeyEvent(91,0,3)};
        SendInput(4,keys,Marshal.SizeOf(typeof(Input)));
    }
    public static async Task<Target> Practice(){
        using(var app=Process.Start(Application.ExecutablePath,"--practice")){
            for(int i=0;i<55;i++){
                await Task.Delay(110);app.Refresh();
                if(app.HasExited)break;
                if(app.MainWindowHandle!=IntPtr.Zero){
                    var t=Identify(app.MainWindowHandle);if(t!=null)return t;
                }
            }
        }
        throw new InvalidOperationException("Practice window not ready.");
    }
    static string Normal(string s){return s.Trim().ToLowerInvariant();}
    static IEnumerable<string> Shortcuts(string root){
        if(!Directory.Exists(root))yield break;
        var dirs=new Queue<string>();dirs.Enqueue(root);
        while(dirs.Count>0){
            var d=dirs.Dequeue();string[] files,children;
            try{files=Directory.GetFiles(d,"*.lnk");children=Directory.GetDirectories(d);}catch{continue;}
            foreach(var f in files)yield return f;
            foreach(var c in children)try{if((File.GetAttributes(c)&FileAttributes.ReparsePoint)==0)dirs.Enqueue(c);}catch{}
        }
    }
    static bool SafeShortcut(string path){
        // Start menu entries can launch scripts or commands. Require a normal installed executable and no command-line arguments.
        object shell=null,link=null;
        try{
            var type=Type.GetTypeFromProgID("WScript.Shell");if(type==null)return false;
            shell=Activator.CreateInstance(type);
            link=type.InvokeMember("CreateShortcut",System.Reflection.BindingFlags.InvokeMethod,null,shell,new object[]{path});
            var t=link.GetType();
            string exe=(string)t.InvokeMember("TargetPath",System.Reflection.BindingFlags.GetProperty,null,link,null);
            string args=(string)t.InvokeMember("Arguments",System.Reflection.BindingFlags.GetProperty,null,link,null);
            return String.IsNullOrWhiteSpace(args)&&Path.IsPathRooted(exe)&&File.Exists(exe)&&
              String.Equals(Path.GetExtension(exe),".exe",StringComparison.OrdinalIgnoreCase)&&
              TaskSafety.AppName(Path.GetFileNameWithoutExtension(exe))&&
              !new[]{"rundll32","mshta","wscript","cscript","msiexec","regsvr32","control","explorer","runas","wmic","bash","wsl","python","node","java","sh","schtasks","mmc"}.Contains(Path.GetFileNameWithoutExtension(exe).ToLowerInvariant());
        }catch{return false;}
        finally{if(link!=null&&Marshal.IsComObject(link))Marshal.FinalReleaseComObject(link);if(shell!=null&&Marshal.IsComObject(shell))Marshal.FinalReleaseComObject(shell);}
    }
    public static async Task<Target> OpenApp(string name,CancellationToken token){
        if(!TaskSafety.AppName(name))throw new InvalidOperationException("Use an installed application name, not a command or path.");
        var wanted=Normal(name);var all=Windows();
        var matches=all.Where(t=>String.Equals(t.ProcessName,name,StringComparison.OrdinalIgnoreCase)||(Apps.Profile(t)!="Desktop"&&String.Equals(Apps.Profile(t),name,StringComparison.OrdinalIgnoreCase))).ToList();
        if(matches.Count==1)return matches[0];
        if(matches.Count>1)throw new InvalidOperationException("Several windows match. Use switch to and the window title.");
        // Built-in tools use fixed paths. Other apps must match a unique Start menu shortcut.
        string path=null;
        if(wanted=="notepad"||wanted=="calculator")path=Path.Combine(Environment.SystemDirectory,wanted=="notepad"?"notepad.exe":"calc.exe");
        else if(wanted=="explorer"||wanted=="file explorer")path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
        else{
            var found=new[]{Environment.GetFolderPath(Environment.SpecialFolder.Programs),Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms)}
                .SelectMany(Shortcuts).Where(f=>String.Equals(Path.GetFileNameWithoutExtension(f),name,StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if(found.Length!=1)throw new InvalidOperationException("No unique Start menu match for "+name+". Use its exact installed shortcut name.");
            if(!SafeShortcut(found[0]))throw new InvalidOperationException("Shortcut requires arguments or a non-app target. Open it yourself and select its window.");
            path=found[0];
        }
        token.ThrowIfCancellationRequested();
        var known=all.Select(t=>t.Handle).ToList();
        using(var started=Process.Start(new ProcessStartInfo(path){UseShellExecute=true})){
            for(int i=0;i<50;i++){
                await Task.Delay(180,token);
                var active=Current();
                if(active!=null&&!known.Contains(active.Handle)&&
                    (String.Equals(active.ProcessName,name,StringComparison.OrdinalIgnoreCase)||
                     (Apps.Profile(active)!="Desktop"&&String.Equals(Apps.Profile(active),name,StringComparison.OrdinalIgnoreCase))||
                     active.Name.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0||
                     (wanted=="calculator"&&active.Name.IndexOf("Calculator",StringComparison.OrdinalIgnoreCase)>=0)||
                     (wanted.Contains("explorer")&&active.ProcessName=="explorer")))return active;
                if(started!=null){
                    try{started.Refresh();var t=Identify(started.MainWindowHandle);
                        if(t!=null&&!known.Contains(t.Handle)&&t.Pid==started.Id)return t;}catch{}
                }
            }
        }
        throw new InvalidOperationException("Launch requested. No verified matching window appeared. Select the app manually.");
    }
    public static async Task<bool> CloseApp(Target t,CancellationToken token){
        Check(t);token.ThrowIfCancellationRequested();
        if(!PostMessage(t.Handle,0x0010,IntPtr.Zero,IntPtr.Zero))throw new InvalidOperationException("Windows refused to close the app.");
        for(int i=0;i<25;i++){
            await Task.Delay(100,token);
            if(!IsWindowVisible(t.Handle))return true;
            if(GetForegroundWindow()!=t.Handle)return false;
        }
        return !IsWindowVisible(t.Handle);
    }
    public static void Launch(string name) {
        string path=name=="calculator"?"calc.exe":name=="notepad"?"notepad.exe":null;
        if(path==null&&name!="explorer"&&name!="file explorer")throw new InvalidOperationException("Choose an installed application.");
        Process.Start(path==null?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"):Path.Combine(Environment.SystemDirectory,path));
    }
 }
}
