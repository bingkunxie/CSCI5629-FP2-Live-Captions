using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace FP2.Captions
{
    public enum CaptionState { Ready, Listening, Transcribing, Translating, Reviewing, Error }
    public interface ICaptionGateway
    {
        Task<string> TranscribeAsync(byte[] audio, CancellationToken token);
        Task<string> TranslateAsync(string text, CancellationToken token);
    }

    public enum CaptionFailure { Network, Access, RateLimit, InvalidResponse }

    public sealed class CaptionServiceException : Exception
    {
        public CaptionFailure Failure { get; }
        public CaptionServiceException(CaptionFailure failure) : base("Caption service failed") => Failure = failure;
    }

    public sealed class CaptionSession : IDisposable
    {
        private readonly ICaptionGateway gateway;
        private readonly TranslationDirection direction;
        private CancellationTokenSource active;
        private int generation;
        private bool disposed;

        public CaptionSession(ICaptionGateway gateway, TranslationDirection direction = TranslationDirection.MandarinToEnglish)
        { this.gateway = gateway ?? throw new ArgumentNullException(nameof(gateway)); this.direction = direction; }
        private string SourceLanguage => direction == TranslationDirection.MandarinToEnglish ? "Mandarin" : "English";
        private string TargetLanguage => direction == TranslationDirection.MandarinToEnglish ? "English" : "Mandarin";
        public CaptionState State { get; private set; }
        public string Caption { get; private set; } = "";
        public string Transcript { get; private set; } = "";
        public string DraftTranscript { get; private set; } = "";
        public string DraftCaption { get; private set; } = "";
        public string TurnId { get; private set; } = "";
        public string OriginalTranscript { get; private set; } = "";
        public string PublishedOriginalTranscript { get; private set; } = "";
        public bool HasRecoverableDraft => !string.IsNullOrWhiteSpace(DraftTranscript);
        public bool CanRevise => !disposed && HasRecoverableDraft && (State == CaptionState.Reviewing || State == CaptionState.Error);
        public bool WasReviewed { get; private set; }
        public int CaptionRevision { get; private set; }
        public bool CaptionIsPrevious { get; private set; }
        public string Status { get; private set; } = "Ready";
        public double ProcessingSeconds { get; private set; }
        public double TranscriptionSeconds { get; private set; }
        public double TranslationSeconds { get; private set; }
        public event Action Changed;

        public bool BeginCapture()
        {
            if (disposed || State == CaptionState.Listening || State == CaptionState.Transcribing || State == CaptionState.Translating) return false;
            generation++;
            DraftTranscript = DraftCaption = OriginalTranscript = "";
            CaptionIsPrevious = Caption.Length > 0;
            SetState(CaptionState.Listening, "Listening to " + SourceLanguage + "…");
            return true;
        }

        public async Task SubmitAsync(byte[] audio, bool requireReview = false)
        {
            if (disposed || State != CaptionState.Listening) return;
            if (audio == null || audio.Length == 0) { RejectCapture("No audio. Hold the trigger while someone speaks."); return; }
            int turn = generation;
            var operation = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            active = operation;
            var clock = Stopwatch.StartNew();
            TranscriptionSeconds = TranslationSeconds = ProcessingSeconds = 0;
            try
            {
                SetState(CaptionState.Transcribing, "Recognizing " + SourceLanguage + "…");
                string transcript = (await gateway.TranscribeAsync(audio, operation.Token))?.Trim();
                operation.Token.ThrowIfCancellationRequested();
                if (!IsCurrent(turn)) return;
                TranscriptionSeconds = clock.Elapsed.TotalSeconds;
                if (string.IsNullOrWhiteSpace(transcript)) { SetState(CaptionState.Error, "No speech detected. Please try again."); return; }
                DraftTranscript = OriginalTranscript = transcript;
                SetState(CaptionState.Translating, "Translating to " + TargetLanguage + "…");
                string translation = (await gateway.TranslateAsync(transcript, operation.Token))?.Trim();
                operation.Token.ThrowIfCancellationRequested();
                if (!IsCurrent(turn)) return;
                if (string.IsNullOrWhiteSpace(translation)) { SetState(CaptionState.Error, "No translation returned. Please try again."); return; }
                ProcessingSeconds = clock.Elapsed.TotalSeconds;
                TranslationSeconds = ProcessingSeconds - TranscriptionSeconds;
                DraftTranscript = transcript;
                DraftCaption = translation;
                if (requireReview) SetState(CaptionState.Reviewing, "Check source and translation. B: confirm / X: edit / LEFT trigger: discard.");
                else Publish(false);
            }
            catch (OperationCanceledException)
            {
                if (IsCurrent(turn)) SetState(CaptionState.Error, "Request timed out. Check your connection and try again.");
            }
            catch (CaptionServiceException error)
            {
                if (IsCurrent(turn)) SetState(CaptionState.Error, FailureMessage(error.Failure));
            }
            catch (Exception)
            {
                // Never publish provider messages: they can contain recordings or credentials.
                if (IsCurrent(turn)) SetState(CaptionState.Error, "Request failed. Check gateway access and try again.");
            }
            finally
            {
                if (active == operation) active = null;
                operation.Dispose();
            }
        }

        public bool PauseForCorrection()
        {
            if (disposed || State != CaptionState.Translating || !HasRecoverableDraft) return false;
            // Invalidate first, even if the transport completes synchronously on cancellation.
            generation++;
            var previous = active;
            active = null;
            previous?.Cancel();
            DraftCaption = "";
            SetState(CaptionState.Error, "Source retained; B retries translation.");
            return true;
        }

        public bool UpdateDraftSource(string source)
        {
            if(!CanRevise || string.IsNullOrWhiteSpace(source) || source.Trim().Length>8000)return false;
            DraftTranscript=source.Trim();DraftCaption="";
            SetState(CaptionState.Error,"Source retained; B retries translation.");return true;
        }

        // Reuse recognized text, never microphone audio. Every retry/correction requires confirmation.
        public async Task RetryTranslationAsync(string correctedSource = null)
        {
            if (!CanRevise) return;
            string text = (correctedSource ?? DraftTranscript).Trim();
            if (text.Length == 0 || text.Length > 8000) return;
            DraftTranscript = text;
            DraftCaption = ""; // An old translation must never accompany a corrected source.
            int turn = ++generation;
            var operation = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            active = operation;
            var clock = Stopwatch.StartNew();
            try
            {
                SetState(CaptionState.Translating, "Translating to " + TargetLanguage + "…");
                string translated = (await gateway.TranslateAsync(text, operation.Token))?.Trim();
                operation.Token.ThrowIfCancellationRequested();
                if (!IsCurrent(turn)) return;
                if (string.IsNullOrWhiteSpace(translated))
                { SetState(CaptionState.Error, "No translation returned. Please try again."); return; }
                DraftCaption = translated;
                TranslationSeconds = clock.Elapsed.TotalSeconds;
                ProcessingSeconds = TranscriptionSeconds + TranslationSeconds;
                SetState(CaptionState.Reviewing, "Check source and translation. B: confirm / X: edit / LEFT trigger: discard.");
            }
            catch (OperationCanceledException)
            { if (IsCurrent(turn)) SetState(CaptionState.Error, "Request timed out. Check your connection and try again."); }
            catch (CaptionServiceException e)
            { if (IsCurrent(turn)) SetState(CaptionState.Error, FailureMessage(e.Failure)); }
            catch (Exception)
            { if (IsCurrent(turn)) SetState(CaptionState.Error, "Request failed. Check gateway access and try again."); }
            finally
            { if (active == operation) active = null; operation.Dispose(); }
        }

        // Network/lease interruption preserves text, but stops late results from publishing.
        public void Suspend()
        {
            if (!HasRecoverableDraft) { Cancel(); return; }
            generation++; active?.Cancel(); active = null;
            DraftCaption = "";
            SetState(CaptionState.Error, "Source retained. Reconnect, then retry translation.");
        }

        public bool AcceptDraft()
        {
            if (disposed || State != CaptionState.Reviewing || string.IsNullOrWhiteSpace(DraftCaption)) return false;
            Publish(true); return true;
        }

        private void Publish(bool reviewed)
        {
            Transcript = DraftTranscript; Caption = DraftCaption; PublishedOriginalTranscript = OriginalTranscript;
            DraftTranscript = DraftCaption = "";
            TurnId = Guid.NewGuid().ToString("N"); WasReviewed = reviewed;
            CaptionRevision++; CaptionIsPrevious = false;
            SetState(CaptionState.Ready, "Translation ready");
        }

        public void RejectCapture(string reason)
        {
            if (disposed) return;
            generation++;
            active?.Cancel();
            active = null;
            SetState(CaptionState.Error, reason);
        }

        public void Cancel()
        {
            DraftTranscript = DraftCaption = OriginalTranscript = "";
            generation++;
            active?.Cancel();
            active = null;
            SetState(CaptionState.Ready, "Ready");
        }

        private bool IsCurrent(int turn) => !disposed && turn == generation;
        private void SetState(CaptionState state, string status)
        {
            State = state; Status = status;
            Changed?.Invoke();
        }

        private static string FailureMessage(CaptionFailure failure)
        {
            switch (failure)
            {
                case CaptionFailure.Network: return "Cannot reach the gateway. Check campus Wi-Fi or the USB/VPN route.";
                case CaptionFailure.Access: return "Gateway access denied. Check the course key and model access.";
                case CaptionFailure.RateLimit: return "Gateway limit reached. Wait and check the course budget.";
                default: return "Gateway returned an invalid result. Please try again.";
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Cancel();
            Changed = null;
        }
    }
}
