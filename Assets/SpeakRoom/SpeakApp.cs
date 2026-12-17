using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FP2.Captions;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using U = UnityEngine.XR.CommonUsages;
using Device = UnityEngine.XR.InputDevices;

public sealed partial class SpeakApp : MonoBehaviour
{
    public Shader oakShader;
    public GameObject leftHandModel,rightHandModel;
    public TMP_FontAsset font;
    public Transform tracking, head;
    public Material pointerMaterial, litMaterial;
    Transform left, right;
    AudioSource voice;
    SpeakHumans humans;
    SpeakInterview brain;
    SpeakReply reply;
    bool zh, mandarin, mock, manual, hidden, paused, running, customRecording;
    int level=2, persona=1, duration, captions, exam, answers, page;
    float remaining, listenAt;
    string custom="", answer="", feedback="", error="";
    (string en,string cn) issue;
    void Issue(string en,string cn)
    {
        issue=(en,cn);
        error=L(en,cn);
    }
    AudioClip prepared;
    CancellationTokenSource request;
    enum View { Setup, Pick, Custom, Preparing, Ready, Live, Reviewing, Summary, Rooms, Scan, Place, Modes, Chat, Saved }
    enum Turn { Thinking, Speaking, Wait, Listening, Transcribing, Failed }
    View view;
    Turn turn;
    static readonly string[] English={"IELTS","TOEFL","Duolingo","Conversation","Job interview","Other"};
    static readonly string[] Chinese={"HSKK","TOCFL","Conversation","Job interview","Other"};
    static readonly string[] Levels={"Beginner","Elementary","Intermediate","Upper intermediate","Advanced"};
    static readonly string[] Personas={"Supportive","Professional","Strict"};
    static readonly int[] Minutes={3,5,10};
    string[] Exams=>mandarin?Chinese:English;
    string Exam=>exam==Exams.Length-1?custom:Exams[exam];
    string L(string en,string cn)=>zh?cn:en;
    float Now=>Time.unscaledTime;
    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        SpeakInterview.WarmConversation();
        // Preserve the project's mobile profile outside this scene.
        if(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset mobile)
        {
            previousScale=mobile.renderScale;
            mobile.renderScale=Mathf.Max(previousScale,.94f);
        }
#endif
        left=new GameObject("Left grip").transform;
        right=new GameObject("Right grip").transform;
        left.position=new Vector3(-.23f,.8f,.34f);
        right.position=new Vector3(.23f,.8f,.34f);
        voice=gameObject.AddComponent<AudioSource>();
        voice.playOnAwake=false;
        voice.spatialBlend=.35f;
        voice.minDistance=2;
        transform.position=new Vector3(0,1.18f,1.93f);
        studio=new GameObject("Interview studio").AddComponent<SpeakRoomEnvironment>();
        studio.Build(oakShader);
        deskSurface=studio.DeskSurface;
        LoadLines();
        lastActor=PlayerPrefs.GetInt("SpeakRoom.LastExaminer",-1);
        // Pay the procedural generation cost once, while the scene is loading.
        if(Application.isPlaying)WarmCast();
        ShowExaminer(actor);
        CreateUI();
        ShowModes();
        Debug.Log("[SpeakRoom] Conversation modes ready");
#if UNITY_ANDROID && !UNITY_EDITOR
        if(Debug.isDebugBuild)TryFrameCheck();
#endif
    }

    void Update()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!OVRManager.hasInputFocus)
        {
            beam.enabled=false;cursor.gameObject.SetActive(false);
            if(moving || highlighted>=0)CancelMove();
            if(customRecording || (!paused && running) || (view==View.Chat && listening))Interrupted();
            return;
        }
#endif
        bool hold=Controls();
        if(view==View.Chat){ChatUpdate();return;}
        humans.HeardSpeech=turn==Turn.Listening && gate.Heard && !paused;
        if(board!=null) ScrollBoard(ScrollInput(),Time.unscaledDeltaTime);
        if(view!=View.Live || paused)
        {
            if(customRecording) Sample(false);
            return;
        }
        if(running && !finishing)
        {
            remaining-=Time.unscaledDeltaTime;
            if(remaining<=0)
            {
                remaining=0;
                if(recording!=null && (gate.Heard || manual)) { StopMic(true); return; }
                if(turn!=Turn.Transcribing && turn!=Turn.Failed){Finish(); return;}
            }
        }
        if(turn==Turn.Speaking && !voice.isPlaying && Now>listenAt) AwaitAnswer();
        if(turn==Turn.Wait && Now>=listenAt && (!manual || hold)){if(hold)manual=true;StartMic();}
        if(turn==Turn.Listening)
        {
            if(hold && !manual){manual=true; Draw();}
            if(manual && !hold)StopMic(true);
            else Sample(!manual);
        }
        if(status!=null) UpdateStatus();
    }

    CancellationToken Begin(int seconds=38)
    {
        Cancel();
        request=new CancellationTokenSource(TimeSpan.FromSeconds(seconds));
        return request.Token;
    }
    void Cancel()
    {
        var old=request; request=null;
        if(old!=null){old.Cancel();old.Dispose();}
    }
    bool Current(CancellationToken token)=>request!=null && request.Token==token;
    SpeakInterview NewBrain()=>new SpeakInterview(mandarin,rehearsal.Length>0?"Conversation":Exam,Levels[level],Personas[persona],mock,zh)
        { Rehearsal=rehearsal, VoiceId=(mandarin?ChineseVoices:EnglishVoices)[actor] };
    async void Prepare()
    {
        if(rehearsal.Length==0 && string.IsNullOrWhiteSpace(Exam)){view=View.Custom;Draw();return;}
        error=answer=feedback="";
        reviewFailed=false;
        answers=page=0; hidden=captions==2; paused=manual=false;
        ResetTranscript();
        if(!assigned){ChooseExaminer();assigned=true;}
        brain=NewBrain();
        view=View.Preparing; Draw();
        var token=Begin();
        try
        {
            ShowExaminer(actor);
            var opening=await brain.Ask("",token);
            if(!Current(token))return;
            reply=opening;
            var clip=await brain.Voice(reply.speech,token);
            if(!Current(token)){Destroy(clip);return;}
            if(clip==null)throw new Exception();
            prepared=clip;view=View.Ready;Draw();
        }
        catch(Exception e)
        {
            if(!Current(token))return;
            view=rehearsal.Length>0?View.Saved:View.Setup;
            rehearsal="";brain=null;reply=null;
            Failure(e);Draw();
        }
    }
    void StartSession()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {

            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            Issue("Allow microphone access, then start.","请允许麦克风访问，然后开始。");Draw();return;
        }
#endif
        lastActor=actor;
        PlayerPrefs.SetInt("SpeakRoom.LastExaminer",actor);
        PlayerPrefs.Save();
        assigned=false;
        running=true;
        humans.Persona=Personas[persona];
        AddLine(false,reply.speech,reply.translation);
        remaining=Minutes[duration]*60;
        view=View.Live;error="";
        var clip=prepared; prepared=null;
        Play(clip);
    }
    void Play(AudioClip clip)
    {
        StopVoice();
        voice.clip=clip;
        humans.React(answers==0?"welcome":reply.gesture);
        turn=Turn.Speaking;listenAt=Now+.2f;
        voice.Play();Draw();
        Debug.Log("[SpeakRoom] Playing examiner audio");
    }
    void StopVoice()
    {
        voice.Stop();
        if(voice.clip!=null){var old=voice.clip;voice.clip=null;Destroy(old);}
    }
    void AwaitAnswer()
    {
        turn=Turn.Wait; listenAt=Now+.38f; Draw();
    }
    async void Process(byte[] wav,bool topic)
    {
        var token=Begin(55);
        if(!topic){pendingWav=wav;turn=Turn.Transcribing;humans.React("think");Draw();}
        else {view=View.Preparing;Draw();}
        try
        {
            string heard=await (topic?NewBrain():brain).Transcribe(wav,token);
            if(!Current(token))return;
            if(string.IsNullOrWhiteSpace(heard)) throw new InvalidOperationException();
            if(topic)
            {
                int length=Math.Min(160,heard.Length);
                if(char.IsHighSurrogate(heard[length-1]))length--;
                custom=heard.Substring(0,length);view=View.Custom;Draw();return;
            }
            pendingWav=null;
            answer=heard;answers++;page=0;
            AddLine(true,heard,"");
            if(finishing || remaining<=0)
            {
                brain.Remember(answer);
                turn=Turn.Thinking;
                Finish();
                return;
            }
            turn=Turn.Thinking;Draw();
            await Next(token);
        }
        catch(Exception e)
        {
            if(!Current(token))return;
            if(topic) view=View.Custom;
            Failure(e);Draw();
        }
    }
    byte[] pendingWav;
    bool retryQuestion, finishing, assigned;
    async Task Next(CancellationToken token)
    {
        retryQuestion=true;
        var next=await brain.Ask(answer,token);
        if(!Current(token))return;
        retryQuestion=false;
        if(remaining<=0){Finish();return;}
        // One atlas upload and one layout pass for the translation and new question.
        PrepareGlyphs(next.speech,next.translation,next.answerTranslation);
        bool updated=TranslateLastAnswer(next.answerTranslation);
        reply=next;
        AppendLine(false,reply.speech,reply.translation,updated);
        Draw();
        await ReadQuestion(token);
    }
    async Task ReadQuestion(CancellationToken token)
    {
        var clip=await brain.Voice(reply.speech,token);
        if(!Current(token)){Destroy(clip);return;}
        if(clip==null)throw new Exception();
        Play(clip);
    }
    async void Repeat()
    {
        StopMic(false);StopVoice();error="";
        if(pendingWav!=null){Process(pendingWav,false);return;}
        turn=Turn.Thinking;Draw();
        var token=Begin();
        try{if(retryQuestion)await Next(token);else await ReadQuestion(token);}
        catch(Exception e){if(Current(token)){Failure(e);Draw();}}
    }
    void Failure(Exception ex)
    {
        Debug.LogWarning("[SpeakRoom] "+ex.GetType().Name);
        if(view!=View.Live)Issue("Check the network and try again.","请检查网络后重试。");
        else
        {
            turn=Turn.Failed;
            if(pendingWav!=null)Issue("Retry this answer without speaking again.","回答识别失败，点重试即可，无需重说。");
            else if(retryQuestion)Issue("Retry to get the next question.","获取下一题失败，请重试。");
            else Issue("Retry to hear the question.","问题语音播放失败，请重试。");
        }
    }
    void Pause()
    {
        if(paused){paused=false;if(turn==Turn.Wait)AwaitAnswer();else Repeat();return;}
        paused=true;Cancel();StopMic(false);StopVoice();
        if(turn==Turn.Listening)turn=Turn.Wait;
        Draw();
    }
    bool reviewFailed;
    void PracticeAgain()
    {
        // Reuse the selected topic and the saved line, never the prior turns.
        Cancel();
        retryQuestion=finishing=running=false;
        pendingWav=null;
        reply=null;
        Prepare();
    }
    async void Finish()
    {
        if(view==View.Live)
        {
            finishing=true;
            if(recording!=null && (gate.Heard || manual))
            {
                StopMic(true);
                if(turn==Turn.Transcribing)return;
            }
            if(turn==Turn.Transcribing && !paused)return;
            if(paused && pendingWav!=null){paused=false;Process(pendingWav,false);return;}
        }
        pendingWav=null;finishing=false;
        running=false;paused=false;StopMic(false);StopVoice();
        reviewFailed=false;
        view=View.Reviewing;Draw();
        var token=Begin();
        string result=null;
        try{if(answers>0)result=await brain.Feedback(token);}
        catch(Exception){/* A failed refresh must leave the last feedback readable. */}
        if(Current(token))ShowFeedback(result);
    }
    void ShowFeedback(string result)
    {
        reviewFailed=answers>0 && string.IsNullOrWhiteSpace(result);
        if(!reviewFailed){feedback=result??"";page=0;}
        view=View.Summary;Draw();
    }
    void Home()
    {
        Cancel();StopMic(false);StopVoice();
        if(prepared!=null)Destroy(prepared);
        pendingWav=null;finishing=false;prepared=null;reply=null;brain=null;retryQuestion=running=paused=false;
        ResetTranscript();
        optionsOpen=false;
        if(topicBeforeEdit!=null){custom=topicBeforeEdit;topicBeforeEdit=null;}
        rehearsal=error="";view=View.Setup;Draw();
    }
    void OnEnable()
    {
        OVRManager.InputFocusLost+=Interrupted;
        OVRManager.HMDUnmounted+=Interrupted;
    }
    void OnDisable()
    {
        OVRManager.InputFocusLost-=Interrupted;
        OVRManager.HMDUnmounted-=Interrupted;
    }
    void Interrupted()
    {
        waitForRelease=true;dragging=false;
        OnApplicationPause(true);
    }
    void OnApplicationPause(bool pause)
    {
        if(pause && view==View.Chat && listening)PauseChat();
        if(pause && (moving || highlighted>=0))CancelMove();
        if(pause && running && !paused)Pause();
        if(pause && customRecording){StopMic(false);Draw();}
    }
#if UNITY_ANDROID && !UNITY_EDITOR
    float previousScale;
#endif
    void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if(previousScale>0 && UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline is UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset mobile)
            mobile.renderScale=previousScale;
#endif
        ++scanId;
        if(Application.isPlaying)
            foreach(var cast in preparedCast)if(cast)Destroy(cast.gameObject);
        StopChat();
        if(edge)Destroy(edge.gameObject);
        if(roomLight)Destroy(roomLight.gameObject);
        if(roomKit)Destroy(roomKit.gameObject);
        Cancel();if(recording!=null)StopMic(false);
        if(prepared!=null)Destroy(prepared);
        if(voice!=null)StopVoice();
        foreach(var action in actions)action.Dispose();
    }
}
