using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Tiny coroutine-based tweens. The runner lives on the animated object itself,
    /// so animations stop automatically when the object is destroyed.
    /// One animation per channel (position / scale / color) at a time.
    /// </summary>
    public class Tween : MonoBehaviour
    {
        readonly Dictionary<string, Coroutine> running = new Dictionary<string, Coroutine>();

        static Tween On(Component c)
        {
            var t = c.GetComponent<Tween>();
            if (t == null) t = c.gameObject.AddComponent<Tween>();
            return t;
        }

        void Play(string channel, IEnumerator routine)
        {
            if (running.TryGetValue(channel, out var c) && c != null) StopCoroutine(c);
            running[channel] = StartCoroutine(routine);
        }

        static float EaseOut(float t) => 1f - Mathf.Pow(1f - t, 3f);

        /// <summary>Overshoots a little and settles: the classic "boing".</summary>
        static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f, c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        // ---------- public API ----------

        /// <summary>Stops a running animation channel ("pos", "scale", "color", "fade", "rot").</summary>
        public static void Stop(Component c, string channel)
        {
            var t = c.GetComponent<Tween>();
            if (t != null && t.running.TryGetValue(channel, out var co) && co != null)
            {
                t.StopCoroutine(co);
                t.running.Remove(channel);
            }
        }

        /// <summary>Scales from one value to another, optionally after a delay and with overshoot.</summary>
        public static void ScaleFromTo(Transform t, float from, float to, float duration, float delay = 0f, bool overshoot = true)
        {
            t.localScale = Vector3.one * from;
            On(t).Play("scale", ScaleFromToRoutine(t, from, to, duration, delay, overshoot));
        }

        /// <summary>Slides in from an offset to the current position (with overshoot).</summary>
        public static void MoveFrom(RectTransform rt, Vector2 offset, float duration, float delay = 0f)
        {
            Vector2 to = rt.anchoredPosition;
            rt.anchoredPosition = to + offset;
            On(rt).Play("pos", MoveBackRoutine(rt, to, duration, delay));
        }

        /// <summary>Flies along a curved path (like being thrown back).</summary>
        public static void MoveArc(RectTransform rt, Vector2 to, float height, float duration = 0.5f)
        {
            On(rt).Play("pos", ArcRoutine(rt, to, height, duration));
        }

        public static void Fade(CanvasGroup cg, float to, float duration, float delay = 0f, Action done = null)
        {
            On(cg).Play("fade", FadeRoutine(cg, to, duration, delay, done));
        }

        public static void Rotate(Transform t, float fromDeg, float toDeg, float duration, float delay = 0f)
        {
            t.localRotation = Quaternion.Euler(0, 0, fromDeg);
            On(t).Play("rot", RotateRoutine(t, fromDeg, toDeg, duration, delay));
        }

        public static void Move(RectTransform rt, Vector2 to, float duration = 0.25f)
        {
            On(rt).Play("pos", MoveRoutine(rt, to, duration));
        }

        public static void Shake(RectTransform rt, float duration = 0.35f, float amplitude = 18f)
        {
            On(rt).Play("pos", ShakeRoutine(rt, duration, amplitude));
        }

        public static void ScaleTo(Transform t, float target, float duration = 0.15f)
        {
            On(t).Play("scale", ScaleRoutine(t, target, duration));
        }

        /// <summary>Quick bounce: grows to peak, then settles back to 1.</summary>
        public static void Pop(Transform t, float peak = 1.2f, float duration = 0.3f)
        {
            On(t).Play("scale", PopRoutine(t, peak, duration));
        }

        /// <summary>Shows the flash colour, then fades back to the given colour.</summary>
        public static void Flash(Graphic g, Color flash, Color back, float duration = 0.5f)
        {
            On(g).Play("color", FlashRoutine(g, flash, back, duration));
        }

        /// <summary>Runs an action later. Cancelled if host is destroyed (e.g. the screen is closed).</summary>
        public static void Delay(Component host, float seconds, Action action)
        {
            On(host).StartCoroutine(DelayRoutine(seconds, action));
        }

        // ---------- routines ----------

        static IEnumerator MoveRoutine(RectTransform rt, Vector2 to, float duration)
        {
            Vector2 from = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOut(t / duration));
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        static IEnumerator ShakeRoutine(RectTransform rt, float duration, float amplitude)
        {
            Vector2 origin = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = 1f - t / duration;
                rt.anchoredPosition = origin + new Vector2(Mathf.Sin(t * 60f) * amplitude * k, 0f);
                yield return null;
            }
            rt.anchoredPosition = origin;
        }

        static IEnumerator ScaleRoutine(Transform tr, float target, float duration)
        {
            float from = tr.localScale.x;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                tr.localScale = Vector3.one * Mathf.Lerp(from, target, EaseOut(t / duration));
                yield return null;
            }
            tr.localScale = Vector3.one * target;
        }

        static IEnumerator PopRoutine(Transform tr, float peak, float duration)
        {
            float half = duration * 0.4f;
            for (float t = 0; t < half; t += Time.deltaTime)
            {
                tr.localScale = Vector3.one * Mathf.Lerp(1f, peak, EaseOut(t / half));
                yield return null;
            }
            float rest = duration - half;
            for (float t = 0; t < rest; t += Time.deltaTime)
            {
                tr.localScale = Vector3.one * Mathf.Lerp(peak, 1f, EaseOut(t / rest));
                yield return null;
            }
            tr.localScale = Vector3.one;
        }

        static IEnumerator FlashRoutine(Graphic g, Color flash, Color back, float duration)
        {
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                g.color = Color.Lerp(flash, back, t / duration);
                yield return null;
            }
            g.color = back;
        }

        static IEnumerator ScaleFromToRoutine(Transform tr, float from, float to, float duration, float delay, bool overshoot)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = overshoot ? EaseOutBack(t / duration) : EaseOut(t / duration);
                tr.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, k);
                yield return null;
            }
            tr.localScale = Vector3.one * to;
        }

        static IEnumerator MoveBackRoutine(RectTransform rt, Vector2 to, float duration, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            Vector2 from = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                rt.anchoredPosition = Vector2.LerpUnclamped(from, to, EaseOutBack(t / duration));
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        static IEnumerator ArcRoutine(RectTransform rt, Vector2 to, float height, float duration)
        {
            Vector2 from = rt.anchoredPosition;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float k = EaseOut(t / duration);
                Vector2 p = Vector2.Lerp(from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * height;
                rt.anchoredPosition = p;
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        static IEnumerator FadeRoutine(CanvasGroup cg, float to, float duration, float delay, Action done)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            float from = cg.alpha;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                cg.alpha = Mathf.Lerp(from, to, EaseOut(t / duration));
                yield return null;
            }
            cg.alpha = to;
            done?.Invoke();
        }

        static IEnumerator RotateRoutine(Transform tr, float fromDeg, float toDeg, float duration, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                tr.localRotation = Quaternion.Euler(0, 0, Mathf.LerpUnclamped(fromDeg, toDeg, EaseOutBack(t / duration)));
                yield return null;
            }
            tr.localRotation = Quaternion.Euler(0, 0, toDeg);
        }

        static IEnumerator DelayRoutine(float seconds, Action action)
        {
            yield return new WaitForSeconds(seconds);
            action();
        }
    }
}
