using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Runtime.InteropServices;

using System.Windows.Forms;
using System.Threading;
using System.Threading.Tasks;

namespace Minnal {
 internal class Target {
    public IntPtr Handle;
    public uint Pid;
    public string Name,ProcessName;
    public bool Editor {get{return String.Equals(ProcessName,"capcut",StringComparison.OrdinalIgnoreCase);}}
    public bool Same(Target other){return other!=null&&other.Pid==Pid&&other.Handle==Handle;}
    public override string ToString(){return Name;}
 }
 internal class Frame:IDisposable {
    public Rectangle Bounds;
    public Bitmap Image;
    public IntPtr Focus;
    public string Title;
    public string Encode(){
        using(var s=new MemoryStream()) {
            Image.Save(s,ImageFormat.Jpeg);
            return Convert.ToBase64String(s.ToArray());
        }
    }
    public void Dispose() { Image.Dispose(); }
    static byte[] SampleRows(Bitmap picture){
        int w=picture.Width,h=picture.Height;
        var samples=new byte[((w+4)/5)*((h+4)/5)*3];
        int bytes=picture.PixelFormat==PixelFormat.Format24bppRgb?3:4;
        var row=new byte[w*bytes];
        var data=picture.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,picture.PixelFormat);
        try{
            int dest=0;
            for(int y=0;y<h;y+=5){
                Marshal.Copy(IntPtr.Add(data.Scan0,y*data.Stride),row,0,row.Length);
                for(int i=0;i<row.Length;i+=5*bytes){
                    samples[dest++]=row[i];samples[dest++]=row[i+1];samples[dest++]=row[i+2];
                }
            }
            return samples;
        }finally{picture.UnlockBits(data);}
    }
    public bool Similar(Frame other,Step p) {
        if(other.Title!=Title || other.Bounds!=Bounds || Image.Size!=other.Image.Size)return false;
        int changed=0,total=0,near=0;
        int x0=p.IsPoint?Step.Pixel(p.x.Value,Image.Width):0,y0=p.IsPoint?Step.Pixel(p.y.Value,Image.Height):0;
        int x1=p.HasEnd?Step.Pixel(p.x2.Value,Image.Width):0,y1=p.HasEnd?Step.Pixel(p.y2.Value,Image.Height):0;
        var left=SampleRows(Image);var right=SampleRows(other.Image);
        int offset=0;
        for(int y=0;y<Image.Height;y+=5)for(int x=0;x<Image.Width;x+=5,offset+=3) {
            if(Math.Abs(left[offset]-right[offset])+Math.Abs(left[offset+1]-right[offset+1])+Math.Abs(left[offset+2]-right[offset+2])>85){
                changed++;
                if(p.IsPoint && Math.Abs(x-x0)<22 && Math.Abs(y-y0)<17)near++;
                if(p.HasEnd && Math.Abs(x-x1)<22 && Math.Abs(y-y1)<17)near++;
            }
            total++;
        }
        return near<5 && changed<=total*0.009;
    }
 }

 internal class Pins {
    Target window;
    Rectangle area;
    Point? a,b;
    public void Reset(){window=null;a=b=null;}
    public void Set(Target selected,Rectangle bounds,Point point,bool first){
        if(selected==null||!bounds.Contains(point))throw new InvalidOperationException("Position your pointer inside the target window.");
        if(window==null||!window.Same(selected)||bounds!=area)Reset();
        window=selected;area=bounds;
        var n=new Point((int)Math.Round(1000.0*(point.X-area.Left)/(area.Width-1)),(int)Math.Round(1000.0*(point.Y-area.Top)/(area.Height-1)));
        if(first)a=n;else b=n;
    }
    public Step Get(Step s,Target t,Rectangle bounds){
        bool drag=s.text=="drag";
        Point? start=s.text=="b"?b:a;
        if(window==null||!window.Same(t)||area!=bounds||start==null||(drag&&(b==null||b==a)))
            throw new InvalidOperationException("Pin positions in this window with Ctrl+Shift+Alt+1 and Ctrl+Shift+Alt+2 first.");
        var step=new Step{action=drag?"drag":s.label=="point"?"point":"click",x=start.Value.X,y=start.Value.Y,label=drag?"A to B":"Pin "+s.text.ToUpperInvariant()};
        if(drag){step.x2=b.Value.X;step.y2=b.Value.Y;}
        return step;
    }
 }
}
