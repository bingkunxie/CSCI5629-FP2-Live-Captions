using System;
using FP2.Captions;
using UnityEngine;

public sealed partial class SpeakApp
{
    readonly SpeakGate gate=new SpeakGate();
    AudioClip recording;
    string mic;
    int checkedAt, firstVoice;
    float opened,peak;
    float[] chunk;
    void StartMic(bool topic=false)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(measuring)return;
#endif
        if(recording!=null)return;
        error="";
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            Issue("Allow the microphone, then try again.","请允许使用麦克风后重试。");turn=Turn.Failed;Draw();return;
        }
#endif
        try
        {
            var devices=Microphone.devices;
            if(devices.Length==0)throw new InvalidOperationException();
            mic=devices[0];
            recording=Microphone.Start(mic,false,topic?20:65,16000);
            if(recording==null)throw new InvalidOperationException();
            customRecording=topic;
            checkedAt=firstVoice=0;opened=Now;gate.Reset();peak=0;
            int window=recording.channels*Math.Max(1,recording.frequency/25);
            if(chunk==null || chunk.Length!=window)chunk=new float[window];
            if(view==View.Chat)return;
            if(!topic){turn=Turn.Listening;humans.Listening=true;}
            Draw();
        }
        catch(Exception){MicError();}
    }
    void MicError()
    {
        StopMic(false);
        if(view==View.Chat)StopChat();
        Issue("Microphone unavailable. Check access and retry.","麦克风不可用，请检查权限并重试。");
        turn=Turn.Failed; Draw();
    }
    void Sample(bool automatic)
    {
        if(recording==null)return;
        int frames=Microphone.GetPosition(mic);
        if(frames<=0 && Now-opened>2.5f){MicError();return;}
        int step=chunk.Length/recording.channels;
        while(checkedAt+step<=frames)
        {
            if(!recording.GetData(chunk,checkedAt)){MicError();return;}
            checkedAt+=step;
            float energy=0;
            foreach(var s in chunk)energy+=s*s;
            peak=Mathf.Sqrt(energy/chunk.Length);
            bool ended=gate.Observe(peak,step/(float)recording.frequency,view==View.Chat?.64f:1.55f);
            if(gate.Heard && firstVoice==0)firstVoice=checkedAt;
            if(ended&&automatic){StopMic(true);return;}
        }
        if(view==View.Chat)
        {
            // Split continuous speech into short phrases. Restart silent buffers without sending them.
            if((gate.Heard && checkedAt-firstVoice>=recording.frequency*9) || Now-opened>55)StopMic(gate.Heard);
            return;
        }
        if(Now-opened>(customRecording?18:60))
        {
            if(automatic && !gate.Heard){StopMic(false);AwaitAnswer();}
            else StopMic(true);
        }
    }
    void StopMic(bool send)
    {
        if(recording==null)return;
        var clip=recording;recording=null;
        bool topic=customRecording;customRecording=false;
        if(humans!=null)humans.Listening=false;
        int frames=Math.Min(clip.samples,Microphone.GetPosition(mic));
        Microphone.End(mic);
        try
        {
            if(!send)return;
            int offset=Math.Max(0,firstVoice-clip.frequency);
            frames-=offset;
            var data=new float[Math.Max(0,frames)*clip.channels];
            if(frames<clip.frequency/4 || !clip.GetData(data,offset))throw new InvalidOperationException();
            var clean=AudioConditioner.Process(data,clip.channels,clip.frequency,true);
            if(clean.Reject)throw new InvalidOperationException();
            var wav=WavUtility.FromSamples(clean.Samples,1,clip.frequency);
            if(view==View.Chat)
            {
                if(conversation.Enqueue(wav))repeatPhraseUntil=0;
                else repeatPhraseUntil=Now+2.5f;
            }
            else Process(wav,topic);
        }
        catch(Exception ex)
        {
            if(view==View.Chat)
            {
                if(!(ex is InvalidOperationException))Debug.LogWarning("[SpeakRoom] Audio: "+ex.GetType().Name);
                repeatPhraseUntil=Now+2.5f;
                return;
            }
            Issue("I couldn't hear that. Please try again.","没有听清，请再试一次。");
            if(!topic){turn=Turn.Wait;listenAt=Now+1.7f;}
            Draw();
        }
        finally{Destroy(clip);}
    }
}
