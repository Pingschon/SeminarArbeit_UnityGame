// Belohnungs-Labor · ZUFALLS-MODUS: Kiste öffnen. Die Belohnung hängt nur vom Zufall ab (feste Wahrscheinlichkeiten).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace BelohnungsLabor
{
    public class RandomMode : Mode
    {
        public override string Title { get { return "ZUFALLS-MODUS"; } }
        public override Color Accent { get { return KZArt.Cyan; } }
        public override Sprite Icon { get { return KZArt.Dice(); } }

        // ---------- Einstellungen (im Inspector änderbar) ----------
        [Header("Wahrscheinlichkeiten (Summe = 1)")]
        public float pGewoehnlich = 0.70f, pSelten = 0.22f, pEpisch = 0.06f, pLegendaer = 0.02f;
        [Tooltip("Wie oft ein Nicht-Legendär-Ergebnis kurz golden aufleuchtet (Beinahe-Treffer, nur Show)")]
        [Range(0, 1)] public float beinaheChance = 0.3f;
        public float spannungDauer = 1.05f;

        struct Rarity { public string name; public Color c0, c1; public string[] items; }
        static readonly Rarity[] R =
        {
            new Rarity { name = "GEWÖHNLICH", c0 = KZArt.Hex("#cfd8e3"), c1 = KZArt.Hex("#7a86a0"), items = new[] { "Holzschwert", "Lederstiefel", "Kupfermünzen", "Stoffmütze" } },
            new Rarity { name = "SELTEN", c0 = KZArt.Hex("#7fd8ff"), c1 = KZArt.Hex("#3a6ad8"), items = new[] { "Silberschild", "Blauer Umhang", "Eisbogen" } },
            new Rarity { name = "EPISCH", c0 = KZArt.Hex("#d6a8ff"), c1 = KZArt.Hex("#6a3ad8"), items = new[] { "Kristallstab", "Drachenhelm", "Schattenklinge" } },
            new Rarity { name = "LEGENDÄR", c0 = KZArt.Hex("#ffe08a"), c1 = KZArt.Hex("#ff8a3d"), items = new[] { "Goldenes Schwert", "Phönix-Feder" } },
        };
        float[] P { get { return new[] { pGewoehnlich, pSelten, pEpisch, pLegendaer }; } }

        // Sitzungs-Statistik (bleibt beim Moduswechsel erhalten)
        readonly int[] counts = new int[4]; int opens, sinceLeg; readonly List<int> history = new List<int>();
        System.Random rng = new System.Random(System.Environment.TickCount);

        enum St { Idle, Opening, Revealed, Resetting }
        St st; float tState; int result; bool nearMiss, queued; int tickIdx;
        // Ansichten
        RectTransform chest, lid, itemRoot, historyRow; Image chestGlow, rays; Pill hintPill, nearPill;
        readonly Image[] lidParts = new Image[3];
        readonly Text[] countTxt = new Text[4]; readonly RectTransform[] rowRt = new RectTransform[4];
        Text opensTxt, legTxt, sinceTxt; RectTransform opensRt;
        static readonly float[] TickAt = { 0f, 0.22f, 0.40f, 0.54f, 0.66f, 0.76f, 0.84f, 0.90f, 0.95f };
        Vector2 chestHome, lidHome;

        protected override void Build()
        {
            st = St.Idle; tState = 0; queued = false;
            // --- Chancen-Tafel links ---
            var panel = UIKit.Round(root, new Vector2(460, 440), UIKit.P(300, 570), KZArt.PanelBg, 40, "Chancen");
            UIKit.Txt(panel.rectTransform, "CHANCEN", 30, new Vector2(0, 175), KZArt.Muted);
            float[] p = P;
            for (int i = 0; i < 4; i++)
            {
                var row = UIKit.Node(panel.rectTransform, "row", new Vector2(420, 80), new Vector2(0, 100 - i * 86)); rowRt[i] = row;
                UIKit.Img(row, KZArt.Orb(R[i].c0, R[i].c1, 96), new Vector2(40, 40), new Vector2(-180, 8), Color.white);
                UIKit.Txt(row, R[i].name, 28, new Vector2(-148, 10), KZArt.White, null, TextAnchor.MiddleLeft);
                UIKit.Txt(row, Pct(p[i]), 28, new Vector2(200, 10), R[i].c0, null, TextAnchor.MiddleRight);
                UIKit.Round(row, new Vector2(300, 12), new Vector2(-10, -24), new Color(1, 1, 1, 0.1f), 6);
                float w = Mathf.Max(12f, 300f * p[i] / Mathf.Max(0.0001f, p[0]));
                var fill = UIKit.Round(row, new Vector2(w, 12), new Vector2(-160 + w / 2, -24), R[i].c0, 6);
                countTxt[i] = UIKit.Txt(row, "×" + counts[i], 24, new Vector2(200, -24), KZArt.Muted, null, TextAnchor.MiddleRight);
                Tween.PopIn(row, 0.1f + i * 0.07f, 0.3f, 1.6f);
                fill.rectTransform.localScale = new Vector3(0, 1, 1); var fr = fill.rectTransform; fr.pivot = new Vector2(0, 0.5f); fr.anchoredPosition = new Vector2(-160, -24);
                Tween.To(fr, 0.5f, u => { if (fr) fr.localScale = new Vector3(Ease.OutCubic(u), 1, 1); }, 0.3f + i * 0.08f);
            }
            // --- Statistik rechts ---
            var sp = UIKit.Round(root, new Vector2(460, 440), UIKit.P(1620, 570), KZArt.PanelBg, 40, "Statistik");
            UIKit.Txt(sp.rectTransform, "DEINE ÖFFNUNGEN", 30, new Vector2(0, 175), KZArt.Muted);
            opensTxt = UIKit.Txt(sp.rectTransform, opens.ToString(), 96, new Vector2(0, 85), KZArt.White); opensRt = opensTxt.rectTransform;
            UIKit.Txt(sp.rectTransform, "Kisten geöffnet", 26, new Vector2(0, 15), KZArt.Muted);
            legTxt = UIKit.Txt(sp.rectTransform, "LEGENDÄR: " + counts[3], 34, new Vector2(0, -70), R[3].c0);
            sinceTxt = UIKit.Txt(sp.rectTransform, SinceText(), 26, new Vector2(0, -130), KZArt.Soft);
            Tween.PopIn(panel.rectTransform, 0f, 0.35f, 1.5f); Tween.PopIn(sp.rectTransform, 0.08f, 0.35f, 1.5f);

            // --- Kiste ---
            chestHome = UIKit.P(960, 640);
            chest = UIKit.Node(root, "Kiste", new Vector2(360, 300), chestHome);
            UIKit.Img(chest, KZArt.Glow(), new Vector2(520, 90), new Vector2(0, -150), new Color(0, 0, 0, 0.45f), "Schatten");
            chestGlow = UIKit.Img(chest, KZArt.Glow(), new Vector2(640, 640), new Vector2(0, -20), new Color(1f, 0.85f, 0.5f, 0.35f), "Leuchten");
            UIKit.Round(chest, new Vector2(300, 170), new Vector2(0, -55), KZArt.Hex("#ff9a3c"), 32, "Körper");
            UIKit.Round(chest, new Vector2(300, 70), new Vector2(0, -5), KZArt.Hex("#ffb85a"), 28, "Körper oben");
            UIKit.Img(chest, null, new Vector2(34, 170), new Vector2(0, -55), KZArt.Hex("#c0603a"), "Band");
            UIKit.Round(chest, new Vector2(64, 50), new Vector2(0, -30), KZArt.Ink, 12, "Schloss");
            UIKit.Img(chest, KZArt.Circle(), new Vector2(14, 14), new Vector2(0, -26), KZArt.Yellow, "Schlüsselloch");
            UIKit.Round(chest, new Vector2(70, 10), new Vector2(-92, -2), new Color(1, 1, 1, 0.45f), 5, "Glanz");
            UIKit.Round(chest, new Vector2(26, 10), new Vector2(-38, -2), new Color(1, 1, 1, 0.3f), 5, "Glanz2");
            lidHome = new Vector2(0, 72);
            lid = UIKit.Node(chest, "Deckel", new Vector2(330, 96), lidHome);
            lidParts[0] = UIKit.Round(lid, new Vector2(330, 96), Vector2.zero, KZArt.Hex("#ffc56a"), 40, "Deckel");
            lidParts[1] = UIKit.Img(lid, null, new Vector2(34, 96), Vector2.zero, KZArt.Hex("#c0603a"), "Band");
            lidParts[2] = UIKit.Round(lid, new Vector2(90, 10), new Vector2(-95, 26), new Color(1, 1, 1, 0.5f), 5, "Glanz");
            Tween.PopIn(chest, 0.15f, 0.45f, 2.0f);

            hintPill = new Pill(root, "KLICKEN ODER LEERTASTE", UIKit.P(960, 880), 30, new Color(0.043f, 0.051f, 0.227f, 0.92f), KZArt.Soft);
            Tween.PopIn(hintPill.root, 0.4f);
            // --- Verlauf ---
            UIKit.Txt(root, "LETZTE ÖFFNUNGEN", 20, UIKit.P(960, 938), KZArt.Muted);
            historyRow = UIKit.Node(root, "Verlauf", new Vector2(1100, 40), UIKit.P(960, 980));
            RebuildHistory(false);
        }

        static string Pct(float p) { return (p * 100f).ToString(p < 0.1f ? "0.#" : "0", System.Globalization.CultureInfo.GetCultureInfo("de-DE")) + " %"; }
        string SinceText() { return "seit dem letzten Legendär: " + sinceLeg; }

        int Roll()
        {
            float[] p = P; float sum = p[0] + p[1] + p[2] + p[3]; float r = (float)rng.NextDouble() * sum;
            for (int i = 0; i < 4; i++) { if (r < p[i]) return i; r -= p[i]; }
            return 0;
        }

        public override void Tick(float dt, Vector2 mouse, bool click)
        {
            if (root == null) return;
            float t = Time.unscaledTime; tState += Time.unscaledDeltaTime;
            bool act = click || InputX.Down(Key2.Space);
            bool overChest = Vector2.Distance(mouse, chestHome) < 220f;
            if (click && !overChest && st == St.Idle) act = false; // Klick daneben zählt nicht
            switch (st)
            {
                case St.Idle:
                    {
                        float hs = overChest ? 1.05f : 1f; float s = Mathf.Lerp(chest.localScale.x, hs, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 10f));
                        if (tState > 0.6f) chest.localScale = Vector3.one * s;
                        chest.anchoredPosition = chestHome + new Vector2(0, Mathf.Sin(t * 2f) * 6f); chest.localEulerAngles = Vector3.zero;
                        chestGlow.color = new Color(1f, 0.85f, 0.5f, 0.28f + 0.08f * Mathf.Sin(t * 3f));
                        hintPill.SetAlpha(0.55f + 0.45f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 1.6f)));
                        if ((act || queued) && tState > 0.3f) StartOpen();
                        break;
                    }
                case St.Opening:
                    {
                        float u = Mathf.Clamp01(tState / spannungDauer);
                        float amp = 2f + 16f * u * u;
                        chest.anchoredPosition = chestHome + new Vector2(Mathf.Sin(t * 55f) * amp, Mathf.Abs(Mathf.Sin(t * 27f)) * amp * 0.4f);
                        chest.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 47f) * u * 5f);
                        float sq = u > 0.88f ? Ease.OutQuad((u - 0.88f) / 0.12f) : 0f; // Ausholen vor dem Aufspringen
                        chest.localScale = new Vector3(1f + 0.1f * sq, 1f - 0.12f * sq, 1f);
                        while (tickIdx < TickAt.Length && u >= TickAt[tickIdx])
                        {
                            Synth.Play("tick", 0.55f, 1f + 0.09f * tickIdx);
                            int col = TickColor(tickIdx); var c = R[col].c0; chestGlow.color = new Color(c.r, c.g, c.b, 0.45f + 0.4f * u);
                            Tween.Punch(chestGlow.rectTransform, 0.12f, 0.12f);
                            tickIdx++;
                        }
                        chestGlow.rectTransform.sizeDelta = Vector2.one * Mathf.Lerp(640f, 860f, u);
                        if (u >= 1f) Reveal();
                        break;
                    }
                case St.Revealed:
                    if (itemRoot != null)
                    {
                        if (rays != null) rays.rectTransform.localEulerAngles = new Vector3(0, 0, -t * 25f);
                        var g = itemRoot.Find("glow"); if (g != null) g.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * 4f));
                    }
                    chestGlow.color = Color.Lerp(chestGlow.color, new Color(1f, 0.85f, 0.5f, 0.25f), Time.unscaledDeltaTime * 3f);
                    if (tState > 1.8f || (act && tState > 0.45f)) { queued = act; ResetChest(); }
                    break;
                case St.Resetting:
                    if (act) queued = true;
                    break;
            }
        }

        int TickColor(int i)
        {
            int n = TickAt.Length;
            if (i >= n - 2 && nearMiss) return 3;          // kurz golden – Beinahe-Treffer
            if (i == n - 1) return result;
            return (i * 3 + 1) % 4 == 3 && i < n - 3 ? 2 : (i * 3 + 1) % 4;
        }

        void StartOpen()
        {
            queued = false; result = Roll(); nearMiss = result != 3 && rng.NextDouble() < beinaheChance;
            st = St.Opening; tState = 0; tickIdx = 0;
            Synth.Play("riser", 0.45f);
            Tween.To(hintPill.root, 0.15f, u => { if (hintPill.root) hintPill.root.localScale = Vector3.one * (1f - u); });
        }

        void Reveal()
        {
            st = St.Revealed; tState = 0;
            var rr = R[result]; Vector2 top = chestHome + new Vector2(0, 60);
            chest.anchoredPosition = chestHome; chest.localEulerAngles = Vector3.zero;
            Tween.To(chest, 0.35f, u => { if (chest) chest.localScale = new Vector3(1f + 0.12f * (1 - u) * Mathf.Cos(u * 9f), 1f - 0.12f * (1 - u) * Mathf.Cos(u * 9f), 1f); });
            // Deckel fliegt weg
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            Tween.To(lid, 0.5f, u =>
            {
                if (!lid) return; float e = Ease.OutCubic(u);
                lid.anchoredPosition = lidHome + new Vector2(side * 140f * e, 330f * e - 260f * u * u);
                lid.localEulerAngles = new Vector3(0, 0, side * -55f * e);
                foreach (var im in lidParts) UIKit.Fill(im, im == lidParts[2] ? 0.5f * (1 - u) : 1f - Ease.InQuad(u));
            });
            float[] flashA = { 0.22f, 0.32f, 0.45f, 0.75f }; float[] shake = { 6f, 10f, 16f, 30f }; int[] parts = { 16, 28, 46, 90 };
            FX.Flash(result == 3 ? KZArt.Yellow : rr.c0, flashA[result], result == 3 ? 0.35f : 0.18f);
            FX.Shake(shake[result], result == 3 ? 0.6f : 0.3f);
            FX.Burst(top, new[] { rr.c0, rr.c1, KZArt.White }, parts[result], 520f + result * 120f, 22f);
            FX.Shock(top, new Color(rr.c0.r, rr.c0.g, rr.c0.b, 0.9f), 50f, 260f + result * 60f, 0.5f);
            Synth.Play("thud", 0.7f); Synth.Play("whoosh", 0.35f, 1.3f);
            switch (result)
            {
                case 0: Synth.Play("pop", 0.6f); break;
                case 1: Synth.Play("chime", 0.6f); break;
                case 2: Synth.Play("chimeHi", 0.7f); Synth.Play("coin", 0.4f); break;
                case 3: Synth.Play("fanfare", 0.85f); Synth.Play("sparkle", 0.6f); Synth.Play("coin", 0.5f); FX.Confetti(110, top); FX.Confetti(60); break;
            }
            // Gegenstand steigt auf
            itemRoot = UIKit.Node(root, "Gegenstand", new Vector2(220, 220), top);
            if (result >= 2) { rays = UIKit.Img(itemRoot, KZArt.Rays(result == 3 ? 14 : 10), new Vector2(620, 620), Vector2.zero, new Color(rr.c0.r, rr.c0.g, rr.c0.b, result == 3 ? 0.7f : 0.45f), "rays"); } else rays = null;
            UIKit.Img(itemRoot, KZArt.Glow(), new Vector2(520, 520), Vector2.zero, new Color(rr.c0.r, rr.c0.g, rr.c0.b, 0.6f), "glow");
            UIKit.Img(itemRoot, KZArt.Orb(rr.c0, rr.c1), new Vector2(210, 210), Vector2.zero, Color.white, "orb");
            var star = UIKit.Img(itemRoot, KZArt.Star(), new Vector2(120, 120), new Vector2(0, -2), Color.white, "star");
            itemRoot.localScale = Vector3.zero; Vector2 to = UIKit.P(960, 315); var ir = itemRoot;
            Tween.To(ir, 0.55f, u => { if (!ir) return; ir.anchoredPosition = Vector2.LerpUnclamped(top, to, Ease.OutBack(u, 1.4f)); ir.localScale = Vector3.one * Ease.Pop(Mathf.Clamp01(u * 1.4f), 2f); });
            var sr = star.rectTransform; Tween.To(sr, 0.8f, u => { if (sr) sr.localEulerAngles = new Vector3(0, 0, 360f * Ease.OutCubic(u)); });
            var stamp = FX.Stamp(itemRoot.parent, result == 3 ? "LEGENDÄR!" : rr.name, UIKit.P(960, 150), rr.c0, result == 3 ? 104f : 84f, -3f, 1.4f);
            stamp.transform.SetAsLastSibling();
            string item = rr.items[rng.Next(rr.items.Length)];
            var namePill = new Pill(itemRoot, item, new Vector2(0, -155), 32, new Color(0.043f, 0.051f, 0.227f, 0.92f), KZArt.White, KZArt.Circle(), rr.c0);
            Tween.PopIn(namePill.root, 0.25f);
            if (nearMiss)
            {
                nearPill = new Pill(root, "SO NAH AN LEGENDÄR!", UIKit.P(960, 880), 30, KZArt.Red, KZArt.White);
                Tween.PopIn(nearPill.root, 0.3f); Tween.Delay(root, 0.35f, () => Synth.Play("bwomp", 0.45f));
            }
            // Statistik
            counts[result]++; opens++; history.Add(result); if (history.Count > 22) history.RemoveAt(0);
            if (result == 3) sinceLeg = 0; else sinceLeg++;
            countTxt[result].text = "×" + counts[result]; Tween.Punch(rowRt[result], 0.15f, 0.3f);
            opensTxt.text = opens.ToString(); Tween.Punch(opensRt, 0.25f, 0.3f);
            legTxt.text = "LEGENDÄR: " + counts[3]; sinceTxt.text = SinceText();
            if (result == 3) Tween.Punch(legTxt.rectTransform, 0.4f, 0.4f);
            RebuildHistory(true);
        }

        void ResetChest()
        {
            st = St.Resetting; tState = 0;
            var ir = itemRoot; itemRoot = null; rays = null;
            if (ir != null) { Vector2 from = ir.anchoredPosition; Tween.To(ir, 0.22f, u => { if (!ir) return; ir.anchoredPosition = from + new Vector2(0, 80f * u); ir.localScale = Vector3.one * (1f - Ease.InCubic(u)); }, 0f, () => { if (ir) Destroy(ir.gameObject); }); }
            if (nearPill != null) { Tween.PopOut(nearPill.root); nearPill = null; }
            // Deckel fällt wieder drauf
            foreach (var im in lidParts) UIKit.Fill(im, im == lidParts[2] ? 0.5f : 1f);
            lid.localEulerAngles = Vector3.zero;
            Tween.To(lid, 0.28f, u => { if (lid) lid.anchoredPosition = lidHome + new Vector2(0, 260f * (1f - Ease.InQuad(u))); }, 0.05f, () =>
            {
                if (!chest) return; Synth.Play("pop", 0.45f, 0.8f); FX.Puff(chestHome + new Vector2(0, 30), new Color(1, 1, 1, 0.5f), 6);
                Tween.To(chest, 0.25f, u => { if (chest) chest.localScale = new Vector3(1f + 0.08f * (1 - u) * Mathf.Cos(u * 9f), 1f - 0.08f * (1 - u) * Mathf.Cos(u * 9f), 1f); });
                st = St.Idle; tState = queued ? 0.31f : 0f;
                if (!queued) { var hr = hintPill.root; Tween.To(hr, 0.25f, u => { if (hr) hr.localScale = Vector3.one * Ease.Pop(u); }); }
            });
        }

        void RebuildHistory(bool animateLast)
        {
            for (int i = historyRow.childCount - 1; i >= 0; i--) Destroy(historyRow.GetChild(i).gameObject);
            float gap = 46f, x0 = -(history.Count - 1) * gap / 2f;
            for (int i = 0; i < history.Count; i++)
            {
                var rr = R[history[i]];
                var im = UIKit.Img(historyRow, KZArt.Orb(rr.c0, rr.c1, 96), new Vector2(32, 32), new Vector2(x0 + i * gap, 0), Color.white, "dot");
                if (animateLast && i == history.Count - 1) Tween.PopIn(im.rectTransform, 0.15f, 0.35f, 2.4f);
            }
        }
    }
}
