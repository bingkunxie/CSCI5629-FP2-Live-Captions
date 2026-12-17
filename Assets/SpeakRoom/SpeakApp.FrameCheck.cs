#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using UnityEngine;

// Developer opt-in only. An app-private, single-use marker starts a controlled replay
// on a stationary headset. No access to the microphone, saved lines or examiner rotation.
public sealed partial class SpeakApp
{
    bool measuring;
    float[] frameMs;

    void TryFrameCheck()
    {
        var path=Path.Combine(QuestLiveCaptions.ConfigurationDirectory,"frame-check");
        if(!File.Exists(path))return;
        var mode=File.ReadAllText(path).Trim();
        File.Delete(path);
        if(mode!="replay" && mode!="online" && mode!="close")return;
        var file=Path.Combine(QuestLiveCaptions.ConfigurationDirectory,"frame-voice.wav");
        if(!File.Exists(file) || new FileInfo(file).Length>2000000)return;
        var speech=File.ReadAllBytes(file);
        File.Delete(file);
        StartCoroutine(FrameCheck(mode,speech));
    }

    static void TraceFrame(string text)=>Debug.Log("[SpeakFrames] "+text);

    IEnumerator FrameCheck(string mode, byte[] sample)
    {
        var origin=tracking.position;
        var rotation=tracking.rotation;
        frameMs=new float[12000];
        measuring=true;
        try
        {
            TraceFrame("start "+mode);
            float deadline=Now+30;
            while(!OVRManager.hasInputFocus && Now<deadline)yield return null;
            yield return new WaitForSecondsRealtime(2);
            if(!OVRManager.hasInputFocus){TraceFrame("no focus");yield break;}
            // Establish the same seated framing on the test stand. No per-frame camera offsets.
            tracking.rotation=Quaternion.Euler(5,0,0)*Quaternion.Inverse(head.rotation)*tracking.rotation;
            tracking.position+=new Vector3(0,1.22f,mode=="close"?.80f:0)-head.position;
            humans.DisplayCast(true);
            VirtualRoom();
            voice.volume=.22f;
            for(int i=0;i<(mode=="online"?1:4);i++)
            {
                actor=i;
                var start=Time.realtimeSinceStartupAsDouble;
                ShowExaminer(actor);
                var setup=(Time.realtimeSinceStartupAsDouble-start)*1000;
                ResetTranscript();
                view=View.Live;
                running=true;manual=true;paused=false;hidden=false;
                remaining=170;answers=0;
                reply=new SpeakReply {speech="What do you enjoy about your hometown?",translation="你喜欢家乡的哪些方面？",gesture="welcome"};
                AddLine(false,reply.speech,reply.translation);
                turn=Turn.Wait;
                Draw();
                float readyAt=Now;
                if(mode=="close")
                {
                    while(!humans.CloseView && Now-readyAt<12)yield return null;
                    if(!humans.CloseView){TraceFrame("close failed");yield break;}
                    TraceFrame($"near {i} ms={(Now-readyAt)*1000:F1}");
                }
                yield return new WaitForSecondsRealtime(3);
                if(paused||!OVRManager.hasInputFocus){TraceFrame("lost focus");yield break;}
                TraceFrame($"begin {i} setup={setup:F1} yaw={head.eulerAngles.y:F1} pitch={head.eulerAngles.x:F1}");
                var begin=Now;
                int count=0,phase=0,active=0;
                int gc=GC.CollectionCount(0);
                if(mode=="online")
                {
                    brain=NewBrain();
                    var token=Begin(50);
                    var opening=brain.Ask("",token);
                    while(!opening.IsCompleted && Now-begin<52){yield return null;RecordFrame(ref count);}
                    if(opening.Status!=System.Threading.Tasks.TaskStatus.RanToCompletion)
                    {
                        TraceFrame("opening failed "+opening.Exception?.GetBaseException().GetType().Name);
                        yield break;
                    }
                    TraceFrame("opening text");
                    reply=opening.Result;
                    ResetTranscript();AddLine(false,reply.speech,reply.translation);
                    turn=Turn.Thinking;Draw();
                    var audio=brain.Voice(reply.speech,token);
                    while(!audio.IsCompleted && Now-begin<54){yield return null;RecordFrame(ref count);}
                    if(audio.Status!=System.Threading.Tasks.TaskStatus.RanToCompletion || !audio.Result)
                    {
                        TraceFrame("voice failed "+audio.Exception?.GetBaseException().GetType().Name);
                        yield break;
                    }
                    Play(audio.Result);
                    TraceFrame("opening audio");
                }
                else Play(WavUtility.ToAudioClip(sample,"Replay"));
                while(Now-begin<(mode=="online"?115:18))
                {
                    yield return null;
                    RecordFrame(ref count);
                    if(paused||!OVRManager.hasInputFocus){TraceFrame("lost focus");yield break;}
                    if(voice.isPlaying) active++;
                    if(mode=="online")
                    {
                        if(turn==Turn.Failed){TraceFrame("service failed");yield break;}
                        if(turn==Turn.Wait && phase==0)
                        {
                            phase=1;TraceFrame("answer");Process(sample,false);
                        }
                        else if(phase==1 && turn==Turn.Speaking){phase=2;TraceFrame("follow-up audio");}
                        else if(phase==2 && turn==Turn.Wait){TraceFrame("follow-up complete");break;}
                    }
                    else
                    {
                        float t=Now-begin;
                        if(phase==0 && t>=6)
                        {
                            StopVoice();AwaitAnswer();humans.Listening=true;humans.React("listen");phase++;
                        }
                        if(phase==1 && t>=8)
                        {
                            humans.Listening=false;answers++;
                            AddLine(true,"I like walking near the lake on weekends.","我喜欢周末在湖边散步。");
                            turn=Turn.Thinking;humans.React("think");Draw();phase++;
                        }
                        if(phase==2 && t>=10)
                        {
                            reply.gesture="explain";
                            AddLine(false,"What do you see on a typical walk?","你散步时一般会看到什么？");
                            Play(WavUtility.ToAudioClip(sample,"Replay"));phase++;
                        }
                        if(phase==3 && t>=14){humans.React("encourage");phase++;}
                    }
                }
                if(humans.CloseView!=(mode=="close")){TraceFrame("distance failed");yield break;}
                TraceFrame($"end {i} active={active} gc={GC.CollectionCount(0)-gc} trim={humans.DetailReduction}");
                if(count>0)
                {
                    // Report events after the timing window so logging cannot affect it.
                    float elapsed=0;
                    for(int j=0;j<count;j++)
                    {
                        elapsed+=frameMs[j];
                        if(frameMs[j]>20.83f)TraceFrame($"delay {i} at={elapsed:F2} ms={frameMs[j]:F2}");
                    }
                    Array.Sort(frameMs,0,count);
                    int slow=0;
                    for(int j=0;j<count;j++)if(frameMs[j]>20.83f)slow++;
                    TraceFrame($"frames {i} n={count} p50={frameMs[count/2]:F2} p95={frameMs[count*95/100]:F2} p99={frameMs[count*99/100]:F2} max={frameMs[count-1]:F2} slow={slow}");
                }
                StopVoice();turn=Turn.Wait;humans.Listening=true;humans.React("listen");
                yield return new WaitForSecondsRealtime(1.8f);
                TraceFrame($"desk {i} mm={humans.DeskClearance():F2}");
                humans.Listening=false;
            }
            TraceFrame("complete");
        }
        finally
        {
            frameMs=null;
            measuring=false;
            if(tracking)tracking.SetPositionAndRotation(origin,rotation);
            if(voice && isActiveAndEnabled)
            {
                voice.volume=1;
                Home();ShowModes();
            }
        }
    }

    void RecordFrame(ref int count)
    {
        if(count<frameMs.Length)frameMs[count++]=Time.unscaledDeltaTime*1000;
    }
}

public partial class SpeakHumans
{
    // Bake only after measurement. Test the rendered skin, including fingertips.
    internal float DeskClearance()
    {
        var temp=new Mesh();
        float y=float.PositiveInfinity;
        foreach(var arm in exam)
        {
            var skin=arm.hand.GetComponentInChildren<SkinnedMeshRenderer>();
            skin.BakeMesh(temp);
            foreach(var p in temp.vertices)
            {
                var w=skin.transform.TransformPoint(p);
                if(Mathf.Abs(w.x)<.68f && w.z>=.42f && w.z<=1.54f)y=Mathf.Min(y,w.y);
            }
        }
        Destroy(temp);
        return (y-.75f)*1000;
    }
}
#endif
