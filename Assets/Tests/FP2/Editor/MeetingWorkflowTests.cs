using System;
using System.IO;
using FP2.Captions;
using NUnit.Framework;

public class MeetingWorkflowTests
{
    [Test] public void MeetingLifecycleCreatesExplicitBoundariesAndFreshIdentity()
    {
        var first=MeetingLifecycle.New();Assert.That(first.phase,Is.EqualTo("preparing"));
        var named=MeetingLifecycle.Change(first,"rename","中英项目讨论");
        var live=MeetingLifecycle.Change(named,"start");Assert.That(live.id,Is.EqualTo(first.id));Assert.That(live.startedUtc,Is.Not.Empty);
        var ended=MeetingLifecycle.Change(live,"end");Assert.That(ended.phase,Is.EqualTo("review"));Assert.That(ended.endedUtc,Is.Not.Empty);
        var next=MeetingLifecycle.Change(ended,"new");Assert.That(next.id,Is.Not.EqualTo(first.id));Assert.That(next.phase,Is.EqualTo("preparing"));
        Assert.That(first.phase,Is.EqualTo("preparing"),"Transitions must not mutate an already persisted snapshot.");
    }
    [Test] public void UnfinishedWorkAndInvalidTransitionsCannotEndOrReplaceMeeting()
    {
        var preparing=MeetingLifecycle.New();Assert.Throws<InvalidOperationException>(()=>MeetingLifecycle.Change(preparing,"end"));
        var live=MeetingLifecycle.Change(preparing,"start");
        Assert.Throws<InvalidOperationException>(()=>MeetingLifecycle.Change(live,"end",busy:true));
        Assert.Throws<InvalidOperationException>(()=>MeetingLifecycle.Change(live,"new"));
        Assert.Throws<InvalidOperationException>(()=>MeetingLifecycle.Change(live,"rename","Overwrite"));
    }
    [TestCase("../unsafe")][TestCase("bad/path")]
    public void MeetingIdentityCannotEscapePrivateArchiveDirectory(string id)
    {var value=MeetingLifecycle.New();value.id=id;Assert.Throws<ArgumentException>(()=>MeetingLifecycle.Validate(value));}
    [Test] public void ReportContainsOnlySelectedMeetingAndItsAgenda()
    {
        string folder=Path.Combine(Environment.CurrentDirectory,"workflow-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);
        try
        {
            var book=new ConversationNotebook(Path.Combine(folder,"book.dat"));
            book.Add(new ConversationEntry{Id="a",MeetingId="current",Source="Current discussion",Translation="当前讨论"});
            book.Add(new ConversationEntry{Id="b",MeetingId="previous",Source="Previous discussion",Translation="先前讨论"});
            var meeting=MeetingLifecycle.New();meeting.id="current";meeting.title="Project planning";
            var agenda=MeetingAgenda.Replace(MeetingAgenda.Empty(),new[]{"Agree on next steps"});
            string report=MeetingLifecycle.ExportHeader(meeting,agenda)+book.ToMarkdown("current");
            Assert.That(report,Does.Contain("Project planning").And.Contain("Agree on next steps").And.Contain("Current discussion"));
            Assert.That(report,Does.Not.Contain("Previous discussion"));Assert.That(book.Entries.Count,Is.EqualTo(2));
        }
        finally{Directory.Delete(folder,true);}
    }
}
