using UnityEngine;

namespace MonsterBait
{
    /// <summary>
    /// Synthesized sounds and music loops, so the mod ships no audio files. All tunes are original.
    /// </summary>
    internal static class Sfx
    {
        const int Hz = 22050;
        static AudioClip ratchet, cymbal, disco, fanfare, breaks, pop, sproing;
        internal static AudioClip Ratchet => ratchet ??= Make("ratchet", 1.5f, Ratchet_);
        internal static AudioClip Cymbal => cymbal ??= Make("cymbal", .9f, Cymbal_);
        internal static AudioClip Disco => disco ??= Make("disco", 8f * 60f / 120f * 2f, Disco_);      // 4 bars at 120 BPM, 8 s
        internal static AudioClip Fanfare => fanfare ??= Make("fanfare", 6f, Fanfare_);
        internal static AudioClip Breaks => breaks ??= Make("breaks", 4f * 4f * 60f / 100f, Breaks_);  // 4 bars at 100 BPM, 9.6 s
        internal static AudioClip Pop => pop ??= Make("pop", .7f, Pop_);
        internal static AudioClip Sproing => sproing ??= Make("sproing", 1.1f, Sproing_);

        static System.Random rng = new System.Random(166);
        static float N() => (float)rng.NextDouble() * 2 - 1;
        static float S(float f, float t) => Mathf.Sin(2 * Mathf.PI * f * t);
        static float Saw(float f, float t) { float p = f * t; return 2 * (p - Mathf.Floor(p + .5f)); }
        static float Sq(float f, float t) => S(f, t) >= 0 ? 1 : -1;
        static float Note(int semitonesFromA4) => 440f * Mathf.Pow(2f, semitonesFromA4 / 12f);

        static AudioClip Make(string name, float seconds, System.Func<float, float, float> f)
        {
            rng = new System.Random(name.GetHashCode());
            var data = new float[(int)(Hz * seconds)];
            for (int i = 0; i < data.Length; i++) data[i] = Mathf.Clamp(f((float)i / Hz, seconds), -1, 1);
            // Tiny fades so loops and one-shots don't click.
            int fade = Mathf.Min(data.Length / 4, 64);
            for (int i = 0; i < fade; i++) { float k = (float)i / fade; data[i] *= k; data[data.Length - 1 - i] *= k; }
            var clip = AudioClip.Create("MonsterBait." + name, data.Length, 1, Hz, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------------------------------------------------------------- one-shots

        static float Ratchet_(float t, float d)
        {
            const float rate = 11f;
            float k = t % (1f / rate);
            float click = (N() * .6f + S(3100, t) * .4f) * Mathf.Exp(-k * 220) + S(900, t) * .3f * Mathf.Exp(-k * 120);
            return click * .55f;
        }

        static float cymLp, cymHp;
        static float Cymbal_(float t, float d)
        {
            if (t == 0) { cymLp = 0; cymHp = 0; }
            float n = N();
            cymHp = n - cymLp; cymLp = cymLp * .7f + n * .3f; // crude high-pass
            float metal = Sq(587, t) * .25f + Sq(845, t) * .2f + Sq(1253, t) * .15f + Sq(1871, t) * .12f;
            float env = Mathf.Exp(-t * 5.5f) * .75f + Mathf.Exp(-t * 40) * .5f;
            return (cymHp * .65f + metal * .3f) * env * .7f;
        }

        static float Pop_(float t, float d)
        {
            float thump = S(120 - 60 * t, t) * Mathf.Exp(-t * 14) * .9f;
            float crack = N() * Mathf.Exp(-t * 35) * .7f;
            float tink = (S(2600, t) + S(3900, t) * .6f) * Mathf.Exp(-t * 9) * .15f;
            return thump + crack + tink;
        }

        static float Sproing_(float t, float d)
        {
            float f = 330 * Mathf.Exp(-t * 1.2f) * (1 + .18f * Mathf.Sin(t * 2 * Mathf.PI * 14 * Mathf.Exp(-t * 1.5f)));
            float phase = 0;
            // integrate approximately: small steps are fine for a cartoon spring
            phase = f * t;
            return S(phase, 1) * .5f * Mathf.Exp(-t * 2.6f) + Saw(f * .5f, t) * .12f * Mathf.Exp(-t * 4f);
        }

        // ---------------------------------------------------------------- loops

        static float Kick(float k) => S(55 + 110 * Mathf.Exp(-k * 30), k) * Mathf.Exp(-k * 9) * .9f;
        static float Hat(float k, float len) => N() * Mathf.Exp(-k * len) * .22f;
        static float Snare(float k) => (N() * .55f + S(190, k) * .45f) * Mathf.Exp(-k * 16) * .6f;

        // 120 BPM disco: four-on-the-floor kick, open hats on the off-beats, octave bass, string stabs.
        static readonly int[] DiscoBass = { -21, -21, -16, -16, -19, -19, -14, -14 }; // C2.. per half bar (A4 = 0)
        static readonly int[][] DiscoChord =
        {
            new[] { -9, -5, -2 }, new[] { -4, 0, 3 }, new[] { -7, -3, 0 }, new[] { -2, 2, 5 },
        };
        static float Disco_(float t, float d)
        {
            const float beat = .5f;
            float b = t / beat;
            int beatIndex = (int)b;
            float k = t - beatIndex * beat;
            float s = Kick(k);
            float off = (b + .5f) % 1f * beat;
            s += Hat(off, 14) * 1.2f;
            s += Hat((t % (beat / 4)), 60) * .5f;
            if (beatIndex % 2 == 1) s += Snare(k) * .6f;
            int half = (int)(t / (beat * 2)) % DiscoBass.Length;
            float eighth = (t % (beat / 2)) / (beat / 2);
            int octave = ((int)(t / (beat / 2))) % 2 == 0 ? 0 : 12;
            float bf = Note(DiscoBass[half] + octave);
            s += (Saw(bf, t) * .35f + S(bf, t) * .35f) * (1 - eighth * .7f) * .55f;
            var chord = DiscoChord[(int)(t / (beat * 4)) % DiscoChord.Length];
            float stabEnv = Mathf.Exp(-off * 7f) * (off < beat * .45f ? 1 : 0);
            float stab = 0;
            foreach (var n in chord) stab += Saw(Note(n), t) + Saw(Note(n) * 1.005f, t);
            s += stab * .07f * stabEnv;
            return s * .7f;
        }

        // A short original brass call, then a rest, played on a toy trumpet (saw + vibrato + soft attack).
        static readonly (int note, float len)[] Tune =
        {
            (-2, .18f), (-2, .18f), (-2, .18f), (2, .55f), (0, .18f), (2, .18f), (5, .8f), (-99, .45f),
            (5, .18f), (3, .18f), (2, .18f), (0, .18f), (-2, .36f), (2, .36f), (-2, .9f), (-99, .75f),
        };
        static float Fanfare_(float t, float d)
        {
            float at = 0;
            foreach (var (note, len) in Tune)
            {
                if (t < at + len)
                {
                    if (note == -99) return 0;
                    float k = t - at;
                    float f = Note(note) * (1 + .006f * Mathf.Sin(2 * Mathf.PI * 5.5f * k) * Mathf.Clamp01(k * 4));
                    float env = Mathf.Clamp01(k * 30) * Mathf.Clamp01((len - k) * 25) * (1 - .25f * k / len);
                    float tone = Saw(f, t) * .5f + Saw(f * 2, t) * .2f + S(f, t) * .35f;
                    float buzz = N() * .04f * Mathf.Exp(-k * 20);
                    return (tone * .55f + buzz) * env;
                }
                at += len;
            }
            return 0;
        }

        // 100 BPM breakbeat with a record scratch every second bar.
        static readonly int[] BreakKick = { 1, 0, 0, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 0, 0 };
        static readonly int[] BreakSnare = { 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 1 };
        static float Breaks_(float t, float d)
        {
            const float sixteenth = 60f / 100f / 4f;
            int step = (int)(t / sixteenth);
            float k = t - step * sixteenth;
            int i = step % 16, bar = step / 16;
            float s = Hat(k, 45) * (i % 2 == 0 ? 1f : .6f);
            for (int back = 0; back < 4; back++)
            {
                int j = (i - back + 16) % 16;
                float kk = k + back * sixteenth;
                if (BreakKick[j] == 1) s += Kick(kk);
                if (BreakSnare[j] == 1) s += Snare(kk);
            }
            float bf = Note(bar % 2 == 0 ? -26 : -23);
            s += Sq(bf, t) * .12f * (i % 4 == 0 || i == 10 ? Mathf.Exp(-k * 6) : .0f);
            if (bar % 2 == 1 && i >= 12)
            {
                float sk = (i - 12) * sixteenth + k;
                float pitch = 600 + 900 * Mathf.Abs(Mathf.Sin(sk * 18f));
                s += (N() * .5f + Saw(pitch, t) * .5f) * .35f * Mathf.Abs(Mathf.Sin(sk * 18f));
            }
            return s * .65f;
        }
    }
}
