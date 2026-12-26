using System;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Minnal {
 internal partial class MainPanel {
    const int MaxTurns=16;
    bool annotating,autoStarted;
    string latestDraft="",priorDraft="";
    void BeginRevision(){
        if(Busy)return;
        if(!Draft.Valid(latestDraft)){Status("Open the draft editor, paste code or text and select Keep draft first.");return;}
        share.Checked=false;prompt.Text="/revise ";prompt.Focus();prompt.SelectionStart=prompt.Text.Length;
        Status("Describe the changes. You will review sharing the current draft before sending it. No window image is sent.");
    }
    void SwapDraft(){
        if(Busy||priorDraft=="")return;
        string old=latestDraft;latestDraft=priorDraft;priorDraft=old;
        ClearPlan();Status("Draft switched. Select Draft to review it.");EditDraft();
    }
    void EditDraft(){
        if(Busy)return;
        StopVoice();
        using(var dialog=new Draft(latestDraft)){
            dialog.ShowDialog(this);
            latestDraft=dialog.Edited??latestDraft;
            Sync();
            if(dialog.Revise)BeginRevision();
        }
    }
    uint stamp;
    string[] milestones=new string[0];
    void Sync(){
        foreach(Control c in new Control[]{settings,lab,refresh,windows,provider,mode,prompt,run,clips,clear,voiceBtn})c.Enabled=!Busy;
        share.Enabled=!Busy&&Cloud;
        zoom.Text=latestDraft!=""&&pending==null?"Draft":"Zoom";
        zoom.Enabled=!Busy&&(frame!=null||latestDraft!="");apply.Enabled=!Busy&&pending!=null&&!Guide&&!pending.Annotation;
        next.Enabled=apply.Enabled&&(localSteps!=null?index+1<localSteps.Length:round<MaxTurns&&count<options.Limit);
        next.Text=Automatic&&!autoStarted?"Start auto":"Apply + continue";
        stats.Text=count+" / "+options.Limit+" requests   ·   "+(timing==""?"Ready":timing);
        voiceBtn.Text=voice.On?"Mute":"Mic";
        voiceBtn.ForeColor=voice.On?PaintKit.Mint:Color.White;
        state.Text=(voice.On?"Listening   ·   ":"")+(Busy?"Working":pending!=null?"Review step "+(index+1):Guide?"Guide":"Ready");
        if(!stopHot)state.Text="F8 is unavailable";
        if(!Busy){
            hint.Text=Automatic&&pending!=null?"Auto continues eligible steps only. F8 stops. F9 pauses for a correction.":ImageOn?"Run shares the selected view with "+provider.Text+". Close private content first.":
            (showHot?keys[options.Hotkey]+" selects a window":"Select a window above")+"   ·   "+(Cloud?"Text only":"Try “open notepad”")+"   ·   Win + H for dictation";
        }
    }
    void Status(string text){
        result.Text=(text??"").Replace("\r\n","\n").Replace("\n","\r\n");
        Sync();ResizePanel(true);
    }
    void Drop(){
        pending=null;preview.UpdateFrame(null,null);
        if(frame!=null){frame.Dispose();frame=null;}
    }
    void ClearPlan(){
        Drop();layer.Hide();annotating=false;autoStarted=false;localSteps=null;index=0;round=0;
        goal="";history="";timing="";trail.Clear();seen.Clear();milestones=new string[0];
        plan.Text="Run a task to see its steps here.";result.Text="Choose a window and a task. Use Guide to see a pointer without changing the app.";
        preview.Note=ImageOn?"Window sharing on":"Window preview";preview.Invalidate();Sync();
    }
    void NewTask(){
        if(Busy)return;
        memory="";latestDraft="";priorDraft="";prompt.Clear();pins.Reset();share.Checked=false;ClearPlan();ResizePanel(false);prompt.Focus();
    }
    void BackFromBar(){
        if(Busy){Steer();return;}
        Expand();prompt.SelectAll();prompt.Focus();
    }
    void Fold(){
        if(Busy)return;
        Hide();island.Hide();layer.Hide();
        var selected=windows.SelectedItem as Target;
        ribbon.Open(work,dock,prompt.Text,voice.On,selected==null?"":selected.Name);
    }
    void Expand(){
        ribbon.Hide();island.Hide();layer.Hide();annotating=false;
        if(!Visible)Show();WindowState=FormWindowState.Normal;Activate();Snap();
    }
    void Shrink(){
        if(Busy)return;
        Hide();island.Display(voice.On?"Listening":"Minnal   ·   "+(pending==null?"Ready":"Review action"),work,dock,false,voice.On);
    }
    void Cancel(){
        steer=false;queuedSpeech="";StopVoice();layer.Hide();island.Hide();
        if(Busy){current.Cancel();return;}
        ClearPlan();Expand();Status("Stopped. No pending input. Changes already made are still in the target app.");
    }
    void Steer(){
        steer=true;layer.Hide();island.Hide();if(Busy){current.Cancel();return;}
        if(history!=""&&localSteps==null)memory="Last task: "+goal+"  Inputs sent: "+history;
        Drop();Expand();Status("Change the instruction and run again. Earlier inputs remain in the app.");prompt.SelectAll();prompt.Focus();
    }
    void StopVoice(){voice.Stop();if(!closing)Sync();}
    void Dispatch(Action f){if(!closing&&IsHandleCreated)BeginInvoke((Action)delegate{if(!closing&&voice.On)f();});}
    void ToggleVoice(){
        if(voice.On){StopVoice();return;}
        if(Busy)return;
        if(MessageBox.Show(this,"Listen continuously with the installed Windows recognizer? Say “Minnal” followed by your request. Say “stop” to cancel. Mic stays active until Mute or Stop. Cloud commands follow the current sharing settings.","Start voice control",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
        try{
            voice.Listen((s,c)=>Dispatch(()=>Heard(s,c)),()=>Dispatch(delegate{
                if(Busy&&Automatic){steer=true;current.Cancel();}
            }),()=>Dispatch(delegate{StopVoice();Expand();Status("Voice recognition ended. Use Win + H for dictation.");}));
            Status("Listening. Say “Minnal, scroll down” or “stop”. Unexpected speech pauses Auto. Mute turns off the microphone.");
        }catch{StopVoice();Status("No compatible Windows recognizer or microphone. Click the instruction field and use Win + H, or type.");}
    }
    void Heard(string words,float confidence){
        string s=words.Trim().TrimEnd('.','!','?');
        if(s.Equals("stop",StringComparison.OrdinalIgnoreCase)||s.Equals("Minnal stop",StringComparison.OrdinalIgnoreCase)||s.Equals("Minnal, stop",StringComparison.OrdinalIgnoreCase)){Cancel();return;}
        if(!Enabled)return;
        if(!s.StartsWith("Minnal ",StringComparison.OrdinalIgnoreCase)&&!s.StartsWith("Minnal,",StringComparison.OrdinalIgnoreCase))return;
        s=s.Substring(6).TrimStart(' ',',');if(s.Length==0)return;
        if(Busy){queuedSpeech=s;steer=true;current.Cancel();return;}
        Expand();prompt.Text=s;
        if(confidence<.70){Status("Check the transcript and press Run.");return;}
        Start();
    }
    void Progress(string text){
        state.Text=text;island.Display(text,work,dock,true,voice.On);
    }
    void UpdatePlan(){
        string a=String.Join("\r\n",milestones.Select((m,i)=>(i+1)+".  "+m));
        string b=String.Join("\r\n",trail.Skip(Math.Max(0,trail.Count-5)));
        plan.Text=(a+(a!=""&&b!=""?"\r\n\r\n":"")+b).Trim();
    }
    void Remember(string message){
        if(localSteps==null)memory=("Goal: "+goal+"\nLast result: "+message);
        if(memory.Length>900)memory=memory.Substring(0,900);
    }
    async void Start(){
        if(Busy||closing)return;
        if(Provider.Revising(prompt.Text.Trim()))share.Checked=false;
        ribbon.Hide();ClearPlan();steer=false;goal=prompt.Text.Trim();target=windows.SelectedItem as Target;
        if(goal==""){Status("Type a task or use the microphone.");return;}
        try{
            localSteps=Recipe.Read(goal);
            if(localSteps!=null&&localSteps[0].action=="open"){
                if(Guide)Status("Open "+localSteps[0].text+" from Start.");
                else{Desktop.Launch(localSteps[0].text);Shrink();}return;
            }
            if(localSteps==null&&!Cloud){Status("For free-form tasks choose a provider and enter its key. Local examples include click File, scroll down, type Hello and press tab.");return;}
            if(Provider.Revising(goal)){
                if(!Draft.Valid(latestDraft)||goal.Length<=8){Status("Keep a draft first, then enter /revise followed by the changes.");return;}
                StopVoice();
                if(MessageBox.Show(this,"Send the entire current draft ("+latestDraft.Length+" characters) and your revision instructions to "+provider.Text+"? Review the draft for secrets first. No screenshot is sent.","Share draft once",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){Status("Draft kept locally.");return;}
            }
            if(target==null&&((localSteps!=null&&localSteps[0].action!="switch")||(localSteps==null&&ImageOn))){Status("Select a window first. Use the shortcut while the app is active.");return;}
            if(Automatic&&!stopHot){Status("Auto needs the F8 stop key. Close other tools using F8 or choose Review.");return;}
            if(localSteps!=null){
                if(!localSteps.Any(s=>s.action=="switch")&&localSteps.Any(s=>s.action=="edit")&&!target.Editor){Status("CapCut commands require a CapCut Desktop window. Select a timeline clip first.");return;}
                milestones=localSteps.Select(Recipe.Title).ToArray();UpdatePlan();
            }
            requestContext=Provider.Revising(goal)?"":Recipe.Context(target!=null&&target.Editor,Guide,options.Instructions,memory)+Apps.Context(target);
            await Work(token=>Loop(token));
        }catch(Exception ex){Expand();Status(ex.Message);}
    }
    async Task Work(Func<CancellationToken,Task> operation){
        if(Busy)return;
        current=new CancellationTokenSource();Sync();quiet=false;
        try{await operation(current.Token);current.Token.ThrowIfCancellationRequested();}
        catch(Exception ex){
            if(!String.IsNullOrEmpty(history))Remember("Inputs sent before pause: "+history);
            Drop();layer.Hide();annotating=false;quiet=false;
            string why=current.IsCancellationRequested?(steer?"Paused. Revise your task and run again.":"Stopped. Already sent input cannot be undone."):
                ex is OperationCanceledException?"Provider timed out. No automatic retry.":
                ex is InvalidOperationException?ex.Message:"Unable to complete the step. Check the window, connection and provider settings.";
            Status(why+(index>0?" Check the app before continuing.":""));
        }finally{
            current.Dispose();current=null;
            if(closing){BeginInvoke((Action)Close);}
            else{
                Sync();
                if(!quiet&&!annotating){Expand();if(steer){prompt.SelectAll();prompt.Focus();}else stop.Focus();}
                if(queuedSpeech!=""){string s=queuedSpeech;queuedSpeech="";Expand();prompt.Text=s;Status("Correction heard. Review it, then press Run.");}
            }
        }
    }
    async Task Focus(CancellationToken token){
        Hide();island.Hide();layer.Hide();await Desktop.Activate(target,token);Desktop.Flush();stamp=Desktop.Stamp();
    }
    Frame ReadWindow(CancellationToken token){
        token.ThrowIfCancellationRequested();island.Hide();layer.Hide();Desktop.Flush();Desktop.Still(target,stamp);
        return Desktop.Capture(target,MaxSide);
    }
    async Task<Step> Resolve(string label,int timeout,CancellationToken token){
        var area=frame.Bounds;var t=target;
        var task=Task.Run(()=>Desktop.Resolve(t,area,label));
        if(await Task.WhenAny(task,Task.Delay(timeout,token))==task&&task.Status==TaskStatus.RanToCompletion)return task.Result;
        token.ThrowIfCancellationRequested();return null;
    }
    async Task<Step> Infer(CancellationToken token){
        bool gem=provider.SelectedIndex==1;
        if(count>=options.Limit)throw new InvalidOperationException("Request cap reached. Use local commands or change the limit in Settings.");
        if(round>=MaxTurns)throw new InvalidOperationException("Task paused at 16 requests. Check progress before starting again.");
        string key=gem?options.GoogleKey:options.NvidiaKey;
        if(String.IsNullOrWhiteSpace(key))throw new InvalidOperationException("Add a key in Settings first.");
        string image=null;
        if(frame!=null){if(!ImageOn)throw new InvalidOperationException("Window sharing is off.");image=frame.Encode();}
        using(var request=Provider.Request(gem,key,gem?options.GoogleModel:options.NvidiaModel,goal,history,image,requestContext,options.Pace==0,Provider.Revising(goal)?latestDraft:null)){
            token.ThrowIfCancellationRequested();if(frame!=null)Desktop.Still(target,stamp);
            count++;round++;
            Progress(provider.Text+"   ·   planning "+round);
            var response=await Provider.Ask(request,gem,token);
            if(Provider.Writing(goal)&&!response.Finished)throw new InvalidOperationException("Draft requests cannot send desktop input.");
            return response;
        }
    }
    async Task Loop(CancellationToken token){
        while(true){
            token.ThrowIfCancellationRequested();var timer=Stopwatch.StartNew();Drop();
            bool local=localSteps!=null,matched=false;
            bool changed=false;
            if(local&&localSteps[index].action=="switch"){
                if(Guide)throw new InvalidOperationException("In Guide mode, select the requested app yourself.");
                var selected=Apps.Match(Desktop.Windows(),localSteps[index].text);
                target=selected;changed=true;autoStarted=false;memory="";pins.Reset();
                ready=false;
                try{
                    windows.Items.Clear();windows.Items.Add("Choose a window");
                    foreach(var item in Desktop.Windows()){
                        int pos=windows.Items.Add(item);if(item.Same(selected))windows.SelectedIndex=pos;
                    }
                    share.Checked=false;
                }finally{ready=true;}
                await Focus(token);
                trail.Add("Selected "+selected.Name);index++;UpdatePlan();
                if(index==localSteps.Length){quiet=true;island.Display("Switched to "+selected.ProcessName,work,dock,false,voice.On);return;}
            }
            if(local||ImageOn){
                if(index==0&&!changed)await Focus(token);
                frame=ReadWindow(token);
                Progress("Reading window");
            }else Hide();
            var s=local?localSteps[index]:null;
            if(local && s.action=="shortcut")Apps.Chord(target,s.text);
            if(local&&s.action=="pins")s=pins.Get(s,target,frame.Bounds);
            if(local&&s.action=="find"){
                var found=await Resolve(s.label,950,token);
                if(found!=null){found.action=s.text;matched=true;s=found;}
                else if(localSteps.Length==1&&ImageOn){localSteps=null;local=false;milestones=new string[0];}
                else throw new InvalidOperationException("No unique visible control. Use the exact Windows label or request visual help with sharing enabled.");
            }
            if(!local){
                s=await Infer(token);token.ThrowIfCancellationRequested();
                if(s.plan.Length>0)milestones=s.plan;
                if(frame!=null&&s.IsPoint&&!s.HasEnd&&!String.IsNullOrEmpty(s.label)){
                    var found=await Resolve(s.label,195,token);s=Step.Ground(s,found);matched=found!=null&&found==s;
                }
                if(!String.IsNullOrEmpty(s.observed))trail.Add("Model saw  ·  "+s.observed);
                if(Recipe.Repeated(seen,s))throw new InvalidOperationException("Repeated action detected. Inspect the window before retrying.");
            }
            timing=(local?"Local":"AI")+" "+timer.ElapsedMilliseconds+" ms";UpdatePlan();
            if(frame!=null){Desktop.Still(target,stamp);preview.UpdateFrame(frame.Image,null);}
            if(s.Finished){
                if(s.action=="draft"){
                    priorDraft=latestDraft;latestDraft=s.text;Remember(s.reason??"Draft ready");
                    Status("Draft ready. Select Draft to review, edit, copy or save as a new file.\r\n"+s.text);
                }else{Remember(s.text);Status("Model response   /   "+s.text);if(options.Speak)voice.Say(s.text);}
                return;
            }
            if(frame==null)throw new InvalidOperationException("An action needs an image. Select a window and enable sharing.");
            if(s.action=="shortcut")s.reason=Apps.Profile(target)+"   /   "+Apps.Chord(target,s.text).ToUpperInvariant()+"   ·   "+s.reason;
            if(s.action=="edit"&&!target.Editor)throw new InvalidOperationException("Refused a CapCut shortcut outside CapCut.");
            pending=s;preview.UpdateFrame(frame.Image,s);Describe();
            if(Guide||s.Annotation){
                if(s.IsPoint){
                    island.Hide();using(var fresh=ReadWindow(token))if(!frame.Similar(fresh,s))throw new InvalidOperationException("View changed. Request a new guide.");
                    await layer.Draw(frame.Bounds,s,options.Pace,token,true);Desktop.Still(target,stamp);
                    annotating=true;island.Display(String.IsNullOrEmpty(s.label)?"Guide   ·   Open for notes":s.label,work,dock,false,voice.On);
                }
                if(options.Speak)voice.Say(s.reason??s.Summary());Remember(s.Summary());return;
            }
            if(!Automatic||!autoStarted||!Recipe.Auto(s,local,matched,target.Editor,goal))return;
            await Perform(token);
            if(!await ContinueAfter(token))return;
        }
    }
    void Describe(){
        if(pending==null)return;
        var label=Guide||pending.Annotation?"Guide":Automatic&&!autoStarted?"Review first step":"Review";
        Status(label+"   /   "+pending.Summary()+"\r\n"+pending.reason+
            (!String.IsNullOrEmpty(pending.expected)?"  →  "+pending.expected:"")+
            (pending.HasEnd?"\r\nLeft click adjusts the start. Right click adjusts the end.":pending.IsPoint?"\r\nClick the preview or Zoom to adjust.":""));
        if(Automatic)hint.Text="Auto continues eligible steps only. F8 stops. F9 pauses for a correction.";
    }
    async Task Perform(CancellationToken token){
        var s=pending;if(s==null||s.Annotation||Guide)throw new InvalidOperationException("This is a guide only.");
        Desktop.Still(target,stamp);
        if(s.IsPoint){
            island.Hide();await layer.Draw(frame.Bounds,s,options.Pace,token,false);
        }
        if(s.action=="type"||s.action=="key"||s.action=="edit"||s.action=="shortcut"){
            var check=Task.Run(()=>Desktop.BlockedField(s.action=="edit"));
            if(await Task.WhenAny(check,Task.Delay(1200,token))!=check||check.IsFaulted||await check)
                throw new InvalidOperationException("Input field could not be verified. Select the intended field or timeline.");
        }
        using(var fresh=ReadWindow(token))if(!frame.Similar(fresh,s))throw new InvalidOperationException("Screen changed. Run again to review the new target.");
        token.ThrowIfCancellationRequested();Desktop.Still(target,stamp);
        await Desktop.Execute(target,frame,s,options.Pace,token);stamp=Desktop.Stamp();
        index++;seen.Add(Recipe.Signature(s));
        string description=s.action=="type"?"Typed text":s.Summary();
        history+="Step "+index+": "+description+". Expected "+s.expected+"\n";
        trail.Add("Sent "+index+"   "+description);UpdatePlan();Drop();Progress("Step "+index+" sent");
    }
    async Task<bool> ContinueAfter(CancellationToken token){
        if(localSteps!=null&&index>=localSteps.Length){
            Status("Sent "+index+" local step(s). Check the result in the target.");quiet=true;
            island.Display("Sent "+index+"   ·   Check result",work,dock,false,voice.On);return false;
        }
        await Task.Delay(options.Pace==0?210:options.Pace==1?410:730,token);
        Desktop.Still(target,stamp);
        return true;
    }
    async void Commit(bool more){
        if(Busy||Guide||pending==null||pending.Annotation)return;
        if(more&&Automatic)autoStarted=true;
        await Work(async token=>{
            await Focus(token);await Perform(token);
            if(more&&await ContinueAfter(token))await Loop(token);
            else if(!more){
                Remember("Sent "+history);Status("Input sent. Check the result in the target window.");quiet=true;
                island.Display("Input sent   ·   Open for more",work,dock,false,voice.On);
            }
        });
    }
 }
}
