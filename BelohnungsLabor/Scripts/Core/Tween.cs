// Belohnungs-Labor · Mini-Tween-System + Easing (läuft in Echtzeit, unabhängig vom Hit-Stop).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace BelohnungsLabor
{
    public static class Ease
    {
        public static float OutBack(float x, float s = 1.70158f) { x = Mathf.Clamp01(x) - 1f; return x * x * ((s + 1f) * x + s) + 1f; }
        public static float OutCubic(float x) { x = 1f - Mathf.Clamp01(x); return 1f - x * x * x; }
        public static float InCubic(float x) { x = Mathf.Clamp01(x); return x * x * x; }
        public static float OutQuad(float x) { x = Mathf.Clamp01(x); return 1f - (1f - x) * (1f - x); }
        public static float InQuad(float x) { x = Mathf.Clamp01(x); return x * x; }
        public static float InOutQuad(float x) { x = Mathf.Clamp01(x); return x < 0.5f ? 2f * x * x : 1f - Mathf.Pow(-2f * x + 2f, 2f) / 2f; }
        public static float OutElastic(float x)
        {
            x = Mathf.Clamp01(x); if (x == 0 || x == 1) return x;
            return Mathf.Pow(2f, -10f * x) * Mathf.Sin((x * 10f - 0.75f) * (2f * Mathf.PI / 3f)) + 1f;
        }
        /// "Pop": 0 → 1 mit Überschwingen
        public static float Pop(float x, float s = 2.2f) { return OutBack(x, s); }
    }

    public class Tween : MonoBehaviour
    {
        class Job { public UnityEngine.Object owner; public bool hasOwner; public float start, dur; public Action<float> step; public Action done; }
        static Tween inst;
        readonly List<Job> jobs = new List<Job>(), add = new List<Job>();
        public static void Ensure(GameObject host) { if (inst == null) inst = host.AddComponent<Tween>(); }

        /// f(u) wird mit u = 0..1 aufgerufen; owner: wird er zerstört, endet der Tween still.
        public static void To(UnityEngine.Object owner, float dur, Action<float> f, float delay = 0f, Action done = null)
        {
            if (inst == null) { f(1f); if (done != null) done(); return; }
            inst.add.Add(new Job { owner = owner, hasOwner = owner != null, start = Time.unscaledTime + delay, dur = Mathf.Max(0.0001f, dur), step = f, done = done });
        }
        public static void Delay(UnityEngine.Object owner, float delay, Action a) { To(owner, 0.0001f, u => { }, delay, a); }

        void Update()
        {
            if (add.Count > 0) { jobs.AddRange(add); add.Clear(); }
            float now = Time.unscaledTime;
            for (int i = jobs.Count - 1; i >= 0; i--)
            {
                var j = jobs[i];
                if (j.hasOwner && j.owner == null) { jobs.RemoveAt(i); continue; }
                if (now < j.start) continue;
                float u = Mathf.Clamp01((now - j.start) / j.dur);
                try { j.step(u); } catch (Exception e) { Debug.LogException(e); jobs.RemoveAt(i); continue; }
                if (u >= 1f) { jobs.RemoveAt(i); if (j.done != null) { try { j.done(); } catch (Exception e) { Debug.LogException(e); } } }
            }
        }

        // ---------- häufige Animationen ----------
        public static void PopIn(RectTransform rt, float delay = 0f, float dur = 0.35f, float s = 2.0f, float target = 1f)
        {
            if (rt == null) return; rt.localScale = Vector3.zero;
            To(rt, dur, u => { if (rt) rt.localScale = Vector3.one * target * Ease.Pop(u, s); }, delay);
        }
        public static void Punch(RectTransform rt, float amount = 0.25f, float dur = 0.3f)
        {
            if (rt == null) return; Vector3 baseS = Vector3.one;
            To(rt, dur, u => { if (rt) rt.localScale = baseS * (1f + amount * Mathf.Sin(u * Mathf.PI) * (1f - u * 0.5f)); });
        }
        public static void PopOut(RectTransform rt, float delay = 0f, float dur = 0.2f, bool destroy = true)
        {
            if (rt == null) return; Vector3 s0 = rt.localScale;
            To(rt, dur, u => { if (rt) rt.localScale = s0 * (1f - Ease.InCubic(u)); }, delay, () => { if (destroy && rt) Destroy(rt.gameObject); });
        }
        public static void Move(RectTransform rt, Vector2 to, float dur, Func<float, float> ease = null, float delay = 0f)
        {
            if (rt == null) return; Vector2 from = rt.anchoredPosition; var e = ease ?? Ease.OutCubic;
            To(rt, dur, u => { if (rt) rt.anchoredPosition = Vector2.LerpUnclamped(from, to, e(u)); }, delay);
        }
    }
}
