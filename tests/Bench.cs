using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using Minnal;
class Bench {
 static void Time(string name,Action work){
    for(int i=0;i<5;i++)work();
    var values=new double[100];var timer=new Stopwatch();
    for(int i=0;i<values.Length;i++){
        timer.Restart();work();timer.Stop();values[i]=timer.Elapsed.TotalMilliseconds;
    }
    Array.Sort(values);
    Console.WriteLine("{0} | {1:F3} ms | {2:F3} ms",name,values[49],values[94]);
 }
 static void Main(){
    foreach(int size in new[]{1024,1600})
    using(var f=new Frame{Image=new Bitmap(size,size*9/16)}){
        using(var g=Graphics.FromImage(f.Image)){
            g.Clear(Color.White);
            for(int y=0;y<f.Image.Height;y+=24)
                g.DrawString("Minnal    File    Edit    View     01   02   03   04   05   06   07   08   09   10",SystemFonts.MessageBoxFont,Brushes.Black,4,y);
        }
        using(var copy=new Frame{Image=new Bitmap(f.Image)}){
            var step=new Step{action="click",x=250,y=300,label="File"};
            Time(size+" px local view comparison",delegate{if(!f.Similar(copy,step))throw new Exception();});
            Time(size+" px JPEG and Gemini request preparation",delegate{
                using(var req=Provider.Request(true,"example123",Provider.Gemini,"click File","",f.Encode())){}
            });
        }
    }
 }
}
