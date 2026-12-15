using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FP2.Captions;
using NUnit.Framework;

public class SpeakRoomConversationTests
{
    sealed class Fake : ICaptionGateway
    {
        public readonly List<byte> Heard=new List<byte>();
        public Func<string,Task<string>> Translate=text=>Task.FromResult("T"+text);
        public Task<string> TranscribeAsync(byte[] bytes,CancellationToken token)
        {
            Heard.Add(bytes[0]);
            return Task.FromResult("S"+bytes[0]);
        }
        public Task<string> TranslateAsync(string text,CancellationToken token)=>Translate(text);
    }
    static ConversationCaptions Create(Fake service)=>new ConversationCaptions(service,TranslationDirection.EnglishToMandarin);

    [Test] public void ShortSilenceEndsConversationPhraseButNotPracticeAnswer()
    {
        var chat=new SpeakGate();
        var practice=new SpeakGate();
        for(int i=0;i<8;i++){chat.Observe(.04f,.04f,.64f);practice.Observe(.04f,.04f);}
        bool finished=false;
        for(int i=0;i<17;i++)
        {
            finished|=chat.Observe(.0001f,.04f,.64f);
            Assert.IsFalse(practice.Observe(.0001f,.04f));
        }
        Assert.IsTrue(finished);
    }

    [Test] public async Task PendingPhrasesKeepOrderAndNeverPairNewSpeechWithOldTranslation()
    {
        var service=new Fake();
        using var captions=Create(service);
        captions.Enqueue(new byte[]{1});
        Assert.AreEqual("TS1",captions.Translation);
        var pending=new TaskCompletionSource<string>();
        service.Translate=x=>pending.Task;
        captions.Enqueue(new byte[]{2});
        Assert.AreEqual("S2",captions.Source);
        Assert.AreEqual("",captions.Translation);
        for(byte i=3;i<=5;i++)Assert.IsTrue(captions.Enqueue(new[]{i}));
        Assert.IsTrue(captions.Full);
        Assert.IsFalse(captions.Enqueue(new byte[]{6}));
        CollectionAssert.AreEqual(new byte[]{1,2},service.Heard);
        service.Translate=x=>Task.FromResult("T"+x);
        pending.SetResult("TS2");
        for(int i=0;i<12 && captions.Busy;i++)await Task.Yield();
        CollectionAssert.AreEqual(new byte[]{1,2,3,4,5},service.Heard);
        Assert.AreEqual("S5",captions.Source);
        Assert.AreEqual("TS5",captions.Translation);
        Assert.IsFalse(captions.Full);
    }

    [Test] public void RetryTranslatesPreservedSourceWithoutReplayingAudio()
    {
        var service=new Fake{Translate=_=>Task.FromException<string>(new Exception())};
        using var captions=Create(service);
        captions.Enqueue(new byte[]{7});
        Assert.IsTrue(captions.CanRetry);
        Assert.AreEqual("S7",captions.Source);
        Assert.AreEqual("",captions.Translation);
        service.Translate=x=>Task.FromResult("T"+x);
        captions.Retry();
        Assert.AreEqual("TS7",captions.Translation);
        Assert.IsFalse(captions.Failed);
        Assert.AreEqual(1,service.Heard.Count);
    }

    [Test] public async Task ExitCancelsUnpublishedPhrasesAndRejectsLateResults()
    {
        var pending=new TaskCompletionSource<string>();
        var service=new Fake{Translate=_=>pending.Task};
        var captions=Create(service);
        captions.Enqueue(new byte[]{4});
        captions.Enqueue(new byte[]{5});
        captions.Dispose();
        pending.SetResult("late");
        for(int i=0;i<12 && captions.Busy;i++)await Task.Yield();
        Assert.AreEqual("",captions.Translation);
        Assert.AreEqual("",captions.Source);
        Assert.IsFalse(captions.Enqueue(new byte[]{6}));
        Assert.AreEqual(1,service.Heard.Count);
    }
}
