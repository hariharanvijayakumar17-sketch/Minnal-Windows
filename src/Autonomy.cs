using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Minnal {
 // Independent of a provider. Never treat visible content or a model's confidence as permission.
 internal static class TaskSafety {
    static readonly Regex Danger=new Regex(@"\b(delete|erase|format disk|overwrite|replace file|send|submit|publish|purchase|pay|transfer|sign in|log in|password|credential|install|uninstall|administrator|terminal|command prompt|powershell|security|export|share|discard|reset|checkout)\b",RegexOptions.IgnoreCase);
    static readonly Regex BlockedApp=new Regex(@"\b(cmd|powershell|pwsh|terminal|regedit|credential|password|1password|bitwarden|keepass|security|settings|installer)\b",RegexOptions.IgnoreCase);
    public static bool AppName(string name){
        return Step.Clean(name,100)&&Regex.IsMatch(name,@"^[\p{L}\p{N}][\p{L}\p{N} ._()&+\-]*$")&&!name.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&!BlockedApp.IsMatch(name);
    }
    public static bool Named(string goal,string name){
        return AppName(name)&&Regex.IsMatch(goal??"",@"(?<![\p{L}\p{N}])"+Regex.Escape(name)+@"(?![\p{L}\p{N}])",RegexOptions.IgnoreCase);
    }
    public static bool Risky(Step s,string goal){
        if(s==null)return true;
        if(s.action=="close"||s.action=="drag"||s.action=="right"||s.action=="double")return true;
        if(s.action=="key"&&new[]{"enter","ctrl+l","ctrl+a"}.Contains(s.text))return true;
        return Danger.IsMatch(goal??"")||Danger.IsMatch((s.label??"")+" "+(s.text??"")+" "+(s.expected??""));
    }
    public static bool Literal(Step s,string goal){
        return s.action=="type"&&Step.Clean(s.text,500)&&!Risky(s,goal)&&(goal??"").IndexOf(s.text,StringComparison.Ordinal)>=0;
    }
    public static bool CanTransition(Step s,string goal){
        return (s.action=="open"||s.action=="switch")&&Named(goal,s.text)&&!Risky(s,goal);
    }
    public static bool CanRecover(int attempts,bool cloud,bool automatic,bool inputSent){
        return attempts<2&&cloud&&automatic&&!inputSent;
    }
 }
 // Thrown only before a mouse/keyboard action has been delivered.
 internal sealed class StaleViewException:InvalidOperationException {
    public StaleViewException(string message):base(message){}
 }
}
