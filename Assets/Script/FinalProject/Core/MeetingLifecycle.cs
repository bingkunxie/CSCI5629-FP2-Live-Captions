using System;
using System.Linq;
using System.Text;

namespace FP2.Captions
{
    [Serializable] public sealed class MeetingContext
    {
        public string id, title="", phase="preparing", startedUtc="", endedUtc="";
        public int revision, lastSequence;
    }
    public static class MeetingLifecycle
    {
        public static MeetingContext New(int revision=0) => new MeetingContext {id=Guid.NewGuid().ToString("N"),revision=revision};
        public static void Validate(MeetingContext value)
        {
            if(value==null || string.IsNullOrEmpty(value.id) || value.id.Length>64 || value.id.Any(c=>!char.IsLetterOrDigit(c)&&c!='-') ||
                value.title==null || value.title.Length>80 || value.title.Contains("\n") || value.title.Contains("\r") ||
                (value.phase!="preparing" && value.phase!="live" && value.phase!="review") || value.revision<0 || value.lastSequence<0)
                throw new ArgumentException("Invalid meeting state.");
        }
        public static MeetingContext Change(MeetingContext current,string action,string title=null,bool busy=false)
        {
            Validate(current);
            if(busy)throw new InvalidOperationException("Finish or discard the current turn and wait for synchronization.");
            if(action=="new")
            {
                if(current.phase!="review")throw new InvalidOperationException("Finish the current meeting first.");
                return New(current.revision+1);
            }
            var next=new MeetingContext {id=current.id,title=current.title,phase=current.phase,startedUtc=current.startedUtc,
                endedUtc=current.endedUtc,revision=current.revision+1,lastSequence=current.lastSequence};
            if(action=="rename" && current.phase=="preparing")next.title=(title??"").Trim();
            else if(action=="start" && current.phase=="preparing") {next.phase="live";next.startedUtc=DateTime.UtcNow.ToString("O");}
            else if(action=="end" && current.phase=="live") {next.phase="review";next.endedUtc=DateTime.UtcNow.ToString("O");}
            else throw new InvalidOperationException("Meeting stage changed. Please try again.");
            Validate(next);return next;
        }
        public static string ExportHeader(MeetingContext meeting,AgendaSnapshot agenda)
        {
            Validate(meeting);
            var text=new StringBuilder("# Meeting report\n\n");
            text.Append("Title: ").Append(string.IsNullOrWhiteSpace(meeting.title)?"Untitled meeting":meeting.title).Append("\n\n");
            text.Append("Meeting ID: ").Append(meeting.id).Append("\nStage: ").Append(meeting.phase)
                .Append("\nStarted (UTC): ").Append(meeting.startedUtc).Append("\nEnded (UTC): ").Append(meeting.endedUtc).Append("\n\n## Agenda\n\n");
            if(agenda?.items!=null)foreach(var item in agenda.items)text.Append(item.done?"- [x] ":"- [ ] ").Append(item.text).Append('\n');
            return text.Append("\nOnly saved, published turns are included. No automatic summary or inferred decisions.\n\n").ToString();
        }
    }
}
