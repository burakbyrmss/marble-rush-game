using System;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Synthesizes the game's sound effects as raw samples at startup (requirements §12b). Generating them in
    /// code means the game ships no third-party audio and has nothing to license. Mono, 44.1 kHz, range [-1, 1].
    /// </summary>
    public static class SfxSynth
    {
        public const int SampleRate = 44100;

        /// <summary>Countdown tick.</summary>
        public static float[] Beep() => Tone(new[] { 880f }, 0.12f, decayPerSecond: 18f, amplitude: 0.5f);

        /// <summary>Gate opening: a bright high tone over a short noise swoosh.</summary>
        public static float[] Go()
        {
            float[] tone = Tone(new[] { 1320f, 1980f }, 0.45f, decayPerSecond: 6f, amplitude: 0.4f);
            float[] swoosh = Noise(0.35f, decayPerSecond: 9f, amplitude: 0.25f, seed: 7);
            return Mix(tone, swoosh);
        }

        /// <summary>A marble crossing the Finish Line: a small bell.</summary>
        public static float[] Chime() => Tone(new[] { 1046.5f, 1568f, 2093f }, 0.6f, decayPerSecond: 7f, amplitude: 0.3f);

        /// <summary>Marble click (glass on glass): very short, two high partials.</summary>
        public static float[] Click() => Tone(new[] { 2400f, 3900f }, 0.04f, decayPerSecond: 120f, amplitude: 0.5f);

        /// <summary>Podium fanfare: a rising C major arpeggio ending on a held chord.</summary>
        public static float[] Fanfare()
        {
            float[] c5 = Tone(new[] { 523.25f, 1046.5f }, 0.14f, 4f, 0.35f);
            float[] e5 = Tone(new[] { 659.25f, 1318.5f }, 0.14f, 4f, 0.35f);
            float[] g5 = Tone(new[] { 783.99f, 1568f }, 0.14f, 4f, 0.35f);
            float[] chord = Tone(new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.9f, 3f, 0.25f);
            return Concat(c5, e5, g5, chord);
        }

        /// <summary>Small gift: two quick high notes.</summary>
        public static float[] GiftSmall() => Concat(
            Tone(new[] { 1568f, 3136f }, 0.09f, 10f, 0.25f),
            Tone(new[] { 2093f, 4186f }, 0.35f, 9f, 0.25f));

        /// <summary>Medium gift: a bright rising arpeggio.</summary>
        public static float[] GiftMedium() => Concat(
            Tone(new[] { 1046.5f, 2093f }, 0.08f, 6f, 0.3f),
            Tone(new[] { 1318.5f, 2637f }, 0.08f, 6f, 0.3f),
            Tone(new[] { 1568f, 3136f }, 0.08f, 6f, 0.3f),
            Tone(new[] { 2093f, 4186f }, 0.5f, 6f, 0.3f));

        /// <summary>Large gift: a fanfare-like run into a held, shimmering chord.</summary>
        public static float[] GiftLarge()
        {
            float[] run = Concat(
                Tone(new[] { 523.25f, 1046.5f }, 0.1f, 4f, 0.35f),
                Tone(new[] { 659.25f, 1318.5f }, 0.1f, 4f, 0.35f),
                Tone(new[] { 783.99f, 1568f }, 0.1f, 4f, 0.35f),
                Tone(new[] { 1046.5f, 2093f }, 0.1f, 4f, 0.35f));
            float[] chord = Tone(new[] { 523.25f, 783.99f, 1046.5f, 1318.5f, 2093f }, 1.4f, 2.2f, 0.32f);
            float[] shimmer = Tone(new[] { 3136f, 4186f, 5274f }, 1.2f, 3.5f, 0.08f);
            return Concat(run, Mix(chord, shimmer));
        }

        /// <summary>Sum of sine partials with a 5 ms attack and an exponential decay.</summary>
        public static float[] Tone(float[] frequencies, float seconds, float decayPerSecond, float amplitude)
        {
            var samples = new float[Math.Max(1, (int)(seconds * SampleRate))];
            float perPartial = amplitude / frequencies.Length;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / SampleRate;
                float envelope = Math.Min(1f, t / 0.005f) * (float)Math.Exp(-decayPerSecond * t);
                float value = 0f;
                foreach (float frequency in frequencies)
                    value += (float)Math.Sin(2.0 * Math.PI * frequency * t);
                samples[i] = value * perPartial * envelope;
            }
            FadeOut(samples);
            return samples;
        }

        static float[] Noise(float seconds, float decayPerSecond, float amplitude, int seed)
        {
            var random = new Random(seed);
            var samples = new float[(int)(seconds * SampleRate)];
            float smoothed = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / SampleRate;
                smoothed += 0.2f * ((float)(random.NextDouble() * 2.0 - 1.0) - smoothed); // Simple low-pass.
                samples[i] = smoothed * amplitude * (float)Math.Exp(-decayPerSecond * t);
            }
            FadeOut(samples);
            return samples;
        }

        static float[] Mix(float[] a, float[] b)
        {
            var mixed = new float[Math.Max(a.Length, b.Length)];
            for (int i = 0; i < mixed.Length; i++)
                mixed[i] = Clamp((i < a.Length ? a[i] : 0f) + (i < b.Length ? b[i] : 0f));
            return mixed;
        }

        static float[] Concat(params float[][] parts)
        {
            int length = 0;
            foreach (float[] part in parts) length += part.Length;
            var joined = new float[length];
            int offset = 0;
            foreach (float[] part in parts)
            {
                Array.Copy(part, 0, joined, offset, part.Length);
                offset += part.Length;
            }
            return joined;
        }

        /// <summary>Last 3 ms ramp to zero so a clip never ends with an audible click.</summary>
        static void FadeOut(float[] samples)
        {
            int fade = Math.Min(samples.Length, SampleRate * 3 / 1000);
            for (int i = 0; i < fade; i++)
                samples[samples.Length - 1 - i] *= (float)i / fade;
        }

        static float Clamp(float value) => value < -1f ? -1f : value > 1f ? 1f : value;
    }
}
