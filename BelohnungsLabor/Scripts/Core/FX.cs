// Belohnungs-Labor · Effekte: Partikel (gepoolt), Konfetti, Schockwellen, schwebende Zahlen, Stempel, Blitz, Bildschirmwackeln, Hit-Stop.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BelohnungsLabor
{
    public class FX : MonoBehaviour
    {
        public static FX I;
        RectTransform layer, shakeRoot; Image flash;
        float shakeAmp, shakeDur, shakeT; float hitStop;
        /// Gameplay-Zeit (steht während Hit-Stop)
        public static float Dt { get { return I != null && I.hitStop > 0 ? 0f : Time.deltaTime; } }

        class P { public Image img; public RectTransform rt; public Vector2 pos, vel; public float life, max, s0, s1, rot, spin, grav, drag; public Color c; public bool alive; }
        readonly List<P> pool = new List<P>();

        public static FX Create(Transform fxLayer, RectTransform shake, Transform top)
        {
            var go = new GameObject("FX", typeof(RectTransform)); var rt = (RectTransform)go.transform; rt.SetParent(fxLayer, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var fx = go.AddComponent<FX>(); fx.layer = rt; fx.shakeRoot = shake; I = fx;
            fx.flash = UIKit.Img(top, null, Vector2.zero, Vector2.zero, new Color(1, 1, 1, 0), "flash");
            var f = fx.flash.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero;
            for (int i = 0; i < 260; i++) fx.pool.Add(fx.NewP());
            return fx;
        }
        P NewP()
        {
            var im = UIKit.Img(layer, KZArt.Circle(), new Vector2(10, 10), Vector2.zero, Color.white, "p");
            im.gameObject.SetActive(false); return new P { img = im, rt = im.rectTransform };
        }
        P Get()
        {
            foreach (var p in pool) if (!p.alive) return p;
            var n = NewP(); pool.Add(n); return n;
        }
        void Spawn(Vector2 pos, Vector2 vel, float life, float s0, float s1, Color c, Sprite sp, float grav = 0, float drag = 2f, float spin = 0, Vector2? rectSize = null)
        {
            var p = Get(); p.alive = true; p.pos = pos; p.vel = vel; p.life = 0; p.max = life; p.s0 = s0; p.s1 = s1; p.c = c; p.grav = grav; p.drag = drag;
            p.rot = Random.value * 360f; p.spin = spin; p.img.sprite = sp; p.img.color = c;
            p.rt.sizeDelta = rectSize ?? new Vector2(1, 1); p.rt.localScale = Vector3.one * s0; p.rt.anchoredPosition = pos; p.rt.localEulerAngles = new Vector3(0, 0, p.rot);
            p.img.gameObject.SetActive(true); p.rt.SetAsLastSibling();
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (hitStop > 0) hitStop -= dt;
            // Bildschirmwackeln (Perlin, klingt ab)
            if (shakeT < shakeDur) { shakeT += dt; float k = 1f - shakeT / shakeDur; k *= k; float tt = Time.unscaledTime * 28f; shakeRoot.anchoredPosition = new Vector2(Mathf.PerlinNoise(tt, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, tt) - 0.5f) * 2f * shakeAmp * k; shakeRoot.localEulerAngles = new Vector3(0, 0, (Mathf.PerlinNoise(tt, 5f) - 0.5f) * shakeAmp * 0.05f * k); }
            else if (shakeRoot.anchoredPosition != Vector2.zero) { shakeRoot.anchoredPosition = Vector2.zero; shakeRoot.localEulerAngles = Vector3.zero; }
            foreach (var p in pool)
            {
                if (!p.alive) continue;
                p.life += dt; float u = p.life / p.max;
                if (u >= 1f) { p.alive = false; p.img.gameObject.SetActive(false); continue; }
                p.vel *= Mathf.Exp(-p.drag * dt); p.vel.y -= p.grav * dt; p.pos += p.vel * dt; p.rot += p.spin * dt;
                p.rt.anchoredPosition = p.pos; p.rt.localEulerAngles = new Vector3(0, 0, p.rot);
                p.rt.localScale = Vector3.one * Mathf.Lerp(p.s0, p.s1, Ease.OutQuad(u));
                var c = p.c; c.a = p.c.a * (u < 0.7f ? 1f : 1f - (u - 0.7f) / 0.3f); p.img.color = c;
            }
        }

        // ---------- öffentliche Effekte ----------
        public static void Burst(Vector2 pos, Color[] cols, int n = 16, float speed = 520f, float size = 22f, float life = 0.6f)
        {
            if (I == null) return;
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * Mathf.PI * 2, sp = speed * (0.45f + Random.value * 0.75f);
                var c = cols[i % cols.Length];
                I.Spawn(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp, life * (0.7f + Random.value * 0.5f), size * (0.6f + Random.value * 0.7f), 0f, c, KZArt.Circle(), 300f, 3.2f, 0, new Vector2(1, 1));
            }
            // ein paar weiche Leucht-Funken obendrauf
            for (int i = 0; i < n / 3; i++)
            {
                float a = Random.value * Mathf.PI * 2, sp = speed * 0.5f * Random.value;
                I.Spawn(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * sp, life * 1.2f, size * 3.5f, 0f, new Color(cols[0].r, cols[0].g, cols[0].b, 0.5f), KZArt.Glow(), 0f, 2.5f);
            }
        }
        public static void Puff(Vector2 pos, Color c, int n = 7)
        {
            if (I == null) return;
            for (int i = 0; i < n; i++) { float a = Random.value * Mathf.PI * 2; I.Spawn(pos, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (80f + Random.value * 120f), 0.45f, 26f + Random.value * 14f, 0f, c, KZArt.Circle(), -40f, 3f); }
        }
        public static void Confetti(int n = 60, Vector2? origin = null)
        {
            if (I == null) return;
            Color[] cols = { KZArt.Cyan, KZArt.Pink, KZArt.Yellow, KZArt.Green, KZArt.Violet, KZArt.Orange };
            for (int i = 0; i < n; i++)
            {
                Vector2 pos; Vector2 vel;
                if (origin.HasValue) { pos = origin.Value; float a = Mathf.Lerp(0.25f, 0.75f, Random.value) * Mathf.PI; vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (700f + Random.value * 700f); }
                else { pos = new Vector2(Random.Range(-960f, 960f), 600f + Random.value * 200f); vel = new Vector2(Random.Range(-120f, 120f), -Random.Range(80f, 260f)); }
                I.Spawn(pos, vel, 1.6f + Random.value * 0.8f, 1f, 0.6f, cols[i % cols.Length], null, origin.HasValue ? 900f : 220f, 1.2f, Random.Range(-540f, 540f), new Vector2(14f, 26f));
            }
        }
        public static void Shock(Vector2 pos, Color c, float r0 = 40f, float r1 = 220f, float dur = 0.45f, Transform parent = null)
        {
            if (I == null) return;
            var im = UIKit.Img(parent ?? I.layer, KZArt.Ring(0.08f), new Vector2(r0 * 2, r0 * 2), pos, c, "shock");
            Tween.To(im, dur, u => { if (!im) return; float e = Ease.OutCubic(u); im.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(r0, r1, e) * 2; UIKit.Fill(im, c.a * (1f - u)); }, 0f, () => { if (im) Destroy(im.gameObject); });
        }
        public static void FloatText(Vector2 pos, string s, Color c, float size = 44f, float rise = 90f, Font font = null)
        {
            if (I == null) return;
            var t = UIKit.Txt(I.layer, s, size, pos, c, font ?? UIKit.Inter); UIKit.Stroke(t, KZArt.Deep, 4f);
            var rt = t.rectTransform; rt.localScale = Vector3.zero;
            Tween.To(t, 0.75f, u =>
            {
                if (!t) return;
                rt.anchoredPosition = pos + new Vector2(0, rise * Ease.OutCubic(u));
                rt.localScale = Vector3.one * (u < 0.25f ? Ease.Pop(u / 0.25f, 2.6f) : 1f);
                UIKit.Fill(t, u < 0.6f ? 1f : 1f - (u - 0.6f) / 0.4f);
            }, 0f, () => { if (t) Destroy(t.gameObject); });
        }
        /// Stempel in Bungee mit dickem Rand (wie im Video), poppt rein und blendet aus
        public static Text Stamp(Transform parent, string s, Vector2 pos, Color c, float size = 96f, float rot = -3f, float hold = 0.9f)
        {
            var t = UIKit.Txt(parent ?? I.layer, s, size, pos, c, UIKit.Bungee); UIKit.Stroke(t, KZArt.Hex("#120f4a"), 8f);
            var rt = t.rectTransform; rt.localEulerAngles = new Vector3(0, 0, rot); rt.localScale = Vector3.one * 2.2f; UIKit.Fill(t, 0);
            Tween.To(t, 0.22f, u => { if (!t) return; rt.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1f, Ease.OutBack(u, 2f)); UIKit.Fill(t, Mathf.Clamp01(u * 3f)); });
            if (hold > 0) Tween.To(t, 0.25f, u => { if (!t) return; UIKit.Fill(t, 1f - u); rt.localScale = Vector3.one * (1f + 0.15f * u); }, 0.22f + hold, () => { if (t) Destroy(t.gameObject); });
            return t;
        }
        public static void Flash(Color c, float alpha = 0.5f, float dur = 0.15f)
        {
            if (I == null) return; var f = I.flash;
            Tween.To(f, dur, u => { if (f) f.color = new Color(c.r, c.g, c.b, alpha * (1f - Ease.OutCubic(u))); });
        }
        public static void Shake(float amp, float dur = 0.3f)
        {
            if (I == null) return;
            if (I.shakeT < I.shakeDur) amp = Mathf.Max(amp, I.shakeAmp * (1f - I.shakeT / I.shakeDur));
            I.shakeAmp = amp; I.shakeDur = dur; I.shakeT = 0;
        }
        public static void HitStop(float sec) { if (I != null) I.hitStop = Mathf.Max(I.hitStop, sec); }
    }
}
