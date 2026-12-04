// Belohnungs-Labor · Synthetische Soundeffekte (wie im Video: weich, glockig, leise). Keine Audiodateien nötig.
using System.Collections.Generic;
using UnityEngine;

namespace BelohnungsLabor
{
    public class Synth : MonoBehaviour
    {
        const int SR = 44100;
        static Synth inst;
        public static float Master = 0.55f;
        public static bool Muted;
        readonly List<AudioSource> pool = new List<AudioSource>();
        int next;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static System.Random rng = new System.Random(7);

        public static void Ensure(GameObject host)
        {
            if (inst != null) return;
            inst = host.AddComponent<Synth>();
            for (int i = 0; i < 16; i++) { var s = host.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0f; inst.pool.Add(s); }
            var cam = Camera.main; if (cam == null || cam.GetComponent<AudioListener>() == null) host.AddComponent<AudioListener>();
            Build();
        }

        public static void Play(string name, float vol = 1f, float pitch = 1f, float pan = 0f)
        {
            if (inst == null || Muted) return; AudioClip c; if (!clips.TryGetValue(name, out c)) return;
            var s = inst.pool[inst.next]; inst.next = (inst.next + 1) % inst.pool.Count;
            s.Stop(); s.clip = c; s.volume = Mathf.Clamp01(vol * Master); s.pitch = pitch; s.panStereo = Mathf.Clamp(pan, -1f, 1f); s.Play();
        }

        // ---------- leiser Raumklang (Ambient-Bett, nahtlose Schleife) ----------
        AudioSource amb;
        public static void StartAmbient()
        {
            if (inst == null || inst.amb != null) return;
            int n = SR * 8; var b = new float[n]; float br = 0, lp = 0, ph = 0;
            for (int i = 0; i < n; i++) { br = Mathf.Clamp(br + Noise() * 0.02f, -1f, 1f); br *= 0.999f; lp += 0.02f * (br - lp); ph += 2 * Mathf.PI * 55f / SR; b[i] = lp * 2.2f + 0.05f * Mathf.Sin(ph) * (0.6f + 0.4f * Mathf.Sin(2 * Mathf.PI * i / n)); }
            int xf = SR; for (int i = 0; i < xf; i++) { float u = i / (float)xf; b[i] = b[i] * u + b[n - xf + i] * (1f - u); }
            var loop = new float[n - xf]; System.Array.Copy(b, loop, n - xf);
            float peak = 0.0001f; foreach (var v in loop) peak = Mathf.Max(peak, Mathf.Abs(v)); for (int i = 0; i < loop.Length; i++) loop[i] *= 0.8f / peak;
            var c = AudioClip.Create("ambient", loop.Length, 1, SR, false); c.SetData(loop, 0);
            inst.amb = inst.gameObject.AddComponent<AudioSource>(); inst.amb.clip = c; inst.amb.loop = true; inst.amb.volume = 0.10f * Master; inst.amb.playOnAwake = false; inst.amb.Play();
        }
        public static void SetAmbient(bool on) { if (inst != null && inst.amb != null) inst.amb.volume = on ? 0.10f * Master : 0f; }

        // ---------- Bau der Klänge ----------
        static void Build()
        {
            Add("pop", Pop(1f), 0.0f);
            Add("popHi", Pop(1.4f), 0.0f);
            Add("tick", Tick(), 0.0f);
            Add("whoosh", Whoosh(400, 4500, 0.45f), 0.15f);
            Add("whooshDown", Whoosh(4000, 350, 0.5f), 0.15f);
            Add("bwomp", Bwomp(), 0.1f);
            Add("thud", Thud(), 0.12f);
            Add("coin", Coin(), 0.2f);
            Add("chime", Chime(523.25f), 0.35f);
            Add("chimeHi", Chime(783.99f), 0.35f);
            Add("bell", Bell(1318.5f, 0.6f), 0.3f);
            Add("fanfare", Fanfare(), 0.35f);
            Add("sparkle", Sparkle(), 0.4f);
            Add("riser", Riser(1.0f), 0.2f);
            Add("beep", Beep(660f, 0.14f), 0.15f);
            Add("go", Beep(990f, 0.35f), 0.25f);
            Add("hit", Hit(), 0.12f);
            Add("perfect", Chime(1046.5f), 0.3f);
            Add("puff", Puff(), 0.05f);
            Add("hover", Pop(1.8f), 0f);
            Add("levelup", LevelUp(), 0.35f);
        }
        static void Add(string name, float[] data, float wet)
        {
            if (wet > 0) data = Verb(data, wet);
            float peak = 0.0001f; foreach (var v in data) peak = Mathf.Max(peak, Mathf.Abs(v));
            float g = 0.85f / peak; for (int i = 0; i < data.Length; i++) data[i] *= g;
            var c = AudioClip.Create(name, data.Length, 1, SR, false); c.SetData(data, 0); clips[name] = c;
        }
        static float[] Buf(float sec) { return new float[Mathf.CeilToInt(sec * SR)]; }
        static float Noise() { return (float)(rng.NextDouble() * 2.0 - 1.0); }
        static float Env(float t, float att, float dec) { return (1f - Mathf.Exp(-t / Mathf.Max(0.0001f, att))) * Mathf.Exp(-t / dec); }

        static float[] Pop(float p)
        {
            var b = Buf(0.18f); float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR; float f = Mathf.Lerp(620f * p, 180f * p, Mathf.Clamp01(t / 0.09f));
                ph += 2 * Mathf.PI * f / SR; b[i] = (Mathf.Sin(ph) + 0.25f * Mathf.Sin(ph * 2.01f)) * Env(t, 0.001f, 0.045f);
            }
            return b;
        }
        static float[] Tick()
        {
            var b = Buf(0.06f);
            for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; b[i] = Mathf.Sin(2 * Mathf.PI * 2600f * t) * Env(t, 0.0005f, 0.008f) + Noise() * 0.3f * Env(t, 0.0002f, 0.003f); }
            return b;
        }
        // Rauschen durch einen State-Variable-Filter mit wanderndem Bandpass
        static float[] Whoosh(float f0, float f1, float dur)
        {
            var b = Buf(dur); float low = 0, band = 0, q = 1.2f;
            for (int i = 0; i < b.Length; i++)
            {
                float u = i / (float)b.Length; float fc = f0 * Mathf.Pow(f1 / f0, u);
                float f = 2f * Mathf.Sin(Mathf.PI * Mathf.Min(fc, SR / 6f) / SR);
                float hp = Noise() - low - band / q; band += f * hp; low += f * band;
                b[i] = band * Mathf.Sin(Mathf.PI * u) * Mathf.Sin(Mathf.PI * u);
            }
            return b;
        }
        static float[] Bwomp()
        {
            var b = Buf(0.45f); float ph = 0, lp = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR, u = t / 0.45f; float f = Mathf.Lerp(200f, 95f, Mathf.Sqrt(u));
                ph += f / SR; float saw = 2f * (ph - Mathf.Floor(ph + 0.5f)) + 0.6f * Mathf.Sin(2 * Mathf.PI * ph);
                float a = Mathf.Lerp(0.25f, 0.06f, u); lp += a * (saw - lp); b[i] = lp * Env(t, 0.01f, 0.18f);
            }
            return b;
        }
        static float[] Thud()
        {
            var b = Buf(0.3f); float ph = 0;
            for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; float f = Mathf.Lerp(160f, 45f, Mathf.Clamp01(t / 0.2f)); ph += 2 * Mathf.PI * f / SR; b[i] = Mathf.Sin(ph) * Env(t, 0.002f, 0.09f) + Noise() * 0.15f * Env(t, 0.0005f, 0.006f); }
            return b;
        }
        static float Sq(float ph) { return Mathf.Sin(ph) + Mathf.Sin(3 * ph) / 3f + Mathf.Sin(5 * ph) / 5f; }
        static float[] Coin()
        {
            var b = Buf(0.45f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR; float f = t < 0.07f ? 987.77f : 1318.5f; float tt = t < 0.07f ? t : t - 0.07f;
                b[i] = Sq(2 * Mathf.PI * f * t) * 0.6f * (t < 0.07f ? Env(tt, 0.001f, 0.2f) : Env(tt, 0.001f, 0.12f));
            }
            return b;
        }
        static void BellInto(float[] b, float at, float freq, float dur, float gain)
        {
            float[] part = { 1f, 2.76f, 5.4f, 8.93f }, amp = { 1f, 0.45f, 0.22f, 0.1f }, dec = { 1f, 0.6f, 0.35f, 0.2f };
            int s0 = Mathf.RoundToInt(at * SR), n = Mathf.RoundToInt(dur * SR);
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)SR, v = 0;
                for (int k = 0; k < 4; k++) v += amp[k] * Mathf.Sin(2 * Mathf.PI * freq * part[k] * t) * Env(t, 0.002f, dur * 0.35f * dec[k]);
                b[s0 + i] += v * gain;
            }
        }
        static float[] Bell(float f, float dur) { var b = Buf(dur); BellInto(b, 0, f, dur, 1f); return b; }
        static float[] Chime(float baseF)
        {
            var b = Buf(1.0f); float[] r = { 1f, 1.25f, 1.5f, 2f };
            for (int i = 0; i < 4; i++) BellInto(b, i * 0.06f, baseF * r[i], 0.8f, 0.6f);
            return b;
        }
        static float[] Fanfare()
        {
            var b = Buf(1.8f); float[] f = { 392f, 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f };
            for (int i = 0; i < f.Length; i++) BellInto(b, i * 0.07f, f[i], 1.2f, 0.55f);
            BellInto(b, 0.5f, 523.25f, 1.3f, 0.35f); BellInto(b, 0.5f, 659.25f, 1.3f, 0.3f); BellInto(b, 0.5f, 783.99f, 1.3f, 0.3f);
            return b;
        }
        static float[] LevelUp()
        {
            var b = Buf(1.1f); float[] f = { 523.25f, 659.25f, 783.99f, 1046.5f };
            for (int i = 0; i < f.Length; i++) BellInto(b, i * 0.05f, f[i], 0.8f, 0.6f);
            return b;
        }
        static float[] Sparkle()
        {
            var b = Buf(1.6f);
            for (int i = 0; i < 16; i++) BellInto(b, (float)rng.NextDouble() * 1.0f, 1800f + (float)rng.NextDouble() * 2400f, 0.5f, 0.25f);
            return b;
        }
        static float[] Riser(float dur)
        {
            var b = Buf(dur); float ph = 0, low = 0, band = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float u = i / (float)b.Length, t = i / (float)SR; float f = Mathf.Lerp(220f, 880f, u * u);
                ph += 2 * Mathf.PI * f / SR; float fc = Mathf.Lerp(500f, 5000f, u);
                float ff = 2f * Mathf.Sin(Mathf.PI * fc / SR); float hp = Noise() - low - band; band += ff * hp; low += ff * band;
                float trem = 0.75f + 0.25f * Mathf.Sin(2 * Mathf.PI * Mathf.Lerp(6f, 22f, u) * t);
                b[i] = (0.35f * Mathf.Sin(ph) + 0.5f * band) * u * u * trem;
            }
            return b;
        }
        static float[] Beep(float f, float dur)
        {
            var b = Buf(dur + 0.05f);
            for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; float tri = Mathf.PingPong(t * f * 2f, 1f) * 2f - 1f; b[i] = (0.7f * Mathf.Sin(2 * Mathf.PI * f * t) + 0.3f * tri) * Env(t, 0.004f, dur * 0.6f); }
            return b;
        }
        static float[] Hit()
        {
            var b = Buf(0.25f); float ph = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)SR; float f = Mathf.Lerp(900f, 300f, Mathf.Clamp01(t / 0.06f)); ph += 2 * Mathf.PI * f / SR;
                b[i] = Mathf.Sin(ph) * Env(t, 0.0008f, 0.05f) + Noise() * 0.35f * Env(t, 0.0003f, 0.012f) + 0.4f * Mathf.Sin(2 * Mathf.PI * 2093f * t) * Env(t, 0.001f, 0.08f);
            }
            return b;
        }
        static float[] Puff()
        {
            var b = Buf(0.2f); float lp = 0;
            for (int i = 0; i < b.Length; i++) { float t = i / (float)SR; lp += 0.08f * (Noise() - lp); b[i] = lp * 3f * Env(t, 0.003f, 0.05f); }
            return b;
        }
        // einfacher Schroeder-Hall
        static float[] Verb(float[] x, float wet)
        {
            int tail = Mathf.RoundToInt(0.7f * SR); var y = new float[x.Length + tail];
            int[] cd = { 1557, 1617, 1491, 1422 }; float fb = 0.78f;
            var combs = new float[4][]; var idx = new int[4];
            for (int k = 0; k < 4; k++) combs[k] = new float[cd[k]];
            int[] ad = { 225, 556 }; var aps = new float[2][]; var aidx = new int[2]; for (int k = 0; k < 2; k++) aps[k] = new float[ad[k]];
            for (int i = 0; i < y.Length; i++)
            {
                float inp = i < x.Length ? x[i] : 0f, s = 0;
                for (int k = 0; k < 4; k++) { float o = combs[k][idx[k]]; combs[k][idx[k]] = inp + o * fb; idx[k] = (idx[k] + 1) % cd[k]; s += o; }
                s *= 0.25f;
                for (int k = 0; k < 2; k++) { float bo = aps[k][aidx[k]]; float v = -0.5f * s + bo; aps[k][aidx[k]] = s + 0.5f * bo; aidx[k] = (aidx[k] + 1) % ad[k]; s = v; }
                y[i] = inp + wet * s;
            }
            return y;
        }
    }
}
