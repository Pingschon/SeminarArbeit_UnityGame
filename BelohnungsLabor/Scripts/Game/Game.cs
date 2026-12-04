// Belohnungs-Labor · Hauptsteuerung: Canvas, Hintergrund, Titelbildschirm, Moduswechsel mit Blende.
// Start: Szene "BelohnungsLabor" nennen (startet automatisch) ODER dieses Skript auf ein leeres GameObject ziehen.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BelohnungsLabor
{
    public abstract class Mode : MonoBehaviour
    {
        public abstract string Title { get; }
        public abstract Color Accent { get; }
        public abstract Sprite Icon { get; }
        public virtual bool HideCursor { get { return false; } }
        protected RectTransform root;
        public void Enter(RectTransform parent) { root = UIKit.Stretch(parent, Title); Build(); }
        public void Exit() { Teardown(); if (root) Destroy(root.gameObject); root = null; }
        protected abstract void Build();
        protected virtual void Teardown() { }
        public abstract void Tick(float dt, Vector2 mouse, bool click);
    }

    /// Kugel mit Leuchten und Symbol (wie die Leitfrage-Kugeln im Video)
    public class OrbView
    {
        public RectTransform root; public Image glow, orb, icon; public float baseGlow;
        public OrbView(Transform parent, Vector2 pos, float d, Color c0, Color c1, Color glowCol, Sprite iconSprite, float iconScale = 0.5f, float glowA = 0.55f)
        {
            root = UIKit.Node(parent, "orb", new Vector2(d, d), pos);
            glow = UIKit.Img(root, KZArt.Glow(), new Vector2(d * 2.3f, d * 2.3f), Vector2.zero, new Color(glowCol.r, glowCol.g, glowCol.b, glowA), "glow");
            orb = UIKit.Img(root, KZArt.Orb(c0, c1), new Vector2(d, d), Vector2.zero, Color.white, "body");
            baseGlow = glowA;
            if (iconSprite != null) icon = UIKit.Img(root, iconSprite, new Vector2(d * iconScale, d * iconScale), Vector2.zero, Color.white, "icon");
        }
    }

    public class Game : MonoBehaviour
    {
        public static Game I;
        public static readonly string SceneName = "BelohnungsLabor";
        RectTransform canvasRt, bgLayer, shakeRoot, worldLayer, hudLayer, topLayer;
        Image fade, spill; Image cursor;
        Pill titlePill; Text hint;
        readonly List<Mode> modes = new List<Mode>();
        Mode current; TitleMode title; RandomMode random; SkillMode skill;
        bool switching; Color spillTarget, spillNow;
        // Hintergrund
        class Blob { public RectTransform rt; public Vector2 home; public float layer, seed; }
        readonly List<Blob> blobs = new List<Blob>(); readonly List<Image> stars = new List<Image>(); readonly List<Vector3> starData = new List<Vector3>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoStart()
        {
            if (I != null) return;
            if (SceneManager.GetActiveScene().name != SceneName) return;
            new GameObject("Belohnungs-Labor").AddComponent<Game>();
        }

        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 1;
            var cam = Camera.main; if (cam != null) { cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = KZArt.Night0; }
            Tween.Ensure(gameObject); Synth.Ensure(gameObject); Synth.StartAmbient();
            BuildCanvas(); BuildBackground();
            FX.Create(worldLayer.parent, shakeRoot, topLayer);
            titlePill = new Pill(hudLayer, "BELOHNUNGS-LABOR", UIKit.P(0, 74), 30, KZArt.PanelBg, KZArt.White, KZArt.Circle(), KZArt.Cyan);
            PlaceTitlePill();
            hint = UIKit.Txt(hudLayer, "1  ZUFALL   ·   2  KÖNNEN   ·   ESC  MENÜ   ·   M  TON", 20, UIKit.P(1880, 1052), new Color(KZArt.Muted.r, KZArt.Muted.g, KZArt.Muted.b, 0.7f), null, TextAnchor.MiddleRight);
            cursor = UIKit.Img(topLayer, KZArt.Crosshair(), new Vector2(64, 64), Vector2.zero, KZArt.White, "cursor"); cursor.enabled = false;
            title = gameObject.AddComponent<TitleMode>(); random = gameObject.AddComponent<RandomMode>(); skill = gameObject.AddComponent<SkillMode>();
            spillNow = spillTarget = new Color(1f, 0.31f, 0.72f, 0.22f);
            Enter(title, true);
        }

        void BuildCanvas()
        {
            var go = new GameObject("Canvas", typeof(RectTransform)); go.transform.SetParent(transform, false);
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = 10;
            var sc = go.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
            canvasRt = (RectTransform)go.transform;
            bgLayer = UIKit.Stretch(canvasRt, "Hintergrund");
            shakeRoot = UIKit.Stretch(canvasRt, "Wackeln");
            worldLayer = UIKit.Stretch(shakeRoot, "Spiel");
            UIKit.Stretch(shakeRoot, "FX-Ebene");
            hudLayer = UIKit.Stretch(canvasRt, "HUD");
            topLayer = UIKit.Stretch(canvasRt, "Oben");
            fade = UIKit.Img(topLayer, null, Vector2.zero, Vector2.zero, new Color(KZArt.Night0.r, KZArt.Night0.g, KZArt.Night0.b, 1f), "Blende");
            var f = fade.rectTransform; f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero;
        }
        public RectTransform Hud { get { return hudLayer; } }
        public RectTransform World { get { return worldLayer; } }

        void BuildBackground()
        {
            var g = UIKit.Img(bgLayer, KZArt.VGradient(KZArt.Night0, KZArt.Night1), Vector2.zero, Vector2.zero, Color.white, "Verlauf");
            var r = g.rectTransform; r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
            spill = UIKit.Img(bgLayer, KZArt.Glow(), new Vector2(2300, 2300), UIKit.P(1730, 1130), new Color(1f, 0.31f, 0.72f, 0.22f), "Farblicht");
            Color[] layerCols = { KZArt.Hex("#110d5e"), KZArt.Hex("#161172"), KZArt.Hex("#1c1686") };
            var rng = new System.Random(42);
            for (int li = 0; li < 3; li++)
                for (int i = 0; i < 8; i++)
                {
                    float x = (float)rng.NextDouble() * 1920f, y = (float)rng.NextDouble() * 1080f, s = (240f + (float)rng.NextDouble() * 520f) * (1f + li * 0.3f);
                    var im = UIKit.Img(bgLayer, KZArt.Blob(rng.Next(0, 6)), new Vector2(s, s), UIKit.P(x, y), layerCols[li], "Form");
                    im.rectTransform.localEulerAngles = new Vector3(0, 0, (float)rng.NextDouble() * 360f);
                    blobs.Add(new Blob { rt = im.rectTransform, home = im.rectTransform.anchoredPosition, layer = li, seed = (float)rng.NextDouble() * 100f });
                }
            for (int i = 0; i < 46; i++)
            {
                float sz = 3f + (float)rng.NextDouble() * 4f;
                var st = UIKit.Img(bgLayer, KZArt.Circle(), new Vector2(sz, sz), UIKit.P((float)rng.NextDouble() * 1920f, (float)rng.NextDouble() * 1080f), new Color(1, 1, 1, 0.3f), "Stern");
                stars.Add(st); starData.Add(new Vector3(10f + 20f * (float)rng.NextDouble(), 0.15f + 0.3f * (float)rng.NextDouble(), (float)rng.NextDouble() * 10f));
            }
        }

        void PlaceTitlePill() { titlePill.root.anchoredPosition = UIKit.P(40 + titlePill.Width / 2f, 74); }
        public void SetTitle(string s, Sprite icon, Color iconCol)
        {
            titlePill.SetText(s); titlePill.icon.sprite = icon; titlePill.icon.color = iconCol; PlaceTitlePill(); Tween.Punch(titlePill.root, 0.15f, 0.3f);
        }

        // ---------- Moduswechsel mit 0,3-s-Blende ----------
        public void Switch(int which)
        {
            Mode m = which == 1 ? (Mode)random : which == 2 ? (Mode)skill : title;
            if (switching || m == current) return;
            switching = true; Synth.Play("whoosh", 0.5f);
            Tween.To(this, 0.16f, u => fade.color = new Color(KZArt.Night0.r, KZArt.Night0.g, KZArt.Night0.b, Ease.InOutQuad(u)), 0f, () => Enter(m, false));
        }
        void Enter(Mode m, bool first)
        {
            if (current != null) current.Exit();
            current = m; m.Enter(worldLayer);
            if (m == title) SetTitle("BELOHNUNGS-LABOR", KZArt.Circle(), KZArt.Cyan); else SetTitle(m.Title, m.Icon, Color.white);
            var a = m.Accent; spillTarget = new Color(a.r, a.g, a.b, 0.26f);
            Tween.To(this, first ? 0.6f : 0.3f, u => fade.color = new Color(KZArt.Night0.r, KZArt.Night0.g, KZArt.Night0.b, 1f - Ease.OutCubic(u)), first ? 0.1f : 0f, () => switching = false);
        }

        void Update()
        {
            float t = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            Vector2 mouse; RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, InputX.MouseScreen, null, out mouse);
            // Hintergrund lebt: Formen treiben langsam, leichte Parallaxe zur Maus
            Vector2 par = new Vector2(Mathf.Clamp(mouse.x / 960f, -1, 1), Mathf.Clamp(mouse.y / 540f, -1, 1));
            foreach (var b in blobs)
            {
                float k = (b.layer + 1f);
                b.rt.anchoredPosition = b.home + new Vector2(Mathf.Sin(t * 0.15f + b.seed) * 6f * k, Mathf.Cos(t * 0.12f + b.seed * 2f) * 6f * k) - par * (4f + 7f * b.layer);
            }
            for (int i = 0; i < stars.Count; i++)
            {
                var d = starData[i]; var rt = stars[i].rectTransform; var p = rt.anchoredPosition; p.y += d.x * dt; if (p.y > 560f) p.y -= 1120f; rt.anchoredPosition = p;
                UIKit.Fill(stars[i], d.y * (0.7f + 0.3f * Mathf.Sin(t * 1.7f + d.z)));
            }
            spillNow = Color.Lerp(spillNow, spillTarget, 1f - Mathf.Exp(-dt * 3f)); spill.color = spillNow;

            // globale Tasten
            if (!switching)
            {
                if (InputX.Down(Key2.One)) Switch(1);
                else if (InputX.Down(Key2.Two)) Switch(2);
                else if (InputX.Down(Key2.Escape)) Switch(0);
                else if (InputX.Down(Key2.Tab)) Switch(current == random ? 2 : 1);
            }
            if (InputX.Down(Key2.M)) { Synth.Muted = !Synth.Muted; Synth.SetAmbient(!Synth.Muted); FX.FloatText(UIKit.P(1760, 1000), Synth.Muted ? "TON AUS" : "TON AN", KZArt.Soft, 28f, 40f); }

            bool click = InputX.ClickDown && !switching;
            if (current != null) current.Tick(FX.Dt, mouse, click);

            // eigenes Fadenkreuz im Können-Modus
            bool hide = current != null && current.HideCursor;
            cursor.enabled = hide; Cursor.visible = !hide;
            if (hide) { cursor.rectTransform.anchoredPosition = mouse; cursor.rectTransform.localScale = Vector3.Lerp(cursor.rectTransform.localScale, Vector3.one, 1f - Mathf.Exp(-dt * 14f)); if (click) cursor.rectTransform.localScale = Vector3.one * 0.7f; }
        }
        public void CursorKick(Color c) { if (cursor) { cursor.color = c; Tween.To(cursor, 0.25f, u => { if (cursor) cursor.color = Color.Lerp(c, Color.white, u); }); } }
        void OnDisable() { Cursor.visible = true; }
    }

    // ======================= TITELBILDSCHIRM =======================
    public class TitleMode : Mode
    {
        public override string Title { get { return "BELOHNUNGS-LABOR"; } }
        public override Color Accent { get { return KZArt.Hex("#ff4fb8"); } }
        public override Sprite Icon { get { return KZArt.Circle(); } }
        OrbView zu, ko; Text prompt; int hover = -1; float t0;

        protected override void Build()
        {
            t0 = Time.unscaledTime;
            var title = FX.Stamp(root, "BELOHNUNGS-LABOR", UIKit.P(960, 225), KZArt.Yellow, 104, -2f, 0f);
            title.rectTransform.anchoredPosition = UIKit.P(960, 225);
            var sub = UIKit.Txt(root, "Zufall oder Können – was hält dich länger am Bildschirm?", 38, UIKit.P(960, 335), KZArt.Soft);
            UIKit.Fill(sub, 0); Tween.To(sub, 0.4f, u => { if (sub) UIKit.Fill(sub, 0.9f * u); }, 0.25f);
            zu = new OrbView(root, UIKit.P(600, 600), 330, KZArt.Cyan, KZArt.Hex("#3a2fd8"), KZArt.Cyan, KZArt.Dice(), 0.42f);
            ko = new OrbView(root, UIKit.P(1320, 600), 330, KZArt.Orange, KZArt.Pink, KZArt.Hex("#ff8a3d"), KZArt.Target(), 0.5f);
            Tween.PopIn(zu.root, 0.3f, 0.45f, 1.8f); Tween.PopIn(ko.root, 0.42f, 0.45f, 1.8f);
            var p1 = new Pill(root, "ZUFALLS-MODUS  [1]", UIKit.P(600, 835), 34, KZArt.Cyan, KZArt.Deep);
            var p2 = new Pill(root, "KÖNNEN-MODUS  [2]", UIKit.P(1320, 835), 34, KZArt.Orange, KZArt.Deep);
            Tween.PopIn(p1.root, 0.5f); Tween.PopIn(p2.root, 0.6f);
            var d1 = UIKit.Txt(root, "Kiste öffnen – das Glück entscheidet", 28, UIKit.P(600, 905), KZArt.Muted);
            var d2 = UIKit.Txt(root, "Ziele treffen – du entscheidest", 28, UIKit.P(1320, 905), KZArt.Muted);
            UIKit.Fill(d1, 0); UIKit.Fill(d2, 0); Tween.To(d1, 0.4f, u => { if (d1) { UIKit.Fill(d1, u); UIKit.Fill(d2, u); } }, 0.7f);
            prompt = UIKit.Txt(root, "K L I C K E   E I N E   K U G E L", 24, UIKit.P(960, 990), KZArt.Soft);
            Synth.Play("pop", 0.4f, 1f, -0.4f); Tween.Delay(root, 0.12f, () => Synth.Play("pop", 0.4f, 1.2f, 0.4f));
            hover = -1;
        }
        public override void Tick(float dt, Vector2 mouse, bool click)
        {
            if (root == null) return;
            float t = Time.unscaledTime - t0;
            int h = -1;
            if (Vector2.Distance(mouse, zu.root.anchoredPosition) < 175f) h = 0; else if (Vector2.Distance(mouse, ko.root.anchoredPosition) < 175f) h = 1;
            if (h != hover && h >= 0) Synth.Play("hover", 0.35f, h == 0 ? 1f : 1.12f);
            hover = h;
            Anim(zu, t, 0f, h == 0, dt); Anim(ko, t, 1.3f, h == 1, dt);
            if (zu.icon) zu.icon.rectTransform.localEulerAngles = new Vector3(0, 0, Mathf.Sin(t * 1.4f) * 14f);
            if (ko.icon) ko.icon.rectTransform.localScale = Vector3.one * (1f + 0.04f * Mathf.Sin(t * 3f));
            UIKit.Fill(prompt, 0.5f + 0.5f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI * 2f / 1.6f)));
            if (click && h >= 0) { Synth.Play("popHi", 0.5f); FX.Burst(h == 0 ? zu.root.anchoredPosition : ko.root.anchoredPosition, h == 0 ? new[] { KZArt.Cyan, KZArt.White } : new[] { KZArt.Orange, KZArt.Pink }, 18); Game.I.Switch(h + 1); }
        }
        void Anim(OrbView o, float t, float phase, bool hov, float dt)
        {
            if (t < 0.95f) return; // Pop-In nicht überschreiben
            float target = hov ? 1.12f : 1f; float s = Mathf.Lerp(o.root.localScale.x, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
            o.root.localScale = Vector3.one * s;
            var p = o.root.anchoredPosition; p.y = UIKit.P(0, 600).y + Mathf.Sin(t * 2.2f + phase) * 8f; o.root.anchoredPosition = p;
            var gc = o.glow.color; gc.a = Mathf.Lerp(gc.a, hov ? 0.95f : o.baseGlow, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 8f)); o.glow.color = gc;
        }
    }
}
