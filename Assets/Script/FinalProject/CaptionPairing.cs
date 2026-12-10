using System;
using System.IO;
using FP2.Captions;
using UnityEngine;

public sealed partial class QuestLiveCaptions
{
    private QuestPairTransport pair;
    private PairConfig pairConfig;
    private bool pairRequired, pairOnline, pairReady, pairHeld, pairStarting;
    private string pairTurn = "", pairOwner = "", pairRemotePhase = "", pairPhaseSent = "";
    private float pairLastState;
    private string pairLastResult = "", pairLoggedStatus = "";
    private Action pendingPairAction;
    private PairPacket pendingRecord;
    private bool recordSaveBlocked;
    private float nextRecordRetry;
    private string PendingRecordPath => Path.Combine(ConfigurationDirectory,"pending-meeting-record.json");
    private void SendPendingRecord()
    {
        if(pendingRecord==null)return;
        pendingRecord.turn=pairTurn;pair.Send(pendingRecord);
        pairTurn="";pairHeld=false;nextRecordRetry=Time.realtimeSinceStartup+3;
    }
    private string recordMeetingId = Guid.NewGuid().ToString("N");
    private string latestCaption = "";
    private PairPacket latestRemoteRecord;
    [Serializable] private sealed class RecordCursor { public string meetingId=""; public int sequence; }
    private RecordCursor recordCursor = new RecordCursor();

    private void RunWithPairTurn(Action action)
    {
        if (!pairRequired) { action(); return; }
        if (!pairOnline || !pairReady || (!string.IsNullOrEmpty(pairOwner) && pairOwner != pairConfig.role))
        { DrawPairStatus(); return; }
        if (pairOwner == pairConfig.role && !string.IsNullOrEmpty(pairTurn)) { action(); return; }
        if (!string.IsNullOrEmpty(pairTurn)) return;
        pendingPairAction=action; pairHeld=true; pairTurn=Guid.NewGuid().ToString("N"); pairPhaseSent="";
        pair.Send(new PairPacket {type="acquire",turn=pairTurn});
        statusText.text=L("Requesting the speaking turn…");
    }

    private void InterruptPairTurn()
    {
        ReleasePairTurn();
        if (recording != null) { Microphone.End(microphone); Destroy(recording); recording=null; }
        voice?.Cancel(); session?.Suspend();
    }

    private void ReceiveMeetingRecord(PairPacket packet)
    {
        if (string.IsNullOrWhiteSpace(packet.source) || string.IsNullOrWhiteSpace(packet.translation)) return;
        string id=string.IsNullOrEmpty(packet.eventId)?packet.turn:packet.eventId;
        if (string.IsNullOrEmpty(id)) return;
        if(pendingRecord!=null && packet.owner==pairConfig.role && id==pendingRecord.eventId)
        {
            pendingRecord=null;
            try { if(File.Exists(PendingRecordPath))File.Delete(PendingRecordPath); } catch(Exception) { }
        }
        bool canonical=packet.sequence>0 && !string.IsNullOrEmpty(packet.meetingId);
        if (canonical && recordCursor.meetingId==packet.meetingId && packet.sequence<=recordCursor.sequence) return;
        if (!canonical && pairLastResult==id) return;
        pairLastResult=id;
        if (packet.owner!=pairConfig.role)
        {
            latestRemoteRecord=packet;
            latestCaption=TargetLanguageCode==packet.sourceLanguage?packet.source:packet.translation;
            if (!toolsOpen && !historyOpen && (session==null || !session.HasRecoverableDraft))
            { captionText.richText=false;ApplyCaptionTypography();captionText.text=latestCaption; page=1; captionText.pageToDisplay=1; }
        }
        bool saved=true;
        if (notebookEnabled && notebook!=null)
        {
            try
            {
                notebook.Add(new ConversationEntry {
                    Id=id, MeetingId=packet.meetingId??recordMeetingId, Sequence=packet.sequence,
                    UtcTime=packet.utcTime??DateTime.UtcNow.ToString("O"), Speaker=packet.owner,
                    Direction=packet.sourceLanguage=="zh"?"MandarinToEnglish":"EnglishToMandarin",
                    Source=packet.source, Translation=packet.translation, OriginalSource=string.IsNullOrEmpty(packet.originalSource)?packet.source:packet.originalSource,
                    ProcessingSeconds=packet.processingSeconds,
                    Reviewed=packet.reviewed, Confirmation=packet.reviewed?"Sender confirmed":"Automatic"
                });
                if(!recordSaveBlocked)notebookMessage="";
            }
            catch(Exception) { saved=false; recordSaveBlocked=true; notebookMessage="Save failed; caption available"; }
        }
        if (canonical && saved && !recordSaveBlocked)
        {
            recordCursor.meetingId=packet.meetingId; recordCursor.sequence=packet.sequence;
            pairConfig.afterMeeting=packet.meetingId; pairConfig.afterSequence=packet.sequence;
            try
            {
                string path=Path.Combine(ConfigurationDirectory,"meeting-record-cursor.json");
                File.WriteAllText(path+".tmp",JsonUtility.ToJson(recordCursor));
                if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);
            }
            catch(Exception) { notebookMessage="Record saved; replay cursor unavailable"; }
        }
        RefreshModes();
    }
    private bool PairChinese => direction == TranslationDirection.MandarinToEnglish;

    private void InitializePair()
    {
        string path = Application.isEditor ? Environment.GetEnvironmentVariable("FP2_PAIR_CONFIG") :
            Path.Combine(ConfigurationDirectory, "pair-session.json");
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return; // Existing single-headset mode.
        pairRequired = true;
        try
        {
            pairConfig = JsonUtility.FromJson<PairConfig>(File.ReadAllText(path));
            if (pairConfig == null || string.IsNullOrWhiteSpace(pairConfig.host) || pairConfig.port < 1 ||
                pairConfig.port > 65535 || (pairConfig.role != "A" && pairConfig.role != "B") ||
                string.IsNullOrEmpty(pairConfig.token) || pairConfig.token.Length < 20) throw new IOException();
            try {
                string cursorPath=Path.Combine(ConfigurationDirectory,"meeting-record-cursor.json");
                if(File.Exists(cursorPath))recordCursor=JsonUtility.FromJson<RecordCursor>(File.ReadAllText(cursorPath))??new RecordCursor();
            } catch(Exception) { recordCursor=new RecordCursor(); }
            pairConfig.afterMeeting=recordCursor.meetingId;pairConfig.afterSequence=recordCursor.sequence;
            try { if(File.Exists(PendingRecordPath))pendingRecord=JsonUtility.FromJson<PairPacket>(File.ReadAllText(PendingRecordPath)); } catch(Exception) { notebookMessage="Pending record unavailable; check local notes"; }
            pair = new QuestPairTransport(pairConfig);
            speaker = pairConfig.role;
        }
        catch (Exception) { Debug.LogWarning("[FP2] Pair configuration invalid; paired recording disabled."); }
    }

    private bool RequestPairTurn()
    {
        if (!pairRequired || pairStarting) return false;
        if (pairOnline && pairReady && pairOwner == pairConfig.role && !string.IsNullOrEmpty(pairTurn) &&
            session != null && session.State == CaptionState.Reviewing)
        {
            pairHeld = true; pairPhaseSent = "";
            pair.Send(new PairPacket { type="phase", turn=pairTurn, phase="speaking" });
            return false; // Re-record an unaccepted draft while retaining this device's lease.
        }
        if (!pairOnline || !pairReady || !string.IsNullOrEmpty(pairOwner) || !string.IsNullOrEmpty(pairTurn))
        { DrawPairStatus(); return true; }
        pairHeld = true;
        pairTurn = Guid.NewGuid().ToString("N");
        pairPhaseSent = "";
        pair.Send(new PairPacket { type="acquire", turn=pairTurn });
        statusText.text = PairChinese ? "正在申请发言，请稍等…" : "Requesting the speaking turn…";
        return true;
    }

    private void ReleasePairTurn()
    {
        pairHeld = false; pendingPairAction=null;
        if (!string.IsNullOrEmpty(pairTurn))
            pair?.Send(new PairPacket { type="release", turn=pairTurn });
        pairTurn = ""; pairPhaseSent = "";
    }

    private void StopPairTrigger()
    {
        if (pendingPairAction!=null) return;
        pairHeld = false;
        // Trigger can be released before the server grant arrives.
        if (recording == null && !string.IsNullOrEmpty(pairTurn) &&
            (session == null || session.State != CaptionState.Transcribing &&
             session.State != CaptionState.Translating && session.State != CaptionState.Reviewing))
            ReleasePairTurn();
    }

    private void PairTick()
    {
        if (!pairRequired) return;
        if (pair != null)
        {
            while (pair.Received.TryDequeue(out PairPacket packet))
            {
                if (HandleMeetingPacket(packet)) continue;
                if (packet.type == "disconnected" || packet.type == "error")
                {
                    pairOnline = pairReady = false;workflowOnline=false;recordSaveBlocked=false;
                    pendingAgendaSave = "";
                    InterruptPairTurn();
                    pairOwner = "";
                }
                else if (packet.type == "state")
                {
                    pairOnline = true; pairReady = packet.paired;
                    if(workflow==null && !string.IsNullOrEmpty(packet.meetingId)) recordMeetingId=packet.meetingId;
                    if(workflow!=null && packet.workflowVersion<1)workflowOnline=false;
                    pairLastState = Time.realtimeSinceStartup;
                    pairOwner = packet.owner ?? ""; pairRemotePhase = packet.phase ?? "";
                    // Lost lease: cancel local work; its late completion must not publish.
                    if (!string.IsNullOrEmpty(pairTurn) && !pairHeld &&
                        (packet.owner != pairConfig.role || packet.turn != pairTurn))
                        InterruptPairTurn();
                    if (recording != null && (!packet.paired || packet.owner != pairConfig.role || packet.turn != pairTurn))
                        InterruptPairTurn();
                    if (!string.IsNullOrEmpty(pairOwner) && pairOwner != pairConfig.role) voice?.Cancel();
                }
                else if (packet.type == "grant")
                {
                    if (packet.turn != pairTurn || !pairHeld || !isActiveAndEnabled)
                    {
                        if (packet.granted) pair.Send(new PairPacket { type="release", turn=packet.turn });
                        continue;
                    }
                    if (!packet.granted) { pairTurn = ""; pairHeld = false; pendingPairAction=null; continue; }
                    if (pendingPairAction!=null)
                    { var action=pendingPairAction;pendingPairAction=null;pairHeld=false;action();continue; }
                    pairStarting = true;
                    try { BeginListening(); }
                    finally { pairStarting = false; }
                    if (recording == null) ReleasePairTurn();
                }
                else if (packet.type == "result") ReceiveMeetingRecord(packet);
            }
        }
        if (pairOnline && Time.realtimeSinceStartup - pairLastState > 4)
        {
            pairOnline = pairReady = false;workflowOnline=false;
            InterruptPairTurn(); pairOwner = "";
        }
        if (!string.IsNullOrEmpty(pairTurn) && session != null)
        {
            if (session.State == CaptionState.Error && pendingPairAction==null) ReleasePairTurn();
            else
            {
                string phase = session.State == CaptionState.Reviewing ? "reviewing" :
                    session.State == CaptionState.Transcribing || session.State == CaptionState.Translating ? "processing" : "";
                if (phase.Length > 0 && phase != pairPhaseSent)
                {
                    pair.Send(new PairPacket { type="phase", turn=pairTurn, phase=phase });
                    pairPhaseSent = phase;
                }
            }
        }
        if(pendingRecord!=null && (workflow==null || (workflowOnline && workflow.phase=="live" && (string.IsNullOrEmpty(pendingRecord.meetingId) || pendingRecord.meetingId==workflow.id))) && pairOnline && pairReady && string.IsNullOrEmpty(pairOwner) && string.IsNullOrEmpty(pairTurn) && Time.realtimeSinceStartup>=nextRecordRetry)
            RunWithPairTurn(SendPendingRecord);
        DrawPairStatus();
    }

    private void PublishPairResult()
    {
        if (!pairRequired || string.IsNullOrEmpty(pairTurn)) return;
        pendingRecord=new PairPacket { type="result", turn=pairTurn, meetingId=recordMeetingId, source=session.Transcript,
            translation=session.Caption, sourceLanguage=PairChinese ? "zh" : "en",
            eventId=session.TurnId, originalSource=session.PublishedOriginalTranscript, reviewed=session.WasReviewed, processingSeconds=session.ProcessingSeconds };
        try { File.WriteAllText(PendingRecordPath+".tmp",JsonUtility.ToJson(pendingRecord));
            if(File.Exists(PendingRecordPath))File.Replace(PendingRecordPath+".tmp",PendingRecordPath,null);else File.Move(PendingRecordPath+".tmp",PendingRecordPath); }
        catch(Exception) { notebookMessage="Pending sync is memory-only; keep app open"; }
        SendPendingRecord();
    }

    private void DrawPairStatus()
    {
        if (!pairRequired || statusText == null || toolsOpen || historyOpen) return;
        string label = null;
        if (!pairOnline) label = PairMessages.Offline(PairChinese);
        else if (!string.IsNullOrEmpty(pairOwner) && pairOwner != pairConfig.role)
            label = PairMessages.Waiting(pairOwner, pairRemotePhase, PairChinese);
        else if (!pairReady)
            label = PairChinese ? "等待另一台 Quest 连接…" : "Waiting for the other Quest to connect…";
        else if (session == null)
            label = PairChinese ? "双人会话已连接；请先配置课程密钥。" : "Pair connected; configure the course key before recording.";
        else if (session.State == CaptionState.Ready)
            label = PairMessages.Ready(PairChinese);
        if(pendingRecord!=null)label=L("Saved locally; waiting for partner synchronization.");
        if (label != null)
        {
            statusText.text = label;
            if (label != pairLoggedStatus)
            {
                pairLoggedStatus = label;
                Debug.Log("[FP2 Pair] " + label); // Fixed UI status only, never conversation text or tokens.
            }
        }
    }
}
