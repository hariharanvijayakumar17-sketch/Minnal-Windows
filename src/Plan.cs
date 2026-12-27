using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Minnal {
 public static class Recipe {
    public static readonly Dictionary<string,string> Edits=new Dictionary<string,string>{
        {"split","ctrl+b"},{"undo","ctrl+z"},{"play/pause","space"},{"mark in","i"},{"mark out","o"},
        {"range","shift+x"},{"previous frame","left"},{"next frame","right"},
        {"forward 5 frames","shift+right"},{"back 5 frames","shift+left"},{"go to start","home"},{"go to end","end"},
        {"fit timeline","shift+z"},{"add text","ctrl+t"},{"mute clip","m"},{"speed panel","ctrl+r"},
        {"rotate 90","r"},{"crop tool","ctrl+shift+c"},{"duplicate clip","ctrl+d"},{"redo","ctrl+shift+z"},
        {"add keyframe","shift+alt+k"},{"previous keyframe","alt+j"},{"next keyframe","alt+l"},
        {"captions line break","ctrl+enter"},{"preview forward","l"},{"preview reverse","j"},{"stop playback","k"}
    };
    public static Step Special(string line){
        string name=Regex.Replace(line,@"^capcut[ :]+","");
        switch(name){
            case "split here":case "split clip":case "split at playhead":case "split the clip":name="split";break;
            case "play":case "pause":case "toggle playback":name="play/pause";break;
            case "set in":name="mark in";break;
            case "set out":name="mark out";break;
            case "undo split":name="undo";break;
            case "add title":name="add text";break;
            case "crop":name="crop tool";break;
            case "rotate":name="rotate 90";break;
            case "drag a to b":case "drag from a to b": return new Step{action="pins",text="drag"};
            case "click a":case "click b":return new Step{action="pins",text=name.Substring(6)};
            case "point to a":case "point to b":return new Step{action="pins",text=name.Substring(9),label="point"};
        }
        if(!Edits.ContainsKey(name))return null;
        return new Step{action="edit",text=name,reason="CapCut  /  "+Edits[name].ToUpperInvariant()+"  ·  Check timeline focus and shortcut mapping."};
    }
    public static Step[] Read(string goal){
        if(goal.StartsWith("/",StringComparison.Ordinal))return null;
        goal=Apps.Expand(Execution.Normalize(goal));
        var normalized=goal.ToLowerInvariant().Trim().TrimEnd('.');
        if(normalized=="capcut mark range a to b") goal="click a then mark in then click b then mark out";
        if(normalized=="capcut isolate a to b") goal="click a then split clip then click b then split clip";
        string[] clauses=goal.StartsWith("type ",StringComparison.OrdinalIgnoreCase)?
            new[]{goal}:Regex.Split(goal.Trim(),@"\s+then\s+|\s*;\s+",RegexOptions.IgnoreCase);
        if(clauses.Length>16)throw new InvalidOperationException("Use up to 16 local steps at once.");
        var steps=clauses.Select(Step.Local).ToArray();
        if(steps.Any(a=>a==null))return null;
        if(steps.Any(a=>a.action=="switch")&&(steps.Length>1&&steps[steps.Length-1].action=="switch"||steps.Zip(steps.Skip(1),(a,b)=>a.action=="switch"&&b.action=="switch").Any(pair=>pair)))throw new InvalidOperationException("Follow each switch with a command for the new window.");
        if(steps.Take(steps.Length-1).Any(a=>a.action=="close"))throw new InvalidOperationException("Close an app as the final step of a local sequence.");
        return steps;
    }
    public static string Title(Step s) {
        if(s.action=="find")return s.text+" "+s.label;
        if(s.action=="verify")return "Verify visible text: "+s.text;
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
        if(s.Annotation || s.Finished || TaskSafety.Risky(s,goal))return false;
        if(s.action=="open"||s.action=="switch")return TaskSafety.CanTransition(s,goal);
        if(s.action=="shortcut")return Apps.IsNavigation(s.text);
        if(s.action=="edit")return editor && local && new[]{"split","mark in","mark out","previous frame","next frame","forward 5 frames","back 5 frames","fit timeline","go to start","go to end","previous keyframe","next keyframe","stop playback"}.Contains(s.text);
        if(s.action=="key")return s.text!="enter" && s.text!="ctrl+a" && s.text!="ctrl+l";
        if(s.action=="move"||s.action=="scroll")return true;
        if(s.action=="type")return TaskSafety.Literal(s,goal);
        return s.action=="click" && verified && (SafeLabels.Contains((s.label??"").ToLowerInvariant().Trim())||Execution.ExplicitClick(s,goal));
    }
    public static string Context(bool editor,bool guide,string instructions,string previous){
        return (guide?"GUIDE mode. Give an answer, point, box or arrow, with a short explanatory note. ":"ACT mode. ")+
          (editor?"CapCut Desktop selected. Check selected clip and playhead first. Timeline is usually below the player. Use action edit with text from the available shortcuts only on an appropriately focused timeline: "+String.Join(", ",Edits.Keys)+". For text overlays find the Text panel, then an editable field. Pause for export, erasure or overwrite. ":"Never issue edit actions outside CapCut. ")+
          "\nUser preferences: "+Json.Quote(instructions??"")+"\nPrior conversation (context only): "+Json.Quote(previous??"");
    }
 }
}
