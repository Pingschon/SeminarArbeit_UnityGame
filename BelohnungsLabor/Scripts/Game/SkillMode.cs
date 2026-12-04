// Belohnungs-Labor · KÖNNEN-MODUS: Ziele treffen. Die Belohnung hängt nur von dir ab – und du wirst von Versuch zu Versuch besser.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BelohnungsLabor
{
    public class SkillMode : Mode
    {
        public override string Title { get { return "KÖNNEN-MODUS"; } }
        public override Color Accent { get { return KZArt.Hex("#ff8a3d"); } }
        public override Sprite Icon { get { return KZArt.Target(); } }
        public override bool HideCursor { get { return st == St.Playing || st == St.Countdown; } }

        // ---------- Einstellungen ----------
        [Header("Runde")] public float rundenDauer = 30f; public int trefferProLevel = 8;
        [Header("Ziele")] public float startRadius = 78f, minRadius = 36f, startTempo = 150f, tempoProLevel = 48f, lebensdauer = 3.2f;
        [Header("Gefühl")] public float hitStop = 0.045f, wackeln = 7f;

        class Target { public RectTransform rt; public Image glow, body, icon; public Vector2 pos, vel; public float r, born, life; public bool dying; }
        readonly List<Target> targets = new List<Target>();
        readonly List<int> attempts = new List<int>(); int best;

        enum St { Countdown, Playing, Ended, Results }
        St st; float tState, timeLeft, spawnT;
        int score, shownScore, hits, shots, combo, bestCombo, level, levelHits, missedTargets;
        // HUD
        Pill scorePill, comboPill; Image timeFill; Text timeTxt; RectTransform timeRt, results; Image xpFill; Text xpLabel;
        readonly Rect arena = new Rect(-860f, -400f, 1720f, 760f); // Canvas-Koordinaten

        protected override void Build()
        {
            targets.Clear();
            scorePill = new Pill(root, "PUNKTE 0", UIKit.P(1700, 74), 34, KZArt.PanelBg, KZArt.Orange, KZArt.Star(), KZArt.Yellow);
            comboPill = new Pill(root, "COMBO ×2", UIKit.P(1700, 150), 28, KZArt.Pink, KZArt.White); comboPill.root.localScale = Vector3.zero;
            // Zeitleiste oben in der Mitte
            timeRt = UIKit.Node(root, "Zeit", new Vector2(560, 40), UIKit.P(960, 74));
            UIKit.Round(timeRt, new Vector2(560, 22), Vector2.zero, KZArt.Hex("#1d1a6e"), 11);
            timeFill = UIKit.Img(timeRt, KZArt.HGradient(KZArt.Cyan, KZArt.Violet), new Vector2(560, 22), Vector2.zero, Color.white, "fill");
            timeFill.type = Image.Type.Filled; timeFill.fillMethod = Image.FillMethod.Horizontal; timeFill.fillOrigin = 0;
            timeTxt = UIKit.Txt(timeRt, "0:30", 28, new Vector2(330, 0), KZArt.Soft, null, TextAnchor.MiddleLeft);
            // XP-Leiste unten (wie im Video)
            UIKit.Txt(root, "XP", 30, UIKit.P(110, 1020), KZArt.Cyan);
            UIKit.Round(root, new Vector2(1520, 30), UIKit.P(920, 1020), KZArt.Hex("#1d1a6e"), 15);
            xpFill = UIKit.Img(root, KZArt.HGradient(KZArt.Cyan, KZArt.Violet), new Vector2(1520, 30), UIKit.P(920, 1020), Color.white, "xp");
            xpFill.type = Image.Type.Filled; xpFill.fillMethod = Image.FillMethod.Horizontal; xpFill.fillAmount = 0;
            for (int k = 1; k < trefferProLevel; k++) UIKit.Img(root, null, new Vector2(4, 22), UIKit.P(160 + 1520f * k / trefferProLevel, 1020), new Color(0.043f, 0.051f, 0.227f, 0.7f), "seg");
            xpLabel = UIKit.Txt(root, "Level 1", 28, UIKit.P(1810, 1020), KZArt.Soft);
            hintFor = null;
            StartCountdown();
        }
        Text hintFor;

        void StartCountdown()
        {
            if (results != null) { Destroy(results.gameObject); results = null; }
            foreach (var t in targets) if (t.rt) Destroy(t.rt.gameObject); targets.Clear();
            score = shownScore = hits = shots = combo = bestCombo = levelHits = missedTargets = 0; level = 1;
            timeLeft = rundenDauer; spawnT = 0; st = St.Countdown; tState = 0;
            scorePill.SetText("PUNKTE 0"); xpFill.fillAmount = 0; xpLabel.text = "Level 1"; comboPill.root.localScale = Vector3.zero;
            timeFill.fillAmount = 1; timeTxt.text = Fmt(rundenDauer);
            FX.Stamp(root, "VERSUCH " + (attempts.Count + 1), UIKit.P(960, 470), KZArt.Orange, 96f, -3f, 0.55f);
            Synth.Play("whoosh", 0.4f);
            for (int i = 0; i < 3; i++) { int n = 3 - i; float d = 0.8f + i * 0.55f; Tween.Delay(root, d, () => { if (st != St.Countdown) return; FX.Stamp(root, n.ToString(), UIKit.P(960, 560), KZArt.White, 150f, 0f, 0.3f); Synth.Play("beep", 0.5f); }); }
            Tween.Delay(root, 2.45f, () => { if (st != St.Countdown) return; FX.Stamp(root, "LOS!", UIKit.P(960, 560), KZArt.Green, 150f, -4f, 0.35f); Synth.Play("go", 0.55f); FX.Flash(KZArt.Green, 0.15f, 0.2f); st = St.Playing; tState = 0; });
        }
        static string Fmt(float s) { int v = Mathf.CeilToInt(Mathf.Max(0, s)); return "0:" + v.ToString("00"); }

        float Radius { get { return Mathf.Max(minRadius, startRadius - (level - 1) * 7f); } }
        float Speed { get { return startTempo + (level - 1) * tempoProLevel; } }
        int MaxTargets { get { return Mathf.Min(6, 2 + (level - 1) / 2); } }
        float Life { get { return Mathf.Max(1.6f, lebensdauer - (level - 1) * 0.2f); } }

        void Spawn()
        {
            float r = Radius; var t = new Target { r = r, born = Time.unscaledTime, life = Life };
            for (int k = 0; k < 12; k++)
            {
                t.pos = new Vector2(Random.Range(arena.xMin + r, arena.xMax - r), Random.Range(arena.yMin + r, arena.yMax - r));
                bool ok = true; foreach (var o in targets) if (Vector2.Distance(o.pos, t.pos) < o.r + r + 40f) ok = false;
                if (ok) break;
            }
            float a = Random.value * Mathf.PI * 2; t.vel = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Speed * Random.Range(0.75f, 1.15f);
            t.rt = UIKit.Node(root, "Ziel", new Vector2(r * 2, r * 2), t.pos);
            t.glow = UIKit.Img(t.rt, KZArt.Glow(), new Vector2(r * 4.4f, r * 4.4f), Vector2.zero, new Color(1f, 0.54f, 0.24f, 0.5f), "glow");
            t.body = UIKit.Img(t.rt, KZArt.Orb(KZArt.Orange, KZArt.Pink), new Vector2(r * 2, r * 2), Vector2.zero, Color.white, "orb");
            t.icon = UIKit.Img(t.rt, KZArt.Target(), new Vector2(r * 1.25f, r * 1.25f), Vector2.zero, Color.white, "icon");
            t.rt.SetSiblingIndex(0);
            Tween.PopIn(t.rt, 0f, 0.28f, 2.4f);
            Synth.Play("hover", 0.18f, 0.8f + Random.value * 0.3f, Mathf.Clamp(t.pos.x / 960f, -1, 1) * 0.6f);
            targets.Add(t);
        }

        public override void Tick(float dt, Vector2 mouse, bool click)
        {
            if (root == null) return;
            tState += Time.unscaledDeltaTime; float now = Time.unscaledTime;
            // Punkte zählen hoch statt zu springen
            if (shownScore != score) { shownScore = (int)Mathf.MoveTowards(shownScore, score, Mathf.Max(8f, Mathf.Abs(score - shownScore) * 10f * Time.unscaledDeltaTime)); scorePill.SetText("PUNKTE " + shownScore.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE"))); scorePill.root.anchoredPosition = UIKit.P(1880 - scorePill.Width / 2, 74); }
            else scorePill.root.anchoredPosition = UIKit.P(1880 - scorePill.Width / 2, 74);
            comboPill.root.anchoredPosition = UIKit.P(1880 - comboPill.Width / 2, 150);

            switch (st)
            {
                case St.Playing:
                    {
                        timeLeft -= dt; timeFill.fillAmount = Mathf.Clamp01(timeLeft / rundenDauer);
                        string ts = Fmt(timeLeft); if (ts != timeTxt.text) { timeTxt.text = ts; if (timeLeft < 5.5f && timeLeft > 0) { Synth.Play("tick", 0.6f, 1.3f); Tween.Punch(timeRt, 0.12f, 0.2f); } }
                        timeFill.color = timeLeft < 5.5f ? Color.Lerp(Color.white, KZArt.Red, 0.5f + 0.5f * Mathf.Sin(now * 12f)) : Color.white;
                        spawnT -= dt;
                        if (spawnT <= 0 && targets.Count < MaxTargets) { Spawn(); spawnT = Mathf.Max(0.25f, 0.6f - level * 0.04f); }
                        MoveTargets(dt, now);
                        if (click) Shoot(mouse);
                        if (timeLeft <= 0) EndRound();
                        break;
                    }
                case St.Ended:
                    if (tState > 1.1f) ShowResults();
                    break;
                case St.Results:
                    if ((click || InputX.Down(Key2.Space) || InputX.Down(Key2.R)) && tState > 0.6f) { Synth.Play("popHi", 0.5f); StartCountdown(); }
                    break;
            }
        }

        void MoveTargets(float dt, float now)
        {
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                var t = targets[i]; if (t.dying) continue;
                t.pos += t.vel * dt;
                if (t.pos.x < arena.xMin + t.r) { t.pos.x = arena.xMin + t.r; t.vel.x = Mathf.Abs(t.vel.x); Squash(t, true); }
                if (t.pos.x > arena.xMax - t.r) { t.pos.x = arena.xMax - t.r; t.vel.x = -Mathf.Abs(t.vel.x); Squash(t, true); }
                if (t.pos.y < arena.yMin + t.r) { t.pos.y = arena.yMin + t.r; t.vel.y = Mathf.Abs(t.vel.y); Squash(t, false); }
                if (t.pos.y > arena.yMax - t.r) { t.pos.y = arena.yMax - t.r; t.vel.y = -Mathf.Abs(t.vel.y); Squash(t, false); }
                t.rt.anchoredPosition = t.pos;
                float age = now - t.born, left = t.life - age;
                if (t.icon) t.icon.rectTransform.localEulerAngles = new Vector3(0, 0, age * 40f);
                if (left < 0.7f) { float b = (Mathf.Sin(age * 30f) > 0) ? 1f : 0.45f; UIKit.Fill(t.body, b); UIKit.Fill(t.icon, b); t.rt.localScale = Vector3.one * Mathf.Lerp(0.6f, 1f, left / 0.7f); }
                if (left <= 0) { Expire(t); }
            }
        }
        void Squash(Target t, bool horizontal)
        {
            var rt = t.rt; float s = 0.82f;
            Tween.To(rt, 0.16f, u => { if (!rt) return; float k = Mathf.Sin(u * Mathf.PI); float a = 1f - (1f - s) * k, b = 1f + (1f - s) * 0.6f * k; rt.localScale = horizontal ? new Vector3(a, b, 1) : new Vector3(b, a, 1); });
        }

        void Shoot(Vector2 m)
        {
            shots++;
            Target hit = null; float bestD = 9e9f;
            foreach (var t in targets) { if (t.dying) continue; float d = Vector2.Distance(m, t.pos); if (d < t.r * 1.08f && d < bestD) { bestD = d; hit = t; } }
            if (hit == null) { Miss(m); return; }
            hits++; levelHits++; combo++; bestCombo = Mathf.Max(bestCombo, combo);
            float prec = bestD / hit.r; bool perfect = prec < 0.3f;
            int mult = Mathf.Min(5, 1 + combo / 4); int gain = 100 * mult + (perfect ? 50 : 0); score += gain;
            // Gefühl: Hit-Stop, Wackeln, Partikel, Schockwelle, Text, Ton
            FX.HitStop(hitStop); FX.Shake(wackeln + (perfect ? 4f : 0f), 0.22f);
            FX.Burst(hit.pos, perfect ? new[] { KZArt.Yellow, KZArt.Orange, KZArt.White } : new[] { KZArt.Orange, KZArt.Pink, KZArt.White }, perfect ? 28 : 18, 560f, 20f);
            FX.Shock(hit.pos, new Color(1f, 1f, 1f, 0.8f), hit.r * 0.8f, hit.r * 2.8f, 0.4f);
            FX.FloatText(hit.pos + new Vector2(0, hit.r * 0.6f), "+" + gain, mult > 1 ? KZArt.Yellow : KZArt.White, 46f + mult * 4f);
            if (perfect) { FX.FloatText(hit.pos + new Vector2(0, hit.r + 50f), "PERFEKT!", KZArt.Yellow, 34f, 70f, UIKit.Bungee); Synth.Play("perfect", 0.45f, 1f + Random.value * 0.05f); }
            Synth.Play("hit", 0.7f, Mathf.Min(1.6f, 1f + 0.05f * combo) * (0.96f + Random.value * 0.08f), Mathf.Clamp(hit.pos.x / 960f, -1, 1) * 0.5f);
            Game.I.CursorKick(perfect ? KZArt.Yellow : KZArt.Orange);
            Kill(hit);
            if (combo >= 2) { comboPill.SetText("COMBO ×" + combo + (mult > 1 ? "   (" + mult + "× PUNKTE)" : "")); if (combo == 2) Tween.PopIn(comboPill.root, 0f, 0.3f, 2.4f); else Tween.Punch(comboPill.root, 0.2f, 0.2f); }
            if (combo > 0 && combo % 10 == 0) { FX.Stamp(root, combo + "ER COMBO!", UIKit.P(960, 300), KZArt.Pink, 80f, -3f, 0.6f); Synth.Play("chimeHi", 0.5f); }
            // XP / Level
            float target = Mathf.Clamp01(levelHits / (float)trefferProLevel); float from = xpFill.fillAmount; var xf = xpFill;
            Tween.To(xf, 0.3f, u => { if (xf) xf.fillAmount = Mathf.Lerp(from, target, Ease.OutCubic(u)); });
            if (levelHits >= trefferProLevel) LevelUp();
        }
        void Miss(Vector2 m)
        {
            FX.Puff(m, new Color(0.67f, 0.7f, 1f, 0.5f), 6); FX.FloatText(m + new Vector2(0, 30), "daneben", KZArt.Muted, 30f, 50f);
            Synth.Play("puff", 0.5f); FX.Shake(3f, 0.15f);
            BreakCombo(m);
        }
        void BreakCombo(Vector2 at)
        {
            if (combo >= 5) { FX.FloatText(at + new Vector2(0, 80), "COMBO WEG", KZArt.Red, 34f, 60f, UIKit.Bungee); Synth.Play("bwomp", 0.45f); }
            combo = 0; if (comboPill.root.localScale.x > 0.01f) Tween.PopOut(comboPill.root, 0f, 0.15f, false);
        }
        void Expire(Target t)
        {
            missedTargets++; FX.Puff(t.pos, new Color(1f, 0.54f, 0.4f, 0.5f), 8); Synth.Play("puff", 0.4f, 0.8f);
            BreakCombo(t.pos); targets.Remove(t); var rt = t.rt; t.dying = true; Tween.PopOut(rt, 0f, 0.15f);
        }
        void Kill(Target t)
        {
            t.dying = true; targets.Remove(t); var rt = t.rt;
            Tween.To(rt, 0.12f, u => { if (rt) rt.localScale = Vector3.one * (1f + 0.35f * u); if (rt) foreach (var g in rt.GetComponentsInChildren<Image>()) UIKit.Fill(g, (g.name == "glow" ? 0.5f : 1f) * (1f - u)); }, 0f, () => { if (rt) Destroy(rt.gameObject); });
        }

        // Level-up als Moment: Blitz → Ton → Banner → Konfetti → Leiste füllt neu
        void LevelUp()
        {
            level++; levelHits = 0;
            FX.Flash(KZArt.Cyan, 0.4f, 0.12f); Synth.Play("levelup", 0.7f);
            FX.Stamp(root, "LEVEL " + level, UIKit.P(960, 420), KZArt.Cyan, 110f, -3f, 0.9f);
            var sub = UIKit.Txt(root, "Ziele schneller und kleiner", 32, UIKit.P(960, 515), KZArt.Soft); UIKit.Fill(sub, 0);
            Tween.To(sub, 1.4f, u => { if (sub) UIKit.Fill(sub, u < 0.15f ? u / 0.15f : (u > 0.8f ? (1 - u) / 0.2f : 1f)); }, 0.1f, () => { if (sub) Destroy(sub.gameObject); });
            FX.Confetti(45, UIKit.P(960, 1080));
            var xf = xpFill; Tween.To(xf, 0.3f, u => { if (xf) xf.fillAmount = 1f - Ease.OutCubic(u); }, 0.4f);
            xpLabel.text = "Level " + level; Tween.Punch(xpLabel.rectTransform, 0.3f, 0.3f);
        }

        void EndRound()
        {
            st = St.Ended; tState = 0; timeLeft = 0; timeFill.fillAmount = 0; timeTxt.text = "0:00";
            foreach (var t in targets) { FX.Puff(t.pos, new Color(1, 1, 1, 0.4f), 5); Tween.PopOut(t.rt, Random.value * 0.15f, 0.18f); }
            targets.Clear();
            FX.Stamp(root, "ZEIT!", UIKit.P(960, 480), KZArt.Red, 150f, -4f, 0.7f); Synth.Play("thud", 0.8f); Synth.Play("bwomp", 0.4f); FX.Shake(14f, 0.35f);
            combo = 0; if (comboPill.root.localScale.x > 0.01f) Tween.PopOut(comboPill.root, 0f, 0.15f, false);
        }

        void ShowResults()
        {
            st = St.Results; tState = 0;
            attempts.Add(score); bool record = score > best && attempts.Count > 1; bool first = attempts.Count == 1; best = Mathf.Max(best, score);
            results = UIKit.Node(root, "Ergebnis", new Vector2(1240, 640), UIKit.P(960, 540));
            UIKit.Round(results, new Vector2(1240, 640), Vector2.zero, new Color(0.043f, 0.051f, 0.227f, 0.94f), 48, "Karte");
            UIKit.Round(results, new Vector2(120, 8), new Vector2(-520, 302), new Color(1, 1, 1, 0.35f), 4, "Glanz");
            UIKit.Txt(results, "VERSUCH " + attempts.Count, 40, new Vector2(-330, 250), KZArt.Orange, UIKit.Bungee);
            float acc = shots > 0 ? hits / (float)shots : 0f;
            string[] lab = { "PUNKTE", "TREFFER", "GENAUIGKEIT", "BESTE COMBO", "LEVEL" };
            string[] val = { score.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")), hits.ToString(), Mathf.RoundToInt(acc * 100) + " %", "×" + bestCombo, level.ToString() };
            for (int i = 0; i < lab.Length; i++)
            {
                var row = UIKit.Node(results, "row", new Vector2(520, 70), new Vector2(-330, 160 - i * 78));
                UIKit.Txt(row, lab[i], 28, new Vector2(-240, 0), KZArt.Muted, null, TextAnchor.MiddleLeft);
                var v = UIKit.Txt(row, val[i], i == 0 ? 48 : 36, new Vector2(240, 0), i == 0 ? KZArt.Yellow : KZArt.White, null, TextAnchor.MiddleRight);
                Tween.PopIn(row, 0.15f + i * 0.09f, 0.3f, 2f); int k = i; Tween.Delay(results, 0.15f + i * 0.09f, () => Synth.Play("pop", 0.3f, 1f + k * 0.08f));
            }
            // Balken aller Versuche: man sieht, dass man besser wird
            UIKit.Txt(results, "DEINE VERSUCHE", 30, new Vector2(300, 250), KZArt.Muted);
            int n = Mathf.Min(8, attempts.Count), startI = attempts.Count - n; float maxV = 1; for (int i = startI; i < attempts.Count; i++) maxV = Mathf.Max(maxV, attempts[i]);
            float bw = 46f, gap = 18f, x0 = 300 - (n * bw + (n - 1) * gap) / 2f + bw / 2f, baseY = -170f, hMax = 330f;
            UIKit.Img(results, null, new Vector2(n * (bw + gap) + 30, 4), new Vector2(300, baseY), new Color(1, 1, 1, 0.4f), "Achse");
            for (int i = 0; i < n; i++)
            {
                int a = startI + i; bool last = a == attempts.Count - 1; float h = Mathf.Max(10f, hMax * attempts[a] / maxV);
                var bar = UIKit.Round(results, new Vector2(bw, h), new Vector2(x0 + i * (bw + gap), baseY + h / 2), last ? KZArt.Orange : KZArt.Hex("#5a52d8"), bw / 2);
                var br = bar.rectTransform; br.pivot = new Vector2(0.5f, 0f); br.anchoredPosition = new Vector2(x0 + i * (bw + gap), baseY); br.localScale = new Vector3(1, 0, 1);
                Tween.To(br, 0.5f, u => { if (br) br.localScale = new Vector3(1, Ease.OutBack(u, 1.3f), 1); }, 0.3f + i * 0.06f);
                UIKit.Txt(results, (a + 1).ToString(), 22, new Vector2(x0 + i * (bw + gap), baseY - 26), last ? KZArt.Orange : KZArt.Muted);
                if (last) { var lt = UIKit.Txt(results, attempts[a].ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")), 24, new Vector2(x0 + i * (bw + gap), baseY + h + 24), KZArt.Orange); UIKit.Fill(lt, 0); Tween.To(lt, 0.3f, u => { if (lt) UIKit.Fill(lt, u); }, 0.8f); }
            }
            var again = new Pill(results, "NOCHMAL   ·   KLICK / LEERTASTE", new Vector2(0, -268), 32, KZArt.Orange, KZArt.Deep);
            Tween.PopIn(again.root, 0.9f); var ar = again.root;
            Tween.To(ar, 99f, u => { if (ar && u * 99f > 1.2f) ar.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(Time.unscaledTime * 4f)); }, 0f);
            Tween.PopIn(results, 0f, 0.4f, 1.6f); Synth.Play("whoosh", 0.4f);
            if (record) { Tween.Delay(results, 0.8f, () => { FX.Stamp(results, "NEUER REKORD!", new Vector2(0, 340), KZArt.Yellow, 84f, -3f, 1.6f); Synth.Play("fanfare", 0.8f); Synth.Play("sparkle", 0.5f); FX.Confetti(90, UIKit.P(960, 1080)); FX.Flash(KZArt.Yellow, 0.3f, 0.3f); }); }
            else if (first) Tween.Delay(results, 0.8f, () => { FX.Stamp(results, "ERSTER VERSUCH", new Vector2(0, 340), KZArt.Cyan, 70f, -3f, 1.4f); Synth.Play("chime", 0.5f); });
            else Tween.Delay(results, 0.8f, () => { FX.Stamp(results, "REKORD: " + best.ToString("N0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")), new Vector2(0, 340), KZArt.Muted, 60f, -3f, 1.4f); });
        }

        protected override void Teardown() { targets.Clear(); results = null; }
    }
}
