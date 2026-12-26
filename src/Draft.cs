using System;
using System.Text;
using System.Text.RegularExpressions;
using System.IO;
using System.Drawing;
using System.Windows.Forms;

namespace Minnal {
 internal class Draft:Surface {
    public static bool Valid(string text){
        return !String.IsNullOrWhiteSpace(text) && text.Length<=24000 &&
            !Regex.IsMatch(text,@"[\x00-\x08\x0B\x0C\x0E-\x1F\u202a-\u202e\u2066-\u2069\u200b\ufeff]");
    }
    public static void SaveNew(string path,string text){
        if(!Valid(text))throw new InvalidOperationException("Invalid or empty draft.");
        using(var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var writer=new StreamWriter(stream,new UTF8Encoding(false)))writer.Write(text);
    }
    public string Edited;
    public bool Revise;
    public Draft(string text){
        Text="Minnal   /   Draft editor";ClientSize=new Size(804,549);MinimumSize=new Size(700,370);StartPosition=FormStartPosition.CenterParent;
        FormBorderStyle=FormBorderStyle.Sizable;MaximizeBox=true;BackColor=PaintKit.Night;ForeColor=Color.White;
        var title=Caption("Review the draft before using it. Saving creates a new file.",20,8,771,34,true);
        title.ForeColor=PaintKit.Mint;
        var editor=Put(new TextBox{Text=text.Replace("\r\n","\n").Replace("\n","\r\n"),Multiline=true,WordWrap=false,ScrollBars=ScrollBars.Both,MaxLength=24000,
            AcceptsReturn=true,AcceptsTab=true,BorderStyle=BorderStyle.None,BackColor=PaintKit.Card,ForeColor=Color.White,Font=new Font("Consolas",11)},20,54,764,415);
        editor.Anchor=AnchorStyles.Bottom|AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        var save=Btn("Save new file",20,488,166,delegate{
            using(var d=new SaveFileDialog{Filter="Text|*.txt|Python|*.py|JavaScript|*.js|C|*.c|C++|*.cpp|HTML|*.html|Arduino|*.ino|Markdown|*.md|JSON|*.json|Java|*.java",AddExtension=true,OverwritePrompt=true}){
                if(d.ShowDialog(this)!=DialogResult.OK)return;
                try{SaveNew(d.FileName,editor.Text);title.Text="Saved "+Path.GetFileName(d.FileName)+". Review before running.";}
                catch(IOException){title.Text="Cannot create this file. Pick a new name or a writable folder.";}
                catch(Exception){title.Text="Check the contents and destination.";}
            }
        },true);
        var copy=Btn("Copy draft",197,488,139,delegate{try{Clipboard.SetText(editor.Text);title.Text="Copied the current draft to the clipboard.";}catch{title.Text="Clipboard unavailable. Try again.";}});copy.ForeColor=PaintKit.Night;
        var close=Btn("Keep draft",643,488,141,delegate{Close();});close.ForeColor=PaintKit.Night;
        var revise=Btn("Revise with AI",347,488,148,delegate{Revise=true;Close();});
        revise.ForeColor=PaintKit.Night;revise.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
        copy.Anchor=save.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;close.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
        FormClosing+=delegate{Edited=editor.Text;};
    }
 }
}
