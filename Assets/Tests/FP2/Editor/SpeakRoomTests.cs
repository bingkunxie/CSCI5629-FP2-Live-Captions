using NUnit.Framework;
using FP2.Captions;

public class SpeakRoomTests
{
    [Test] public void BackgroundAndShortClicksNeverSubmit()
    {
        var gate = new SpeakGate();
        for(int i=0;i<100;i++) Assert.IsFalse(gate.Observe(i==17?.06f:.001f,.05f));
        Assert.IsFalse(gate.Heard);
    }
    [Test] public void SilenceAfterSpeechEndsAnAnswerButHesitationDoesNot()
    {
        var gate=new SpeakGate();
        for(int i=0;i<10;i++)Assert.IsFalse(gate.Observe(.035f,.05f));
        Assert.IsTrue(gate.Heard);
        for(int i=0;i<17;i++)Assert.IsFalse(gate.Observe(.0002f,.05f));
        gate.Observe(.027f,.05f);
        for(int i=0;i<23;i++)Assert.IsFalse(gate.Observe(.0002f,.05f));
        Assert.IsTrue(gate.Observe(.0002f,.6f));
    }
    [Test] public void SpeechResetsOnNewTurn()
    {
        var gate=new SpeakGate();
        for(int i=0;i<12;i++)gate.Observe(.03f,.05f);
        gate.Reset();
        Assert.IsFalse(gate.Observe(.0001f,2));
        Assert.IsFalse(gate.Heard);
    }

    [Test] public void SteadyRoomNoiseDoesNotMaskTheEnd()
    {
        var gate=new SpeakGate();
        for(int i=0;i<20;i++)Assert.IsFalse(gate.Observe(.004f,.04f));
        Assert.IsFalse(gate.Heard);
        for(int i=0;i<20;i++)Assert.IsFalse(gate.Observe(.035f,.04f));
        Assert.IsTrue(gate.Heard);
        for(int i=0;i<38;i++)Assert.IsFalse(gate.Observe(.004f,.04f));
        Assert.IsTrue(gate.Observe(.004f,.08f));
    }
}
