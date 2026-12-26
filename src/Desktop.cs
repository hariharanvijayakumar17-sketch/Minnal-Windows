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
    static IntPtr Focus(Target t) {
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
        var matches=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,label,PropertyConditionFlags.IgnoreCase));
        Step found=null;
        foreach(AutomationElement element in matches){
            var c=element.Current;
            if(!c.IsEnabled||c.IsOffscreen||c.IsPassword)continue;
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
    public static bool BlockedField(bool editing){
        var f=AutomationElement.FocusedElement;
        if(f==null||f.Current.IsPassword||(editing&&f.Current.ControlType==ControlType.Edit))return true;
        string cls=(f.Current.ClassName??"").ToLowerInvariant();
        string name=(f.Current.Name??"").ToLowerInvariant();
        return cls.Contains("xterm")||cls.Contains("consolewindow")||name=="terminal"||name.StartsWith("terminal ")||name.StartsWith("terminal,");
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
    public static void Launch(string name) {
        string path=name=="calculator"?"calc.exe":name=="notepad"?"notepad.exe":null;
        Process.Start(path==null?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe"):Path.Combine(Environment.SystemDirectory,path));
    }
 }
}
