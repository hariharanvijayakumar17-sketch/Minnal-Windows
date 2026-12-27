using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using System.Threading;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Reflection;

[assembly:AssemblyTitle("Minnal")]
[assembly:AssemblyProduct("Minnal for Windows")]
[assembly:AssemblyVersion("0.3.0.0")]
[assembly:AssemblyFileVersion("0.3.0.0")]
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
namespace Minnal {
 internal partial class MainPanel:Surface {
    Options options;
    ComboBox windows,provider,mode;
    CheckBox share;
    Button apply,next,run,stop,zoom,expand,voiceBtn,refresh,settings,lab,clear,clips;
    TextBox prompt,result,plan;
    Preview preview;
    Label stats,state,hint,heading;
    Island island;
    Ribbon ribbon;
    GuideLayer layer;
    Voice voice=new Voice();
    Pins pins=new Pins();
    ToolTip help=new ToolTip{AutoPopDelay=15000};
    bool stopHot,showHot,detail,ready,closing,dragging,steer,quiet;
    Point dragFrom;
    int dock=1;
    Rectangle work;
    float scale=1;
    int count,round,index;
    string timing="",goal="",history="",memory="",requestContext="",queuedSpeech="";
    Target target;
    Step pending;
    Step[] localSteps;
    List<string> seen=new List<string>(),trail=new List<string>();
    Frame frame;
    CancellationTokenSource current;
    bool Busy{get{return current!=null;}}
    bool Guide{get{return mode.SelectedIndex==0;}}
    bool Automatic{get{return mode.SelectedIndex==2;}}
    bool Cloud{get{return provider.SelectedIndex!=0;}}
    bool ImageOn{get{return Cloud&&share.Checked;}}
    int MaxSide{get{return options.Detail?1600:1024;}}
    string[] keys={"Ctrl + Alt + Space","Ctrl + Alt + M","Ctrl + Alt + S"};
    Color muted=PaintKit.Gray;
    Color panel=PaintKit.Night;
    Button ActionButton(string text,int x,int y,int w,EventHandler onClick,bool primary=false){
        var b=Btn(text,x,y,w,onClick);b.BackColor=primary?PaintKit.Mint:PaintKit.Soft;
        b.ForeColor=primary?panel:Color.White;
        b.Font=new Font("Segoe UI",9,FontStyle.Bold);b.Resize+=delegate{PaintKit.Shape(b,12);};PaintKit.Shape(b,12);
        return b;
    }
    Label TextLabel(string text,int x,int y,int w,int h,bool bold=false){
        var l=Caption(text,x,y,w,h,bold);l.BackColor=Color.Transparent;l.ForeColor=bold?Color.White:muted;l.AutoEllipsis=true;return l;
    }
    ComboBox SelectBox(string label,int x,int y,int width,params string[] items){
        var box=Put(new PanelSelect{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=PaintKit.Card,ForeColor=Color.White,AccessibleName=label},x,y,width,30);
        if(items.Length>0){box.Items.AddRange(items);box.SelectedIndex=0;}return box;
    }
    TextBox Readout(string label,int x,int y,int w,int h){
        return Put(new TextBox{BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",10),ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,AccessibleName=label,BackColor=panel,ForeColor=Color.White},x,y,w,h);
    }
    public MainPanel(){
        SuspendLayout();string warning="";
        try{options=Options.Read();if(options==null)throw new Exception();}catch{options=new Options();warning="Saved settings unavailable. ";}
        options.Limit=Math.Max(1,Math.Min(options.Limit,100));options.Hotkey=Options.Bound(options.Hotkey,2);options.Pace=Options.Bound(options.Pace,2);
        AutoScaleMode=AutoScaleMode.None;AutoScroll=false;BackColor=panel;ForeColor=Color.White;TopMost=true;
        FormBorderStyle=FormBorderStyle.None;DoubleBuffered=true;Opacity=.975;Text="Minnal";StartPosition=FormStartPosition.Manual;
        try{Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);}catch{}
        work=Screen.FromPoint(Desktop.Pointer()).WorkingArea;
        ClientSize=new Size(720,574);
        heading=TextLabel("Minnal",61,9,101,36,true);heading.Font=new Font("Segoe UI",15,FontStyle.Bold);
        state=TextLabel("Ready",171,10,204,34);state.ForeColor=PaintKit.Mint;
        settings=ActionButton("Settings",390,9,94,delegate{Configure();});
        lab=ActionButton("Practice",492,9,92,delegate{Practice();});
        var mini=ActionButton("—",592,9,50,delegate{Fold();});
        var quit=ActionButton("×",650,9,50,delegate{Close();});quit.Font=new Font("Segoe UI",15);
        mini.AccessibleName="Minimize to top bar";quit.AccessibleName="Exit";
        prompt=Put(new TextBox{Multiline=true,MaxLength=2000,ScrollBars=ScrollBars.None,BorderStyle=BorderStyle.None,Font=new Font("Segoe UI",12),BackColor=PaintKit.Card,ForeColor=Color.White,AccessibleName="What should Minnal do?"},32,68,456,48);
        voiceBtn=ActionButton("Mic",506,72,77,delegate{ToggleVoice();});
        run=ActionButton("Run   ↵",592,72,108,delegate{Start();},true);
        windows=SelectBox("Target window",20,140,289);windows.DropDownWidth=590;
        refresh=ActionButton("↻",315,135,44,delegate{RefreshWindows(null);});refresh.AccessibleName="Refresh targets";
        provider=SelectBox("Provider",368,140,164,"Local only","Gemini","NVIDIA");
        mode=SelectBox("Action mode",542,140,158,"Guide","Review","Auto");mode.SelectedIndex=1;
        share=Put(new CheckBox{Text="Share window",BackColor=Color.Transparent,ForeColor=Color.White},20,177,157,30);
        clips=ActionButton("Tools",178,174,97,delegate{ToolsMenu();});
        clear=ActionButton("New task",283,174,105,delegate{NewTask();});
        expand=ActionButton("Details",396,174,107,delegate{ResizePanel(!detail);});
        stop=ActionButton("Stop   F8",550,174,150,delegate{Cancel();});stop.ForeColor=Color.FromArgb(255,171,174);
        hint=TextLabel("",21,216,678,26);hint.ForeColor=PaintKit.Violet;
        TextLabel("WINDOW",21,250,198,21,true);TextLabel("PLAN  /  ACTIVITY",418,250,263,21,true);
        preview=Put(new Preview(),20,280,376,144);preview.BackColor=PaintKit.Card;
        plan=Readout("Plan and local activity",418,280,282,144);plan.ForeColor=PaintKit.Gray;
        result=Readout("Response and current action",21,437,679,71);
        apply=ActionButton("Apply once",20,520,127,delegate{Commit(false);},true);
        next=ActionButton("Apply + continue",155,520,165,delegate{Commit(true);});
        zoom=ActionButton("Zoom",328,520,88,delegate{Zoom();});
        stats=TextLabel("",430,519,270,38);stats.TextAlign=ContentAlignment.MiddleRight;
        help.SetToolTip(run,"Enter runs. Shift + Enter adds a line.");
        help.SetToolTip(voiceBtn,"Start or stop Windows speech recognition. For dictation, click the command field and press Win + H.");
        help.SetToolTip(share,"Allow an image of the selected window to be sent with each model request.");
        help.SetToolTip(mode,"Guide draws on screen. Review asks before each step. Auto performs limited navigation, with review for other actions.");
        help.SetToolTip(heading,"Drag to the top left, center or right of a monitor.");
        help.SetToolTip(lab,"Open the offline training window for clicking, typing and dragging.");
        help.SetToolTip(clips,"Coding, writing, browser, document, file and CapCut commands.");
        preview.Corrected=Describe;
        island=new Island(BackFromBar,Cancel);layer=new GuideLayer();
        ribbon=new Ribbon(delegate(string line,bool submit){
            Expand();prompt.Text=line;prompt.Focus();
            if(submit)Start();
        }, delegate(string line){Expand();prompt.Text=line;ToggleVoice();},Cancel);
        var cue=Put(new Label{BackColor=PaintKit.Card,ForeColor=muted,Text="What would you like to do?",TextAlign=ContentAlignment.MiddleLeft,Font=new Font("Segoe UI",11)},34,70,419,40);
        cue.BringToFront();cue.Click+=delegate{prompt.Focus();};
        prompt.TextChanged+=delegate{cue.Visible=prompt.Text.Length==0;};
        foreach(Control surface in new Control[]{this,heading,state}){
            surface.MouseDown+=delegate(object o,MouseEventArgs e){if(e.Button==MouseButtons.Left){dragging=true;dragFrom=PointToClient(Cursor.Position);}};
            surface.MouseMove+=delegate{if(dragging)Location=new Point(Cursor.Position.X-dragFrom.X,Cursor.Position.Y-dragFrom.Y);};
            surface.MouseUp+=delegate{if(dragging){dragging=false;work=Screen.FromPoint(Cursor.Position).WorkingArea;dock=Options.Bound((Cursor.Position.X-work.Left)*3/work.Width,2);Snap();}};
        }
        windows.SelectedIndexChanged+=delegate{if(ready&&!Busy){share.Checked=false;memory="";ClearPlan();}};
        provider.SelectedIndexChanged+=delegate{if(ready&&!Busy){share.Checked=false;memory="";ClearPlan();}};
        share.CheckedChanged+=delegate{if(ready&&!Busy){memory="";ClearPlan();}};
        mode.SelectedIndexChanged+=delegate{if(ready&&!Busy)ClearPlan();};
        prompt.TextChanged+=delegate{if(ready&&!Busy)ClearPlan();};
        Shown+=delegate{
            Register();RefreshWindows(Desktop.Current());ready=true;ClearPlan();
            if(warning!="")Status(warning);
            prompt.Focus();
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){
            if(Busy){closing=true;Cancel();e.Cancel=true;return;}
            closing=true;ready=false;voice.Dispose();ClearObservation();Drop();layer.Dispose();island.Dispose();ribbon.Dispose();help.Dispose();
            for(int i=1;i<=5;i++)Desktop.UnregisterHotKey(Handle,i);
        };
        using(var g=CreateGraphics())scale=Math.Max(0.8f,Math.Min(g.DpiX/96f,Math.Min((work.Height-22)/574f,(work.Width-12)/720f)));
        if(Math.Abs(scale-1)>.01){Scale(new SizeF(scale,scale));foreach(Control c in Controls)c.Font=new Font(c.Font.FontFamily,c.Font.Size*scale*96f/DeviceScale(),c.Font.Style);}
        ResumeLayout(false);ResizePanel(false);
    }
    float DeviceScale(){using(var g=CreateGraphics())return g.DpiX;}
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);var g=e.Graphics;PaintKit.Surface(g,ClientRectangle,(int)(22*scale));g.ScaleTransform(scale,scale);
        PaintKit.Bolt(g,20,12,31);
        using(var b=new SolidBrush(PaintKit.Card))using(var p=PaintKit.Round(new Rectangle(20,56,474,70),15))g.FillPath(b,p);
        using(var pen=new Pen(PaintKit.Soft)){g.DrawLine(pen,20,247,700,247);g.DrawLine(pen,404,274,404,422);}
    }
    void Snap(){Location=new Point(Island.PanelX(work,Width,dock),work.Top+10);}
    void ResizePanel(bool full){
        detail=full;expand.Text=full?"Less":"Details";
        ClientSize=new Size((int)(720*scale),(int)((full?574:246)*scale));PaintKit.Shape(this,(int)(22*scale));Snap();Invalidate();
    }
    void Register(){
        for(int i=1;i<=5;i++)Desktop.UnregisterHotKey(Handle,i);
        showHot=Desktop.RegisterHotKey(Handle,1,0x4003,new uint[]{32,77,83}[options.Hotkey]);
        stopHot=Desktop.RegisterHotKey(Handle,2,0x4000,119);
        bool steerKey=Desktop.RegisterHotKey(Handle,3,0x4000,120);
        bool pinsOK=Desktop.RegisterHotKey(Handle,4,0x4007,49)&Desktop.RegisterHotKey(Handle,5,0x4007,50);
        help.SetToolTip(state,(showHot?keys[options.Hotkey]:"Open shortcut unavailable")+(stopHot?"  ·  F8 stops":"  ·  Stop shortcut unavailable")+(steerKey?"  ·  F9 steers":"  ·  F9 unavailable")+(pinsOK?"":"  ·  Pin keys unavailable"));
    }
    protected override void WndProc(ref Message m){
        if(m.Msg==0x312&&ready){
            int k=m.WParam.ToInt32();
            if(k==2){if(!Enabled&&ActiveForm!=null&&ActiveForm!=this)ActiveForm.Close();Cancel();return;}
            if(!Enabled||!island.Enabled)return;
            if(k==3||(k==1&&Busy)){Steer();return;}
            if(k==1){
                var w=Desktop.Current();
                if(w==null&&Visible){Fold();return;}
                work=Screen.FromPoint(Desktop.Pointer()).WorkingArea;Snap();Expand();
                if(w!=null&&!w.Same(windows.SelectedItem as Target))RefreshWindows(w);prompt.SelectAll();prompt.Focus();return;
            }
            if(k>=4&&k<=5&&!Busy){
                var t=Desktop.Current();if(t==null)return;
                try{
                    Desktop.Pin(pins,t,k==4);
                    if(!t.Same(windows.SelectedItem as Target))RefreshWindows(t);
                    ClearPlan();ribbon.Hide();Hide();island.Display(k==4?"A pinned   ·   Ctrl+Shift+Alt+2 for B":"B pinned   ·   drag A to B",work,dock,false,voice.On);
                }catch(Exception err){Expand();Status(err.Message);}
                return;
            }
        }
        base.WndProc(ref m);
    }
    protected override void OnKeyDown(KeyEventArgs e){
        if(e.KeyCode==Keys.Escape){Cancel();e.SuppressKeyPress=true;}
        if(e.Control&&e.KeyCode==Keys.D){e.SuppressKeyPress=true;ToggleVoice();}
        if(e.KeyCode==Keys.Enter&&!e.Shift&&(prompt.Focused||e.Control)){e.SuppressKeyPress=true;Start();}
        base.OnKeyDown(e);
    }
    void RefreshWindows(Target wanted){
        bool was=ready;ready=false;windows.BeginUpdate();windows.Items.Clear();windows.Items.Add("Choose a window");windows.SelectedIndex=0;
        foreach(var t in Desktop.Windows()){
            int i=windows.Items.Add(t);if(t.Same(wanted))windows.SelectedIndex=i;
        }
        windows.EndUpdate();share.Checked=false;memory="";ready=was;ClearPlan();
    }
    void Configure(){
        StopVoice();ClearPlan();
        using(var dialog=new Settings(options,count)){
            if(dialog.ShowDialog(this)==DialogResult.OK){
                options=dialog.Result;memory="";Register();ClearPlan();Status("Settings applied. Choose a provider and try a short request.");
            }
        }
    }
    async void Practice(){
        StopVoice();NewTask();provider.SelectedIndex=0;mode.SelectedIndex=1;
        try{
            var t=await Desktop.Practice();
            if(t==null||Busy||closing)return;
            RefreshWindows(t);Expand();prompt.Text="click Start then type Hello Minnal";prompt.Focus();
            Status("Click Run, then approve each step to try the practice window. No API key is needed.");
        }catch{Status("Open Minnal.exe --practice and select the new window.");}
    }
    void ToolsMenu(){
        var menu=new ContextMenuStrip();
        menu.Items.Add("Code draft with AI",null,delegate{prompt.Text="/code ";prompt.Focus();prompt.SelectionStart=prompt.Text.Length;});
        menu.Items.Add("Write or revise with AI",null,delegate{prompt.Text="/draft ";prompt.Focus();prompt.SelectionStart=prompt.Text.Length;});
        menu.Items.Add("Open draft editor",null,delegate{EditDraft();});
        menu.Items.Add("Revise current draft with AI",null,delegate{BeginRevision();});
        menu.Items.Add("Swap with previous draft",null,delegate{SwapDraft();}).Enabled=priorDraft!="";
        menu.Items.Add(new ToolStripSeparator());
        string selected=Apps.Profile(windows.SelectedItem as Target);
        foreach(var app in Apps.Maps.OrderByDescending(t=>t.Key==selected)){
            var sub=new ToolStripMenuItem(app.Key);
            foreach(var pair in app.Value){
                string name=pair.Key;
                sub.DropDownItems.Add(name+"     "+pair.Value.ToUpperInvariant(),null,delegate{prompt.Text=name;prompt.Focus();});
            }
            menu.Items.Add(sub);
        }
        menu.Items.Add("CapCut timeline…",null,delegate{BeginInvoke((Action)ClipMenu);});
        menu.Closed+=delegate{BeginInvoke((Action)delegate{menu.Dispose();});};
        menu.Show(clips,0,clips.Height);
    }
    void ClipMenu(){
        var menu=new ContextMenuStrip();
        foreach(var entry in Recipe.Edits){
            var name=entry.Key;
            ToolStripItemCollection group=menu.Items;
            if(menu.Items.Count>8){
                if(menu.Items.Count==9)menu.Items.Add(new ToolStripMenuItem("More editing tools"));
                group=((ToolStripMenuItem)menu.Items[9]).DropDownItems;
            }
            group.Add(name+"    ·    "+entry.Value.ToUpperInvariant(),null,delegate{prompt.Text="CapCut "+name;prompt.Focus();});
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Drag A to B",null,delegate{prompt.Text="drag A to B";Status("Pin the source and destination in the selected window with Ctrl+Shift+Alt+1 and Ctrl+Shift+Alt+2. Review before applying.");});
        menu.Items.Add("Mark range between A and B",null,delegate{prompt.Text="CapCut mark range A to B";prompt.Focus();});
        menu.Items.Add("Split at A and B",null,delegate{prompt.Text="CapCut isolate A to B";prompt.Focus();});
        menu.Items.Add("Split, advance a frame",null,delegate{prompt.Text="split clip then next frame";prompt.Focus();});
        menu.Closed+=delegate{BeginInvoke((Action)delegate{menu.Dispose();});};
        menu.Show(clips,0,clips.Height);
    }
    void Zoom(){
        if(Busy)return;
        if(latestDraft!=""&&pending==null){EditDraft();return;}
        if(frame==null)return;
        using(var dialog=new Form{Text="Minnal   /   Left click adjusts start, right click adjusts end   ·   Esc to return",StartPosition=FormStartPosition.CenterParent,KeyPreview=true,WindowState=FormWindowState.Maximized})
        using(var enlarged=new Preview{Dock=DockStyle.Fill}){
            enlarged.UpdateFrame(frame.Image,pending);
            enlarged.Corrected=delegate{preview.Invalidate();Describe();};
            dialog.Controls.Add(enlarged);dialog.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.KeyCode==Keys.Escape)dialog.Close();};
            dialog.ShowDialog(this);
        }
    }
    [STAThread] public static void Main(string[] args){
        try{if(!Desktop.SetProcessDpiAwarenessContext(new IntPtr(-4)))Desktop.SetProcessDPIAware();}catch{Desktop.SetProcessDPIAware();}
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
        if(args.Contains("--practice")){Application.Run(new Training());return;}
        using(var main=new MainPanel())Application.Run(main);
    }
 }
}
