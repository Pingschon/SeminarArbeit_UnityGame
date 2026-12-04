// Belohnungs-Labor · Prozedurale Grafik im Stil des Videos (glänzende Kugeln, Lichtstriche, Leuchten).
// Alles wird zur Laufzeit erzeugt – keine Bilddateien nötig.
using System.Collections.Generic;
using UnityEngine;

namespace BelohnungsLabor
{
    public static class KZArt
    {
        // ---------- Farben (wie im Video) ----------
        public static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString(h, out c); return c; }
        public static readonly Color Night0 = Hex("#080a33"), Night1 = Hex("#251772"), Deep = Hex("#0b0d3a"), PanelBg = new Color(0.043f, 0.051f, 0.227f, 0.9f);
        public static readonly Color Cyan = Hex("#3de3ff"), Violet = Hex("#a07bff"), Orange = Hex("#ffb04f"), Pink = Hex("#ff3f8a"), Yellow = Hex("#ffd23f"),
            Green = Hex("#3ddc97"), Red = Hex("#ff4f6a"), White = Color.white, Ink = Hex("#1a1440"), Soft = Hex("#e8ecff"), Muted = Hex("#aab4ff");

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static float SS(float e0, float e1, float x) { float t = Mathf.Clamp01((x - e0) / (e1 - e0)); return t * t * (3f - 2f * t); }
        static Texture2D NewTex(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; t.hideFlags = HideFlags.DontSave;
            return t;
        }
        static Sprite Make(string key, Texture2D tex, Vector4 border)
        {
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
            s.name = key; cache[key] = s; return s;
        }
        // "over" Alpha-Mischung
        static Color Over(Color dst, Color src, float a)
        {
            a = Mathf.Clamp01(a * src.a); float outA = a + dst.a * (1 - a);
            if (outA <= 0.0001f) return new Color(0, 0, 0, 0);
            Color c = (src * a + dst * dst.a * (1 - a)) / outA; c.a = outA; return c;
        }
        // Winkel im "Bildschirm"-System (y nach unten), 0..2π
        static float Ang(float x, float yDown) { float a = Mathf.Atan2(yDown, x); return a < 0 ? a + Mathf.PI * 2 : a; }
        static float ArcMask(float r, float ang, float rad, float w, float a0, float a1, float px)
        {
            if (ang < a0 || ang > a1) return 0f;
            return 1f - SS(w * 0.5f - px, w * 0.5f + px, Mathf.Abs(r - rad));
        }

        // ---------- Glänzende Kugel: Verlauf + innerer Schatten + Randlicht + weiße Lichtstriche ----------
        public static Sprite Orb(Color c0, Color c1, int size = 256, bool dashes = true)
        {
            string key = "orb" + ColorUtility.ToHtmlStringRGBA(c0) + ColorUtility.ToHtmlStringRGBA(c1) + size + dashes;
            Sprite s; if (cache.TryGetValue(key, out s)) return s;
            var tex = NewTex(size, size); var px = new Color[size * size]; float aa = 2f / size;
            float pi = Mathf.PI;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float nx = (x + 0.5f) / size * 2 - 1, ny = (y + 0.5f) / size * 2 - 1, sy = -ny; // sy: y nach unten
                    float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = 1f - SS(1f - aa * 1.5f, 1f, r);
                    if (edge <= 0) { px[y * size + x] = new Color(0, 0, 0, 0); continue; }
                    float g = Mathf.Clamp01(((nx + sy) * 0.5f + 1f) * 0.5f);
                    Color c = Color.Lerp(c0, c1, g); c.a = 1;
                    // innerer Schatten (versetzte Ellipse unten rechts)
                    float ex = (nx - 0.25f) / 0.95f, ey = (sy - 0.3f) / 0.85f; float er = Mathf.Sqrt(ex * ex + ey * ey);
                    c = Over(c, new Color(0, 0, 0, 1), 0.18f * (1f - SS(1f - aa * 3, 1f + aa * 3, er)));
                    float ang = Ang(nx, sy);
                    // Randlicht oben links
                    c = Over(c, Color.white, 0.35f * ArcMask(r, ang, 0.93f, 0.08f, pi * 0.85f, pi * 1.6f, aa));
                    if (dashes)
                    {
                        float a0 = pi * 1.1f, a1 = pi * 1.55f, span = (a1 - a0) / 3f, w = 0.07f;
                        for (int i = 0; i < 3; i++)
                        {
                            float s0 = a0 + i * span, e0 = s0 + span * 0.82f * (i == 0 ? 1f : 0.6f);
                            float m = ArcMask(r, ang, 0.78f, w, s0, e0, aa);
                            // runde Enden
                            for (int k = 0; k < 2; k++)
                            {
                                float aE = k == 0 ? s0 : e0; float cx = Mathf.Cos(aE) * 0.78f, cy = Mathf.Sin(aE) * 0.78f;
                                float dd = Mathf.Sqrt((nx - cx) * (nx - cx) + (sy - cy) * (sy - cy));
                                m = Mathf.Max(m, 1f - SS(w * 0.5f - aa, w * 0.5f + aa, dd));
                            }
                            c = Over(c, Color.white, 0.75f * m);
                        }
                    }
                    c.a = edge; px[y * size + x] = c;
                }
            tex.SetPixels(px); return Make(key, tex, Vector4.zero);
        }

        // ---------- weiches Leuchten (weiß, per Image.color einfärben) ----------
        public static Sprite Glow()
        {
            Sprite s; if (cache.TryGetValue("glow", out s)) return s;
            int n = 128; var tex = NewTex(n, n); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1; float r = Mathf.Clamp01(Mathf.Sqrt(nx * nx + ny * ny));
                    float a = Mathf.Pow(1f - r, 2.2f); px[y * n + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(px); return Make("glow", tex, Vector4.zero);
        }
        public static Sprite Circle()
        {
            Sprite s; if (cache.TryGetValue("circle", out s)) return s;
            int n = 128; var tex = NewTex(n, n); var px = new Color[n * n]; float aa = 2f / n;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1; float r = Mathf.Sqrt(nx * nx + ny * ny);
                    px[y * n + x] = new Color(1, 1, 1, 1f - SS(1 - aa * 1.5f, 1, r));
                }
            tex.SetPixels(px); return Make("circle", tex, Vector4.zero);
        }
        public static Sprite Ring(float thickness = 0.12f)
        {
            string key = "ring" + thickness; Sprite s; if (cache.TryGetValue(key, out s)) return s;
            int n = 256; var tex = NewTex(n, n); var px = new Color[n * n]; float aa = 2f / n;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1; float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = (1f - SS(1 - aa * 1.5f, 1, r)) * SS(1 - thickness - aa, 1 - thickness + aa, r);
                    px[y * n + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(px); return Make(key, tex, Vector4.zero);
        }
        // 128x128, Radius 64, 9-Slice-Ränder 64 → mit Image.pixelsPerUnitMultiplier jeden Radius
        public static Sprite RoundRect()
        {
            Sprite s; if (cache.TryGetValue("rr", out s)) return s;
            int n = 128; var tex = NewTex(n, n); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = x + 0.5f - 64f, ny = y + 0.5f - 64f; float r = Mathf.Sqrt(nx * nx + ny * ny);
                    px[y * n + x] = new Color(1, 1, 1, 1f - SS(62.5f, 64f, r));
                }
            tex.SetPixels(px); return Make("rr", tex, new Vector4(63, 63, 63, 63));
        }
        // senkrechter Verlauf (für Hintergrund/Balken), oben c0, unten c1
        public static Sprite VGradient(Color top, Color bottom)
        {
            string key = "vg" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            Sprite s; if (cache.TryGetValue(key, out s)) return s;
            var tex = NewTex(4, 256); var px = new Color[4 * 256];
            for (int y = 0; y < 256; y++) { Color c = Color.Lerp(bottom, top, y / 255f); for (int x = 0; x < 4; x++) px[y * 4 + x] = c; }
            tex.SetPixels(px); return Make(key, tex, Vector4.zero);
        }
        public static Sprite HGradient(Color left, Color right)
        {
            string key = "hg" + ColorUtility.ToHtmlStringRGBA(left) + ColorUtility.ToHtmlStringRGBA(right);
            Sprite s; if (cache.TryGetValue(key, out s)) return s;
            var tex = NewTex(256, 4); var px = new Color[256 * 4];
            for (int x = 0; x < 256; x++) { Color c = Color.Lerp(left, right, x / 255f); for (int y = 0; y < 4; y++) px[y * 256 + x] = c; }
            tex.SetPixels(px); return Make(key, tex, Vector4.zero);
        }

        // ---------- Symbole ----------
        public static Sprite Dice()
        {
            Sprite s; if (cache.TryGetValue("dice", out s)) return s;
            int n = 256; var tex = NewTex(n, n); var px = new Color[n * n]; Color ink = Ink;
            Vector2[] pips = { new Vector2(-0.43f, -0.43f), new Vector2(0.43f, 0.43f), Vector2.zero, new Vector2(0.43f, -0.43f), new Vector2(-0.43f, 0.43f) };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1;
                    float qx = Mathf.Max(Mathf.Abs(nx) - 0.55f, 0), qy = Mathf.Max(Mathf.Abs(ny) - 0.55f, 0);
                    float d = Mathf.Sqrt(qx * qx + qy * qy) - 0.42f; // abgerundetes Quadrat
                    float a = 1f - SS(-0.01f, 0.01f, d);
                    Color c = Color.white;
                    foreach (var p in pips) { float pd = Vector2.Distance(new Vector2(nx, ny), p); c = Color.Lerp(c, ink, 1f - SS(0.15f, 0.17f, pd)); }
                    c.a = a; px[y * n + x] = c;
                }
            tex.SetPixels(px); return Make("dice", tex, Vector4.zero);
        }
        public static Sprite Target()
        {
            Sprite s; if (cache.TryGetValue("target", out s)) return s;
            int n = 256; var tex = NewTex(n, n); var px = new Color[n * n]; float aa = 2f / n;
            Color red = Red; float[] rr = { 1f, 0.73f, 0.49f, 0.245f };
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1; float r = Mathf.Sqrt(nx * nx + ny * ny);
                    Color c = new Color(0, 0, 0, 0);
                    for (int i = 0; i < 4; i++) { float m = 1f - SS(rr[i] - aa * 1.5f, rr[i], r); c = Over(c, i % 2 == 0 ? Color.white : red, m); }
                    px[y * n + x] = c;
                }
            tex.SetPixels(px); return Make("target", tex, Vector4.zero);
        }
        public static Sprite Star()
        {
            Sprite s; if (cache.TryGetValue("star", out s)) return s;
            int n = 256; var tex = NewTex(n, n); var px = new Color[n * n];
            var poly = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5; float r = i % 2 == 0 ? 0.95f : 0.42f; poly[i] = new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r - 0.05f); }
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    int hit = 0; // 4x Supersampling
                    for (int sy = 0; sy < 2; sy++) for (int sx = 0; sx < 2; sx++)
                        {
                            float nx = (x + 0.25f + sx * 0.5f) / n * 2 - 1, ny = (y + 0.25f + sy * 0.5f) / n * 2 - 1;
                            if (InPoly(poly, nx, ny)) hit++;
                        }
                    px[y * n + x] = new Color(1, 1, 1, hit / 4f);
                }
            tex.SetPixels(px); return Make("star", tex, Vector4.zero);
        }
        public static Sprite Rays(int count = 12)
        {
            string key = "rays" + count; Sprite s; if (cache.TryGetValue(key, out s)) return s;
            int n = 256; var tex = NewTex(n, n); var px = new Color[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1; float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float a = Mathf.Atan2(ny, nx); float w = Mathf.Cos(a * count) * 0.5f + 0.5f;
                    float m = SS(0.55f, 0.75f, w) * (1f - SS(0.4f, 1f, r)) * SS(0.05f, 0.25f, r);
                    px[y * n + x] = new Color(1, 1, 1, m);
                }
            tex.SetPixels(px); return Make(key, tex, Vector4.zero);
        }
        public static Sprite Crosshair()
        {
            Sprite s; if (cache.TryGetValue("cross", out s)) return s;
            int n = 128; var tex = NewTex(n, n); var px = new Color[n * n]; float aa = 2f / n;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1; float r = Mathf.Sqrt(nx * nx + ny * ny);
                    float ring = (1f - SS(0.62f, 0.62f + aa * 2, r)) * SS(0.5f - aa, 0.5f + aa, r);
                    float tick = 0;
                    if (Mathf.Abs(nx) < 0.05f && Mathf.Abs(ny) > 0.72f && Mathf.Abs(ny) < 0.98f) tick = 1;
                    if (Mathf.Abs(ny) < 0.05f && Mathf.Abs(nx) > 0.72f && Mathf.Abs(nx) < 0.98f) tick = 1;
                    float dot = 1f - SS(0.07f, 0.07f + aa * 2, r);
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Max(ring, Mathf.Max(tick, dot)));
                }
            tex.SetPixels(px); return Make("cross", tex, Vector4.zero);
        }
        // abgerundete Vielecke für die Hintergrund-Ebenen (wie die "Felsen" im Video)
        public static Sprite Blob(int variant)
        {
            string key = "blob" + variant; Sprite s; if (cache.TryGetValue(key, out s)) return s;
            int n = 256; var tex = NewTex(n, n); var px = new Color[n * n];
            var rng = new System.Random(1000 + variant * 77);
            int sides = 5 + variant % 3; float rot = (float)rng.NextDouble() * 6f;
            var poly = new Vector2[sides];
            for (int k = 0; k < sides; k++) { float a = rot + k * Mathf.PI * 2 / sides; float rr = 0.62f + (float)rng.NextDouble() * 0.08f; poly[k] = new Vector2(Mathf.Cos(a) * rr, Mathf.Sin(a) * rr); }
            float round = 0.28f, aa = 2f / n;
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
                {
                    float nx = (x + 0.5f) / n * 2 - 1, ny = (y + 0.5f) / n * 2 - 1;
                    float d = InPoly(poly, nx, ny) ? 0f : DistPoly(poly, nx, ny);
                    px[y * n + x] = new Color(1, 1, 1, 1f - SS(round - aa, round + aa, d));
                }
            tex.SetPixels(px); return Make(key, tex, Vector4.zero);
        }
        static bool InPoly(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (((p[i].y > y) != (p[j].y > y)) && (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
            return c;
        }
        static float DistPoly(Vector2[] p, float x, float y)
        {
            float best = 9f; var q = new Vector2(x, y);
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            {
                Vector2 a = p[j], b = p[i], ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(q, a + ab * t));
            }
            return best;
        }
    }
}
