using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace Minnal {
 internal static class PaintKit {
    public static Color Night=Color.FromArgb(25,25,31), Card=Color.FromArgb(39,39,47), Soft=Color.FromArgb(51,51,62), Gray=Color.FromArgb(187,188,202), Mint=Color.FromArgb(115,239,206), Violet=Color.FromArgb(188,173,255);
    public static GraphicsPath Round(Rectangle rect,int r){
        var p=new GraphicsPath();int d=Math.Min(r*2,Math.Min(rect.Width,rect.Height));
        p.AddArc(rect.Left,rect.Top,d,d,180,90);p.AddArc(rect.Right-d,rect.Top,d,d,270,90);
        p.AddArc(rect.Right-d,rect.Bottom-d,d,d,0,90);p.AddArc(rect.Left,rect.Bottom-d,d,d,90,90);p.CloseFigure();return p;
    }
    public static void Shape(Control c,int radius){
        if(c.Width<2||c.Height<2)return;
        var old=c.Region;
        using(var p=Round(c.ClientRectangle,radius))c.Region=new Region(p);
        if(old!=null)old.Dispose();
    }
    static Bitmap icon;
    public static void Surface(Graphics g,Rectangle area,int radius) {
        if(area.Width<5||area.Height<5)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        area.Inflate(-1,-1);
        using(var path=Round(area,radius))
        using(var face=new LinearGradientBrush(area,Color.FromArgb(43,52,68),Color.FromArgb(28,27,41),22f))
        using(var edges=new LinearGradientBrush(area,Color.FromArgb(167,220,232),Color.FromArgb(76,70,95),75f)){
            face.InterpolationColors=new ColorBlend{Colors=new[]{Color.FromArgb(44,57,72),Color.FromArgb(26,28,36),Color.FromArgb(29,28,40),Color.FromArgb(48,43,69)},Positions=new[]{0f,.28f,.76f,1f}};
            g.FillPath(face,path);
            using(var pen=new Pen(edges,1.4f))g.DrawPath(pen,path);
        }
    }
    public static void Bolt(Graphics g,int x,int y,int size){
        if(icon==null){
            using(var stream=typeof(PaintKit).Assembly.GetManifestResourceStream("mark.png")){
                if(stream!=null)using(var raw=new Bitmap(stream))icon=new Bitmap(raw);
            }
        }
        if(icon!=null){g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.DrawImage(icon,x,y,size,size);return;}
        g.SmoothingMode=SmoothingMode.AntiAlias;
        var rect=new Rectangle(x,y,size,size);
        using(var gradient=new LinearGradientBrush(rect,Mint,Violet,52f))
        using(var path=Round(rect,size/3))g.FillPath(gradient,path);
        var points=new[]{new Point(55,12),new Point(21,58),new Point(47,58),new Point(39,89),new Point(80,39),new Point(54,39),new Point(65,12)};
        for(int i=0;i<points.Length;i++)points[i]=new Point(x+size*points[i].X/100,y+size*points[i].Y/100);
        using(var b=new SolidBrush(Night))g.FillPolygon(b,points);
    }
 }
 internal class Island:Form {
    Label message;
    Button back,stop;
    public Island(Action steer,Action cancel){
        FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;
        BackColor=PaintKit.Night;ClientSize=new Size(430,50);DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
        message=new Label{ForeColor=Color.White,Font=new Font("Segoe UI",10,FontStyle.Bold),AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,Bounds=new Rectangle(52,5,213,40)};
        Controls.Add(message);back=Chip("Steer",268,69,steer,PaintKit.Soft,Color.White);
        stop=Chip("Stop  F8",342,78,cancel,Color.FromArgb(253,147,149),PaintKit.Night);
        PaintKit.Shape(this,24);Opacity=0.97;message.BackColor=Color.Transparent;
    }
    Button Chip(string label,int x,int w,Action action,Color bg,Color fg){
        var b=new PanelButton{Text=label,BackColor=bg,ForeColor=fg,FlatStyle=FlatStyle.Flat,Bounds=new Rectangle(x,8,w,34),Font=new Font("Segoe UI",9,FontStyle.Bold),Cursor=Cursors.Hand};
        b.FlatAppearance.BorderSize=0;b.Click+=delegate{action();};Controls.Add(b);PaintKit.Shape(b,16);return b;
    }
    public void Display(string text,Rectangle screen,int dock,bool active,bool listening){
        message.Text=text;message.ForeColor=listening?PaintKit.Mint:Color.White;
        back.Text=active?"Steer":"Open";
        stop.Text=active?"Stop  F8":"Clear";
        Location=new Point(PanelX(screen,Width,dock),screen.Top+10);
        if(!Visible)Show();
        Invalidate();
    }
    public static int PanelX(Rectangle r,int width,int dock){
        return r.Left+Math.Max(0,dock==0?10:dock==2?r.Width-width-10:(r.Width-width)/2);
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var v=base.CreateParams;v.ExStyle|=0x08000000|0x80;return v;}}
    protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);PaintKit.Surface(e.Graphics,ClientRectangle,24);PaintKit.Bolt(e.Graphics,10,10,30);}
 }
 // A transparent, non-activating overlay. Only the executor sends real input.
 internal class GuideLayer:Form {
    Point head,tail;
    string note,kind;
    int phase;
    public GuideLayer(){
        ShowInTaskbar=false;TopMost=true;FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;
        BackColor=Color.Fuchsia;TransparencyKey=BackColor;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
    }
    protected override bool ShowWithoutActivation{get{return true;}}
    protected override CreateParams CreateParams{get{var p=base.CreateParams;p.ExStyle|=0x08000000|0x20|0x80000|0x80;return p;}}
    public async Task Draw(Rectangle bounds,Step s,int speed,CancellationToken token,bool hold){
        if(!s.IsPoint)return;
        Bounds=bounds;
        var dest=new Point(Step.Pixel(s.x.Value,bounds.Width),Step.Pixel(s.y.Value,bounds.Height));
        var from=Desktop.Pointer();from.Offset(-bounds.Left,-bounds.Top);
        if(!ClientRectangle.Contains(from))from=new Point(Math.Max(0,dest.X-75),Math.Max(0,dest.Y-50));
        note=String.IsNullOrEmpty(s.label)?"Minnal":s.label;
        tail=s.HasEnd?new Point(Step.Pixel(s.x2.Value,bounds.Width),Step.Pixel(s.y2.Value,bounds.Height)):dest;
        kind=s.action;
        int count=speed==0?4:speed==1?10:18;
        double dx=dest.X-from.X,dy=dest.Y-from.Y;
        double curve=Math.Min(40.0,Math.Sqrt(dx*dx+dy*dy)*.075);
        for(int i=1;i<=count;i++){
            token.ThrowIfCancellationRequested();phase=i;double pos=1-Math.Pow(1.0-i/(double)count,3);
            double arc=4*pos*(1-pos)*curve;
            head=new Point(from.X+(int)Math.Round(dx*pos),Math.Max(0,from.Y+(int)Math.Round(dy*pos-arc)));
            if(!Visible)Show();Refresh();await Task.Delay(14,token);
        }
        if(!hold){await Task.Delay(speed==0?35:speed==1?135:320,token);Hide();}
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var edge=new Pen(PaintKit.Night,6))
        using(var ink=new Pen(PaintKit.Mint,3)){
            if(kind=="box"){
                var rect=Rectangle.FromLTRB(Math.Min(head.X,tail.X),Math.Min(head.Y,tail.Y),Math.Max(head.X,tail.X),Math.Max(head.Y,tail.Y));
                g.DrawRectangle(edge,rect);g.DrawRectangle(ink,rect);
            }else if(kind=="arrow"||kind=="drag"){
                ink.EndCap=LineCap.ArrowAnchor;ink.Width=5;g.DrawLine(edge,head,tail);g.DrawLine(ink,head,tail);
                g.DrawEllipse(ink,tail.X-7,tail.Y-7,14,14);
            }
            int r=16-Math.Min(6,phase);
            g.DrawEllipse(edge,head.X-r,head.Y-r,2*r,2*r);g.DrawEllipse(ink,head.X-r,head.Y-r,2*r,2*r);
            var arrow=new[]{head,new Point(head.X+6,head.Y+27),new Point(head.X+13,head.Y+17),new Point(head.X+25,head.Y+14)};
            g.DrawPolygon(edge,arrow);
            using(var glass=new LinearGradientBrush(new Rectangle(head.X,head.Y,25,27),Color.White,PaintKit.Violet,52f)){
                glass.InterpolationColors=new ColorBlend{Colors=new[]{Color.White,PaintKit.Mint,PaintKit.Violet},Positions=new[]{0f,.50f,1f}};
                g.FillPolygon(glass,arrow);
            }
            using(var rim=new Pen(Color.White,1.25f))g.DrawLines(rim,new[]{arrow[1],arrow[0],arrow[3]});
        }
        using(var f=new Font("Segoe UI",10,FontStyle.Bold)){
            int w=Math.Min(320,TextRenderer.MeasureText(note,f).Width+28);
            var tag=new Rectangle(Math.Max(0,Math.Min(Width-w-2,head.X+20)),head.Y+66<Height?head.Y+26:Math.Max(0,head.Y-50),w,32);
            using(var path=PaintKit.Round(tag,12))using(var brush=new SolidBrush(PaintKit.Night))g.FillPath(brush,path);
            TextRenderer.DrawText(g,note,f,tag,Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
    }
 }
}
