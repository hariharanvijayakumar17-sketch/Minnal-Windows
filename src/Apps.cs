using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Minnal {
 internal static class Apps {
    public static string Profile(Target t){
        switch(t==null?"":(t.ProcessName??"").ToLowerInvariant()){
            case "code": case "code - insiders": case "vscodium":return "VS Code";
            case "chrome": case "msedge": case "brave": case "firefox": case "vivaldi":return "Browser";
            case "winword":return "Word";
            case "powerpnt":return "PowerPoint";
            case "excel":return "Excel";
            case "notepad":case "notepad++":return "Notepad";
            case "explorer":return "Explorer";
            case "capcut":return "CapCut";
            default:return "Desktop";
        }
    }
    internal static Dictionary<string,Dictionary<string,string>> Maps=new Dictionary<string,Dictionary<string,string>>(){
        {"VS Code",new Dictionary<string,string>{
            {"quick open","ctrl+p"},{"go to line","ctrl+g"},{"search project","ctrl+shift+f"},
            {"show explorer","ctrl+shift+e"},{"show problems","ctrl+shift+m"},{"go to symbol","ctrl+shift+o"},
            {"format document","shift+alt+f"},{"new file","ctrl+n"},{"next editor","ctrl+pagedown"},
            {"previous editor","ctrl+pageup"},{"find text","ctrl+f"},{"toggle sidebar","ctrl+b"},
            {"split editor","ctrl+backslash"},{"indent line","ctrl+bracketright"},{"outdent line","ctrl+bracketleft"},
            {"toggle line comment","ctrl+slash"},{"move line up","alt+up"},{"move line down","alt+down"},
            {"copy line down","shift+alt+down"},{"insert line above","ctrl+shift+enter"},
            {"insert line below","ctrl+enter"},{"select current line","ctrl+l"},{"select next match","ctrl+d"}}},
        {"Browser",new Dictionary<string,string>{
            {"new tab","ctrl+t"},{"next tab","ctrl+tab"},{"previous tab","ctrl+shift+tab"},
            {"address bar","ctrl+l"},{"find on page","ctrl+f"},{"next match","f3"},
            {"previous match","shift+f3"},{"go back","alt+left"},{"go forward","alt+right"},
            {"reset zoom","ctrl+0"},{"page top","ctrl+home"},{"page bottom","ctrl+end"}}},
        {"Word",new Dictionary<string,string>{
            {"bold","ctrl+b"},{"italic","ctrl+i"},{"underline","ctrl+u"},{"align left","ctrl+l"},
            {"align right","ctrl+r"},{"center text","ctrl+e"},{"justify","ctrl+j"},{"find in document","ctrl+f"},
            {"heading one","ctrl+alt+1"},{"heading two","ctrl+alt+2"},{"page break","ctrl+enter"}}},
        {"Excel",new Dictionary<string,string>{
            {"next sheet","ctrl+pagedown"},{"previous sheet","ctrl+pageup"},{"go to cell","ctrl+g"},
            {"format cells","ctrl+1"},{"find in sheet","ctrl+f"},{"bold cell","ctrl+b"},{"toggle filters","ctrl+shift+l"}}},
        {"PowerPoint",new Dictionary<string,string>{
            {"new slide","ctrl+m"},{"duplicate slide","ctrl+d"},{"start slideshow","f5"},
            {"present from here","shift+f5"},{"next slide","pagedown"},{"previous slide","pageup"}}},
        {"Notepad",new Dictionary<string,string>{
            {"find in note","ctrl+f"},{"top of note","ctrl+home"},{"end of note","ctrl+end"},{"go to line","ctrl+g"}}},
        {"Explorer",new Dictionary<string,string>{
            {"parent folder","alt+up"},{"search folder","ctrl+f"},{"folder address","alt+d"},{"folder back","alt+left"}}}
    };
    public static string Chord(Target t,string name){
        Dictionary<string,string> map;string code;
        if(Maps.TryGetValue(Profile(t),out map)&&map.TryGetValue(name??"",out code))return code;
        throw new InvalidOperationException("“"+name+"” is unavailable in "+Profile(t)+". Select the right app first.");
    }
    public static bool Known(string value){return Maps.Values.Any(m=>m.ContainsKey(value??""));}
    public static string Context(Target t){
        Dictionary<string,string> map;
        return Maps.TryGetValue(Profile(t),out map)?"\nThe selected app is "+Profile(t)+". Use action shortcut with text exactly one of: "+String.Join(", ",map.Keys)+". Never open a terminal, run code or invoke an external service.":"";
    }
    public static Target Match(IEnumerable<Target> all,string name){
        var items=all.Where(t=>t!=null&&t.Name!=null).ToList();
        var selected=items.Where(t=>String.Equals(t.ProcessName,name,StringComparison.OrdinalIgnoreCase)||
            (Profile(t)!="Desktop"&&String.Equals(Profile(t),name,StringComparison.OrdinalIgnoreCase))).ToList();
        if(selected.Count==0)selected=items.Where(t=>t.Name.IndexOf(name,StringComparison.OrdinalIgnoreCase)>=0).ToList();
        if(selected.Count!=1)throw new InvalidOperationException("Choose a unique open window for “"+name+"”. Use more of its title.");
        return selected[0];
    }
    public static bool IsNavigation(string name){
        return new[]{"next tab","previous tab","quick open","go to line","search project","show explorer","show problems","go to symbol","find text","find on page","find in note","next editor","previous editor","next match","previous match","next sheet","previous sheet","next slide","previous slide","page top","page bottom"}.Contains(name);
    }
    public static string Expand(string s){
        var line=Regex.Match(s,@"^go to line (\d{1,7})$",RegexOptions.IgnoreCase);
        if(line.Success)return "go to line then type "+line.Groups[1].Value+" then press enter";
        foreach(var alias in new[]{"find on page ","quick open ","search project ","find in note ","find in document "})
            if(s.StartsWith(alias,StringComparison.OrdinalIgnoreCase)&&Step.Clean(s.Substring(alias.Length),180))
                return alias.Trim()+" then type "+s.Substring(alias.Length);
        return s;
    }
 }
}
