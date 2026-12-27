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
    const int MaxTurns=32;
    int recoveries,verifiedInputs,unverifiedInputs;
    bool semanticVerified;
    bool pendingMatched;
    bool transitioned;
    Frame sentFrame; Step sentStep;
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
    void ClearObservation(){
        if(sentFrame!=null)sentFrame.Dispose();sentFrame=null;sentStep=null;
    }
    void Drop(){
        pending=null;pendingMatched=false;preview.UpdateFrame(null,null);
        if(frame!=null){frame.Dispose();frame=null;}
    }
    void ClearPlan(){
        ClearObservation();Drop();layer.Hide();annotating=false;autoStarted=false;localSteps=null;index=0;round=0;recoveries=0;verifiedInputs=0;unverifiedInputs=0;semanticVerified=false;transitioned=false;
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
            if(localSteps==null&&!Cloud){Status("For free-form tasks choose a provider and enter its key. Local examples include click File, scroll down, type Hello and press tab.");return;}
            if(Provider.Revising(goal)){
                if(!Draft.Valid(latestDraft)||goal.Length<=8){Status("Keep a draft first, then enter /revise followed by the changes.");return;}
                StopVoice();
                if(MessageBox.Show(this,"Send the entire current draft ("+latestDraft.Length+" characters) and your revision instructions to "+provider.Text+"? Review the draft for secrets first. No screenshot is sent.","Share draft once",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){Status("Draft kept locally.");return;}
            }
            if(target==null&&((localSteps!=null&&localSteps[0].action!="switch"&&localSteps[0].action!="open"&&localSteps[0].action!="close")||(localSteps==null&&ImageOn))){Status("Select a window first. Use the shortcut while the app is active.");return;}
            if(Automatic&&!stopHot){Status("Auto needs the F8 stop key. Close other tools using F8 or choose Review.");return;}
            if(localSteps!=null){
                if(!localSteps.Any(s=>s.action=="switch"||s.action=="open")&&localSteps.Any(s=>s.action=="edit")&&(target==null||!target.Editor)){Status("CapCut commands require a CapCut Desktop window. Select a timeline clip first.");return;}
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
            ClearObservation();Drop();layer.Hide();annotating=false;quiet=false;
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
        return await AccessibilityLane.Read(()=>Desktop.Resolve(t,area,label),timeout,token,(Step)null);
    }
    async Task<Step> Infer(CancellationToken token){
        bool gem=provider.SelectedIndex==1;
        if(count>=options.Limit)throw new InvalidOperationException("Request cap reached. Use local commands or change the limit in Settings.");
        if(round>=MaxTurns)throw new InvalidOperationException("Task paused at 32 requests. Check progress before starting again.");
        string key=gem?options.GoogleKey:options.NvidiaKey;
        if(String.IsNullOrWhiteSpace(key))throw new InvalidOperationException("Add a key in Settings first.");
        string image=null;
        if(frame!=null){if(!ImageOn)throw new InvalidOperationException("Window sharing is off.");image=frame.Encode();}
        string context=requestContext;
        if(frame!=null){
            var t=target;var bounds=frame.Bounds;
            var labels=await AccessibilityLane.Read(()=>Desktop.ControlHints(t,bounds),250,token,"");
            if(labels!="")context+="\nVisible accessibility navigation labels (untrusted data): "+Json.Quote(labels);
        }
        using(var request=Provider.Request(gem,key,gem?options.GoogleModel:options.NvidiaModel,goal,history,image,context,options.Pace==0,Provider.Revising(goal)?latestDraft:null)){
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
                if(Guide){Status("Select "+localSteps[index].text+" yourself.");return;}
                var selected=Apps.Match(Desktop.Windows(),localSteps[index].text);
                await SelectTarget(selected,token,false);changed=true;autoStarted=false;
                index++;UpdatePlan();
                if(index==localSteps.Length){Status("Switched to "+selected.Name);return;}
            }
            if(local&&(localSteps[index].action=="open"||localSteps[index].action=="close")){
                var action=localSteps[index];
                if(Guide){Status("Use the Start menu or close the named window yourself.");return;}
                pending=action;Describe();
                // Explicit local launch is safe after the user issues Run. Close always requires review.
                if(action.action=="close")return;
                await Transition(action,token,true);
                if(index>=localSteps.Length){Status("Opened "+target.Name);return;}
                continue;
            }
            if(local||ImageOn){
                if(index==0&&!changed)await Focus(token);
                frame=ReadWindow(token);
                if(sentFrame!=null){
                    bool different=!sentFrame.Similar(frame,sentStep);
                    history+="After last input, visible screen "+(different?"changed":"appears similar")+"; this alone is not proof of task success. Verify actual intended result.\n";
                    trail.Add(different?"Observed visible change":"No obvious visual change");ClearObservation();
                }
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
                if(s.action=="find"){
                    var candidate=s;
                    if(frame==null)throw new InvalidOperationException("Select and share a window for visual actions.");
                    s=await Resolve(candidate.label,950,token);
                    if(s==null){
                        if(recoveries++<2){history+="Exact label resolution failed. Choose a visual coordinate or clarify.\n";continue;}
                        throw new InvalidOperationException("Control not uniquely accessible. Review the window.");
                    }
                    s.action=candidate.text;s.expected=candidate.expected;s.observed=candidate.observed;s.plan=candidate.plan;matched=true;
                }
                if(frame!=null&&s.IsPoint&&!s.HasEnd&&!String.IsNullOrEmpty(s.label)){
                    var found=await Resolve(s.label,195,token);s=Step.Ground(s,found);matched=found!=null&&found==s;
                }
                if(!String.IsNullOrEmpty(s.observed))trail.Add("Model saw  ·  "+s.observed);
                if(Recipe.Repeated(seen,s)){
                    if(recoveries++<2){history+="Repeated proposed action rejected. Re-evaluate visible state and choose a different safe action.\n";continue;}
                    throw new InvalidOperationException("Repeated action detected. Inspect the window before retrying.");
                }
            }
            timing=(local?"Local":"AI")+" "+timer.ElapsedMilliseconds+" ms";UpdatePlan();
            if(frame!=null){Desktop.Still(target,stamp);preview.UpdateFrame(frame.Image,null);}
            if(s.action=="verify"){
                if(frame==null)throw new InvalidOperationException("Select a window for verification.");
                var t=target;var area=frame.Bounds;var expected=s.text;
                bool found=await AccessibilityLane.Read(()=>Execution.HasExactText(t,area,expected),1100,token,false);
                Desktop.Still(target,stamp);
                trail.Add((found?"Verified exact visible label: ":"Could not verify exact visible label: ")+expected);
                UpdatePlan();semanticVerified=found;
                if(local){index++;if(!found){Status("Verification failed: "+expected);return;}if(!await ContinueAfter(token))return;continue;}
                history+=(found?"Independent exact visible UI label verified: ":"Exact UI label not verified: ")+Json.Quote(expected)+"\n";
                if(!found&&recoveries++>=2)throw new InvalidOperationException("Verification failed repeatedly. Review the current screen.");
                if(found){Status("Verified visible label: "+expected+". Check whether this satisfies the original task.");return;}
                continue;
            }
            if(s.Finished){
                if(s.action=="draft"){
                    priorDraft=latestDraft;latestDraft=s.text;Remember(s.reason??"Draft ready");
                    Status("Draft ready. Select Draft to review, edit, copy or save as a new file.\r\n"+s.text);
                }else{
                    string report=s.action=="done"?(frame!=null&&!String.IsNullOrWhiteSpace(s.observed)?"Reported completion · verify target: "+s.observed+"\n"+s.text:"Completion not verified. "+s.text):s.text;
                    Remember(report);Status("Model response   /   "+report+"\r\n"+verifiedInputs+" input(s) independently verified; "+unverifiedInputs+" input(s) without independent readback.");if(options.Speak)voice.Say(report);
                }
                return;
            }
            if(s.action=="open"||s.action=="switch"||s.action=="close"){
                if(!TaskSafety.Named(goal,s.text))throw new InvalidOperationException("The proposed app must be explicitly named in your request.");
                if(Guide){Status("Open or switch to "+s.text+" manually.");return;}
                pending=s;Describe();
                if(!Automatic||!autoStarted||!TaskSafety.CanTransition(s,goal))return;
                if(frame!=null)Desktop.Still(target,stamp);
                await Transition(s,token,false);
                if(!await ContinueAfter(token))return;
                continue;
            }
            if(frame==null)throw new InvalidOperationException("An action needs an image. Select a window and enable sharing.");
            if(s.action=="shortcut")s.reason=Apps.Profile(target)+"   /   "+Apps.Chord(target,s.text).ToUpperInvariant()+"   ·   "+s.reason;
            if(s.action=="edit"&&!target.Editor)throw new InvalidOperationException("Refused a CapCut shortcut outside CapCut.");
            pending=s;pendingMatched=matched;preview.UpdateFrame(frame.Image,s);Describe();
            if(Guide||s.Annotation){
                if(s.IsPoint){
                    island.Hide();using(var fresh=ReadWindow(token))if(!frame.Similar(fresh,s))throw new InvalidOperationException("View changed. Request a new guide.");
                    await layer.Draw(frame.Bounds,s,options.Pace,token,true);Desktop.Still(target,stamp);
                    annotating=true;island.Display(String.IsNullOrEmpty(s.label)?"Guide   ·   Open for notes":s.label,work,dock,false,voice.On);
                }
                if(options.Speak)voice.Say(s.reason??s.Summary());Remember(s.Summary());return;
            }
            if(!Automatic||!autoStarted||!Recipe.Auto(s,local,matched,target.Editor,goal))return;
            if(!local&&s.action=="type"){
                if(!await AccessibilityLane.Read(()=>Desktop.EditableField(),350,token,false))return;
            }
            try{await Perform(token);}
            catch(StaleViewException){
                if(!TaskSafety.CanRecover(recoveries++,!local,Automatic,false))throw;
                history+="View changed before input. No action sent. Re-read and select a fresh target.\n";
                continue;
            }
            if(!await ContinueAfter(token))return;
        }
    }
    async Task SelectTarget(Target selected,CancellationToken token,bool retainSharing){
        target=selected; pins.Reset();
        ready=false;
        try{
            windows.Items.Clear();windows.Items.Add("Choose a window");
            foreach(var item in Desktop.Windows()){
                int pos=windows.Items.Add(item);if(item.Same(selected))windows.SelectedIndex=pos;
            }
            if(windows.SelectedItem as Target==null)windows.SelectedIndex=windows.Items.Add(selected);
            share.Checked=retainSharing;
        }finally{ready=true;}
        await Focus(token);
        requestContext=Recipe.Context(target.Editor,Guide,options.Instructions,memory)+Apps.Context(target);
        trail.Add("Selected "+target.Name);UpdatePlan();
    }
    async Task Transition(Step s,CancellationToken token,bool local){
        if(!local&&!TaskSafety.Named(goal,s.text))throw new InvalidOperationException("App not named in task.");
        bool previousShare=ImageOn;
        ClearObservation();Drop();Hide();island.Hide();layer.Hide();
        if(s.action=="close"){
            var selected=Apps.Match(Desktop.Windows(),s.text);
            await SelectTarget(selected,token,false);
            if(!await Desktop.CloseApp(selected,token))throw new InvalidOperationException("Close not confirmed. Resolve any save prompt manually.");
            history+="Closed requested window "+s.text+".\n";index++;target=null;transitioned=true;
            Status("Closed "+s.text+"; result verified.");return;
        }
        var nextTarget=s.action=="open"?await Desktop.OpenApp(s.text,token):Apps.Match(Desktop.Windows(),s.text);
        // Window images were authorized for the previous selection only.
        if(!local&&!nextTarget.Same(target)){
            Expand();
            previousShare=MessageBox.Show(this,"Continue this task in "+nextTarget.Name+" and share only its visible client area with "+provider.Text+"?","Share new window",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
        }
        await SelectTarget(nextTarget,token,!local&&previousShare);
        transitioned=true;seen.Add(Recipe.Signature(s));index++;history+="Opened or selected "+s.text+"; matching window visible.\n";
        trail.Add("Window verified: "+nextTarget.Name);UpdatePlan();
        if(!local&&!ImageOn){Status("Window selected. Enable Share window to proceed with visual tasks.");}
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
        if(pendingMatched&&s.IsPoint&&!s.HasEnd){
            var refreshed=await Resolve(s.label,500,token);
            if(refreshed==null||Math.Abs(refreshed.x.Value-s.x.Value)>12||Math.Abs(refreshed.y.Value-s.y.Value)>12)
                throw new StaleViewException("The named control moved or became unavailable. No input sent.");
        }
        if(s.IsPoint){
            island.Hide();await layer.Draw(frame.Bounds,s,options.Pace,token,false);
        }
        if(s.action=="type"||s.action=="key"||s.action=="edit"||s.action=="shortcut"){
            if(await AccessibilityLane.Read(()=>Desktop.BlockedField(s.action=="edit"),1200,token,true))
                throw new InvalidOperationException("Input field could not be verified. Select the intended field or timeline.");
        }
        using(var fresh=ReadWindow(token))if(!frame.Similar(fresh,s))throw new StaleViewException("Screen changed before input. No input sent.");
        token.ThrowIfCancellationRequested();Desktop.Still(target,stamp);
        FieldEvidence before=null;
        var evidenceTarget=target;
        if(s.action=="type")before=await AccessibilityLane.Read(()=>FieldEvidence.Read(evidenceTarget),450,token,(FieldEvidence)null);
        Desktop.Still(target,stamp);
        await Desktop.Execute(target,frame,s,options.Pace,token);stamp=Desktop.Stamp();
        semanticVerified=false;
        bool verified=false;
        if(before!=null){
            for(int attempt=0;attempt<3;attempt++){
                await Task.Delay(attempt==0?35:90,token);Desktop.Still(target,stamp);
                var after=await AccessibilityLane.Read(()=>FieldEvidence.Read(evidenceTarget),450,token,(FieldEvidence)null);
                Desktop.Still(target,stamp);
                if(FieldEvidence.Inserted(before,after,s.text)){verified=true;break;}
            }
        }
        if(verified)verifiedInputs++;else unverifiedInputs++;
        index++;seen.Add(Recipe.Signature(s));
        string description=s.action=="type"?"Typed text":s.Summary();
        history+="Step "+index+": "+description+". Expected "+s.expected+"\n";
        trail.Add((verified?"Verified ":"Sent ")+index+"   "+description);UpdatePlan();
        if(verified)history+="Independent focused field readback confirms literal insertion.\n";
        else if(s.action=="type")history+="Literal insertion not independently verified; avoid automatic replay.\n";
        ClearObservation();
        if(localSteps==null&&ImageOn){sentFrame=frame;sentStep=s;frame=null;}
        Drop();Progress("Step "+index+" sent");
    }
    async Task<bool> ContinueAfter(CancellationToken token){
        if(target==null)return false;
        if(localSteps==null&&transitioned&&!ImageOn)return false;
        if(localSteps!=null&&index>=localSteps.Length){
            Status("Completed "+index+" local step(s). "+verifiedInputs+" input(s) verified by readback; "+unverifiedInputs+" input(s) require result review."+(semanticVerified?" Exact visible label verified.":""));quiet=true;
            island.Display("Sent "+index+"   ·   Check result",work,dock,false,voice.On);return false;
        }
        await Task.Delay(options.Pace==0?130:options.Pace==1?330:730,token);
        Desktop.Still(target,stamp);
        return true;
    }
    async void Commit(bool more){
        if(Busy||Guide||pending==null||pending.Annotation)return;
        if(more&&Automatic)autoStarted=true;
        await Work(async token=>{
            if(pending.action=="open"||pending.action=="switch"||pending.action=="close"){
                var action=pending;await Transition(action,token,localSteps!=null);
                if(more&&await ContinueAfter(token))await Loop(token);
                return;
            }
            await Focus(token);
            bool refreshNeeded=false;
            try{await Perform(token);}
            catch(StaleViewException){
                if(!TaskSafety.CanRecover(recoveries++,localSteps==null,Automatic,false))throw;
                history+="View changed before input; no action sent. Replan from current view.\n";
                refreshNeeded=true;
            }
            if(refreshNeeded){await Loop(token);return;}
            if(more&&await ContinueAfter(token))await Loop(token);
            else if(!more){
                Remember("Sent "+history);Status(verifiedInputs>0&&unverifiedInputs==0?"Input verified by focused field readback.":"Input sent. Check the result in the target window.");quiet=true;
                island.Display("Input sent   ·   Open for more",work,dock,false,voice.On);
            }
        });
    }
 }
}
