// Belohnungs-Labor · UI-Bausteine (Canvas, Bilder, Text, Pillen). Koordinaten wie im Video: x 0..1920 von links, y 0..1080 von oben.
using UnityEngine;
using UnityEngine.UI;

namespace BelohnungsLabor
{
    public static class UIKit
    {
        static Font inter, bungee;
        public static Font Inter { get { if (inter == null) inter = LoadFont("BelohnungsLabor/Inter-800"); return inter; } }
        public static Font Bungee { get { if (bungee == null) bungee = LoadFont("BelohnungsLabor/Bungee-Regular"); return bungee; } }
        static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            if (f != null) return f;
            Debug.LogWarning("[Belohnungs-Labor] Schrift nicht gefunden: Resources/" + path + ".ttf – nutze Standardschrift.");
            try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { f = null; }
            if (f == null) { try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { f = null; } }
            return f;
        }

        /// Video-Koordinaten (oben links = 0,0) → Canvas-Koordinaten (Mitte = 0,0, y nach oben)
        public static Vector2 P(float x, float y) { return new Vector2(x - 960f, 540f - y); }

        public static RectTransform Node(Transform parent, string name, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos; return rt;
        }
        public static RectTransform Stretch(Transform parent, string name)
        {
            var rt = Node(parent, name, Vector2.zero, Vector2.zero);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; return rt;
        }
        public static Image Img(Transform parent, Sprite sprite, Vector2 size, Vector2 pos, Color color, string name = "img")
        {
            var rt = Node(parent, name, size, pos);
            var im = rt.gameObject.AddComponent<Image>(); im.sprite = sprite; im.color = color; im.raycastTarget = false; return im;
        }
        /// abgerundetes Rechteck mit beliebigem Radius
        public static Image Round(Transform parent, Vector2 size, Vector2 pos, Color color, float radius, string name = "round")
        {
            var im = Img(parent, KZArt.RoundRect(), size, pos, color, name);
            im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 64f / Mathf.Max(1f, radius); return im;
        }
        public static Text Txt(Transform parent, string s, float size, Vector2 pos, Color color, Font font = null, TextAnchor align = TextAnchor.MiddleCenter, string name = "txt")
        {
            var rt = Node(parent, name, new Vector2(1600, size * 1.6f), pos);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font ?? Inter; t.fontSize = Mathf.RoundToInt(size); t.color = color; t.alignment = align; t.text = s;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            t.supportRichText = false;
            if (align == TextAnchor.MiddleLeft || align == TextAnchor.UpperLeft || align == TextAnchor.LowerLeft) { rt.pivot = new Vector2(0f, 0.5f); }
            if (align == TextAnchor.MiddleRight || align == TextAnchor.UpperRight || align == TextAnchor.LowerRight) { rt.pivot = new Vector2(1f, 0.5f); }
            return t;
        }
        /// dicker dunkler Rand für Stempel-Schrift (wie im Video)
        public static void Stroke(Text t, Color c, float w)
        {
            foreach (var d in new[] { w * 0.5f, w })
            {
                var o = t.gameObject.AddComponent<Outline>(); o.effectColor = c; o.effectDistance = new Vector2(d, -d); o.useGraphicAlpha = true;
            }
        }
        public static void Fill(Graphic g, float alpha) { var c = g.color; c.a = alpha; g.color = c; }
    }

    /// Glänzende Pille mit Text (optional mit Symbol), passt die Breite automatisch an.
    public class Pill
    {
        public RectTransform root; public Image bg; public Text label; public Image icon, shine, border;
        float size; bool hasIcon;
        public Pill(Transform parent, string text, Vector2 pos, float size, Color bgColor, Color fg, Sprite iconSprite = null, Color? iconColor = null, Color? borderColor = null)
        {
            this.size = size; hasIcon = iconSprite != null; bgA = bgColor.a;
            root = UIKit.Node(parent, "pill", new Vector2(100, size * 1.9f), pos);
            if (borderColor.HasValue) border = UIKit.Round(root, Vector2.zero, Vector2.zero, borderColor.Value, size * 0.95f + 4, "border");
            bg = UIKit.Round(root, Vector2.zero, Vector2.zero, bgColor, size * 0.95f, "bg");
            shine = UIKit.Round(root, new Vector2(Mathf.Min(60, size * 1.6f), 5), Vector2.zero, new Color(1, 1, 1, 0.35f), 3, "shine");
            label = UIKit.Txt(root, text, size, Vector2.zero, fg);
            if (hasIcon) icon = UIKit.Img(root, iconSprite, new Vector2(size * 0.9f, size * 0.9f), Vector2.zero, iconColor ?? Color.white, "icon");
            SetText(text);
        }
        public void SetText(string s)
        {
            label.text = s;
            float tw = label.preferredWidth, iw = hasIcon ? size * 1.3f : 0f, w = tw + iw + size * 1.4f, h = size * 1.9f;
            root.sizeDelta = new Vector2(w, h);
            bg.rectTransform.sizeDelta = new Vector2(w, h);
            if (border != null) border.rectTransform.sizeDelta = new Vector2(w + 8, h + 8);
            shine.rectTransform.anchoredPosition = new Vector2(-w / 2 + h * 0.45f + shine.rectTransform.sizeDelta.x / 2, h / 2 - 9);
            label.rectTransform.anchoredPosition = new Vector2(iw / 2, 1);
            if (hasIcon) icon.rectTransform.anchoredPosition = new Vector2(-w / 2 + size * 0.7f + iw * 0.4f, 0);
        }
        public float Width { get { return root.sizeDelta.x; } }
        public void SetAlpha(float a)
        {
            foreach (var g in root.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a = g == shine ? 0.35f * a : (g == bg ? Mathf.Min(1f, bgA) * a : a); g.color = c; }
        }
        float bgA = 1f;
        public void SetBg(Color c) { bgA = c.a; bg.color = c; }
    }
}
