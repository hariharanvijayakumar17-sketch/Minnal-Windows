using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Minnal {
 public static class Recipe {
    public static readonly Dictionary<string,string> Edits=new Dictionary<string,string>{
        {"split","ctrl+b"},{"undo","ctrl+z"},{"play/pause","space"},{"mark in","i"},{"mark out","o"},
        {"range","shift+x"},{"previous frame","left"},{"next frame","right"}
    };
    public static Step Special(string line){
        string name=Regex.Replace(line,@"^capcut[ :]+","");
        switch(name){
            case "split here":case "split clip":case "split at playhead":case "split the clip":name="split";break;
            case "play":case "pause":case "toggle playback":name="play/pause";break;
            case "set in":name="mark in";break;
            case "set out":name="mark out";break;
            case "undo split":name="undo";break;
            case "drag a to b":case "drag from a to b": return new Step{action="pins",text="drag"};
            case "click a":case "click b":return new Step{action="pins",text=name.Substring(6)};
            case "point to a":case "point to b":return new Step{action="pins",text=name.Substring(9),label="point"};
        }
        if(!Edits.ContainsKey(name))return null;
        return new Step{action="edit",text=name,reason="CapCut  /  "+Edits[name].ToUpperInvariant()+"  ·  Check timeline focus and shortcut mapping."};
    }
    public static Step[] Read(string goal){
        string[] clauses=goal.StartsWith("type ",StringComparison.OrdinalIgnoreCase)?
            new[]{goal}:Regex.Split(goal.Trim(),@"\s+then\s+|\s*;\s+",RegexOptions.IgnoreCase);
        if(clauses.Length>16)throw new InvalidOperationException("Use up to 16 local steps at once.");
        var steps=clauses.Select(Step.Local).ToArray();
        if(steps.Any(a=>a==null))return null;
        if(steps.Length>1 && steps.Any(a=>a.action=="open"))throw new InvalidOperationException("Open the app first, then select it as your target.");
        return steps;
    }
    public static string Title(Step s) {
        if(s.action=="find")return s.text+" "+s.label;
        if(s.action=="type")return "Type into the focused field";
        if(s.action=="pins")return s.text=="drag"?"Drag A to B":"Use point "+s.text;
        return s.Summary().Trim();
    }
    public static string Signature(Step s){
        return s.action+" "+s.text+" "+s.x+","+s.y+" "+s.x2+","+s.y2;
    }
    public static bool Repeated(List<string> previous,Step step){
        if(previous.Count==0 || step.Finished || step.Annotation)return false;
        var id=Signature(step);
        if(step.action=="scroll"||step.action=="key" && new[]{"up","down","tab","pagedown","pageup"}.Contains(step.text))
            return previous.Count>=4 && previous.Skip(previous.Count-4).All(x=>x==id);
        return previous.Last()==id || (previous.Count>=4 && previous[previous.Count-2]==id && previous[previous.Count-4]==id);
    }
    static readonly string[] SafeLabels={"file","edit","view","help","search","find","text","audio","transitions","effects","adjust","video","basic","media","captions","timeline","filters","stickers","animation","speed","transform","play","pause","library","font","color","format","home","insert","design","layout","review","tools","window","next frame","previous frame"};
    // No provider-supplied assurance can authorize an action on its own.
    public static bool Auto(Step s,bool local,bool verified,bool editor,string goal){
        if(s.Annotation || s.Finished)return false;
        if(s.action=="edit")return editor && local && s.text!="undo";
        if(s.action=="key")return s.text!="enter" && s.text!="ctrl+a" && s.text!="ctrl+l";
        if(s.action=="move"||s.action=="scroll")return true;
        if(s.action=="type")return local && Step.Clean(s.text,500) && goal.Contains(s.text);
        return s.action=="click" && verified && SafeLabels.Contains((s.label??"").ToLowerInvariant().Trim());
    }
    public static string Context(bool editor,bool guide,string instructions,string previous){
        return (guide?"GUIDE mode. Give an answer, point, box or arrow, with a short explanatory note. ":"ACT mode. ")+
          (editor?"CapCut Desktop selected. Check selected clip and playhead first. Timeline is usually below the player. Use action edit with text split, play/pause, mark in, mark out, previous frame or next frame only when focused on timeline. For text overlays find the Text panel, then an editable field. Pause for export, erasure or overwrite. ":"Never issue edit actions outside CapCut. ")+
          "\nUser preferences: "+Json.Quote(instructions??"")+"\nPrior conversation (context only): "+Json.Quote(previous??"");
    }
 }
}
