using System;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using FP2.Captions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

public class RecordInteractionTests
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    private Type type;
    private UnityEngine.Object host;
    private string folder, oldDirectory;
    private sealed class Gateway : ICaptionGateway {
        public Task<string> TranscribeAsync(byte[] audio,CancellationToken token)=>Task.FromResult("原文");
        public Task<string> TranslateAsync(string text,CancellationToken token)=>Task.FromResult("Translation");
    }
    private void Set(string name,object value)=>type.GetField(name,Flags).SetValue(host,value);
    private object Get(string name)=>type.GetField(name,Flags).GetValue(host);
    private object Call(string name,params object[] args)=>type.GetMethod(name,Flags).Invoke(host,args);
    private string Text(string name) { var field=Get(name);return (string)field.GetType().GetProperty("text").GetValue(field); }
    [SetUp] public void Setup()
    {
        folder=Path.Combine(TestContext.CurrentContext.WorkDirectory ?? Environment.CurrentDirectory,"interaction-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        oldDirectory=Environment.GetEnvironmentVariable("FP2_DATA_DIR");Environment.SetEnvironmentVariable("FP2_DATA_DIR",folder);
        EditorSceneManager.OpenScene("Assets/Scenes/FP2LiveCaptions.unity");
        type=Type.GetType("QuestLiveCaptions, Assembly-CSharp",true);host=UnityEngine.Object.FindFirstObjectByType(type);
        Set("notebook",new ConversationNotebook(Path.Combine(folder,"notes.dat")));
        var config=Activator.CreateInstance(Type.GetType("PairConfig, Assembly-CSharp",true));config.GetType().GetField("role").SetValue(config,"B");Set("pairConfig",config);
    }
    [TearDown] public void Cleanup()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        Environment.SetEnvironmentVariable("FP2_DATA_DIR",oldDirectory);Directory.Delete(folder,true);
    }
    private object Packet(int sequence=1)
    {
        var packet=Activator.CreateInstance(Type.GetType("PairPacket, Assembly-CSharp",true));
        void Value(string key,object value)=>packet.GetType().GetField(key).SetValue(packet,value);
        Value("owner","A");Value("source","收到的原文");Value("translation","Received translation");Value("sourceLanguage","zh");
        Value("meetingId","test-meeting");Value("eventId","record-one");Value("turn","lease-one");Value("sequence",sequence);
        Value("utcTime","2026-12-08T16:00:00Z");Value("reviewed",true);return packet;
    }
    [Test] public void ShippedSceneStartsWithEnglishInput()
    {
        Assert.AreEqual(TranslationDirection.EnglishToMandarin,Get("direction"));
    }

    [TestCase(TranslationDirection.MandarinToEnglish,"Received translation")]
    [TestCase(TranslationDirection.EnglishToMandarin,"收到的原文")]
    public void RemoteTurnWhileToolsOpenIsSavedAndRestoredOnClose(TranslationDirection direction,string expected)
    {
        Set("direction",direction);
        Set("toolsOpen",true);Call("DrawTools");string menu=Text("captionText");
        Call("ReceiveMeetingRecord",Packet());Assert.That(Text("captionText"),Is.EqualTo(menu));
        Assert.That(((ConversationNotebook)Get("notebook")).Entries.Count,Is.EqualTo(1));
        Call("ToggleTools");Assert.That(Text("captionText"),Is.EqualTo(expected));
        Call("ReceiveMeetingRecord",Packet());Assert.That(((ConversationNotebook)Get("notebook")).Entries.Count,Is.EqualTo(1));
    }
    [Test] public async Task PaginationNeverConfirmsButBDoes()
    {
        using var session=new CaptionSession(new Gateway());session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);Set("session",session);
        Call("NextPage");Call("NextPage");Assert.That(session.CaptionRevision,Is.Zero);
        Call("ToggleVoice");Assert.That(session.CaptionRevision,Is.EqualTo(1));Assert.That(session.WasReviewed,Is.True);
    }
    [Test] public async Task OpeningToolsCannotSilentlyDiscardARecoverableDraft()
    {
        using var session=new CaptionSession(new Gateway());session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);Set("session",session);
        Call("ToggleTools");Assert.That(session.State,Is.EqualTo(CaptionState.Reviewing));Assert.That(Get("toolsOpen"),Is.False);
    }
    [Test] public void DisabledNotesDoNotPersistRemoteTextAndClearedNotesDoNotReturnOnReplay()
    {
        Set("notebookEnabled",false);Call("ReceiveMeetingRecord",Packet());var book=(ConversationNotebook)Get("notebook");Assert.That(book.Entries.Count,Is.Zero);
        Set("notebookEnabled",true);Call("ReceiveMeetingRecord",Packet());Assert.That(book.Entries.Count,Is.Zero);
        Call("ReceiveMeetingRecord",Packet(2));Assert.That(book.Entries.Count,Is.EqualTo(1));
        book.Clear();Call("ReceiveMeetingRecord",Packet(2));Assert.That(book.Entries.Count,Is.Zero);
    }
}
