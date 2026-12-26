using System;
using System.Drawing;
using System.Windows.Forms;

namespace Minnal {
 internal class Training:Surface{
    public Training(){
        Text="Minnal Practice";ClientSize=new Size(628,355);
        Caption("Practice   /   No API required",26,16,556,41,true).Font=new Font("Segoe UI",17,FontStyle.Bold);
        Caption("Try “click Start then type Hello Minnal”. Choose Review or Auto in the top panel.",26,64,582,44);
        var edit=Field("",125,false);edit.Width=415;edit.AccessibleName="Practice text";edit.TabIndex=0;
        var status=Caption("Ready",26,165,571,31,true);
        var button=Btn("Start",471,118,127,delegate{edit.Focus();status.Text="Ready to type";},true);
        button.AccessibleName="Start";edit.TextChanged+=delegate{status.Text="Typed "+edit.Text.Length+" characters";};
        Caption("Pin the mint square with Ctrl + Shift + Alt + 1, the other end with Ctrl + Shift + Alt + 2, then run “drag A to B”.",26,199,569,44);
        var lane=Put(new Panel{BackColor=Soft},26,255,570,64);
        var block=new Panel{AccessibleName="Mint square",AccessibleRole=AccessibleRole.PushButton,BackColor=Accent,Cursor=Cursors.Hand,Bounds=new Rectangle(8,8,48,48)};lane.Controls.Add(block);
        int dx=0;bool moving=false;
        block.MouseDown+=delegate(object obj,MouseEventArgs args){moving=true;block.Capture=true;dx=args.X;};
        block.MouseMove+=delegate(object obj,MouseEventArgs args){if(moving)block.Left=Math.Max(8,Math.Min(lane.Width-56,block.Left+args.X-dx));};
        block.MouseUp+=delegate{moving=false;block.Capture=false;status.Text="Drag finished at "+block.Left;};
    }
 }
}
