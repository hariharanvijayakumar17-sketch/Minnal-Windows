using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Minnal {
 // Native keyboard behaviour, high-contrast text and rounded, custom painted faces.
 internal class PanelButton:Button {
    bool over,held;
    public PanelButton(){DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){over=true;Invalidate();base.OnMouseEnter(e);}
    protected override void OnMouseLeave(EventArgs e){over=false;held=false;Invalidate();base.OnMouseLeave(e);}
    protected override void OnMouseDown(MouseEventArgs e){held=true;Invalidate();base.OnMouseDown(e);}
    protected override void OnMouseUp(MouseEventArgs e){held=false;Invalidate();base.OnMouseUp(e);}
    protected override void OnPaint(PaintEventArgs e){
        if(String.IsNullOrEmpty(Text)){base.OnPaint(e);return;}
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        var r=new Rectangle(1,1,Width-3,Height-3);
        Color face=Enabled?BackColor:Color.FromArgb(39,41,51);
        bool accent=face==PaintKit.Mint;
        if(held)face=ControlPaint.Dark(face,.08f);
        else if(over&&Enabled)face=ControlPaint.Light(face,.09f);
        using(var path=PaintKit.Round(r,Math.Min(16,Height/2-1)))
        using(var fill=new LinearGradientBrush(r,accent?Color.FromArgb(157,255,224):ControlPaint.Light(face,.05f),accent?Color.FromArgb(85,220,208):face,84f))
        using(var edge=new Pen(Focused&&ShowFocusCues?Color.White:Color.FromArgb(45,255,255,255),1)){
            g.FillPath(fill,path);g.DrawPath(edge,path);
        }
        TextRenderer.DrawText(g,Text,Font,ClientRectangle,Enabled?ForeColor:Color.FromArgb(140,146,160),TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
    }
 }
 internal class PanelSelect:ComboBox {
    public PanelSelect(){DrawMode=DrawMode.OwnerDrawFixed;ItemHeight=23;}
    protected override void OnDrawItem(DrawItemEventArgs e){
        bool focus=(e.State&DrawItemState.Selected)!=0;
        using(var brush=new SolidBrush(focus?Color.FromArgb(65,68,87):PaintKit.Card))e.Graphics.FillRectangle(brush,e.Bounds);
        if(e.Index>=0 && e.Index<Items.Count){
            Rectangle r=e.Bounds;r.Inflate(-6,0);
            TextRenderer.DrawText(e.Graphics,GetItemText(Items[e.Index]),Font,r,Enabled?Color.White:PaintKit.Gray,
                TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }
    }
 }
}
