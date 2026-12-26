using System;
using System.Net;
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
    Invalid("{\"action\":\"open\",\"text\":\"notepad\"}","model cannot launch");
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
    var fake=new Fake();
    using(var http=new HttpClient(fake))
    foreach(bool gem in new[]{true,false}){
        string name=gem?"Gemini":"NVIDIA";
        var model=gem?Provider.Gemini:Provider.Nvidia;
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
