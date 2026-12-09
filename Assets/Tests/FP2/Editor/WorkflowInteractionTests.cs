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
        Call("InitializeTools");Call("InitializeMeeting");Call("InitializeWorkflow");Set("session",new CaptionSession(new Gateway()));
    }
    [TearDown]public void Cleanup(){EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);Environment.SetEnvironmentVariable("FP2_DATA_DIR",previous);Directory.Delete(folder,true);}
    [Test]public void PreparationBlocksRecordingAndBStartsThenEndOpensReview()
    {
        Call("BeginListening");Assert.That(Get("recording"),Is.Null);Assert.That(Flow.phase,Is.EqualTo("preparing"));
        Call("ToggleVoice");Assert.That(Flow.phase,Is.EqualTo("live"));Assert.That(Home,Is.False);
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
    [Test]public void TitleEditorIsAnExplicitPreparationStepAndReturnsHome()
    {
        Call("OpenMeetingTitle");var ui=Get("meetingUI");Assert.That((bool)ui.GetType().GetProperty("EditorVisible").GetValue(ui),Is.True);
        ui.GetType().GetMethod("SetCorrectionText").Invoke(ui,new object[]{"中文项目会议"});Call("ToggleVoice");
        Assert.That(Flow.title,Is.EqualTo("中文项目会议"));Assert.That(Flow.phase,Is.EqualTo("preparing"));Assert.That(Home,Is.True);
    }
}
