using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using FP2.Captions;
using NUnit.Framework;

public class MeetingRecordTests
{
    private sealed class Gateway : ICaptionGateway
    {
        public int RecognitionCalls, TranslationCalls;
        public Func<string,Task<string>> Translate = text=>Task.FromResult("Translated: "+text);
        public Task<string> TranscribeAsync(byte[] audio,CancellationToken token) { RecognitionCalls++;return Task.FromResult("会议三点开始"); }
        public Task<string> TranslateAsync(string text,CancellationToken token) { TranslationCalls++;return Translate(text); }
    }
    [Test] public async Task TranslationFailureRetainsSourceAndRetryDoesNotRecordAgain()
    {
        var gateway=new Gateway { Translate=_=>throw new CaptionServiceException(CaptionFailure.Network) };
        using var session=new CaptionSession(gateway);
        session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        Assert.That(session.State,Is.EqualTo(CaptionState.Error));
        Assert.That(session.CanRevise,Is.True);Assert.That(session.DraftTranscript,Is.EqualTo("会议三点开始"));
        Assert.That(session.AcceptDraft(),Is.False);
        gateway.Translate=text=>Task.FromResult("Retry: "+text);
        await session.RetryTranslationAsync();
        Assert.That(gateway.RecognitionCalls,Is.EqualTo(1));Assert.That(gateway.TranslationCalls,Is.EqualTo(2));
        Assert.That(session.CaptionRevision,Is.Zero);Assert.That(session.State,Is.EqualTo(CaptionState.Reviewing));
        Assert.That(session.AcceptDraft(),Is.True);
    }
    [Test] public async Task CorrectionInvalidatesOldTranslationAndPreservesOriginalRecognition()
    {
        var gateway=new Gateway();using var session=new CaptionSession(gateway);
        session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        Assert.That(session.UpdateDraftSource("会议四点开始"),Is.True);
        Assert.That(session.DraftCaption,Is.Empty);Assert.That(session.AcceptDraft(),Is.False);
        await session.RetryTranslationAsync();Assert.That(session.CaptionRevision,Is.Zero);
        session.AcceptDraft();
        Assert.That(session.Transcript,Is.EqualTo("会议四点开始"));
        Assert.That(session.Caption,Is.EqualTo("Translated: 会议四点开始"));
        Assert.That(session.PublishedOriginalTranscript,Is.EqualTo("会议三点开始"));
        Assert.That(gateway.RecognitionCalls,Is.EqualTo(1));
    }
    [Test] public async Task CancelDuringCorrectionRejectsLateTranslationAndDoesNotPublish()
    {
        var gateway=new Gateway();using var session=new CaptionSession(gateway);
        session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        var pending=new TaskCompletionSource<string>();gateway.Translate=_=>pending.Task;
        var task=session.RetryTranslationAsync("新的内容");session.Cancel();pending.SetResult("Late old result");await task;
        Assert.That(session.CaptionRevision,Is.Zero);Assert.That(session.DraftTranscript,Is.Empty);Assert.That(session.AcceptDraft(),Is.False);
    }
    [Test] public async Task DisconnectPreservesSourceAndRejectsLateResult()
    {
        var gateway=new Gateway();using var session=new CaptionSession(gateway);
        session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        var pending=new TaskCompletionSource<string>();gateway.Translate=_=>pending.Task;
        var task=session.RetryTranslationAsync("Corrected before disconnect");session.Suspend();
        pending.SetResult("stale");await task;
        Assert.That(session.DraftTranscript,Is.EqualTo("Corrected before disconnect"));Assert.That(session.DraftCaption,Is.Empty);
        Assert.That(session.CanRevise,Is.True);Assert.That(session.AcceptDraft(),Is.False);
    }
    [Test] public async Task DuplicateRetryAndEmptyCorrectionCannotStartRequests()
    {
        var gateway=new Gateway();using var session=new CaptionSession(gateway);
        session.BeginCapture();await session.SubmitAsync(new byte[]{1},true);
        Assert.That(session.UpdateDraftSource(" "),Is.False);
        var pending=new TaskCompletionSource<string>();gateway.Translate=_=>pending.Task;
        var first=session.RetryTranslationAsync();await session.RetryTranslationAsync();
        Assert.That(gateway.TranslationCalls,Is.EqualTo(2));pending.SetResult("one result");await first;
    }
    [Test] public async Task DiscardAfterFailureClearsRecoverableSource()
    {
        var gateway=new Gateway { Translate=_=>throw new Exception("private provider detail") };
        using var session=new CaptionSession(gateway);session.BeginCapture();await session.SubmitAsync(new byte[]{1});
        Assert.That(session.Status,Does.Not.Contain("private provider detail"));session.Cancel();
        await session.RetryTranslationAsync();Assert.That(gateway.TranslationCalls,Is.EqualTo(1));Assert.That(session.CanRevise,Is.False);
    }
    private string folder;
    [SetUp] public void Setup() { folder=Path.Combine(TestContext.CurrentContext.WorkDirectory ?? Environment.CurrentDirectory,"record-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder); }
    [TearDown] public void Cleanup() { Directory.Delete(folder,true); }
    private ConversationEntry Entry(string id,string speaker,int sequence=0)=>new ConversationEntry {
        Id=id,MeetingId="meeting-one",Sequence=sequence,Speaker=speaker,UtcTime="2026-12-08T16:00:00Z",
        Direction="MandarinToEnglish",Source="会议四点开始",OriginalSource="会议三点开始",Translation="Meeting starts at four",Reviewed=true,Confirmation="Sender confirmed"
    };
    [Test] public void BothSpeakersPersistAndCanonicalEchoUpdatesInsteadOfDuplicating()
    {
        string path=Path.Combine(folder,"book.dat");var book=new ConversationNotebook(path);
        book.Add(Entry("a","A"));book.Add(Entry("a","A",1));book.Add(Entry("b","B",2));
        Assert.That(book.Add(Entry("a","A",1)),Is.False);
        var loaded=new ConversationNotebook(path);Assert.That(loaded.Entries.Count,Is.EqualTo(2));
        Assert.That(loaded.Entries[0].Sequence,Is.EqualTo(1));Assert.That(loaded.Entries[1].Speaker,Is.EqualTo("B"));
        string export=loaded.ToMarkdown();Assert.That(export,Does.Contain("Meeting meeting-one"));
        Assert.That(export,Does.Contain("Sender confirmed"));Assert.That(export,Does.Contain("会议三点开始"));Assert.That(export,Does.Contain("会议四点开始"));
    }
    [Test] public void LegacyV1NotebookUpgradesWithoutLosingOldTurn()
    {
        string path=Path.Combine(folder,"book.dat");
        using(var writer=new BinaryWriter(File.Create(path),Encoding.UTF8))
        {
            writer.Write("FP2-NOTEBOOK-1");writer.Write(1);
            foreach(var value in new[]{"old","2026-11-11T00:00:00Z","A","MandarinToEnglish","旧原文","Old translation"})writer.Write(value);
            writer.Write(true);writer.Write(2.5d);
        }
        var book=new ConversationNotebook(path);book.Add(Entry("new","B",1));
        var loaded=new ConversationNotebook(path);Assert.That(loaded.Entries.Count,Is.EqualTo(2));Assert.That(loaded.Entries[0].Source,Is.EqualTo("旧原文"));
    }
    [TestCase("Source retained; B retries translation.")]
    [TestCase("Edit recognized source")]
    [TestCase("Translate again")]
    [TestCase("Saved locally; waiting for partner synchronization.")]
    public void NewReviewAndRecordLabelsAreBilingual(string key)
    { Assert.That(UiText.Get(key,true),Is.Not.EqualTo(key));Assert.That(UiText.Get(UiText.Get(key,true),false),Is.EqualTo(key)); }
}
