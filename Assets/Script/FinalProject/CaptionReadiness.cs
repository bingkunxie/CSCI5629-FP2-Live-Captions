using System;
using FP2.Captions;
using UnityEngine;

// Real, explicitly requested speech check. This session never publishes or writes notes.
public sealed partial class QuestLiveCaptions
{
    private CaptionSession readinessSession;
    private bool readinessPassed,readinessArmed;
    private AudioClip readinessRecording;
    private string readinessMicrophone,readinessNotice="";
    private float readinessStarted;
    private bool ReadinessOpen=>experiencePage=="readiness";
    private bool MicrophoneAllowed {
        get {
#if UNITY_ANDROID && !UNITY_EDITOR
            return UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
#else
            return true;
#endif
        }
    }
    private void OpenReadiness()
    {
        if(workflow==null || workflow.phase!="preparing" || MeetingBusy)return;
        toolsOpen=historyOpen=false;experiencePage="readiness";readinessNotice="";DrawReadiness();
    }
    private void CreateReadinessSession(ICaptionGateway service)
    {
        DisposeReadinessTrial();readinessPassed=false;
        readinessSession=new CaptionSession(service,direction);readinessSession.Changed+=DrawReadiness;
    }
    private void DisposeReadinessTrial()
    {
        readinessArmed=false;
        if(readinessRecording!=null){Microphone.End(readinessMicrophone);Destroy(readinessRecording);readinessRecording=null;}
        if(readinessSession!=null){readinessSession.Changed-=DrawReadiness;readinessSession.Dispose();readinessSession=null;}
    }
    private void CloseReadiness()
    {DisposeReadinessTrial();experiencePage="";ShowWorkflowHome();}
    private void InvalidateReadiness()
    {readinessPassed=false;DisposeReadinessTrial();if(ReadinessOpen)readinessNotice=W("Check paused. Try a short phrase again.","检查已暂停，请重新试说一句。");}
    private void PrepareSpeechTrial()
    {
        readinessNotice="";
        readinessPassed=false;
        if(session==null)ConfigureGateway();
        if(gateway==null){readinessNotice=W("Connect USB and configure speech access with the device setup tool, then return here.","请连接 USB，用设备配置工具设置语音服务，然后返回重试。");DrawReadiness();return;}
        if(!MicrophoneAllowed)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
#endif
            readinessNotice=W("Allow microphone access in the system dialog, then select Try a phrase again. If denied permanently, enable it in Quest app permissions.","请在系统窗口允许麦克风，再选择试说一句。若已永久拒绝，请在 Quest 应用权限中开启。");DrawReadiness();return;
        }
        CreateReadinessSession(gateway);readinessArmed=true;DrawReadiness();
    }
    private bool BeginReadinessRecording()
    {
        if(!ReadinessOpen || !readinessArmed)return false;
        if(readinessRecording!=null)return true;
        if(!MicrophoneAllowed){readinessArmed=false;readinessNotice=W("Microphone permission is needed. Select Try a phrase.","需要麦克风权限，请选择试说一句。");DrawReadiness();return true;}
        if(Microphone.devices.Length==0){readinessArmed=false;readinessNotice=L("No microphone available.");DrawReadiness();return true;}
        if(!readinessSession.BeginCapture())return true;
        readinessMicrophone=Microphone.devices[0];
        try {readinessRecording=Microphone.Start(readinessMicrophone,false,8,sampleRate);if(readinessRecording==null)throw new InvalidOperationException();readinessStarted=Time.realtimeSinceStartup;}
        catch(Exception){readinessArmed=false;readinessSession.RejectCapture(L("Microphone did not start. Check permission and retry."));}
        DrawReadiness();return true;
    }
    private bool StopReadinessRecording()
    {
        if(!ReadinessOpen)return false;
        if(readinessRecording==null)return true;
        var captured=readinessRecording;readinessRecording=null;readinessArmed=false;
        int frames=Microphone.IsRecording(readinessMicrophone)?Microphone.GetPosition(readinessMicrophone):Time.realtimeSinceStartup-readinessStarted>=7.9f?captured.samples:0;
        Microphone.End(readinessMicrophone);
        try
        {
            if(frames<captured.frequency/4){readinessSession.RejectCapture(L("Too short. Hold the trigger while someone speaks."));return true;}
            float[] samples=new float[frames*captured.channels];if(!captured.GetData(samples,0))throw new InvalidOperationException();
            var conditioned=AudioConditioner.Process(samples,captured.channels,captured.frequency,noiseReduction);
            if(conditioned.Reject){readinessSession.RejectCapture(conditioned.Message);return true;}
            var clean=AudioClip.Create("Readiness trial",conditioned.Samples.Length,1,captured.frequency,false);
            try {clean.SetData(conditioned.Samples,0);_ = readinessSession.SubmitAsync(WavUtility.FromAudioClip(clean,conditioned.Samples.Length),true);}
            finally {Destroy(clean);}
        }
        catch(Exception){readinessSession.RejectCapture(L("Could not process microphone audio. Please retry."));}
        finally{Destroy(captured);}
        return true;
    }
    private void ConfirmReadiness()
    {
        if(readinessSession==null || readinessSession.State!=CaptionState.Reviewing)return;
        readinessPassed=true;DisposeReadinessTrial();DrawReadiness();
    }
    private void StartAfterReadiness()
    {
        DisposeReadinessTrial();experiencePage="";RequestWorkflow("start");
    }
    private void ReadinessTick()
    {if(readinessRecording!=null && Time.realtimeSinceStartup-readinessStarted>=8)StopReadinessRecording();}
    private void DrawReadiness()
    {
        if(!ReadinessOpen || meetingUI==null)return;
        bool reviewing=readinessSession?.State==CaptionState.Reviewing;
        bool busy=readinessSession!=null && (readinessSession.State==CaptionState.Listening || readinessSession.State==CaptionState.Transcribing || readinessSession.State==CaptionState.Translating);
        string body;string primary;Action action;
        if(readinessPassed)
        {
            body=W("Microphone, recognition and translation worked in this check.\nThe trial was not saved or sent to a partner.\nConnection can still change during a meeting.","本次麦克风、语音识别和翻译检查通过。\n试译未保存，也未发送给对方。\n会中连接仍可能变化。");
            primary=W("Start meeting","开始会议");action=StartAfterReadiness;
        }
        else if(reviewing)
        {
            body=ReadingText(readinessSession.DraftTranscript,readinessSession.DraftCaption);
            primary=W("B · Confirm check","B · 确认检查");action=ConfirmReadiness;
        }
        else
        {
            body=W("Speech setup: ","语音配置：")+(session!=null?W("available","已存在"):W("needed","待配置"))+"\n"+
                W("Microphone: ","麦克风：")+(MicrophoneAllowed?W("permission allowed","已允许权限"):W("permission needed","待授权"))+"\n"+
                (readinessSession?.State==CaptionState.Error?L(readinessSession.Status):busy?L(readinessSession.Status):readinessArmed?W("Hold right trigger and say a short phrase; release to translate.","按住右扳机试说一句，松开后翻译。"):W("Try a real phrase to check speech access. No meeting record is created.","试说一句，检查真实语音服务；不会生成会议记录。"));
            primary=busy?W("Cancel check","取消检查"):readinessArmed?W("Cancel recording practice","取消试说"):W("Try a phrase","试说一句");
            action=busy||readinessArmed?(Action)(()=>{InvalidateReadiness();DrawReadiness();}):PrepareSpeechTrial;
        }
        string pairNotice=pairRequired&&(!pairOnline||!pairReady||!workflowOnline)?W("Partner / meeting relay not ready. Connect both headsets before starting.","对方或会议中继尚未就绪，开始前请连接双方头显。"):"";
        string notice=readinessNotice.Length>0?readinessNotice:pairNotice;
        string[] labels;Action[] actions;
        if(reviewing){labels=new[]{primary,W("Try again","重新试说"),W("Back to preparation","返回会前准备")};actions=new[]{action,(Action)PrepareSpeechTrial,CloseReadiness};}
        else if(busy||readinessArmed){labels=new[]{primary,W("Back to preparation","返回会前准备")};actions=new[]{action,(Action)CloseReadiness};}
        else {labels=new[]{primary,readinessPassed?W("Check again","重新检查"):W("Skip check and start","跳过检查并开始"),W("Back to preparation","返回会前准备")};actions=new[]{action,readinessPassed?(Action)PrepareSpeechTrial:StartAfterReadiness,CloseReadiness};}
        meetingUI.DrawWorkflow(W("Before you begin","开始前检查"),readinessPassed?W("Check passed · this session only","本次检查通过 · 仅限当前使用"):W("Permission → real phrase → review","权限 → 真实试译 → 核对"),body,labels,actions,
            reviewing?W("A page · X retry · B confirm · Y back","A 翻页 · X 重试 · B 确认 · Y 返回"):PageNavigation,reviewing?"reading":"home","readiness-"+(readinessPassed?"passed":readinessSession?.State.ToString()??"setup"),notice);
    }
}
