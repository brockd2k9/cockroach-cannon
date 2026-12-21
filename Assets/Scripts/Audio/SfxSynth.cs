using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Procedurally synthesised placeholder sound effects (no audio files needed).
    /// Deliberately exaggerated and cartoony. Swap for real clips via AudioManager.SetClip.
    /// </summary>
    public static class SfxSynth
    {
        const int Rate = 44100;

        static AudioClip Make(string name, float seconds, System.Func<float, float, float> sample)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(seconds * Rate));
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                data[i] = Mathf.Clamp(sample(t, t / seconds), -1f, 1f);
            }
            AudioClip clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float Env(float k, float attack, float decayPow)
        {
            if (k < attack) return k / attack;
            return Mathf.Pow(1f - (k - attack) / (1f - attack), decayPow);
        }

        // Cheap deterministic noise
        static uint seed = 12345;
        static float Noise()
        {
            seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5;
            return (seed & 0xFFFFFF) / (float)0x7FFFFF - 1f;
        }

        public static AudioClip Cannon()
        {
            float lp = 0f, phase = 0f;
            return Make("sfx_cannon", 0.75f, (t, k) =>
            {
                lp += (Noise() - lp) * 0.08f;
                float freq = Mathf.Lerp(110f, 35f, Mathf.Sqrt(k));
                phase += freq / Rate;
                float body = Mathf.Sin(phase * Mathf.PI * 2f) * 0.9f;
                return (body + lp * 2.2f) * Env(k, 0.01f, 2.5f);
            });
        }

        public static AudioClip Explosion()
        {
            float lp = 0f, lp2 = 0f, phase = 0f;
            return Make("sfx_explosion", 1.3f, (t, k) =>
            {
                float n = Noise();
                lp += (n - lp) * Mathf.Lerp(0.35f, 0.03f, k);
                lp2 += (lp - lp2) * 0.2f;
                phase += Mathf.Lerp(70f, 25f, k) / Rate;
                float rumble = Mathf.Sin(phase * Mathf.PI * 2f) * 0.6f;
                float crackle = (Noise() > 0.985f ? Noise() : 0f) * (1f - k);
                return (lp2 * 2.6f + rumble + crackle) * Env(k, 0.005f, 1.8f);
            });
        }

        public static AudioClip Boing()
        {
            float phase = 0f;
            return Make("sfx_boing", 0.6f, (t, k) =>
            {
                float freq = 180f + 380f * k + Mathf.Sin(t * 2f * Mathf.PI * 18f) * 60f * (1f - k);
                phase += freq / Rate;
                float s = Mathf.Sin(phase * Mathf.PI * 2f);
                s = s * 0.7f + Mathf.Sign(s) * 0.15f; // a bit of twang
                return s * Env(k, 0.02f, 1.5f) * 0.7f;
            });
        }

        public static AudioClip Punch()
        {
            float lp = 0f, phase = 0f;
            return Make("sfx_punch", 0.22f, (t, k) =>
            {
                lp += (Noise() - lp) * 0.3f;
                phase += Mathf.Lerp(220f, 60f, k) / Rate;
                return (Mathf.Sin(phase * Mathf.PI * 2f) * 0.8f + lp * 1.5f) * Env(k, 0.005f, 3f);
            });
        }

        public static AudioClip Thud()
        {
            float lp = 0f, phase = 0f;
            return Make("sfx_thud", 0.16f, (t, k) =>
            {
                lp += (Noise() - lp) * 0.12f;
                phase += Mathf.Lerp(140f, 50f, k) / Rate;
                return (Mathf.Sin(phase * Mathf.PI * 2f) * 0.9f + lp * 1.2f) * Env(k, 0.01f, 2.5f);
            });
        }

        public static AudioClip Splat()
        {
            float lp = 0f, phase = 0f;
            return Make("sfx_splat", 0.7f, (t, k) =>
            {
                lp += (Noise() - lp) * Mathf.Lerp(0.6f, 0.05f, k);
                float squeakK = Mathf.Clamp01((k - 0.15f) / 0.85f);
                phase += Mathf.Lerp(1400f, 300f, squeakK) / Rate;
                float squeak = k > 0.15f ? Mathf.Sin(phase * Mathf.PI * 2f) * 0.35f * (1f - squeakK) : 0f;
                return (lp * 2f * Env(k, 0.005f, 4f)) + squeak;
            });
        }

        public static AudioClip Click()
        {
            float phase = 0f;
            return Make("sfx_click", 0.06f, (t, k) =>
            {
                phase += Mathf.Lerp(1400f, 900f, k) / Rate;
                return Mathf.Sin(phase * Mathf.PI * 2f) * Env(k, 0.02f, 2f) * 0.6f;
            });
        }

        public static AudioClip Whee()
        {
            float phase = 0f;
            return Make("sfx_whee", 0.9f, (t, k) =>
            {
                float freq = Mathf.Lerp(900f, 1500f, Mathf.Sin(k * Mathf.PI)) + Mathf.Sin(t * 40f) * 40f;
                phase += freq / Rate;
                float saw = (phase % 1f) * 2f - 1f;
                float sq = Mathf.Sin(phase * Mathf.PI * 2f);
                return (saw * 0.25f + sq * 0.25f) * Env(k, 0.05f, 1.2f);
            });
        }

        public static AudioClip Whoosh()
        {
            float lp = 0f;
            return Make("sfx_whoosh", 0.6f, (t, k) =>
            {
                float cutoff = Mathf.Lerp(0.02f, 0.25f, Mathf.Sin(k * Mathf.PI));
                lp += (Noise() - lp) * cutoff;
                return lp * 2.2f * Mathf.Sin(k * Mathf.PI);
            });
        }

        static AudioClip Arpeggio(string name, float[] notes, float noteLen)
        {
            float phase = 0f;
            float total = notes.Length * noteLen + 0.25f;
            return Make(name, total, (t, k) =>
            {
                int idx = Mathf.Min(notes.Length - 1, (int)(t / noteLen));
                float local = (t - idx * noteLen) / noteLen;
                if (idx == notes.Length - 1) local = (t - idx * noteLen) / (noteLen + 0.25f);
                phase += notes[idx] / Rate;
                float sq = (phase % 1f) < 0.5f ? 1f : -1f;
                float env = Mathf.Clamp01(1f - local) * Mathf.Clamp01(local * 40f);
                return sq * 0.22f * env;
            });
        }

        public static AudioClip Results() => Arpeggio("sfx_results", new[] { 523.25f, 392f, 329.63f, 261.63f }, 0.12f);
        public static AudioClip NewRecord() => Arpeggio("sfx_record", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.11f);
    }
}
