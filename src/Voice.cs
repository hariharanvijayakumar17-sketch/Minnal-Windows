using System;
using System.Speech.Recognition;
using System.Speech.Synthesis;

namespace Minnal {
 internal class Voice:IDisposable {
    SpeechRecognitionEngine ear;
    SpeechSynthesizer speaker;
    public bool On {get{return ear!=null;}}
    public void Listen(Action<string,float> words,Action partial,Action ended) {
        Stop();
        var engine=new SpeechRecognitionEngine();
        ear=engine;
        try {
            engine.LoadGrammar(new DictationGrammar());
            engine.SpeechHypothesized+=delegate{if(engine==ear)partial();};
            engine.SpeechRecognized+=delegate(object sender,SpeechRecognizedEventArgs args){
                if(engine==ear)words(args.Result.Text,args.Result.Confidence);
            };
            engine.RecognizeCompleted+=delegate{if(engine==ear)ended();};
            engine.SetInputToDefaultAudioDevice();
            engine.RecognizeAsync(RecognizeMode.Multiple);
        }catch{Stop();throw;}
    }
    public void Say(string text){
        if(On)return;
        try{
            if(speaker==null){speaker=new SpeechSynthesizer();speaker.SetOutputToDefaultAudioDevice();}
            speaker.SpeakAsyncCancelAll();speaker.SpeakAsync(text.Substring(0,Math.Min(450,text.Length)));
        }catch{}
    }
    public void Stop(){
        var previous=ear;ear=null;
        if(previous!=null){try{previous.RecognizeAsyncCancel();}catch{}previous.Dispose();}
        if(speaker!=null)speaker.SpeakAsyncCancelAll();
    }
    public void Dispose(){Stop();if(speaker!=null)speaker.Dispose();}
 }
}
