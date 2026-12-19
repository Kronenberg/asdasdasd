using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Lightweight particle system for uGUI: pooled Images moved every frame.
    /// Two layers exist: Back (behind all screens, for comets) and Front (above everything, for bursts and confetti).
    /// Positions are in the layer's local space (reference pixels from the screen centre).
    /// </summary>
    [AutoStaticsCleanup] // layer references are reset on every Play
    public partial class UIParticles : MonoBehaviour
    {
        public static UIParticles Front { get; private set; }
        public static UIParticles Back { get; private set; }

        const int MaxLive = 900;

        struct Particle
        {
            public RectTransform Rt;
            public Image Img;
            public Vector2 Pos, Vel;
            public float Gravity, Drag, Age, Life, Rot, Spin, Scale0, Scale1;
            public Color Color0, Color1;
            public bool AlignToVelocity;
        }

        readonly List<Particle> live = new List<Particle>();
        readonly Stack<Image> pool = new Stack<Image>();

        public RectTransform Rect { get; private set; }

        public static void CreateLayers(RectTransform back, RectTransform front)
        {
            Back = back.gameObject.AddComponent<UIParticles>();
            Back.Rect = back;
            Front = front.gameObject.AddComponent<UIParticles>();
            Front.Rect = front;
        }

        /// <summary>Position of any UI element in this layer's local space.</summary>
        public Vector2 LocalPos(Transform t) => Rect.InverseTransformPoint(t.position);

        public void Emit(Vector2 pos, Sprite sprite, Vector2 size, Vector2 velocity, float life,
            Color color0, Color color1, float scale0 = 1f, float scale1 = 0f,
            float gravity = 0f, float drag = 0f, float rotation = 0f, float spin = 0f, bool alignToVelocity = false)
        {
            if (live.Count >= MaxLive) return;

            var img = pool.Count > 0 ? pool.Pop() : CreateImage();
            img.sprite = sprite;
            img.color = color0;
            img.gameObject.SetActive(true);
            var rt = img.rectTransform;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            rt.localScale = Vector3.one * scale0;
            rt.localRotation = Quaternion.Euler(0, 0, rotation);
            rt.SetAsLastSibling();

            live.Add(new Particle
            {
                Rt = rt, Img = img, Pos = pos, Vel = velocity, Life = Mathf.Max(0.01f, life),
                Gravity = gravity, Drag = drag, Rot = rotation, Spin = spin,
                Scale0 = scale0, Scale1 = scale1, Color0 = color0, Color1 = color1,
                AlignToVelocity = alignToVelocity,
            });
        }

        Image CreateImage()
        {
            var rt = UIKit.CreateRect("Particle", Rect);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            return img;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var p = live[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    p.Img.gameObject.SetActive(false);
                    pool.Push(p.Img);
                    live.RemoveAt(i);
                    continue;
                }

                p.Vel.y -= p.Gravity * dt;
                if (p.Drag > 0f) p.Vel *= Mathf.Max(0f, 1f - p.Drag * dt);
                p.Pos += p.Vel * dt;
                p.Rot = p.AlignToVelocity ? Mathf.Atan2(p.Vel.y, p.Vel.x) * Mathf.Rad2Deg : p.Rot + p.Spin * dt;

                float t = p.Age / p.Life;
                p.Rt.anchoredPosition = p.Pos;
                p.Rt.localRotation = Quaternion.Euler(0, 0, p.Rot);
                p.Rt.localScale = Vector3.one * Mathf.Lerp(p.Scale0, p.Scale1, t);
                p.Img.color = Color.Lerp(p.Color0, p.Color1, t);
                live[i] = p;
            }
        }
    }

    /// <summary>Ready-made effects built on UIParticles.</summary>
    [NoAutoStaticsCleanup] // only a constant colour palette
    public static class Fx
    {
        static readonly Color[] ConfettiColors =
        {
            new Color(1f, 0.78f, 0.22f), new Color(0.32f, 0.86f, 0.45f), new Color(0.35f, 0.6f, 1f),
            new Color(1f, 0.45f, 0.55f), new Color(0.75f, 0.5f, 1f), new Color(0.3f, 0.9f, 0.95f),
        };

        static Color Clear(Color c) => new Color(c.r, c.g, c.b, 0f);
        static Vector2 Dir(float deg) => new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad));

        public static Vector2 PosOf(Transform t) => UIParticles.Front != null ? UIParticles.Front.LocalPos(t) : Vector2.zero;

        /// <summary>Twinkly star burst.</summary>
        public static void Sparkles(Vector2 pos, Color color, int count = 18, float speed = 420f)
        {
            var fx = UIParticles.Front;
            if (fx == null) return;
            for (int i = 0; i < count; i++)
            {
                var v = Dir(Random.Range(0f, 360f)) * Random.Range(speed * 0.35f, speed);
                float s = Random.Range(26f, 56f);
                var c = Color.Lerp(color, Color.white, Random.Range(0f, 0.6f));
                fx.Emit(pos, FxArt.Sparkle, new Vector2(s, s), v, Random.Range(0.5f, 0.9f), c, Clear(c),
                    1f, 0.1f, 0f, 3.5f, Random.Range(0f, 90f), Random.Range(-200f, 200f));
            }
            fx.Emit(pos, FxArt.Glow, new Vector2(220, 220), Vector2.zero, 0.35f,
                new Color(color.r, color.g, color.b, 0.8f), Clear(color), 0.4f, 1.4f);
        }

        /// <summary>Expanding ring, like a ripple in space.</summary>
        public static void Shockwave(Vector2 pos, Color color, float size = 300f)
        {
            var fx = UIParticles.Front;
            if (fx == null) return;
            fx.Emit(pos, UIKit.Ring, new Vector2(size, size), Vector2.zero, 0.55f,
                new Color(color.r, color.g, color.b, 0.9f), Clear(color), 0.2f, 1.3f);
            fx.Emit(pos, FxArt.ThinRing, new Vector2(size, size), Vector2.zero, 0.8f,
                new Color(1, 1, 1, 0.7f), new Color(1, 1, 1, 0f), 0.3f, 1.8f);
        }

        /// <summary>Small soft cloud, used for "oops" moments.</summary>
        public static void Puff(Vector2 pos, Color color, int count = 8)
        {
            var fx = UIParticles.Front;
            if (fx == null) return;
            for (int i = 0; i < count; i++)
            {
                var v = Dir(Random.Range(0f, 360f)) * Random.Range(60f, 180f);
                float s = Random.Range(60f, 110f);
                fx.Emit(pos, FxArt.Glow, new Vector2(s, s), v, Random.Range(0.4f, 0.6f),
                    new Color(color.r, color.g, color.b, 0.6f), Clear(color), 0.5f, 1.3f, 0f, 2f);
            }
        }

        /// <summary>One frame of a magic trail behind something being dragged.</summary>
        public static void Trail(Vector2 pos, Color color)
        {
            var fx = UIParticles.Front;
            if (fx == null) return;
            var v = Dir(Random.Range(0f, 360f)) * Random.Range(10f, 60f);
            float s = Random.Range(14f, 30f);
            var c = Color.Lerp(color, Color.white, 0.5f);
            fx.Emit(pos + Random.insideUnitCircle * 20f, FxArt.Sparkle, new Vector2(s, s), v,
                Random.Range(0.35f, 0.6f), c, Clear(c), 1f, 0f, -40f, 1f, 0f, Random.Range(-180f, 180f));
        }

        /// <summary>Confetti fountain shooting up from a point.</summary>
        public static void ConfettiBurst(Vector2 pos, int count = 40)
        {
            Sfx.Play("sfx_confetti");
            var fx = UIParticles.Front;
            if (fx == null) return;
            for (int i = 0; i < count; i++)
            {
                var v = Dir(Random.Range(55f, 125f)) * Random.Range(500f, 1000f);
                var c = ConfettiColors[Random.Range(0, ConfettiColors.Length)];
                fx.Emit(pos, null, new Vector2(Random.Range(10f, 16f), Random.Range(18f, 28f)), v,
                    Random.Range(1.2f, 1.8f), c, Clear(c), 1f, 0.8f, 1400f, 1.2f,
                    Random.Range(0f, 360f), Random.Range(-720f, 720f));
            }
        }

        /// <summary>Confetti raining down over the whole screen.</summary>
        public static void ConfettiRain(int count = 140)
        {
            Sfx.Play("sfx_confetti");
            var fx = UIParticles.Front;
            if (fx == null) return;
            var size = fx.Rect.rect.size;
            for (int i = 0; i < count; i++)
            {
                var pos = new Vector2(Random.Range(-size.x * 0.5f, size.x * 0.5f), size.y * 0.5f + Random.Range(20f, 400f));
                var v = new Vector2(Random.Range(-120f, 120f), Random.Range(-500f, -250f));
                var c = ConfettiColors[Random.Range(0, ConfettiColors.Length)];
                fx.Emit(pos, null, new Vector2(Random.Range(10f, 16f), Random.Range(18f, 28f)), v,
                    Random.Range(2.4f, 3.4f), c, c, 1f, 0.9f, 120f, 0.2f,
                    Random.Range(0f, 360f), Random.Range(-540f, 540f));
            }
        }

        /// <summary>Hyperspace jump: light streaks fly out from the centre.</summary>
        public static void Warp(int count = 80)
        {
            Sfx.Play("sfx_whoosh");
            var fx = UIParticles.Front;
            if (fx == null) return;
            for (int i = 0; i < count; i++)
            {
                float ang = Random.Range(0f, 360f);
                var dir = Dir(ang);
                var c = Color.Lerp(Color.white, new Color(0.55f, 0.75f, 1f), Random.value);
                fx.Emit(dir * Random.Range(30f, 260f), FxArt.Streak, new Vector2(Random.Range(120f, 260f), 10f),
                    dir * Random.Range(1400f, 2600f), Random.Range(0.45f, 0.7f), c, Clear(c),
                    0.3f, 2.2f, 0f, -1.5f, ang, 0f, true);
            }
        }

        /// <summary>A shooting star crossing the sky (drawn behind all screens).</summary>
        public static void Comet()
        {
            var fx = UIParticles.Back;
            if (fx == null) return;
            var size = fx.Rect.rect.size;
            var start = new Vector2(Random.Range(-size.x * 0.55f, size.x * 0.2f), size.y * 0.5f + 40f);
            var v = new Vector2(Random.Range(0.75f, 1f), -Random.Range(0.3f, 0.55f)).normalized * Random.Range(900f, 1300f);
            var c = new Color(0.85f, 0.92f, 1f, 0.9f);
            fx.Emit(start, FxArt.Streak, new Vector2(Random.Range(220f, 340f), 9f), v, 1.8f, c,
                new Color(c.r, c.g, c.b, 0f), 1f, 1f, 0f, 0f, 0f, 0f, true);
        }
    }
}
