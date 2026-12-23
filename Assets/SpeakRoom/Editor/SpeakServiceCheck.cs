using System;
using System.Threading;
using UnityEditor;
using UnityEngine;

// Explicit opt-in smoke test. Only synthetic prompts and generated audio leave the Editor.
public static class SpeakServiceCheck
{
    public static async void Run()
    {
        int code=1;
        try
        {
            using var source=new CancellationTokenSource(TimeSpan.FromSeconds(135));
            var token=source.Token;
            foreach(bool chinese in new[]{false,true})
            {
                var bot=new SpeakInterview(chinese,chinese?"HSKK":"IELTS","Intermediate","Supportive",false,!chinese);
                var q=await bot.Ask("",token);
                if(string.IsNullOrWhiteSpace(q.translation))throw new Exception("No opening translation");
                var clip=await bot.Voice(q.speech,token);
                if(!clip||clip.length<.3f)throw new Exception("Empty examiner voice");
                UnityEngine.Object.DestroyImmediate(clip);
                var answer=await bot.Voice(chinese?"我的家乡有很多公园，我喜欢周末骑自行车。":"I like riding a bicycle in the park on weekends.",token);
                var transcript=await bot.Transcribe(WavUtility.FromAudioClip(answer,answer.samples),token);
                UnityEngine.Object.DestroyImmediate(answer);
                if(transcript.Length<5)throw new Exception("Empty transcription");
                var follow=await bot.Ask(transcript,token);
                if(string.IsNullOrWhiteSpace(follow.answerTranslation)||follow.speech==q.speech)throw new Exception("No follow-up");
                foreach(bool zh in new[]{false,true})
                {
                    bot.SetUI(zh);
                    var feedback=await bot.Feedback(token);
                    if(feedback.Length<15||feedback.Contains("unavailable")||feedback.Contains("暂时无法")||feedback.Contains("Local practice")||feedback.Contains("本地练习"))
                        throw new Exception("No model feedback");
                    Debug.Log("[SpeakRoom] Live feedback passed. Mandarin practice="+chinese+" Chinese UI="+zh);
                }
                Debug.Log("[SpeakRoom] Synthetic audio, follow-up and feedback passed for "+(chinese?"Mandarin":"English"));
            }
            code=0;
        }
        catch(Exception e){Debug.LogError("[SpeakRoom] Synthetic check failed: "+e.GetType().Name+" "+(e.GetType()==typeof(Exception)?e.Message:""));}
        EditorApplication.Exit(code);
    }
}
