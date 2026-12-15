using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FP2.Captions
{
    // One translation at a time. Capture can continue while a previous phrase is on the network.
    public sealed class ConversationCaptions : IDisposable
    {
        readonly Queue<byte[]> waiting = new Queue<byte[]>();
        readonly CaptionSession session;
        bool working, closed;
        public bool Full => waiting.Count >= 3;
        public bool Failed => session.State == CaptionState.Error;
        public bool CanRetry => Failed && session.HasRecoverableDraft;
        public bool Busy => working;
        public string Source => session.HasRecoverableDraft ? session.DraftTranscript : session.Transcript;
        public string Translation => session.HasRecoverableDraft ? "" : session.Caption;

        public ConversationCaptions(ICaptionGateway gateway, TranslationDirection direction)
        {
            session = new CaptionSession(gateway, direction);
        }

        public bool Enqueue(byte[] audio)
        {
            if (closed || Failed || Full || audio == null || audio.Length == 0) return false;
            waiting.Enqueue(audio);
            if (!working) _ = Drain(false);
            return true;
        }

        public void Retry()
        {
            if (!Failed || working || closed) return;
            // Retry a retained transcript first. If recognition produced no text, the
            // speaker must repeat that phrase, but later captures are still valid.
            bool translateDraft = CanRetry;
            if (!translateDraft) session.Cancel();
            _ = Drain(translateDraft);
        }

        async Task Drain(bool retry)
        {
            working = true;
            try
            {
                if (retry)
                {
                    await session.RetryTranslationAsync();
                    if (!closed) session.AcceptDraft();
                }
                while (!closed && !Failed && waiting.Count > 0)
                {
                    if (!session.BeginCapture()) break;
                    await session.SubmitAsync(waiting.Dequeue());
                }
            }
            finally
            {
                working = false;
            }
        }

        public void Dispose()
        {
            if (closed) return;
            closed = true;
            waiting.Clear();
            session.Dispose();
        }
    }
}
