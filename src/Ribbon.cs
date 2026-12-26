using System;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
namespace Minnal {
 // Keep a full keyboard-accessible command surface even when the main panel is folded.
 internal class Ribbon:Form {
    TextBox field;
    Label cue;
    Button mic;
    readonly Action<string,bool> submit;
    public Ribbon(Action<string,bool> send, Action<string> voice, Action cancel){
        submit=send;
        FormBorderStyle=FormBorderStyle.None;TopMost=true;ShowInTaskbar=false;KeyPreview=true;
        StartPosition=FormStartPosition.Manual;BackColor=PaintKit.Night;AutoScaleMode=AutoScaleMode.None;
        ClientSize=new Size(578,61);DoubleBuffered=true;Opacity=.975;
        var expand=Make("☰",9,43,delegate{submit(field.Text,false);});
        expand.AccessibleName="Open full panel";expand.FlatAppearance.BorderSize=0;
        expand.Text="";expand.BackColor=Color.Transparent;
        expand.Paint+=delegate(object o,PaintEventArgs e){PaintKit.Bolt(e.Graphics,1,1,39);};
        field=new TextBox{BorderStyle=BorderStyle.None,Bounds=new Rectangle(67,20,302,27),BackColor=PaintKit.Card,ForeColor=Color.White,Font=new Font("Segoe UI",11),MaxLength=2000,AccessibleName="Command"};
        Controls.Add(field);
        cue=new Label{Text="Ask Minnal to do something",AutoEllipsis=true,Bounds=new Rectangle(67,15,300,31),TextAlign=ContentAlignment.MiddleLeft,BackColor=PaintKit.Card,ForeColor=PaintKit.Gray,Font=new Font("Segoe UI",10)};
        Controls.Add(cue);cue.BringToFront();
        cue.Click+=delegate{field.Focus();};field.TextChanged+=delegate{cue.Visible=field.Text.Length==0;};
        mic=Make("Mic",389,57,delegate{voice(field.Text);});
        var run=Make("Run",452,58,delegate{submit(field.Text,true);});
        run.BackColor=PaintKit.Mint;run.ForeColor=PaintKit.Night;
        var more=Make("•••",516,50,delegate{submit(field.Text,false);});more.AccessibleName="Expand options and settings";
        KeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.KeyCode==Keys.Enter){e.SuppressKeyPress=true;submit(field.Text,true);}
            if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;cancel();}
            if(e.Control&&e.KeyCode==Keys.D){e.SuppressKeyPress=true;voice(field.Text);}
        };
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(e.CloseReason==CloseReason.UserClosing){e.Cancel=true;submit(field.Text,false);}};
        PaintKit.Shape(this,30);
    }
    Button Make(string title,int x,int w,EventHandler handler){
        var b=new PanelButton{Text=title,FlatStyle=FlatStyle.Flat,BackColor=PaintKit.Soft,ForeColor=Color.White,Bounds=new Rectangle(x,10,w,41),Font=new Font("Segoe UI",9,FontStyle.Bold),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.Click+=handler;Controls.Add(b);PaintKit.Shape(b,20);return b;
    }
    public void Open(Rectangle area,int dock,string text,bool listening,string target){
        Location=new Point(Island.PanelX(area,Width,dock),area.Top+10);
        field.Text=text;cue.Visible=text.Length==0;
        cue.Text=String.IsNullOrEmpty(target)?"Type a request   ·   ••• for controls":"Ask about "+target;
        mic.Text=listening?"Mute":"Mic";Show();Activate();field.Focus();field.SelectAll();
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);PaintKit.Surface(e.Graphics,ClientRectangle,30);
        using(var brush=new SolidBrush(PaintKit.Card))
        using(var box=PaintKit.Round(new Rectangle(52,9,330,43),21))e.Graphics.FillPath(brush,box);
    }
 }
}
