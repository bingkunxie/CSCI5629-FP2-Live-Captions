using System;
using System.Collections;
using System.Diagnostics;
using System.IO;
using FP2.Captions;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

public sealed partial class QuestLiveCaptions : MonoBehaviour, IVoicePlayback
{
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text hintText;
    [SerializeField] private RectTransform panel;
    [SerializeField] private TMP_Text languageLabel;
    [SerializeField] private TMP_Text modeText;
    [SerializeField] private ThumbsUpEffects gestures;
    [SerializeField] private AudioSource voiceOutput;
    [SerializeField] private TranslationDirection direction = TranslationDirection.EnglishToMandarin;
    private MandarinCaptionGateway gateway;
    private TranslatedVoice voice;
    private AudioClip speechClip;
    private string configuredEndpoint, configuredKey;
    public TranslationDirection Direction => direction;
    public bool VoiceEnabled => voice != null && voice.Enabled;
    private string TargetLanguageCode => direction == TranslationDirection.MandarinToEnglish ? "en" : "zh";
    [SerializeField, Range(1, 15)] private int maxRecordingSeconds = 15;
    [SerializeField] private int sampleRate = 16000;
    private CaptionSession session;
    private AudioClip recording;
    private string microphone;
    private float recordingStarted;
    private bool upper;
    private string routeLabel = "Direct UMN HTTPS";
    private long captureEnded;
    private long submittedAt;
    private int timingAttempt;
    private bool measuringCapture;
    private int lastShownRevision;
    private int page = 1;

    public static string KeyPath => Application.isEditor
        ? Environment.GetEnvironmentVariable("UMN_GATEWAY_KEY_FILE") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../.secrets/umn-key.txt"))
        : Path.Combine(ConfigurationDirectory, "umn-key.txt");

    internal static string ConfigurationDirectory
    {
        get
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
            using var directory = activity.Call<AndroidJavaObject>("getFilesDir");
            return directory.Call<string>("getAbsolutePath");
#else
            return Environment.GetEnvironmentVariable("FP2_DATA_DIR") ?? Application.persistentDataPath;
#endif
        }
    }

    private void Awake()
    {
        if (captionText == null || statusText == null || hintText == null || panel == null || languageLabel == null || modeText == null || voiceOutput == null)
        { Debug.LogError("[FP2] Caption scene references missing."); enabled = false; return; }
        InitializeTools();
        InitializePair();
        InitializeMeeting();
        InitializeWorkflow();
        InitializeExperience();
        ShowDirection();
        statusText.text = L("Ready to configure");
        UpdateHint();
        if (gestures != null) gestures.StatusChanged += RefreshModes;
    }

    private IEnumerator Start()
    {
#if UNITY_EDITOR_OSX || UNITY_STANDALONE_OSX
        yield return Application.RequestUserAuthorization(UserAuthorization.Microphone);
#endif
        yield return null;
        ConfigureGateway();
    }

    public void ConfigureGateway()
    {
        if (session != null) return;
        try
        {
            string key = File.Exists(KeyPath) ? File.ReadAllText(KeyPath).Trim() : "";
            if (string.IsNullOrWhiteSpace(key)) { statusText.text = L("Course gateway key not configured."); return; }
            string endpoint = "https://api.aigateway.umn.edu";
            string routePath = Path.Combine(ConfigurationDirectory, "gateway-url.txt");
            if (Debug.isDebugBuild && File.Exists(routePath) && File.ReadAllText(routePath).Trim() == "http://127.0.0.1:8765")
            { endpoint = "http://127.0.0.1:8765"; routeLabel = "USB / laptop VPN relay"; }
            configuredEndpoint = endpoint; configuredKey = key;
            CreateCaptionSession();
            voice = new TranslatedVoice(gateway, this);
            voice.Changed += RefreshModes;
            if (gestures != null)
            {
                gestures.Configure((jpeg, token) => gateway.ClassifyThumbsUpAsync(jpeg, token));
                gestures.CanSample = () => session != null &&
                    session.State != CaptionState.Listening && session.State != CaptionState.Transcribing && session.State != CaptionState.Translating;
            }
            RefreshView();
            Debug.Log("[FP2] Ready. Route=" + routeLabel);
        }
        catch (IOException) { statusText.text = L("Cannot read the local course key."); }
    }

    private void CreateCaptionSession()
    {
        gateway = new MandarinCaptionGateway(configuredEndpoint, configuredKey, direction);
        ApplyVoicePreset();
        session = new CaptionSession(gateway, direction);
        session.Changed += RefreshView;
        lastShownRevision = 0;
        page = 1; captionText.pageToDisplay = 1;
    }

    public void ToggleVoice()
    {
        if (meetingUI!=null && (meetingUI.CorrectionOpen || (workflow!=null && meetingUI.EditorVisible))) { meetingUI.SaveEditor();return; }
        if (HandleWorkflowInput("apply")) return;
        if (HandleToolsInput("apply")) return;
        if (session!=null && session.State==CaptionState.Reviewing)
        { RunWithPairTurn(()=>session.AcceptDraft());return; }
        if (session!=null && session.CanRevise && session.State==CaptionState.Error)
        { RunWithPairTurn(()=>{_ = session.RetryTranslationAsync();});return; }
        if(workflow!=null){DrawCaptionStatus();return;}
        if (pairRequired && (!pairOnline || !string.IsNullOrEmpty(pairOwner))) return;
        if (voice == null) ConfigureGateway();
        if (voice == null) return;
        voice.SetEnabled(!voice.Enabled);
        if (voice.Enabled && session.State == CaptionState.Ready && !session.CaptionIsPrevious)
            _ = voice.PresentAsync(session.Caption, TargetLanguageCode);
        RefreshModes();
    }

    public void ToggleDirection()
    {
        if(!changePreference)
        {
            if (HandleWorkflowInput("close")) return;
            if (HandleToolsInput("close")) return;
            if(workflow!=null){ShowWorkflowHome();return;}
        }
        if(session!=null && session.HasRecoverableDraft)return;
        if(!changePreference)CancelCurrentTurn();else{ReleasePairTurn();voice?.Cancel();session?.Cancel();}
        if (session != null) { session.Changed -= RefreshView; session.Dispose(); session = null; }
        InvalidateReadiness();
        direction = direction == TranslationDirection.MandarinToEnglish ? TranslationDirection.EnglishToMandarin : TranslationDirection.MandarinToEnglish;
        latestCaption=latestRemoteRecord==null?"":TargetLanguageCode==latestRemoteRecord.sourceLanguage?latestRemoteRecord.source:latestRemoteRecord.translation;
        ShowDirection();
        if (!string.IsNullOrEmpty(configuredKey))
        {
            bool enabledVoice = voice != null && voice.Enabled;
            if (voice != null) { voice.Changed -= RefreshModes; voice.Dispose(); }
            CreateCaptionSession();
            voice = new TranslatedVoice(gateway, this);
            voice.Changed += RefreshModes; voice.SetEnabled(enabledVoice);
        }
        RefreshView();
        UpdateHint();
        DrawPairStatus();
        Debug.Log("[FP2 UI] Source language=" + (PairChinese ? "zh" : "en"));
    }

    public void ToggleCameraGestures() { if (!toolsOpen && !historyOpen) gestures?.ToggleCameraMode(); }

    private string L(string text) => UiText.Get(text, PairChinese);

    private void ShowDirection()
    {
        meetingUI?.SetLanguage(PairChinese);
        languageLabel.text = PairChinese ? "普通话 → 英语" : "English → Mandarin";
        captionText.richText=false;
        captionText.text = PairChinese ? "英文译文将显示在这里。" : "Mandarin translations will appear here.";
        captionText.ForceMeshUpdate();
        RefreshModes();
        if(meetingUI!=null && meetingUI.WorkflowVisible)DrawWorkflowView();
    }

    private void RefreshModes()
    {
        if (modeText == null) return;
        string voiceMode = voice == null || !voice.Enabled ? L("OFF") : voice.State == VoiceState.Preparing ? L("preparing") :
            voice.State == VoiceState.Speaking ? L("speaking") : voice.State == VoiceState.Error ? L("unavailable; toggle to retry") : L("ON");
        if(workflow!=null)
        {
            string message=string.IsNullOrEmpty(notebookMessage)?"":L(notebookMessage);
            if(!notebookEnabled && message.Length==0)message=W("Recording notes is off","会议记录已关闭");
            if(voice!=null && voice.Enabled && (voice.State==VoiceState.Preparing || voice.State==VoiceState.Speaking || voice.State==VoiceState.Error))
                message=(message.Length>0?message+"  ·  ":"")+L("Voice: ")+voiceMode;
            modeText.text=message;
            modeText.gameObject.SetActive(message.Length>0 && meetingUI!=null && !meetingUI.WorkflowVisible && !meetingUI.EditorVisible);
            return;
        }
        modeText.text = L("Voice: ") + voiceMode + L("  |  Speaker ") + speaker +
            L("  |  Notes: ") + (notebookEnabled ? L("ON") : L("OFF")) +
            (notebook == null ? "" : " (" + (workflow==null?notebook.Entries.Count:MeetingTurnCount) + ")") +
            (string.IsNullOrEmpty(notebookMessage) ? "" : "\n" + L(notebookMessage));
    }

    void IVoicePlayback.Play(byte[] wav)
    {
        StopSpeech();
        speechClip = WavUtility.ToAudioClip(wav, "Translated speech");
        voiceOutput.clip = speechClip;
        voiceOutput.Play();
    }
    void IVoicePlayback.Stop() => StopSpeech();
    private void StopSpeech()
    {
        if (voiceOutput != null) { voiceOutput.Stop(); voiceOutput.clip = null; }
        if (speechClip != null) { Destroy(speechClip); speechClip = null; }
    }

    private void Update()
    {
        PairTick();PollSourceCorrection();ReadinessTick();WorkflowTick();
        if (voice != null && voice.State == VoiceState.Speaking && !voiceOutput.isPlaying) voice.PlaybackEnded();
        if (recording != null && Time.realtimeSinceStartup - recordingStarted >= maxRecordingSeconds) StopListening();
    }

    [ContextMenu("Begin Listening")]
    public void BeginListening()
    {
        Debug.Log("[FP2] Trigger begin state=" + (session == null ? "Unconfigured" : session.State.ToString()));
        if (!isActiveAndEnabled) return;
        if(GuideBeginRecording())return;
        if(ReadinessOpen && meetingUI!=null && meetingUI.TryClickPointedChoice())return;
        if(BeginReadinessRecording())return;
        if (meetingUI != null && meetingUI.TryConsumeTrigger()) return;
        if (toolsOpen || historyOpen || pendingPairAction!=null || pendingRecord!=null) return;
        if(workflow!=null && (workflow.phase!="live" || (pairRequired&&!workflowOnline))) {DrawWorkflowView();return;}
        if (session == null) ConfigureGateway();
        if (session == null) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone);
            statusText.text = L("Allow microphone access, then hold the trigger again.");
            return;
        }
#endif
        if (Microphone.devices.Length == 0) { statusText.text = L("No microphone available."); return; }
        if (RequestPairTurn()) return;
        if (!session.BeginCapture()) return;
        voice?.Cancel();
        microphone = Microphone.devices[0];
        try
        {
            Microphone.End(microphone);
            recording = Microphone.Start(microphone, false, maxRecordingSeconds, sampleRate);
            if (recording == null) throw new InvalidOperationException();
            recordingStarted = Time.realtimeSinceStartup;
            Debug.Log("[FP2] Microphone start active=" + Microphone.IsRecording(microphone) +
                " frequency=" + recording.frequency + " capacity_frames=" + recording.samples);
        }
        catch (Exception) { session.RejectCapture(L("Microphone did not start. Check permission and retry.")); }
    }

    [ContextMenu("Stop Listening")]
    public void StopListening()
    {
        if(GuideStopRecording())return;
        if(StopReadinessRecording())return;
        StopPairTrigger();
        if (recording == null || session == null) return;
        captureEnded = Stopwatch.GetTimestamp();
        bool microphoneActive = Microphone.IsRecording(microphone);
        float heldSeconds = Time.realtimeSinceStartup - recordingStarted;
        int frames = microphoneActive ? Microphone.GetPosition(microphone) :
            heldSeconds >= maxRecordingSeconds - .1f ? recording.samples : 0;
        Debug.Log("[FP2] Trigger stop elapsed_s=" + (Time.realtimeSinceStartup - recordingStarted).ToString("F3") +
            " active=" + microphoneActive + " position_frames=" + frames + " frequency=" + recording.frequency);
        Microphone.End(microphone);
        AudioClip captured = recording;
        recording = null;
        try
        {
            if (frames < captured.frequency / 4)
            { session.RejectCapture(L("Too short. Hold the trigger while someone speaks.")); return; }
            float[] samples = new float[frames * captured.channels];
            if (!captured.GetData(samples, 0)) throw new InvalidOperationException("Cannot read microphone samples.");
            ConditionedAudio conditioned = AudioConditioner.Process(samples, captured.channels, captured.frequency, noiseReduction);
            audioQuality = conditioned.Message;
            if (conditioned.Reject) { session.RejectCapture(conditioned.Message); return; }
            AudioClip cleaned = AudioClip.Create("Conditioned capture", conditioned.Samples.Length, 1, captured.frequency, false);
            try
            {
                cleaned.SetData(conditioned.Samples, 0);
                byte[] wav = WavUtility.FromAudioClip(cleaned, conditioned.Samples.Length);
                submittedAt = Stopwatch.GetTimestamp();
                measuringCapture = true;
                timingAttempt++;
                _ = session.SubmitAsync(wav, reviewEveryTurn || pairRequired || conditioned.NeedsReview);
            }
            finally { Destroy(cleaned); }
        }
        catch (Exception) { session.RejectCapture(L("Could not process microphone audio. Please retry.")); }
        finally { Destroy(captured); }
    }

    public void CancelCurrentTurn()
    {
        if(ReadinessOpen){CloseReadiness();return;}
        if(correctionChoicesOpen){CloseCorrectionChoices();return;}
        if(meetingUI!=null && meetingUI.CorrectionOpen) { meetingUI.CloseEditor();RefreshView();return; }
        if(workflow!=null && meetingUI.WorkflowVisible){HandleWorkflowInput("close");return;}
        ReleasePairTurn();
        Debug.Log("[FP2] Cancel state=" + (session == null ? "Unconfigured" : session.State.ToString()) + " recording=" + (recording != null));
        if (recording != null)
        {
            Microphone.End(microphone);
            Destroy(recording); recording = null;
        }
        voice?.Cancel();
        session?.Cancel();
        if (!toolsOpen && !historyOpen && session != null)
        {
            captionText.richText=false;
            captionText.text = !string.IsNullOrEmpty(latestCaption) ? latestCaption : session.Caption.Length > 0 ? session.Caption : L("Ready for the next speaker.");
            captionText.pageToDisplay = 1;
        }
    }

    public void ToggleHeight()
    {
        if (HandleWorkflowInput("previous")) return;
        if (HandleToolsInput("previous")) return;
        if (session != null && meetingUI != null && !meetingUI.EditorVisible &&
            session.State == CaptionState.Translating)
            session.PauseForCorrection();
        if(session!=null && session.CanRevise)
        {
            if(meetingUI!=null && !meetingUI.CorrectionOpen)
                OpenSourceCorrection();
            return;
        }
        if(workflow!=null){captionText.ForceMeshUpdate();page=Math.Max(1,page-1);captionText.pageToDisplay=page;UpdateHint();return;}
        upper = !upper;
        panel.localPosition = new Vector3(0, upper ? -0.25f : -0.50f, 1.5f);
    }

    public void NextPage()
    {
        if (HandleWorkflowInput("next")) return;
        if (HandleToolsInput("next")) return;
        if(meetingUI!=null && meetingUI.CorrectionOpen)return;
        captionText.ForceMeshUpdate();
        int count = Math.Max(1, captionText.textInfo.pageCount);
        page = page % count + 1;
        captionText.pageToDisplay = page;
        UpdateHint();
    }

    private void RefreshView()
    {
        if (session != null && (session.State == CaptionState.Error || session.State == CaptionState.Listening ||
            (session.State == CaptionState.Ready && !session.HasRecoverableDraft && session.CaptionRevision == lastShownRevision)))
            measuringCapture = false;
        ApplyCaptionTypography();captionText.richText=false;
        if (session == null) { statusText.text=L(statusText.text); RefreshModes(); return; }
        if (!toolsOpen && !historyOpen && session.State != CaptionState.Reviewing)
            captionText.text = !string.IsNullOrEmpty(latestCaption) ? latestCaption : session.Caption.Length > 0 ? session.Caption : L("Ready for one speaker at a time.");
        statusText.text = L(session.Status) + (workflow==null?"  |  " + L(routeLabel):"");
        statusText.color = session.State == CaptionState.Error ? new Color(1f, .72f, .55f) : new Color(.65f, .93f, .83f);
        if (session.CaptionRevision > lastShownRevision)
        {
            latestRemoteRecord=null;latestCaption=session.Caption;
            captionText.text = session.Caption;
            SaveAcceptedTurn();
            PublishPairResult();
            lastShownRevision = session.CaptionRevision;
            page = 1; captionText.pageToDisplay = 1;
            captionText.ForceMeshUpdate();
            if (!session.WasReviewed) MeasureCaptionFrame(false);
            if (voice != null) _ = voice.PresentAsync(session.Caption, TargetLanguageCode);
        }
        if (session.State == CaptionState.Reviewing)
        {
            captionText.richText=true;captionText.text=ReadingText(session.DraftTranscript,session.DraftCaption);
            page = 1; captionText.pageToDisplay = 1;
            captionText.ForceMeshUpdate();
            statusText.text = L(audioQuality) + L("  |  Check each speaker separately.");
            MeasureCaptionFrame(false);
        }
        if(session.HasRecoverableDraft && session.State!=CaptionState.Reviewing)
        {
            captionText.richText = true;
            captionText.text = ReadingText(session.DraftTranscript, null);
            page = captionText.pageToDisplay = 1;
            captionText.ForceMeshUpdate();
            if (session.State == CaptionState.Translating) MeasureCaptionFrame(true);
            if(session.State==CaptionState.Error)statusText.text += "  |  "+L("Source retained; B retries translation.");
        }
        // A previous caption stays visible but is explicitly identified during the next turn.
        if (session.CaptionIsPrevious && !session.HasRecoverableDraft) statusText.text += L("  |  Previous translation");
        if(workflow!=null)DrawCaptionStatus();
        UpdateHint();
        RefreshModes();
    }

    private void MeasureCaptionFrame(bool sourceOnly)
    {
        if (!Application.isPlaying || !measuringCapture || captureEnded <= 0) return;
        StartCoroutine(LogCaptionFrame(session, timingAttempt, sourceOnly));
    }

    private IEnumerator LogCaptionFrame(CaptionSession owner, int attempt, bool sourceOnly)
    {
        yield return new WaitForEndOfFrame();
        if (!measuringCapture || attempt != timingAttempt || owner != session ||
            !captionText.isActiveAndEnabled || toolsOpen || historyOpen ||
            (meetingUI != null && (meetingUI.WorkflowVisible || meetingUI.EditorVisible))) yield break;
        double elapsed = (Stopwatch.GetTimestamp() - captureEnded) / (double)Stopwatch.Frequency;
        if (sourceOnly)
        {
            // A same-frame completion never presented a separate original-only frame.
            if (owner.State == CaptionState.Translating)
                Debug.Log($"[FP2] attempt={attempt} capture_to_original_frame_s={elapsed:F3}");
            yield break;
        }
        if (owner.State != CaptionState.Reviewing && owner.State != CaptionState.Ready) yield break;
        measuringCapture = false;
        double prep = (submittedAt - captureEnded) / (double)Stopwatch.Frequency;
        Debug.Log($"[FP2] Caption ready capture_to_caption_frame_s={elapsed:F3} stt_s={owner.TranscriptionSeconds:F3} translation_s={owner.TranslationSeconds:F3} audio_prep_s={prep:F3} attempt={attempt}");
    }

    private void DrawCaptionStatus()
    {
        if(session==null || toolsOpen || historyOpen)return;
        if(session.State==CaptionState.Reviewing)
            statusText.text=notebookEnabled && notebook!=null ? W("Review before saving","待核对 · 尚未保存")
                : W("Review · no local recording","待核对 · 不保存到本机");
        else if(session.State==CaptionState.Error && session.HasRecoverableDraft)statusText.text=L(session.Status)+W("\nOriginal retained. B retries translation.","\n原文已保留；按 B 重试翻译。");
        else if(session.State==CaptionState.Transcribing)statusText.text=W("Recognizing speech… Please wait.","正在识别语音，请稍候。");
        else if(session.State==CaptionState.Translating)statusText.text=W("Translating… Draft only","正在翻译 · 尚未保存");
        else if(session.State==CaptionState.Listening)statusText.text=W("Listening… Release the right trigger when finished.","正在录音，说完后松开右扳机。");
        else if(session.CaptionRevision>0 && !session.CaptionIsPrevious)
        {
            bool saved=notebook!=null && System.Linq.Enumerable.Any(notebook.Entries,e=>e.Id==session.TurnId);
            statusText.text=saved?W("Confirmed · saved on this headset","已确认 · 已保存在本机"):W("Confirmed · not saved on this headset","已确认 · 未保存在本机");
        }
        else if(session.State==CaptionState.Ready)statusText.text=W("Ready. Hold the right trigger to speak.","已就绪，按住右扳机即可说话。");
    }

    private void UpdateHint()
    {
        int pages = captionText == null ? 1 : Math.Max(1, captionText.textInfo.pageCount);
        if(workflow!=null)
        {
            if(toolsOpen || historyOpen)return;
            if(session!=null && (session.State==CaptionState.Listening || session.State==CaptionState.Transcribing))
            {
                hintText.text=W("Left trigger to cancel","左扳机取消");
                return;
            }
            if(session!=null && session.State==CaptionState.Reviewing)hintText.text=(notebookEnabled && notebook!=null?W("B confirm & save  ·  X edit original\nLeft trigger discard  ·  Right trigger record again","B 确认并保存  ·  X 修改原文\n左扳机放弃  ·  右扳机重新录音")
                :W("B confirm  ·  X edit original\nLeft trigger discard  ·  Right trigger record again","B 确认  ·  X 修改原文\n左扳机放弃  ·  右扳机重新录音"))+(pages>1?W("  ·  A next page","  ·  A 翻页"):"");
            else if(session!=null && session.State==CaptionState.Translating)
                hintText.text=W("X edit original  ·  Left trigger discard","X 修改原文  ·  左扳机放弃")+
                    (pages>1?W("\nA next page","\nA 翻页"):"");
            else if(session!=null && session.CanRevise)hintText.text=W("B retry translation  ·  X edit original\nOriginal retained  ·  Left trigger discard","B 重试翻译  ·  X 修改原文\n原文已保留  ·  左扳机放弃");
            else hintText.text=W("Hold right trigger to speak  ·  Y / right grip: meeting home","按住右扳机说话  ·  Y／右握把：会议首页")+(pages>1?W("   ·   A next / X previous","   ·   A 下一页／X 上一页"):"");
            if(pages>1)hintText.text+=W("   ·   Page ","   ·   正文 ")+page+"/"+pages;
            return;
        }
        if (toolsOpen || historyOpen) return;
        if (session != null && session.State == CaptionState.Translating)
        {
            hintText.text=W("X edit original  ·  Left trigger discard","X 修改原文  ·  左扳机放弃");
            return;
        }
        if (session != null && session.State == CaptionState.Reviewing)
        {
            hintText.text = L("A: next page   |   B: confirm   |   X: edit source\nLEFT trigger: discard   |   Hold RIGHT trigger: record again");
            return;
        }
        if(session!=null && session.CanRevise)
        {
            hintText.text=L("B: retry translation   |   X: edit source   |   A: next page\nLEFT trigger: discard   |   Hold RIGHT trigger: record again");return;
        }
        hintText.text = L("Hold RIGHT trigger: listen   |   Release: translate   |   LEFT trigger: cancel\n") +
            L("B: voice   |   Y: language   |   X: height   |   A: next page") + (pages > 1 ? " (" + page + "/" + pages + ")" : "") + (workflow==null?L("\nLEFT grip: camera gestures   |   RIGHT grip: tools / notebook"):W("\nRIGHT grip: meeting home   |   LEFT grip: camera gestures","\n右握把：会议首页   |   左握把：摄像头手势"));
    }

    private void OnApplicationPause(bool paused) { if (paused) { InvalidateReadiness();guideHolding=false;meetingUI?.CloseEditor(); InterruptPairTurn(); } }
    private void OnDisable() { InvalidateReadiness(); if (meetingUI != null) meetingUI.enabled=false; InterruptPairTurn(); toolsAction?.Disable(); AudioSettings.OnAudioConfigurationChanged -= AudioRouteChanged; }
    private void OnEnable() { if (meetingUI != null) meetingUI.enabled=true; toolsAction?.Enable(); AudioSettings.OnAudioConfigurationChanged += AudioRouteChanged; }
    private void AudioRouteChanged(bool deviceChanged)
    {
        InvalidateReadiness();
        CancelCurrentTurn();
        if (statusText != null) statusText.text = L("Audio device changed. Release the trigger, then try again.");
    }
    private void OnDestroy()
    {
        DisposeReadinessTrial();
        if (gestures != null) gestures.NativeThumbsUp -= SendThumbReaction;
        pair?.Dispose();
        toolsAction?.Dispose();
        if (gestures != null) gestures.StatusChanged -= RefreshModes;
        if (voice != null) { voice.Changed -= RefreshModes; voice.Dispose(); voice = null; }
        if (session != null) { session.Changed -= RefreshView; session.Dispose(); session = null; }
    }
}
