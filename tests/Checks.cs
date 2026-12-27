using System;
using System.Net;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using Minnal;

class Checks {
 static int passed;
 static void Assert(bool value,string message){
    if(!value)throw new Exception("FAIL "+message);
    Console.WriteLine("PASS "+message);passed++;
 }
 sealed class Fake:HttpMessageHandler {
    public HttpStatusCode status=HttpStatusCode.OK;
    public int calls;
    public string data;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken token){
        calls++;token.ThrowIfCancellationRequested();
        return Task.FromResult(new HttpResponseMessage(status){Content=new StringContent(data,Encoding.UTF8,"application/json")});
    }
 }
 static void Invalid(string text,string message){
    try{Step.Parse(text);}catch{Assert(true,message);return;}
    Assert(false,message);
 }
 static void Main(){
    Assert(Step.Local("Open Notepad").action=="open","local launch");
    Assert(Step.Local("Notepad open pannu").text=="Notepad","Tanglish launch");
    Assert(Step.Local("திற Notepad").action=="open","Tamil launch");
    Assert(Step.Local("type Notepad open pannu").text=="Notepad open pannu","literal content is not translated");
    Assert(Step.Local("open create a file")==null,"compound launch falls back to planner");
    Assert(Step.Local("verify text Ready").action=="verify","local independent verification command");
    Assert(Step.Parse("{\"action\":\"find\",\"label\":\"Start\",\"text\":\"click\"}").action=="find","model semantic control action");
    Invalid("{\"action\":\"find\",\"label\":\"Start\",\"text\":\"execute\"}","invalid semantic action denied");
    Assert(Step.Parse("{\"action\":\"verify\",\"text\":\"Ready\"}").action=="verify","model observation action");
    var evidenceBefore=new FieldEvidence{Identity="1",Value="Hello World"};
    Assert(FieldEvidence.Inserted(evidenceBefore,new FieldEvidence{Identity="1",Value="Hello Minnal World"},"Minnal "),"verify inserted literal within text");
    Assert(FieldEvidence.Inserted(evidenceBefore,new FieldEvidence{Identity="1",Value="Hello Minnal"},"Minnal"),"verify replaced selection");
    Assert(!FieldEvidence.Inserted(evidenceBefore,new FieldEvidence{Identity="1",Value="Hello World"},"World"),"unchanged value not success");
    Assert(!FieldEvidence.Inserted(evidenceBefore,new FieldEvidence{Identity="2",Value="Hello Minnal"},"Minnal"),"wrong focused field not success");
    Assert(!FieldEvidence.Inserted(evidenceBefore,new FieldEvidence{Identity="1",Value="Different Minnal"},"Minnal"),"unrelated edit not success");
    Assert(Recipe.Auto(new Step{action="click",label="Start"},true,true,false,"click Start then type Hello"),"exact explicit safe click");
    Assert(!Recipe.Auto(new Step{action="click",label="Delete"},true,true,false,"click Delete"),"dangerous explicit click still reviewed");
    var laneStarted=new ManualResetEventSlim(false);var release=new ManualResetEventSlim(false);
    var first=AccessibilityLane.Read(()=>{laneStarted.Set();release.Wait();return 1;},100,CancellationToken.None,-1);
    Assert(laneStarted.Wait(1000)&&first.Result==-1,"hung accessibility read bounded");
    try{Assert(AccessibilityLane.Read(()=>2,100,CancellationToken.None,-1).Result==-1,"hung accessibility read cannot spawn other workers");}finally{release.Set();}

    Assert(Step.Local("open cmd")==null,"no arbitrary executable");
    Assert(Step.Local("press win+r")==null,"no Run shortcut");
    Assert(Step.Local("type வணக்கம்").text=="வணக்கம்","Tamil literal");
    Assert(Step.Local("click File").label=="File","exact label");
    Assert(Step.Local("Scroll down.").text=="down","dictation punctuation");
    Assert(Step.Local("press ctrl+f").action=="key","find shortcut");
    Assert(Step.Pixel(1000,1920)==1919 && Step.Pixel(0,1920)==0 && Step.Pixel(500,1921)==960,"edge and center pixels");
    Invalid("{\"action\":\"click\",\"x\":1001,\"y\":0}","out of bounds");
    Invalid("{\"action\":\"click\",\"x\":10}","missing coordinate");
    Invalid("{\"action\":\"key\",\"text\":\"alt+f4\"}","unsafe shortcut");
    Invalid("{\"action\":\"type\",\"text\":\"test\\nfoo\"}","multiline payload");
    Invalid("{\"action\":\"type\",\"text\":\"abc\\u202etest\"}","direction overrides");
    Assert(Step.Parse("{\"action\":\"open\",\"text\":\"notepad\"}").action=="open","model can propose named launch");
    Invalid("Just run it","plain output");
    Invalid("[]","batch response");
    string click="{\"action\":\"click\",\"x\":235,\"y\":400,\"label\":\"A\"}";
    Assert(Step.Parse("```json\n"+click+"\n```").y==400,"fenced reply");
    var proposal=Step.Parse(click);
    var nearby=new Step{action="click",x=240,y=410,label="A"};
    Assert(Step.Ground(proposal,nearby)==nearby,"nearby matching control");
    nearby.x=820;
    Assert(Step.Ground(proposal,nearby)==proposal,"distant control rejected");
    nearby.x=230;nearby.label="B";
    Assert(Step.Ground(proposal,nearby)==proposal,"conflicting label rejected");
    Assert(Recipe.Read("CapCut mark range A to B").Length==4,"range macro");
    Assert(Recipe.Read("CapCut isolate A to B").Count(s=>s.action=="edit"&&s.text=="split")==2,"split at two pins");
    Assert(Recipe.Edits["add text"]=="ctrl+t"&&Recipe.Edits["add keyframe"]=="shift+alt+k","timeline shortcuts");
    Assert(!Recipe.Auto(Step.Local("duplicate clip"),true,true,true,"duplicate clip"),"duplicate always reviewed");
    var fake=new Fake();
    var editor=new Target{Name="main.py - Visual Studio Code",ProcessName="Code"};
    var browser=new Target{Name="Window - Chrome",ProcessName="chrome"};
    var word=new Target{Name="Doc - Word",ProcessName="WINWORD"};
    Assert(Apps.Chord(editor,"format document")=="shift+alt+f","VS Code format mapping");
    Assert(Apps.Chord(editor,"toggle line comment")=="ctrl+slash","VS Code line editing");
    Assert(!Recipe.Auto(Step.Local("move line up"),true,true,false,"move line up"),"code edits require review");
    Assert(Apps.Chord(browser,"previous tab")=="ctrl+shift+tab","browser navigation mapping");
    Assert(Apps.Chord(word,"bold")=="ctrl+b","Word format mapping");
    Assert(Apps.Profile(new Target{ProcessName="Excel"})=="Excel","spreadsheet detection");
    Assert(Apps.Match(new[]{editor,browser},"main.py")==editor,"switch match by window title");
    bool conflict=false;try{Apps.Match(new[]{editor,editor},"Code");}catch(InvalidOperationException){conflict=true;}
    Assert(conflict,"ambiguous target rejection");
    bool wrong=false;try{Apps.Chord(word,"quick open");}catch(InvalidOperationException){wrong=true;}
    Assert(wrong,"wrong profile rejected");
    Assert(Recipe.Read("go to line 42").Select(x=>x.text).SequenceEqual(new[]{"go to line","42","enter"}),"line navigation plan");
    Assert(Recipe.Read("quick open main.py")[1].text=="main.py","quick open plan");
    Assert(Recipe.Read("switch to Chrome then next tab")[0].action=="switch","explicit local app switch");
    Assert(Step.Parse("{\"action\":\"switch\",\"text\":\"Chrome\"}").action=="switch","AI can propose cross-app navigation");
    Invalid("{\"action\":\"shortcut\",\"text\":\"run terminal\"}","unknown shortcuts rejected");
    Assert(Recipe.Read("/code new loop then type result")==null,"draft separate from local commands");
    Assert(Step.Parse("{\"action\":\"draft\",\"text\":\"def f():\\n    return 42\"}").Finished,"multiline code output");
    Assert(!Draft.Valid("bad\u202etext"),"draft directional override rejection");
    string file=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid().ToString()+".txt");
    try{
        Draft.SaveNew(file,"hello வணக்கம்");
        Assert(System.IO.File.ReadAllText(file)=="hello வணக்கம்","UTF-8 draft file");
        bool blocked=false;try{Draft.SaveNew(file,"replace");}catch(System.IO.IOException){blocked=true;}
        Assert(blocked && System.IO.File.ReadAllText(file)=="hello வணக்கம்","preserve existing file");
    }finally{if(System.IO.File.Exists(file))System.IO.File.Delete(file);}
    Assert(Step.Parse("{\"action\":\"drag\",\"x\":5,\"y\":9,\"x2\":600,\"y2\":890}").HasEnd,"drag endpoint");
    Invalid("{\"action\":\"drag\",\"x\":5,\"y\":9}","missing endpoint");
    Invalid("{\"action\":\"drag\",\"x\":5,\"y\":9,\"x2\":1001,\"y2\":600}","invalid endpoint");
    Invalid("{\"action\":\"edit\",\"text\":\"export\"}","no export shortcut from cloud");
    Assert(Step.Local("capcut split clip").text=="split","CapCut local split");
    Assert(Recipe.Read("split clip then next frame").Length==2,"two-step editing plan");
    Assert(Recipe.Read("type click then go")[0].text=="click then go","literal typing");
    Assert(!Recipe.Auto(Step.Local("split clip"),true,false,false,"split clip"),"CapCut process restriction");
    Assert(!Recipe.Auto(Step.Local("split clip"),false,true,true,"split clip"),"cloud edit review");
    Assert(!Recipe.Auto(new Step{action="click",label="Delete"},true,true,true,""),"no auto delete");
    Assert(!Recipe.Auto(new Step{action="click",label="File"},true,false,true,""),"unmatched label review");
    Assert(Recipe.Auto(new Step{action="type",text="insert"},false,false,true,"insert"),"literal cloud typing eligible with editable-field check");
    Assert(!Recipe.Auto(new Step{action="type",text="invented"},false,false,true,"insert"),"invented text needs review");
    Assert(Recipe.Auto(new Step{action="shortcut",text="next tab"},false,false,false,"read the next tab"),"known cloud navigation eligible");
    Assert(!Recipe.Auto(new Step{action="open",text="Chrome"},false,false,false,"open Word"),"unrequested app transition denied");
    Assert(Recipe.Auto(new Step{action="open",text="Chrome"},false,false,false,"open Chrome"),"named app transition eligible");
    Assert(!Recipe.Auto(new Step{action="close",text="Chrome"},true,false,false,"close Chrome"),"close reviewed");
    Assert(!Recipe.Auto(new Step{action="click",label="File"},false,true,false,"delete all files"),"risky goal blocks automatic navigation");
    Invalid("{\"action\":\"open\",\"text\":\"C:\\\\Windows\\\\cmd.exe\"}","path launch rejected");
    Invalid("{\"action\":\"open\",\"text\":\"Windows Terminal\"}","terminal launch rejected");
    Assert(Recipe.Read("open Notepad then type hello").Length==2,"cross-app local launch plan");
    Assert(TaskSafety.CanRecover(0,true,true,false)&&!TaskSafety.CanRecover(2,true,true,false)&&!TaskSafety.CanRecover(0,true,true,true),"recovery bounded and never replays delivered input");
    Assert(!Recipe.Auto(new Step{action="key",text="enter"},true,true,false,""),"enter review");
    Assert(Recipe.Auto(new Step{action="click",label="File"},true,true,true,""),"matched navigation");
    Assert(Recipe.Repeated(new System.Collections.Generic.List<string>{Recipe.Signature(proposal)},proposal),"loop detection");
    var pins=new Pins();var w=new Target{Handle=new IntPtr(300),Pid=333};
    var area=new Rectangle(-1024,50,1024,501);
    pins.Set(w,area,new Point(-1024,50),true);pins.Set(w,area,new Point(-1,550),false);
    var drag=pins.Get(Step.Local("drag A to B"),w,area);
    Assert(drag.x==0 && drag.y==0 && drag.x2==1000 && drag.y2==1000,"pin mapping on negative desktop coordinates");
    bool denied=false;try{pins.Get(Step.Local("click A"),new Target{Handle=w.Handle,Pid=444},area);}catch(InvalidOperationException){denied=true;}
    Assert(denied,"pin rejected after process change");
    Assert(Json.Read<Options>(Json.Write(new Options{Pace=2,Hotkey=1})).Pace==2,"preferences serialization");
    using(var http=new HttpClient(fake))
    foreach(bool gem in new[]{true,false}){
        string name=gem?"Gemini":"NVIDIA";
        var model=gem?Provider.Gemini:Provider.Nvidia;
        using(var r=Provider.Request(gem,"example123",model,"/revise fix the loop","",null,"",true,"for item in data: pass")){
            var payload=r.Content.ReadAsStringAsync().Result;
            Json.Read<object>(payload);
            Assert(payload.Contains("for item in data")&&!payload.Contains("image_url")&&!payload.Contains("inlineData"),name+" text-only revision");
            Assert(gem!=payload.Contains("enable_thinking"),name+" fast request settings");
        }
        using(var r=Provider.Request(gem,"example123",model,"what is 2+2","","","",false,"privateDraft")){
            var payload=r.Content.ReadAsStringAsync().Result;
            Assert(!payload.Contains("privateDraft")&&!payload.Contains("enable_thinking"),name+" no automatic draft sharing");
        }
        bool deniedImage=false;
        try{using(Provider.Request(gem,"example123",model,"/revise explain","", "YmFy","",true,"valid text")){}}
        catch(InvalidOperationException){deniedImage=true;}
        Assert(deniedImage,name+" no screenshot with draft revision");
        using(var r=Provider.Request(gem,"example123",model,"what \"about\" \n வணக்கம்","","YmFy")){
            var body=r.Content.ReadAsStringAsync().Result;
            Json.Read<object>(body);
            Assert(!body.Contains("example123")&&!r.RequestUri.ToString().Contains("example123"),name+" no key in URL or JSON");
            Assert(body.Contains("YmFy") && body.Contains("image"),name+" attached image");
            fake.data=gem?"{\"candidates\":[{\"content\":{\"parts\":[{\"thought\":true,\"text\":\"ignore\"},{\"text\":"+Json.Quote(click)+"}]}}]}":"{\"choices\":[{\"message\":{\"content\":"+Json.Quote(click)+"}}]}";
            fake.status=HttpStatusCode.OK;
            var step=Provider.Ask(r,gem,CancellationToken.None,http).GetAwaiter().GetResult();
            Assert(step.x==235&&step.IsPoint,name+" mock vision response");
        }
        using(var r=Provider.Request(gem,"example123",model,"test","",null)){
            string body=r.Content.ReadAsStringAsync().Result;
            Assert(!body.Contains("inlineData")&&!body.Contains("image_url"),name+" no frame in text mode");
            fake.status=(HttpStatusCode)429;var before=fake.calls;
            bool stopped=false;
            try{Provider.Ask(r,gem,CancellationToken.None,http).GetAwaiter().GetResult();}
            catch(InvalidOperationException e){stopped=e.Message.Contains("Quota");}
            Assert(stopped&&fake.calls==before+1,name+" 429 stops without retry");
        }
        using(var r=Provider.Request(gem,"example123",model,"test","",null)){
            fake.status=HttpStatusCode.OK;fake.data="{}";bool stopped=false;
            try{Provider.Ask(r,gem,CancellationToken.None,http).GetAwaiter().GetResult();}
            catch(InvalidOperationException e){stopped=e.Message.Contains("usable");}
            Assert(stopped,name+" malformed response");
        }
        using(var r=Provider.Request(gem,"example123",model,"test","",null)){
            bool stopped=false;
            try{Provider.Ask(r,gem,new CancellationToken(true),http).GetAwaiter().GetResult();}catch(OperationCanceledException){stopped=true;}
            Assert(stopped,name+" cancellation");
        }
    }
    using(var a=new Frame{Image=new Bitmap(800,500),Bounds=new Rectangle(0,0,800,500)})
    using(var b=new Frame{Image=new Bitmap(800,500),Bounds=new Rectangle(0,0,800,500)}){
        var s=new Step{action="click",x=500,y=500};
        Assert(a.Similar(b,s),"stable view");
        b.Title="different tab";
        Assert(!a.Similar(b,s),"changed window title");
        b.Title=null;
        using(var g=Graphics.FromImage(b.Image))g.FillRectangle(Brushes.White,390,240,25,25);
        Assert(!a.Similar(b,s),"changed click target");
        using(var g=Graphics.FromImage(b.Image))g.Clear(Color.White);
        Assert(!a.Similar(b,new Step{action="key",text="tab"}),"stale screen");
        Assert(a.Encode().StartsWith("/9j/"),"JPEG output");
    }
    Console.WriteLine(passed+" checks passed.");
 }
}
