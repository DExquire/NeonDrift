using UnityEngine;

namespace NeonDrift.Audio
{
    /// <summary>Synthesises every sound in the game: SFX one-shots, seamless loops and a synthwave music loop.</summary>
    public static class ProcAudio
    {
        public const int Rate = 22050;
        const float TwoPi = Mathf.PI * 2f;

        static System.Random _rng = new System.Random(7);
        static float Noise() { return (float)(_rng.NextDouble() * 2.0 - 1.0); }

        static AudioClip Make(string name, float[] data)
        {
            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static float[] Buffer(float seconds) { return new float[Mathf.CeilToInt(seconds * Rate)]; }

        /// <summary>Attack/decay envelope that starts and ends at zero (no clicks).</summary>
        static float Env(float t, float length, float attack)
        {
            if (t < attack) return t / attack;
            float k = 1f - (t - attack) / Mathf.Max(0.0001f, length - attack);
            return Mathf.Clamp01(k) * Mathf.Clamp01(k);
        }

        static void Normalize(float[] d, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < d.Length; i++) max = Mathf.Max(max, Mathf.Abs(d[i]));
            float g = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= g;
        }

        static float Saw(float phase) { return 2f * (phase - Mathf.Floor(phase + 0.5f)); }
        static float Square(float phase) { return phase - Mathf.Floor(phase) < 0.5f ? 1f : -1f; }
        static float Tri(float phase) { float p = phase - Mathf.Floor(phase); return p < 0.5f ? 4f * p - 1f : 3f - 4f * p; }

        public static AudioClip Click()
        {
            float len = 0.06f;
            float[] d = Buffer(len);
            float phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                phase += Mathf.Lerp(1500f, 700f, t / len) / Rate;
                d[i] = Mathf.Sin(phase * TwoPi) * Env(t, len, 0.003f);
            }
            Normalize(d, 0.6f);
            return Make("click", d);
        }

        public static AudioClip Blip(float freq, float len, string name)
        {
            float[] d = Buffer(len);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                d[i] = (Square(freq * t) * 0.35f + Mathf.Sin(TwoPi * freq * t)) * Env(t, len, 0.005f);
            }
            Normalize(d, 0.5f);
            return Make(name, d);
        }

        public static AudioClip Crash()
        {
            float len = 0.45f;
            float[] d = Buffer(len);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise() - lp) * 0.25f;
                phase += Mathf.Lerp(140f, 50f, t / len) / Rate;
                d[i] = (lp * 1.4f + Mathf.Sin(phase * TwoPi) * 0.9f) * Env(t, len, 0.002f);
            }
            Normalize(d, 0.85f);
            return Make("crash", d);
        }

        public static AudioClip Smash()
        {
            float len = 0.35f;
            float[] d = Buffer(len);
            float hp = 0f, prev = 0f;
            float[] partials = { 1130f, 1720f, 2390f, 3110f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float n = Noise();
                hp = 0.7f * (hp + n - prev);
                prev = n;
                float ring = 0f;
                for (int p = 0; p < partials.Length; p++) ring += Mathf.Sin(TwoPi * partials[p] * t) / (p + 1);
                d[i] = (hp * Env(t, 0.12f, 0.001f) + ring * 0.35f * Env(t, len, 0.002f));
            }
            Normalize(d, 0.6f);
            return Make("smash", d);
        }

        public static AudioClip Token()
        {
            float len = 0.32f;
            float[] d = Buffer(len);
            float[] notes = { 880f, 1108.7f, 1318.5f, 1760f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                int n = Mathf.Min(notes.Length - 1, (int)(t / 0.06f));
                float lt = t - n * 0.06f;
                d[i] = (Mathf.Sin(TwoPi * notes[n] * t) + Square(notes[n] * t) * 0.2f) * Env(lt, n == notes.Length - 1 ? len - n * 0.06f : 0.07f, 0.003f);
            }
            Normalize(d, 0.5f);
            return Make("token", d);
        }

        public static AudioClip Whoosh()
        {
            float len = 0.7f;
            float[] d = Buffer(len);
            float bp = 0f, lp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float cutoff = Mathf.Lerp(0.05f, 0.45f, Mathf.Sin(Mathf.PI * t / len));
                lp += (Noise() - lp) * cutoff;
                bp += (lp - bp) * 0.3f;
                d[i] = (lp - bp) * Env(t, len, 0.15f);
            }
            Normalize(d, 0.7f);
            return Make("whoosh", d);
        }

        public static AudioClip Explosion()
        {
            float len = 1.3f;
            float[] d = Buffer(len);
            float lp = 0f, phase = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise() - lp) * Mathf.Lerp(0.35f, 0.03f, t / len);
                phase += Mathf.Lerp(90f, 30f, t / len) / Rate;
                d[i] = (lp * 1.6f + Mathf.Sin(phase * TwoPi) * Env(t, 0.5f, 0.003f)) * Env(t, len, 0.004f);
            }
            Normalize(d, 0.9f);
            return Make("explosion", d);
        }

        /// <summary>Major arpeggio jingle (win) or a descending minor line (lose).</summary>
        public static AudioClip Jingle(bool win)
        {
            float[] notes = win ? new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f } : new[] { 392f, 349.2f, 311.1f, 233.1f };
            float step = win ? 0.11f : 0.2f;
            float len = step * notes.Length + (win ? 0.7f : 0.6f);
            float[] d = Buffer(len);
            for (int n = 0; n < notes.Length; n++)
            {
                int start = (int)(n * step * Rate);
                float noteLen = (n == notes.Length - 1) ? len - n * step : step * 2.2f;
                for (int i = start; i < d.Length && i < start + (int)(noteLen * Rate); i++)
                {
                    float lt = (i - start) / (float)Rate;
                    float t = i / (float)Rate;
                    float v = win ? Saw(notes[n] * t) * 0.3f + Mathf.Sin(TwoPi * notes[n] * t) : Saw(notes[n] * t) * 0.5f + Tri(notes[n] * 0.5f * t);
                    d[i] += v * Env(lt, noteLen, 0.008f);
                }
            }
            Normalize(d, 0.6f);
            return Make(win ? "win" : "lose", d);
        }

        public static AudioClip Alarm()
        {
            float len = 0.7f;
            float[] d = Buffer(len);
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = t < 0.35f ? 988f : 740f;
                float lt = t < 0.35f ? t : t - 0.35f;
                d[i] = (Square(f * t) * 0.4f + Mathf.Sin(TwoPi * f * t)) * Env(lt, 0.34f, 0.01f);
            }
            Normalize(d, 0.45f);
            return Make("alarm", d);
        }

        // ---------- loops: tonal parts complete whole cycles, so only noise is at the seam ----------

        public static AudioClip EngineLoop()
        {
            float len = 0.5f;
            float[] d = Buffer(len);
            float lp = 0f;
            // First pass warms the filter up so the loop seam matches; all partials complete whole cycles.
            for (int i = -d.Length; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                const float f = 60f;
                float v = Saw(f * t) * 0.6f + Square(f * 2f * t) * 0.2f + Mathf.Sin(TwoPi * f * 0.5f * t) * 0.5f;
                lp += (v - lp) * 0.18f;
                if (i >= 0) d[i] = lp + Noise() * 0.03f;
            }
            Normalize(d, 0.5f);
            return Make("engine", d);
        }

        public static AudioClip DriftLoop()
        {
            float len = 1f;
            float[] d = Buffer(len);
            float lp = 0f, bp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                lp += (Noise() - lp) * 0.5f;
                bp += (lp - bp) * 0.12f;
                float squeal = Mathf.Sin(TwoPi * (850f * t - 6f / (TwoPi * 7f) * Mathf.Cos(TwoPi * 7f * t)));
                d[i] = (lp - bp) * 0.6f + squeal * 0.25f;
            }
            Normalize(d, 0.5f);
            return Make("drift", d);
        }

        public static AudioClip SirenLoop()
        {
            float len = 2f;
            float[] d = Buffer(len);
            // Accumulate phase of a 1 Hz-modulated wail, then rescale so the loop ends on a whole cycle.
            float[] phase = new float[d.Length];
            float acc = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 800f + 220f * Mathf.Sin(TwoPi * t * 1f);
                acc += f / Rate;
                phase[i] = acc;
            }
            float scale = Mathf.Round(acc) / acc;
            for (int i = 0; i < d.Length; i++)
            {
                float p = phase[i] * scale;
                d[i] = Tri(p) * 0.7f + Square(p) * 0.15f;
            }
            Normalize(d, 0.4f);
            return Make("siren", d);
        }

        public static AudioClip RainLoop()
        {
            float len = 2f;
            float[] d = Buffer(len);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                lp += (Noise() - lp) * 0.4f;
                lp2 += (lp - lp2) * 0.05f;
                float drop = _rng.NextDouble() < 0.002 ? Noise() * 2f : 0f;
                d[i] = (lp - lp2) * 0.8f + drop;
            }
            Normalize(d, 0.35f);
            return Make("rain", d);
        }

        /// <summary>
        /// 4-bar synthwave loop (Am - F - C - G, 96 BPM): pulsing saw bass, detuned pad, 16th arpeggio,
        /// kick / gated snare / hats. Every voice decays inside its bar so the loop is seamless.
        /// </summary>
        public static AudioClip MusicLoop()
        {
            const float bpm = 96f;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            float len = bar * 4f;
            float[] d = Buffer(len);
            float[][] chords =
            {
                new[] { 110f, 130.81f, 164.81f },   // Am
                new[] { 87.31f, 110f, 130.81f },    // F
                new[] { 130.81f, 164.81f, 196f },   // C
                new[] { 98f, 123.47f, 146.83f },    // G
            };
            float bassLp = 0f, padLp = 0f;
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate;
                int barIndex = Mathf.Min(3, (int)(t / bar));
                float tb = t - barIndex * bar;
                float[] chord = chords[barIndex];

                // bass: 8th-note pulses on the root
                float eighth = beat * 0.5f;
                float te = tb % eighth;
                float bass = Saw(chord[0] * 0.5f * t) * Env(te, eighth, 0.004f);
                bassLp += (bass - bassLp) * 0.12f;

                // pad: detuned saws, swells within the bar
                float pad = 0f;
                for (int n = 0; n < 3; n++)
                {
                    pad += Saw(chord[n] * 2f * t * 1.003f) + Saw(chord[n] * 2f * t * 0.997f);
                }
                float padEnv = Mathf.Clamp01(tb / 0.4f) * Mathf.Clamp01((bar - tb) / 0.3f);
                padLp += (pad * padEnv - padLp) * 0.05f;

                // arpeggio: 16th notes across chord tones two octaves up
                float sixteenth = beat * 0.25f;
                int step = (int)(tb / sixteenth);
                float ts = tb - step * sixteenth;
                float arpF = chord[step % 3] * 4f * (step % 6 >= 3 ? 2f : 1f);
                float arp = Square(arpF * t) * 0.5f * Env(ts, sixteenth, 0.003f);

                // drums
                float tBeat = tb % beat;
                int beatInBar = (int)(tb / beat);
                float kickPhase = 45f * tBeat + (120f - 45f) * 0.03f * (1f - Mathf.Exp(-tBeat / 0.03f));
                float kick = (beatInBar % 2 == 0) ? Mathf.Sin(TwoPi * kickPhase) * Env(tBeat, 0.28f, 0.002f) : 0f;
                float snare = (beatInBar % 2 == 1) ? (Noise() * 0.7f + Mathf.Sin(TwoPi * 185f * tBeat) * 0.4f) * Env(tBeat, 0.32f, 0.002f) : 0f;
                float hat = Noise() * Env(tb % eighth, 0.045f, 0.001f) * 0.35f;

                float mix = bassLp * 0.55f + padLp * 0.07f + arp * 0.11f + kick * 0.8f + snare * 0.32f + hat * 0.25f;
                d[i] = (float)System.Math.Tanh(mix * 1.3f);
            }
            Normalize(d, 0.75f);
            return Make("music", d);
        }
    }
}
