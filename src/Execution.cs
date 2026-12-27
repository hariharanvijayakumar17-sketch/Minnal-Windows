using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Automation;
using System.Drawing;

namespace Minnal {
 // Serialize calls into foreign accessibility providers. A hung provider cannot
 // spawn an unbounded number of background workers or block the UI message pump.
 internal static class AccessibilityLane {
    static readonly SemaphoreSlim gate=new SemaphoreSlim(1,1);
    public static async Task<T> Read<T>(Func<T> operation,int milliseconds,CancellationToken token,T fallback){
        token.ThrowIfCancellationRequested();
        if(!gate.Wait(0))return fallback;
        var work=Task.Run(delegate{
            try{return operation();}catch{return fallback;}
            finally{gate.Release();}
        });
        if(await Task.WhenAny(work,Task.Delay(milliseconds,token))!=work){
            token.ThrowIfCancellationRequested();return fallback;
        }
        token.ThrowIfCancellationRequested();return await work;
    }
 }
 internal sealed class FieldEvidence {
    public string Identity,Value;
    public static FieldEvidence Read(Target target){
        var native=Desktop.NativeField(target);
        if(native!=null)return native;
        var f=AutomationElement.FocusedElement;
        if(f==null)return null;
        var c=f.Current;
        if(c.ProcessId!=(int)target.Pid||c.IsPassword||!c.IsEnabled||c.IsOffscreen||Desktop.BlockedField(false))return null;
        object pattern;string value;
        if(f.TryGetCurrentPattern(ValuePattern.Pattern,out pattern)){
            var p=((ValuePattern)pattern).Current;if(p.IsReadOnly)return null;value=p.Value;
        }else if(c.ControlType==ControlType.Edit&&f.TryGetCurrentPattern(TextPattern.Pattern,out pattern))
            value=((TextPattern)pattern).DocumentRange.GetText(4097);
        else return null;
        if(value==null||value.Length>4096)return null;
        return new FieldEvidence{Identity=String.Join(",",f.GetRuntimeId()),Value=value};
    }
    // Verify exactly one insertion/replacement of the requested literal.
    // Repeated identical values are not proof that a new action succeeded.
    public static bool Inserted(FieldEvidence before,FieldEvidence after,string literal){
        if(before==null||after==null||before.Identity!=after.Identity||String.IsNullOrEmpty(literal)||before.Value==after.Value)return false;
        string a=before.Value,b=after.Value;
        int p=0;while(p<a.Length&&p<b.Length&&a[p]==b[p])p++;
        // Try each plausible literal start up to the unchanged prefix, preserving
        // both surrounding portions. This also handles replacement selections.
        for(int i=Math.Min(p,b.Length-literal.Length);i>=0;i--){
            if(String.CompareOrdinal(b,i,literal,0,literal.Length)!=0)continue;
            int tail=b.Length-i-literal.Length;
            if(tail>a.Length-i)continue;
            if(String.CompareOrdinal(a,a.Length-tail,b,i+literal.Length,tail)==0)return true;
        }
        return false;
    }
 }
 internal static class Execution {
    public static bool ExplicitClick(Step s,string goal){
        if(s.action!="click"||!Step.Clean(s.label,80))return false;
        return Regex.IsMatch(goal??"",@"(?:^|\bthen\s+|;\s*)click\s+"+Regex.Escape(s.label)+@"(?:\s+then\s+|\s*[.;!?]?$)",RegexOptions.IgnoreCase);
    }
    public static bool IsCompound(string input){
        return Regex.IsMatch(input??"",@"\b(and|then|please|to|with|in|after|before|using|for|create|write|calculate|search|make)\b",RegexOptions.IgnoreCase);
    }
    public static string Normalize(string raw){
        string s=raw.Trim();
        if(s.StartsWith("type ",StringComparison.OrdinalIgnoreCase))return s;
        // Only explicit suffix commands. Never translate literal typed content.
        var m=Regex.Match(s,@"^(.+?)\s+(open|close|click|type)\s+(pannu|pannunga|pannidu|செய்|பண்ணு)$",RegexOptions.IgnoreCase);
        if(m.Success&&!IsCompound(m.Groups[1].Value))return m.Groups[2].Value.ToLowerInvariant()+" "+m.Groups[1].Value;
        m=Regex.Match(s,@"^(?:திற|திறக்கவும்)\s+(.+)$");
        if(m.Success)return "open "+m.Groups[1].Value;
        m=Regex.Match(s,@"^(?:எழுது|டைப் செய்)\s+(.+)$");
        if(m.Success)return "type "+m.Groups[1].Value;
        return s;
    }
    public static bool HasExactText(Target target,Rectangle area,string text){
        if(!Step.Clean(text,180))return false;
        var root=AutomationElement.FromHandle(target.Handle);
        var items=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.NameProperty,text));
        foreach(AutomationElement el in items){
            var c=el.Current;var b=c.BoundingRectangle;
            if(c.ProcessId==(int)target.Pid&&!c.IsPassword&&!c.IsOffscreen&&!b.IsEmpty&&area.Contains((int)(b.Left+b.Width/2),(int)(b.Top+b.Height/2)))return true;
        }
        return false;
    }
 }
}
