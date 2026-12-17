using System;
namespace FP2.Captions
{
    // Onset requires sustained speech. Give learners time to pause between phrases.
    public sealed class SpeakGate
    {
        float voiced, quiet, floor, elapsed;
        public bool Heard { get; private set; }
        public void Reset() { voiced = quiet = floor = elapsed = 0; Heard = false; }

        public bool Observe(float rms, float dt, float silence = 1.55f)
        {
            // Only seed from modest levels so immediate clear speech remains detectable.
            if (elapsed < .24f && !Heard && rms < .012f)
                floor = elapsed == 0 ? rms : Math.Min(floor, rms);
            elapsed += dt;
            var threshold = Math.Max(.0032f, floor * 2.6f);
            if (rms >= threshold)
            {
                voiced += Math.Min(.08f, dt);
                quiet = 0;
                Heard |= voiced >= .18f;
            }
            else
            {
                if (!Heard) floor += (rms - floor) * .12f;
                voiced = Math.Max(0, voiced - dt * .6f);
                quiet += dt;
            }
            return Heard && quiet >= silence;
        }
    }
}
