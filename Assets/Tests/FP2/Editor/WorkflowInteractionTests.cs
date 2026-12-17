using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FP2.Captions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class WorkflowInteractionTests
{
    private const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    private Type type;private UnityEngine.Object host;private string folder,previous;
    private sealed class Gateway:ICaptionGateway
    {public Task<string> TranscribeAsync(byte[] a,CancellationToken t)=>Task.FromResult("原文");public Task<string> TranslateAsync(string s,CancellationToken t)=>Task.FromResult("Translation");}
    private object Call(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(host,args);
    private object Get(string name)=>type.GetField(name,Flags).GetValue(host);
    private void Set(string name,object value)=>type.GetField(name,Flags).SetValue(host,value);
    private MeetingContext Flow=>(MeetingContext)Get("workflow");
    private bool Home=> (bool)Get("meetingUI").GetType().GetProperty("WorkflowVisible").GetValue(Get("meetingUI"));
    [SetUp]public void Setup()
    {
        folder=Path.Combine(Environment.CurrentDirectory,"workflow-ui-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        previous=Environment.GetEnvironmentVariable("FP2_DATA_DIR");Environment.SetEnvironmentVariable("FP2_DATA_DIR",folder);
        EditorSceneManager.OpenScene("Assets/Scenes/FP2LiveCaptions.unity");type=Type.GetType("QuestLiveCaptions, Assembly-CSharp",true);host=UnityEngine.Object.FindFirstObjectByType(type);
        // These fixtures use Mandarin prompts and Mandarin input from the fake gateway.
        // The shipped scene starts in English and has its own default-language check.
        Set("direction",TranslationDirection.MandarinToEnglish);
        Call("InitializeTools");Call("InitializeMeeting");Call("InitializeWorkflow");Set("session",new CaptionSession(new Gateway(),TranslationDirection.MandarinToEnglish));
    }
    [TearDown]public void Cleanup(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);Environment.SetEnvironmentVariable("FP2_DATA_DIR",previous);Directory.Delete(folder,true);}
    [Test]public void PreparationBlocksRecordingAndBStartsThenEndOpensReview()
    {
        Call("BeginListening");Assert.That(Get("recording"),Is.Null);Assert.That(Flow.phase,Is.EqualTo("preparing"));
        Call("ToggleVoice");Assert.That(Flow.phase,Is.EqualTo("preparing"));Assert.That(UIString("workflowHeading"),Is.EqualTo("开始前检查"));Choose(1);Assert.That(Flow.phase,Is.EqualTo("live"));Assert.That(Home,Is.False);
        Call("RequestWorkflow","end",null);Assert.That(Flow.phase,Is.EqualTo("review"));Assert.That(Home,Is.True);
        Call("BeginListening");Assert.That(Get("recording"),Is.Null);
    }
    [Test]public void NextMeetingPreservesPreviousNotesAndCreatesNewIdentity()
    {
        Call("RequestWorkflow","start",null);string old=Flow.id;
        ((ConversationNotebook)Get("notebook")).Add(new ConversationEntry{Id="saved",MeetingId=old,Source="Keep this",Translation="保留"});
        Call("RequestWorkflow","end",null);Call("RequestWorkflow","new",null);
        Assert.That(Flow.id,Is.Not.EqualTo(old));Assert.That(Flow.phase,Is.EqualTo("preparing"));
        Assert.That(((ConversationNotebook)Get("notebook")).Entries.Count,Is.EqualTo(1));Assert.That(File.Exists(Path.Combine(folder,"MeetingSessions",old+".json")),Is.True);
    }
    [Test]public async Task EndCannotDiscardUnconfirmedTranslation()
    {
        Call("RequestWorkflow","start",null);var session=(CaptionSession)Get("session");session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        Call("RequestWorkflow","end",null);Assert.That(Flow.phase,Is.EqualTo("live"));Assert.That(session.DraftTranscript,Is.EqualTo("原文"));
    }
    [Test]public void CurrentMeetingHistoryAndReportExcludePreviousMeeting()
    {
        Call("RequestWorkflow","start",null);var book=(ConversationNotebook)Get("notebook");
        book.Add(new ConversationEntry{Id="current",MeetingId=Flow.id,Source="Current only",Translation="当前"});
        book.Add(new ConversationEntry{Id="old",MeetingId="other",Source="Other meeting",Translation="其他"});
        Call("RequestWorkflow","end",null);Call("OpenWorkflowHistory",false);var caption=Get("captionText");
        Assert.That((string)caption.GetType().GetProperty("text").GetValue(caption),Does.Contain("Current only").And.Not.Contain("Other meeting"));
        Call("ExportCurrentMeeting");string export=File.ReadAllText(Directory.GetFiles(Path.Combine(folder,"NotebookExports"))[0]);
        Assert.That(export,Does.Contain("Current only").And.Not.Contain("Other meeting"));
    }
    [Test]public void MeetingHomeHidesCaptionLayerAndLiveRestoresIt()
    {
        var caption=(Component)Get("captionText");Assert.That(caption.gameObject.activeSelf,Is.False);
        Call("RequestWorkflow","start",null);Assert.That(caption.gameObject.activeSelf,Is.True);
        Call("ShowWorkflowHome");Assert.That(caption.gameObject.activeSelf,Is.False);
    }
    [TestCase(true)][TestCase(false)]public void WorkflowUsesSourceLanguageWithoutTranslatingMeetingTitle(bool chinese)
    {
        Flow.title="Keep this project name";Set("direction",chinese?TranslationDirection.MandarinToEnglish:TranslationDirection.EnglishToMandarin);Call("ShowDirection");Call("DrawWorkflowView");
        var ui=Get("meetingUI");var heading=ui.GetType().GetField("workflowHeading",Flags).GetValue(ui);
        Assert.That((string)heading.GetType().GetProperty("text").GetValue(heading),Is.EqualTo(chinese?"准备一场会议":"Prepare your meeting"));
        Assert.That(Flow.title,Is.EqualTo("Keep this project name"));
    }
    [Test]public void StrandedPendingTurnIsArchivedBeforeClearingAndDoesNotLeakIntoNewMeeting()
    {
        var packetType=Type.GetType("PairPacket, Assembly-CSharp",true);var packet=Activator.CreateInstance(packetType);
        packetType.GetField("meetingId").SetValue(packet,"previous-meeting");packetType.GetField("source").SetValue(packet,"Preserve unsent text");
        Set("pendingRecord",packet);Set("workflowOnline",true);File.WriteAllText(Path.Combine(folder,"pending-meeting-record.json"),"original");
        Call("ArchiveStrandedRecord");Assert.That(Get("pendingRecord"),Is.Null);
        Assert.That(File.ReadAllText(Directory.GetFiles(Path.Combine(folder,"UnsentMeetingRecords"))[0]),Does.Contain("Preserve unsent text"));
        Assert.That(File.Exists(Path.Combine(folder,"pending-meeting-record.json")),Is.False);
        Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
    }
    private object UI=>Get("meetingUI");
    private string TextOf(object value)=>(string)value.GetType().GetProperty("text").GetValue(value);
    private string UIString(string field)=>TextOf(UI.GetType().GetField(field,Flags).GetValue(UI));
    private void Choose(int index)=>UI.GetType().GetMethod("InvokeWorkflow",Flags).Invoke(UI,new object[]{index});
    [Test]public void PreparationHasOnlyThreeActionsAndOneFullWidthPrimary()
    {
        var actions=(Action[])UI.GetType().GetField("workflowActions",Flags).GetValue(UI);Assert.That(actions.Length,Is.EqualTo(3));
        Choose(1);Assert.That(UIString("workflowHeading"),Is.EqualTo("会议设置"));Assert.That(Get("toolsOpen"),Is.True);
        Assert.That(((Component)Get("captionText")).gameObject.activeSelf,Is.False);
    }
    [Test]public void SettingsCategoriesAreDirectAndBackReturnsToSettingsThenMeeting()
    {
        Call("OpenWorkflowSettings");Assert.That(Get("settingsPage"),Is.EqualTo(-1));Choose(5);Assert.That(Get("settingsPage"),Is.EqualTo(3));
        Assert.That(((Action[])UI.GetType().GetField("workflowActions",Flags).GetValue(UI)).Length,Is.EqualTo(3));
        Call("ToggleDirection");Assert.That(Get("settingsPage"),Is.EqualTo(-1));Assert.That(Get("toolsOpen"),Is.True);
        Choose(3);Assert.That(Get("settingsPage"),Is.EqualTo(0));Choose(3);Assert.That(Get("settingsPage"),Is.EqualTo(-1));
        Call("ToggleDirection");Assert.That(Get("toolsOpen"),Is.False);Assert.That(Flow.phase,Is.EqualTo("preparing"));
    }
    [Test]public void LanguageChangesOnlyThroughItsSettingsRowAndPreservesTitle()
    {
        Flow.title="Do not translate";Call("OpenWorkflowSettings");Choose(0);
        Assert.That(Get("direction"),Is.EqualTo(TranslationDirection.EnglishToMandarin));Assert.That(Flow.title,Is.EqualTo("Do not translate"));
        Assert.That(UIString("workflowHeading"),Is.EqualTo("Meeting settings"));
    }
    [Test]public void LiveYReturnsHomeInsteadOfChangingLanguageAndXDoesNotMovePanel()
    {
        Call("RequestWorkflow","start",null);var direction=Get("direction");var position=((RectTransform)Get("panel")).localPosition;
        Call("ToggleHeight");Assert.That(((RectTransform)Get("panel")).localPosition,Is.EqualTo(position));
        Call("ToggleDirection");Assert.That(Home,Is.True);Assert.That(Get("direction"),Is.EqualTo(direction));
    }
    [Test]public void HistoryUsesSharedPageAndDefaultBExportsOnlySelectedScope()
    {
        var book=(ConversationNotebook)Get("notebook");book.Add(new ConversationEntry{Id="now",MeetingId=Flow.id,Source="Visible",Translation="当前"});
        book.Add(new ConversationEntry{Id="before",MeetingId="older",Source="Excluded",Translation="旧内容"});
        Call("OpenWorkflowHistory",false);Assert.That(UIString("workflowHeading"),Is.EqualTo("会议记录"));Assert.That(UIString("workflowDetails"),Does.Contain("Visible").And.Not.Contain("Excluded"));
        Call("ToggleVoice");Assert.That(File.ReadAllText(Directory.GetFiles(Path.Combine(folder,"NotebookExports"))[0]),Does.Not.Contain("Excluded"));
    }
    [Test]public async Task ReviewStatusDoesNotClaimUnconfirmedOrUnsavedContentIsSaved()
    {
        Call("RequestWorkflow","start",null);var session=(CaptionSession)Get("session");session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        Call("DrawCaptionStatus");Assert.That(TextOf(Get("statusText")),Does.Contain("尚未保存"));
        session.AcceptDraft();Call("DrawCaptionStatus");Assert.That(TextOf(Get("statusText")),Does.Contain("未保存在本机"));
        Call("SaveAcceptedTurn");Call("DrawCaptionStatus");Assert.That(TextOf(Get("statusText")),Does.Contain("已保存在本机"));
    }
    [Test]public void EndConfirmationDefaultsToKeepingMeetingOpen()
    {
        Call("RequestWorkflow","start",null);Call("ShowWorkflowHome");Choose(4);
        Assert.That(UIString("workflowHeading"),Is.EqualTo("结束本场会议？"));Call("ToggleVoice");Assert.That(Flow.phase,Is.EqualTo("live"));Assert.That(Get("endMeetingArmed"),Is.False);
    }
    [Test]public void ReadingLongRecordDoesNotResetPageOnPeriodicRedraw()
    {
        var body=string.Join("\n",new string[40]).Replace("\n","Long meeting sentence.\n");
        ((ConversationNotebook)Get("notebook")).Add(new ConversationEntry{Id="long",MeetingId=Flow.id,Source=body,Translation="长文本"});
        Call("OpenWorkflowHistory",false);Call("NextPage");int page=(int)UI.GetType().GetProperty("ContentPage").GetValue(UI);
        Assert.That(page,Is.GreaterThan(1));Call("DrawWorkflowView");Assert.That((int)UI.GetType().GetProperty("ContentPage").GetValue(UI),Is.EqualTo(page));
    }
    [Test]public void ReactionArtworkAlwaysHasItsRequiredCanvasRenderer()
    {
        var go=new GameObject("Reaction renderer regression",typeof(RectTransform));
        try{go.AddComponent(type.Assembly.GetType("ReactionGraphic"));Assert.That(go.GetComponent<CanvasRenderer>(),Is.Not.Null);}
        finally{UnityEngine.Object.DestroyImmediate(go);}
    }
    [Test]public void FirstUsePracticeNeverCapturesAudioOrWritesMeetingRecords()
    {
        Call("InitializeExperience");Assert.That(Get("guideOpen"),Is.True);Call("ToggleVoice");Assert.That(Get("guideStep"),Is.EqualTo(1));
        Call("BeginListening");Assert.That(Get("guideHolding"),Is.True);Assert.That(Get("recording"),Is.Null);Assert.That(((CaptionSession)Get("session")).State,Is.EqualTo(CaptionState.Ready));
        Call("StopListening");Assert.That(Get("guideStep"),Is.EqualTo(2));Call("ToggleVoice");Assert.That(Get("guideStep"),Is.EqualTo(3));Call("ToggleVoice");
        Assert.That(Get("guideOpen"),Is.False);Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
        Assert.That(File.ReadAllText(Path.Combine(folder,"ui-preferences.json")),Does.Contain("\"guideCompleted\":true"));
    }
    [Test]public void SkippedGuideStaysDismissedAndCanBeReopened()
    {
        Call("InitializeExperience");Call("ToggleDirection");Assert.That(Get("guideOpen"),Is.False);Call("InitializeExperience");Assert.That(Get("guideOpen"),Is.False);
        Call("OpenGuide");Assert.That(Get("guideOpen"),Is.True);
    }
    [Test]public void ComfortPreferencesPersistAndDistanceMaintainsApparentSize()
    {
        Call("InitializeExperience");Call("CloseGuide");Call("OpenComfort");var panel=(RectTransform)Get("panel");float before=panel.localScale.x/panel.localPosition.z;
        Choose(1);Assert.That(panel.localScale.x/panel.localPosition.z,Is.EqualTo(before).Within(.0001));Choose(0);
        string saved=File.ReadAllText(Path.Combine(folder,"ui-preferences.json"));Assert.That(saved,Does.Contain("\"textSize\":1").And.Contain("\"distance\":2"));
        Call("InitializeExperience");Assert.That(panel.localScale.x/panel.localPosition.z,Is.EqualTo(before).Within(.0001));
        Choose(4);Assert.That(panel.localPosition.z,Is.EqualTo(1.5f));
    }
    [Test]public void CompanionHelpDoesNotChangeMeetingStageOrRecords()
    {
        string before=Flow.id;Call("OpenCompanionHelp");Assert.That(UIString("workflowHeading"),Is.EqualTo("电脑会议助手"));
        Call("ToggleDirection");Assert.That(Flow.id,Is.EqualTo(before));Assert.That(Flow.phase,Is.EqualTo("preparing"));
        Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
    }
    [Test]public void ReportSaveIsScopedDurableAndRepeatedClickDoesNotDuplicate()
    {
        Call("RequestWorkflow","start",null);string id=Flow.id;
        var book=(ConversationNotebook)Get("notebook");book.Add(new ConversationEntry{Id="mine",MeetingId=id,Source="Only current meeting",Translation="当前"});
        book.Add(new ConversationEntry{Id="old",MeetingId="old",Source="Excluded meeting",Translation="旧"});Call("RequestWorkflow","end",null);
        Call("ToggleVoice");Assert.That(Call("ReadReportTransferState"),Is.EqualTo("waiting"));Call("RequestReportTransfer");
        string request=Directory.GetFiles(Path.Combine(folder,"ReportRequests"),"*.json")[0];
        string text=File.ReadAllText(request);Assert.That(text,Does.Contain(id));Assert.That(Directory.GetFiles(Path.Combine(folder,"NotebookExports")).Length,Is.EqualTo(1));
        Assert.That(File.ReadAllText(Directory.GetFiles(Path.Combine(folder,"NotebookExports"))[0]),Does.Contain("Only current meeting").And.Not.Contain("Excluded meeting"));
        Call("RequestWorkflow","new",null);Assert.That(File.ReadAllText(request),Is.EqualTo(text));Assert.That(Call("ReadReportTransferState"),Is.EqualTo("none"));
    }
    [Test]public void ComputerSavedRequiresMatchingReceiptAndSurvivesReload()
    {
        Call("RequestReportTransfer");string request=Directory.GetFiles(Path.Combine(folder,"ReportRequests"),"*.json")[0];string text=File.ReadAllText(request);
        string receipt=Path.Combine(folder,"ReportReceipts",Path.GetFileName(request));Directory.CreateDirectory(Path.GetDirectoryName(receipt));
        File.WriteAllText(receipt,"{\"version\":1,\"id\":\"stale\",\"state\":\"saved\"}");Assert.That(Call("ReadReportTransferState"),Is.EqualTo("waiting"));
        // Use the actual snapshot identity and digest, not merely a saved flag.
        var receiptType=type.GetNestedType("ReportTransfer",BindingFlags.NonPublic);var data=JsonUtility.FromJson(text,receiptType);receiptType.GetField("state").SetValue(data,"saved");File.WriteAllText(receipt,JsonUtility.ToJson(data));Assert.That(Call("ReadReportTransferState"),Is.EqualTo("saved"));
        Set("workflow",JsonUtility.FromJson<MeetingContext>(File.ReadAllText(Path.Combine(folder,"meeting-workflow.json"))));Assert.That(Call("ReadReportTransferState"),Is.EqualTo("saved"));
    }
    [Test]public async Task ReportSaveCannotPublishAnUnconfirmedDraft()
    {
        Call("RequestWorkflow","start",null);var session=(CaptionSession)Get("session");session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        Call("RequestReportTransfer");Assert.That(Directory.Exists(Path.Combine(folder,"ReportRequests")),Is.False);Assert.That(session.HasRecoverableDraft,Is.True);
    }
    [Test]public void ComfortAndHelpReturnToCommonSettingsWithoutExtraCategoryCycling()
    {
        Call("InitializeExperience");Call("CloseGuide");Call("OpenWorkflowSettings");Choose(2);Choose(5);Assert.That(Get("settingsPage"),Is.EqualTo(-1));
        Choose(5);Choose(1);Choose(0);Assert.That(Get("settingsPage"),Is.EqualTo(-1));Assert.That(Get("toolsOpen"),Is.True);
    }
    [Test]public void TitleEditorIsAnExplicitPreparationStepAndReturnsHome()
    {
        Call("OpenMeetingTitle");var ui=Get("meetingUI");Assert.That((bool)ui.GetType().GetProperty("EditorVisible").GetValue(ui),Is.True);
        ui.GetType().GetMethod("SetCorrectionText").Invoke(ui,new object[]{"中文项目会议"});Call("ToggleVoice");
        Assert.That(Flow.title,Is.EqualTo("中文项目会议"));Assert.That(Flow.phase,Is.EqualTo("preparing"));Assert.That(Home,Is.True);
    }
    private sealed class LiteralGateway:ICaptionGateway
    {
        public string Value="<size=200>literal</size> </noparse> <color=red>会议</color>";
        public Task<string> TranscribeAsync(byte[] a,CancellationToken t)=>Task.FromResult(Value);
        public Task<string> TranslateAsync(string s,CancellationToken t)=>Task.FromResult(Value);
    }
    private string Parsed(object label)
    {
        label.GetType().GetMethod("ForceMeshUpdate",new[]{typeof(bool),typeof(bool)}).Invoke(label,new object[]{true,true});
        return (string)label.GetType().GetMethod("GetParsedText").Invoke(label,null);
    }
    [TestCase(true)][TestCase(false)]public async Task ReadingHierarchyRendersLiteralMarkupAndSavesUnformattedContent(bool chinese)
    {
        Set("direction",chinese?TranslationDirection.MandarinToEnglish:TranslationDirection.EnglishToMandarin);
        var gateway=new LiteralGateway();var session=new CaptionSession(gateway);Set("session",session);Call("RequestWorkflow","start",null);
        session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);Call("RefreshView");
        Assert.That(Parsed(Get("captionText")),Does.Contain(gateway.Value));Assert.That(session.DraftTranscript,Is.EqualTo(gateway.Value));
        session.AcceptDraft();Call("RefreshView");Assert.That(Parsed(Get("captionText")),Is.EqualTo(gateway.Value));
        var book=(ConversationNotebook)Get("notebook");Assert.That(book.Entries[0].Source,Is.EqualTo(gateway.Value));
        Call("OpenWorkflowHistory",false);var ui=Get("meetingUI");var body=ui.GetType().GetField("workflowDetails",Flags).GetValue(ui);
        Assert.That(Parsed(body),Does.Contain(gateway.Value));Assert.That(book.ToMarkdown(Flow.id),Does.Contain(gateway.Value).And.Not.Contain("#A8CEC7"));
    }
    [Test]public void LongRecordsKeepPagingAndDefaultLayoutReturnsAfterReading()
    {
        Call("RequestWorkflow","start",null);var book=(ConversationNotebook)Get("notebook");
        book.Add(new ConversationEntry{Id="long",MeetingId=Flow.id,Source=new string('会',1800),Translation=new string('W',1800)});
        Call("OpenWorkflowHistory",false);var ui=Get("meetingUI");var body=(Component)ui.GetType().GetField("workflowDetails",Flags).GetValue(ui);
        float height=((RectTransform)body.transform).sizeDelta.y;Assert.That((int)ui.GetType().GetProperty("ContentPages").GetValue(ui),Is.GreaterThan(1));
        Call("NextPage");Assert.That((int)ui.GetType().GetProperty("ContentPage").GetValue(ui),Is.EqualTo(2));
        Parsed(body);int pages=(int)ui.GetType().GetProperty("ContentPages").GetValue(ui);Assert.That(UIString("workflowHint"),Does.Contain("2/"+pages));
        Call("ShowWorkflowHome");Assert.That(((RectTransform)body.transform).sizeDelta.y,Is.LessThan(height));
        Assert.That((bool)body.GetType().GetProperty("richText").GetValue(body),Is.False);
    }
    [Test]public void QuietLiveSurfaceKeepsSaveFailureVisible()
    {
        Call("RequestWorkflow","start",null);Call("RefreshModes");var modes=(Component)Get("modeText");Assert.That(modes.gameObject.activeSelf,Is.False);
        Set("notebookMessage","Save failed; caption available");Call("RefreshModes");Assert.That(modes.gameObject.activeSelf,Is.True);
        Assert.That(Parsed(modes),Is.Not.Empty);Call("ShowWorkflowHome");Assert.That(modes.gameObject.activeSelf,Is.False);
        Call("ReturnToCaptions");Assert.That(modes.gameObject.activeSelf,Is.True);
    }


    [Test]public async Task ReadinessTrialNeverPublishesMeetingRecords()
    {
        Call("OpenReadiness");Call("CreateReadinessSession",new Gateway());
        var probe=(CaptionSession)Get("readinessSession");probe.BeginCapture();await probe.SubmitAsync(new byte[]{1},true);
        Assert.That(probe.State,Is.EqualTo(CaptionState.Reviewing));
        Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
        Call("ConfirmReadiness");Assert.That((bool)Get("readinessPassed"),Is.True);
        Assert.That(Flow.phase,Is.EqualTo("preparing"));Assert.That(((CaptionSession)Get("session")).CaptionRevision,Is.Zero);
    }
    [Test]public void ClosingReadinessCancelsItsSessionWithoutChangingMeeting()
    {
        Call("OpenReadiness");Call("CreateReadinessSession",new Gateway());
        var probe=(CaptionSession)Get("readinessSession");probe.BeginCapture();
        Call("CloseReadiness");Assert.That(Get("readinessSession"),Is.Null);
        Assert.That((bool)Get("readinessPassed"),Is.False);Assert.That(Flow.phase,Is.EqualTo("preparing"));
    }
    [Test]public void RecordNextPreviousBrowseTurnsWithoutMenuFocus()
    {
        var book=(ConversationNotebook)Get("notebook");
        book.Add(new ConversationEntry{Id="first",MeetingId=Flow.id,Source="First",Translation="第一"});
        book.Add(new ConversationEntry{Id="second",MeetingId=Flow.id,Source="Second",Translation="第二"});
        Call("OpenWorkflowHistory",false);Call("ToggleHeight");Assert.That(Get("historyIndex"),Is.EqualTo(0));
        Call("NextPage");Assert.That(Get("historyIndex"),Is.EqualTo(1));
        Call("NextPage");Assert.That(Get("historyIndex"),Is.EqualTo(1));
    }
    [Test]public async Task CorrectionOffersRerecordBeforeKeyboardAndBackRetainsDraft()
    {
        Call("RequestWorkflow","start",null);var s=(CaptionSession)Get("session");s.BeginCapture();await s.SubmitAsync(new byte[]{1},true);
        Call("OpenSourceCorrection");Assert.That(Home,Is.True);Assert.That(UIString("workflowHeading"),Is.EqualTo("修改原文"));
        Assert.That((bool)UI.GetType().GetProperty("EditorVisible").GetValue(UI),Is.False);
        Call("ToggleDirection");Assert.That(Home,Is.False);Assert.That(s.DraftTranscript,Is.EqualTo("原文"));
    }

    [Test] public async Task PassedTrialReturnsToStartWithoutAnotherCheckPrompt()
    {
        Call("OpenReadiness");Call("CreateReadinessSession",new Gateway());
        var trial=(CaptionSession)Get("readinessSession");
        trial.BeginCapture();await trial.SubmitAsync(new byte[]{1},true);
        Call("ConfirmReadiness");Call("CloseReadiness");
        Assert.That(UIString("workflowStatus"),Does.Contain("开始会议").And.Not.Contain("短句"));
        Call("ToggleVoice");Assert.That(Flow.phase,Is.EqualTo("live"));
    }
    [Test] public async Task DisabledNotesNeverPromiseToSaveOrWriteOnConfirmation()
    {
        Set("notebookEnabled",false);Call("RequestWorkflow","start",null);
        var current=(CaptionSession)Get("session");current.Changed+=()=>Call("RefreshView");
        current.BeginCapture();await current.SubmitAsync(new byte[]{1},true);
        Assert.That(TextOf(Get("hintText")),Does.Not.Contain("确认并保存"));
        Assert.That(TextOf(Get("statusText")),Does.Contain("不保存到本机"));
        Call("ToggleVoice");Assert.That(current.CaptionRevision,Is.EqualTo(1));
        Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
    }
    [Test] public async Task InterruptedCorrectionCanResumeFromOriginalWithoutRecording()
    {
        Call("RequestWorkflow","start",null);
        var current=(CaptionSession)Get("session");
        current.BeginCapture();await current.SubmitAsync(new byte[]{1},true);
        current.Suspend();Call("OpenSourceCorrection");Choose(4);
        Assert.That(current.State,Is.EqualTo(CaptionState.Reviewing));
        Assert.That(current.DraftTranscript,Is.EqualTo("原文"));
        Assert.That(current.CaptionRevision,Is.Zero);
        Call("OpenSourceCorrection");Choose(4);
        Assert.That(current.DraftCaption,Is.EqualTo("Translation"));
        Assert.That(Get("correctionChoicesOpen"),Is.False);
    }
    [Test] public void EmptyHistoryOffersOnlyReturnAndDoesNotExportAnEmptyNotebook()
    {
        Call("OpenWorkflowHistory",true);
        Assert.That(((Action[])UI.GetType().GetField("workflowActions",Flags).GetValue(UI)).Length,Is.EqualTo(1));
        Call("ToggleVoice");Assert.That(Get("historyOpen"),Is.False);
        Assert.That(Directory.Exists(Path.Combine(folder,"NotebookExports")),Is.False);
        Set("notebookEnabled",false);Call("OpenWorkflowHistory",false);
        Assert.That(UIString("workflowDetails"),Does.Contain("会议选项"));
        Call("ToggleDirection");Assert.That(Get("historyOpen"),Is.False);
    }
    [Test] public void SoloFinishDoesNotImplyAConnectedPartner()
    {
        Call("RequestWorkflow","start",null);Call("ShowWorkflowHome");Choose(4);
        Assert.That(UIString("workflowDetails"),Does.Not.Contain("双方"));
        Set("pairRequired",true);Call("DrawWorkflowView");
        Assert.That(UIString("workflowDetails"),Does.Contain("双方"));
        Set("pairRequired",false);Choose(1);
        Assert.That(Flow.phase,Is.EqualTo("review"));
        Assert.That(UIString("workflowDetails"),Does.Not.Contain("A: 0 / B: 0"));
    }
    [Test] public void EnglishPracticeDuringMeetingKeepsDirectionAndStage()
    {
        Set("direction",TranslationDirection.EnglishToMandarin);Call("ShowDirection");
        Call("RequestWorkflow","start",null);Call("OpenGuide");Choose(0);
        Call("BeginListening");Call("StopListening");
        Assert.That(UIString("workflowDetails"),Does.Contain("Original: We will").And.Contain("Translation: 我们"));
        Choose(0);Assert.That(UIString("workflowDetails"),Does.Not.Contain("Check and start"));
        Choose(0);Assert.That(Flow.phase,Is.EqualTo("live"));
        Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
    }
    [Test] public void BusyVoiceHintsNeverOfferAnUnavailableMeetingHome()
    {
        Call("RequestWorkflow","start",null);
        var current=(CaptionSession)Get("session");
        current.BeginCapture();Call("RefreshView");
        Assert.That(TextOf(Get("hintText")),Does.Contain("取消").And.Not.Contain("会议首页"));
        Call("CancelCurrentTurn");
        Assert.That(current.State,Is.EqualTo(CaptionState.Ready));
        Call("RefreshView");Assert.That(TextOf(Get("hintText")),Does.Contain("会议首页"));
    }
    [Test] public void InteractionToolsReturnOneLevelForButtonAndController()
    {
        Call("OpenWorkflowSettings");Choose(4);Choose(3);
        Assert.That(Get("settingsPage"),Is.EqualTo(2));
        Call("ToggleDirection");Assert.That(Get("settingsPage"),Is.EqualTo(1));
        Choose(3);Choose(3);Assert.That(Get("settingsPage"),Is.EqualTo(1));
        Call("ToggleDirection");Assert.That(Get("settingsPage"),Is.EqualTo(-1));
    }
    [Test] public void LiveMeetingOptionsSkipLockedTitleAndUnavailableStorage()
    {
        Call("RequestWorkflow","start",null);Call("OpenWorkflowSettings");Choose(3);
        Assert.That(UIString("workflowJourney"),Does.Contain("会前"));
        Assert.That(((Action[])UI.GetType().GetField("workflowActions",Flags).GetValue(UI)).Length,Is.EqualTo(3));
        Choose(1);Assert.That(Get("notebookEnabled"),Is.False);
        Set("notebook",null);Call("DrawMeetingPreferences");
        Assert.That(UIString("workflowJourney"),Does.Contain("记录不可用"));
        Assert.That(((Action[])UI.GetType().GetField("workflowActions",Flags).GetValue(UI)).Length,Is.EqualTo(2));
        Choose(1);Assert.That(Get("settingsPage"),Is.EqualTo(-1));
    }
    [Test] public void FailedHistoryExportNeverInstructsUserToRetrieveMissingFile()
    {
        var book=(ConversationNotebook)Get("notebook");
        book.Add(new ConversationEntry{Id="one",MeetingId=Flow.id,Source="Hello",Translation="你好"});
        string path=Path.Combine(folder,"NotebookExports");
        File.WriteAllText(path,"simulated conflict");
        Call("OpenWorkflowHistory",true);Call("ToggleVoice");
        Assert.That(UIString("workflowStatus"),Does.Contain("导出失败").And.Not.Contain("取回"));
        Assert.That(book.Entries.Count,Is.EqualTo(1));
        File.Delete(path);
        Call("OpenWorkflowHistory",true);Call("ToggleVoice");
        Assert.That(UIString("workflowStatus"),Does.Contain("会议报告").And.Contain("取回"));
        Assert.That(Directory.GetFiles(path).Length,Is.EqualTo(1));
    }
    private sealed class SlowTrial:ICaptionGateway
    {
        public TaskCompletionSource<string> Translation=new TaskCompletionSource<string>();
        public Task<string> TranscribeAsync(byte[] a,CancellationToken t)=>Task.FromResult("试译原文");
        public Task<string> TranslateAsync(string s,CancellationToken t)=>Translation.Task;
    }
    [TestCase(true)][TestCase(false)]
    public async Task TranslationShowsOriginalFromFirstPageAndXStopsLatePublication(bool chinese)
    {
        Set("direction",chinese?TranslationDirection.MandarinToEnglish:TranslationDirection.EnglishToMandarin);
        var gateway=new SlowTrial();
        using var current=new CaptionSession(gateway);
        Set("session",current);
        Call("RequestWorkflow","start",null);
        current.Changed+=()=>Call("RefreshView");
        current.BeginCapture();
        Set("page",4);
        var pending=current.SubmitAsync(new byte[]{1},false);
        Assert.That(Parsed(Get("captionText")),Does.Contain("试译原文"));
        Assert.That(Get("page"),Is.EqualTo(1));
        Assert.That(Parsed(Get("hintText")),Does.Contain(chinese?"X 修改原文":"X edit original"));
        Call("ToggleVoice");
        Assert.That(current.State,Is.EqualTo(CaptionState.Translating));
        Call("ToggleHeight");
        Assert.That(Get("correctionChoicesOpen"),Is.True);
        Call("CancelCurrentTurn");
        Assert.That(current.DraftTranscript,Is.EqualTo("试译原文"));
        gateway.Translation.SetResult("Late");
        await pending;
        Assert.That(current.CaptionRevision,Is.Zero);
        Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
    }
    [Test]public async Task CancelledReadinessIgnoresLateTranslation()
    {
        Call("OpenReadiness");var gateway=new SlowTrial();Call("CreateReadinessSession",gateway);
        var trial=(CaptionSession)Get("readinessSession");trial.BeginCapture();var pending=trial.SubmitAsync(new byte[]{1},true);
        Call("CloseReadiness");gateway.Translation.SetResult("Late result");await pending;
        Assert.That((bool)Get("readinessPassed"),Is.False);Assert.That(((ConversationNotebook)Get("notebook")).Entries,Is.Empty);
        Assert.That(trial.CaptionRevision,Is.Zero);Assert.That(UIString("workflowHeading"),Is.EqualTo("准备一场会议"));
    }
    [Test]public async Task FailedReadinessCannotBeConfirmedAndNewTrialInvalidatesPass()
    {
        Call("OpenReadiness");Call("CreateReadinessSession",new Gateway());var trial=(CaptionSession)Get("readinessSession");
        trial.BeginCapture();trial.RejectCapture("No microphone available.");Call("ConfirmReadiness");Assert.That((bool)Get("readinessPassed"),Is.False);
        trial.BeginCapture();await trial.SubmitAsync(new byte[]{1},true);Call("ConfirmReadiness");Assert.That((bool)Get("readinessPassed"),Is.True);
        Call("CreateReadinessSession",new Gateway());Assert.That((bool)Get("readinessPassed"),Is.False);
        Call("InvalidateReadiness");Assert.That(Get("readinessSession"),Is.Null);
    }
    [Test]public async Task ComputerCorrectionKeepsDraftUntilExplicitRetranslationAndLocalizesNotice()
    {
        Call("RequestWorkflow","start",null);var trial=(CaptionSession)Get("session");trial.BeginCapture();await trial.SubmitAsync(new byte[]{1},true);
        Call("OpenSourceCorrection");Call("OpenCorrectionInput","computer");
        Assert.That(UIString("draftText"),Does.Contain("电脑打开会议助手"));
        UI.GetType().GetMethod("SetLanguage").Invoke(UI,new object[]{false});Assert.That(UIString("draftText"),Does.Contain("Open the computer companion"));
        UI.GetType().GetMethod("SetCorrectionText").Invoke(UI,new object[]{"中文修正"});Assert.That(trial.DraftTranscript,Is.EqualTo("原文"));
        Call("ToggleVoice");Assert.That(trial.DraftTranscript,Is.EqualTo("中文修正"));Assert.That(trial.State,Is.EqualTo(CaptionState.Reviewing));
        Assert.That(trial.CaptionRevision,Is.Zero);Assert.That(Home,Is.False);
    }
    [Test]public void BackwardReadingCrossesToPreviousTurnsLastPage()
    {
        var book=(ConversationNotebook)Get("notebook");book.Add(new ConversationEntry{Id="long",MeetingId=Flow.id,Source=new string('会',1800),Translation="Long"});
        book.Add(new ConversationEntry{Id="last",MeetingId=Flow.id,Source="Last",Translation="最后"});Call("OpenWorkflowHistory",false);
        Call("ToggleHeight");Assert.That(Get("historyIndex"),Is.EqualTo(0));
        int pages=(int)UI.GetType().GetProperty("ContentPages").GetValue(UI);Assert.That(pages,Is.GreaterThan(1));
        Assert.That((int)UI.GetType().GetProperty("ContentPage").GetValue(UI),Is.EqualTo(pages));
        Call("NextPage");Assert.That(Get("historyIndex"),Is.EqualTo(1));Assert.That((int)UI.GetType().GetProperty("ContentPage").GetValue(UI),Is.EqualTo(1));
    }
}
