using System;
using System.Linq;
using System.Drawing;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;
using System.Threading.Tasks;
using System.Threading;
using System.Diagnostics;

namespace Minnal {
 public class Options {
    public string GoogleKey="",NvidiaKey="",GoogleModel=Provider.Gemini,NvidiaModel=Provider.Nvidia;
    public bool Save,Detail,Speak;
    public int Pace=1, Hotkey=0;
    public string Instructions="";
    public static int Bound(int x,int max){return Math.Max(0,Math.Min(max,x));}
    public int Limit=12;
    static string FileName {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Minnal","preferences.dat");}}
    public static Options Read(){
        if(!File.Exists(FileName))return new Options();
        return Json.Read<Options>(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(FileName),null,DataProtectionScope.CurrentUser)));
    }
    public void Store(){
        if(!Save){if(File.Exists(FileName))File.Delete(FileName);return;}
        Directory.CreateDirectory(Path.GetDirectoryName(FileName));
        File.WriteAllBytes(FileName,ProtectedData.Protect(Encoding.UTF8.GetBytes(Json.Write(this)),null,DataProtectionScope.CurrentUser));
    }
 }
 internal class Surface:Form {
    public static Color Ink=Color.FromArgb(23,37,54),Muted=Color.FromArgb(70,88,109),Accent=Color.FromArgb(0,104,92),Soft=Color.FromArgb(227,237,238);
    public Surface(){
        Font=new Font("Segoe UI",10);ForeColor=Ink;BackColor=Color.FromArgb(246,248,250);
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;KeyPreview=true;AutoScroll=true;
    }
    protected T Put<T>(T c,int x,int y,int w,int h) where T:Control {
        c.SetBounds(x,y,w,h); Controls.Add(c);return c;
    }
    protected Label Caption(string s,int x,int y,int w,int h,bool bold=false){
        return Put(new Label{Text=s,UseMnemonic=false,TextAlign=ContentAlignment.MiddleLeft,ForeColor=bold?Ink:Muted,Font=new Font("Segoe UI",bold?10:9,bold?FontStyle.Bold:FontStyle.Regular)},x,y,w,h);
    }
    protected Button Btn(string title,int x,int y,int w,EventHandler action,bool primary=false) {
        var b=Put(new PanelButton{Text=title,FlatStyle=FlatStyle.Flat,BackColor=primary?Accent:Soft,ForeColor=primary?Color.White:Ink,Cursor=Cursors.Hand,Font=new Font("Segoe UI Semibold",10)},x,y,w,36);
        b.FlatAppearance.BorderSize=0;b.Click+=action;return b;
    }
    protected TextBox Field(string text,int y,bool password){
        return Put(new TextBox{Text=text,UseSystemPasswordChar=password,BorderStyle=BorderStyle.FixedSingle},24,y,472,27);
    }
 }
 internal class Settings:Surface {
    public Options Result;
    public Settings(Options o,int used){
        SuspendLayout();
        Text="Minnal   /   Connections"; ClientSize=new Size(520,654);StartPosition=FormStartPosition.CenterParent;
        Caption("Gemini API key",24,14,230,24,true);
        var g=Field(o.GoogleKey,42,true);
        Caption("Google model ID",24,73,230,21);var gm=Field(o.GoogleModel,96,false);
        Caption("NVIDIA API key",24,136,230,24,true);
        var n=Field(o.NvidiaKey,164,true);
        Caption("NVIDIA vision model ID",24,195,300,21);var nm=Field(o.NvidiaModel,218,false);
        var save=Put(new CheckBox{Text="Remember settings for this Windows user (DPAPI)",Checked=o.Save},24,258,472,26);
        var detail=Put(new CheckBox{Text="Higher detail for small text  ·  1600 px instead of 1024 px",Checked=o.Detail},24,289,477,26);
        Caption("Request limit per launch  ·  "+used+" already used",24,321,350,32);
        var cap=Put(new NumericUpDown{Minimum=1,Maximum=100,Value=o.Limit},403,324,93,28);
        Caption("Use an unbilled project for zero spend. Providers can process your prompts and shared window images. Never share private screens.",24,357,468,57);
        Caption("Action speed",24,415,210,24,true);Caption("Open panel",267,415,230,24,true);
        var speed=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},24,441,222,28);
        speed.Items.AddRange(new object[]{"Fast","Balanced","Deliberate"});speed.SelectedIndex=Options.Bound(o.Pace,2);
        var hot=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},267,441,229,28);
        hot.Items.AddRange(new object[]{"Ctrl + Alt + Space","Ctrl + Alt + M","Ctrl + Alt + S"});hot.SelectedIndex=Options.Bound(o.Hotkey,2);
        Caption("Custom instructions for AI",24,480,246,24,true);
        var speak=Put(new CheckBox{Text="Read replies aloud",Checked=o.Speak},290,480,196,24);
        var rules=Put(new TextBox{Text=o.Instructions,Multiline=true,MaxLength=480,ScrollBars=ScrollBars.Vertical},24,510,472,68);
        Btn("Cancel",244,598,104,delegate{Close();});
        Btn("Apply",359,598,137,delegate{
            var next=new Options{GoogleKey=g.Text.Trim(),NvidiaKey=n.Text.Trim(),GoogleModel=gm.Text.Trim(),NvidiaModel=nm.Text.Trim(),Pace=speed.SelectedIndex,Hotkey=hot.SelectedIndex,Instructions=rules.Text,Speak=speak.Checked,Limit=(int)cap.Value,Save=save.Checked,Detail=detail.Checked};
            try{next.Store();Result=next;DialogResult=DialogResult.OK;}catch{MessageBox.Show("Could not save settings. Check the local preferences file.");}
        },true);
        ResumeLayout(false);PerformLayout();
    }
 }
 internal class Preview:Control {
    public Bitmap Frame;
    public Step Proposal;
    public string Note="Choose a window or try “open notepad”";
    public Action Corrected;
    public Preview(){DoubleBuffered=true;BackColor=Surface.Ink;}
    Rectangle Fit(){
        if(Frame==null||Width<12||Height<12)return Rectangle.Empty;
        float s=Math.Min((Width-12f)/Frame.Width,(Height-12f)/Frame.Height);
        int w=(int)(Frame.Width*s),h=(int)(Frame.Height*s);
        return new Rectangle((Width-w)/2,(Height-h)/2,w,h);
    }
    public void UpdateFrame(Bitmap image,Step p){
        Frame=image;Proposal=p;Cursor=p!=null && p.IsPoint?Cursors.Cross:Cursors.Default;Invalidate();
    }
    protected override void OnMouseDown(MouseEventArgs e){
        var r=Fit();
        if(Proposal==null||!Proposal.IsPoint||r.Width<2||r.Height<2||!r.Contains(e.Location))return;
        int nx=(int)Math.Round((e.X-r.Left)*1000.0/(r.Width-1)),ny=(int)Math.Round((e.Y-r.Top)*1000.0/(r.Height-1));
        if(Proposal.HasEnd&&(e.Button==MouseButtons.Right||(ModifierKeys&Keys.Shift)!=0)){Proposal.x2=nx;Proposal.y2=ny;}
        else{Proposal.x=nx;Proposal.y=ny;}
        Proposal.label="Manual target";Proposal.reason="Adjusted in preview.";Corrected();Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;var r=Fit();
        if(Frame==null){
            using(var font=new Font("Segoe UI Semibold",13))
                TextRenderer.DrawText(g,Note,font,ClientRectangle,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
            return;
        }
        if(r.Width<2||r.Height<2)return;
        g.DrawImage(Frame,r);
        if(Proposal==null||!Proposal.IsPoint)return;
        var x=r.Left+Step.Pixel(Proposal.x.Value,r.Width);var y=r.Top+Step.Pixel(Proposal.y.Value,r.Height);
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using(var black=new Pen(Color.Black,5))g.DrawEllipse(black,x-11,y-11,22,22);
        using(var mint=new Pen(Color.FromArgb(66,255,207),3))g.DrawEllipse(mint,x-11,y-11,22,22);
        g.FillEllipse(Brushes.Red,x-3,y-3,6,6);
        if(Proposal.HasEnd){
            int ex=r.Left+Step.Pixel(Proposal.x2.Value,r.Width),ey=r.Top+Step.Pixel(Proposal.y2.Value,r.Height);
            using(var arrow=new Pen(Color.MediumPurple,4)){arrow.EndCap=System.Drawing.Drawing2D.LineCap.ArrowAnchor;g.DrawLine(arrow,x,y,ex,ey);}
            g.DrawEllipse(Pens.BlueViolet,ex-7,ey-7,14,14);
        }
    }
 }
}
