using Axiom.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// Living pixel-art rocket exhaust: a layered flame (white core, yellow, orange, red rim) that flickers
    /// between hand-made-looking frames and stretches with thrust, a breathing glow, flying embers and soft smoke.
    /// Turbo turns the flame blue. Add it to the rocket's "Flame" glow image and call Init.
    /// </summary>
    [NoAutoStaticsCleanup] // only constant palettes and sizes
    public class RocketFlame : MonoBehaviour
    {
        /// <summary>0..1: 0 = idle on the launch pad, 1 = flying.</summary>
        public float Power = 0.35f;
        /// <summary>0..1: extra push while the rocket steers.</summary>
        public float Thrust;
        /// <summary>0..1: turbo (blue flame, long and bright).</summary>
        public float Boost;

        const int W = 30, H = 15, Frames = 4;
        static readonly Vector2 BaseSize = new Vector2(132f, 66f);

        Image glow, flame;
        RectTransform flameRt, tip, nozzle;
        Sprite[] warm, blue;
        Color glowColor;
        float frameTimer, emberAcc, smokeAcc, seed;
        int frame;

        public void Init(float nozzleX)
        {
            glow = GetComponent<Image>();
            glowColor = glow.color;
            var breathe = GetComponent<Breathe>();
            if (breathe != null) Destroy(breathe);

            var rt = (RectTransform)transform;
            rt.anchoredPosition = new Vector2(nozzleX - 60f, 0f);
            rt.sizeDelta = new Vector2(220f, 120f);

            seed = Random.Range(0f, 100f);
            var rnd = new System.Random(Random.Range(0, int.MaxValue));
            warm = new Sprite[Frames];
            blue = new Sprite[Frames];
            for (int f = 0; f < Frames; f++)
            {
                int s = rnd.Next();
                warm[f] = MakeFrame(f, new System.Random(s), WarmPalette);
                blue[f] = MakeFrame(f, new System.Random(s), BluePalette);
            }

            // the flame is a child of the glow: it draws above the glow but still behind the rocket body
            flame = UIKit.CreateImage(rt, "Fire", warm[0], Color.white);
            flame.raycastTarget = false;
            flameRt = flame.rectTransform;
            flameRt.anchorMin = flameRt.anchorMax = new Vector2(0.5f, 0.5f);
            flameRt.pivot = new Vector2(1f, 0.5f); // grows to the left, out of the nozzle
            flameRt.anchoredPosition = new Vector2(60f + 10f, 0f); // tucked a little under the body
            flameRt.sizeDelta = BaseSize;

            tip = UIKit.CreateRect("Tip", flameRt);
            tip.anchorMin = tip.anchorMax = new Vector2(0.15f, 0.5f);
            tip.anchoredPosition = Vector2.zero;
            nozzle = UIKit.CreateRect("Nozzle", flameRt);
            nozzle.anchorMin = nozzle.anchorMax = new Vector2(0.85f, 0.5f);
            nozzle.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            if (flame == null) return;
            float dt = Time.deltaTime;
            float t = Time.time;

            // flicker: swap pixel frames at an uneven pace, like a hand-animated sprite
            frameTimer -= dt;
            if (frameTimer <= 0f)
            {
                frameTimer = Random.Range(0.045f, 0.075f);
                frame = (frame + 1 + Random.Range(0, Frames - 1)) % Frames;
            }
            flame.sprite = (Boost > 0.5f ? blue : warm)[frame];

            float n1 = Mathf.PerlinNoise(t * 9f, seed) - 0.5f;
            float n2 = Mathf.PerlinNoise(seed, t * 13f) - 0.5f;
            float length = (0.45f + 0.55f * Power) * (1f + 0.45f * Thrust + 0.75f * Boost) + n1 * 0.28f;
            float width = (0.7f + 0.3f * Power) * (1f + 0.15f * Boost) + n2 * 0.12f;
            flameRt.sizeDelta = new Vector2(BaseSize.x * length, BaseSize.y * width);

            var gc = Boost > 0.5f ? new Color(0.45f, 0.75f, 1f, glowColor.a) : glowColor;
            gc.a = glowColor.a * Mathf.Clamp01(0.45f + 0.35f * Power + 0.3f * Boost + n2 * 0.5f);
            glow.color = gc;
            float gs = 0.8f + 0.25f * length;
            glow.rectTransform.localScale = new Vector3(gs, 0.85f + 0.2f * width, 1f);

            Emit(dt);
        }

        void Emit(float dt)
        {
            var fx = UIParticles.Front;
            if (fx == null || Power <= 0.01f) return;

            Vector2 a = Fx.PosOf(nozzle), b = Fx.PosOf(tip);
            bool turbo = Boost > 0.5f;

            emberAcc += dt * (12f + 45f * Power + 50f * Thrust + 70f * Boost);
            while (emberAcc >= 1f)
            {
                emberAcc -= 1f;
                var pos = Vector2.Lerp(a, b, Random.Range(0.3f, 1f)) + new Vector2(0f, Random.Range(-14f, 14f));
                var c0 = turbo
                    ? Color.Lerp(new Color(0.75f, 0.95f, 1f), new Color(0.4f, 0.7f, 1f), Random.value)
                    : Color.Lerp(new Color(1f, 0.93f, 0.5f), new Color(1f, 0.6f, 0.22f), Random.value);
                var c1 = turbo ? new Color(0.55f, 0.4f, 1f, 0f) : new Color(0.9f, 0.25f, 0.25f, 0f);
                float s = Random.Range(6f, 12f);
                fx.Emit(pos, null, new Vector2(s, s),
                    new Vector2(-Random.Range(280f, 620f), Random.Range(-80f, 80f)),
                    Random.Range(0.25f, 0.55f), c0, c1, 1f, 0.2f, 0f, 1.5f);
            }

            smokeAcc += dt * (3f + 8f * Power);
            while (smokeAcc >= 1f)
            {
                smokeAcc -= 1f;
                var pos = b + new Vector2(Random.Range(-20f, 10f), Random.Range(-10f, 10f));
                var c0 = turbo ? new Color(0.7f, 0.8f, 1f, 0.22f) : new Color(0.8f, 0.72f, 0.92f, 0.26f);
                float s = Random.Range(34f, 52f);
                fx.Emit(pos, FxArt.Glow, new Vector2(s, s),
                    new Vector2(-Random.Range(220f, 380f), Random.Range(-35f, 35f)),
                    Random.Range(0.8f, 1.3f), c0, new Color(c0.r, c0.g, c0.b, 0f), 0.5f, 1.9f, 0f, 0.6f);
            }
        }

        // ---------- pixel frames ----------

        static readonly Color[] WarmPalette =
        {
            new Color(1f, 0.98f, 0.88f),  // core
            new Color(1f, 0.86f, 0.36f),  // yellow
            new Color(1f, 0.56f, 0.2f),   // orange
            new Color(0.93f, 0.3f, 0.27f) // red rim
        };

        static readonly Color[] BluePalette =
        {
            new Color(0.96f, 1f, 1f),
            new Color(0.6f, 0.92f, 1f),
            new Color(0.35f, 0.62f, 1f),
            new Color(0.5f, 0.38f, 0.95f)
        };

        static Sprite MakeFrame(int f, System.Random rnd, Color[] pal)
        {
            var px = new Color[W * H];
            float len = 0.78f + 0.22f * (float)rnd.NextDouble();
            float phase = (float)rnd.NextDouble() * 6.28f;
            float cy = H * 0.5f;

            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float d = (W - 1 - x) / (float)(W - 1); // 0 at the nozzle (right), 1 at the far tip
                if (d > len) continue;
                float t = d / len;
                float half = cy * (0.82f + 0.18f * Mathf.Sin(t * Mathf.PI)) * (1f - Mathf.Pow(t, 1.7f))
                             + Mathf.Sin(t * 11f + phase) * 0.7f * t;
                float dy = Mathf.Abs(y + 0.5f - cy);
                if (half <= 0.3f || dy > half) continue;

                float u = Mathf.Max(t * 0.95f, dy / half);
                if (((x + y + f) & 1) == 1) u += 0.06f; // checkerboard dither between bands
                int band = u < 0.33f ? 0 : u < 0.56f ? 1 : u < 0.8f ? 2 : 3;
                px[y * W + x] = pal[band];
            }

            // a few loose pixels breaking off the tip
            int loose = 3 + rnd.Next(3);
            for (int i = 0; i < loose; i++)
            {
                int x = rnd.Next(0, Mathf.Max(1, (int)(W * (1f - len)) + 3));
                int y = Mathf.Clamp((int)cy + rnd.Next(-3, 3), 0, H - 1);
                px[y * W + x] = pal[2 + rnd.Next(2)];
            }

            return PixelArt.ToSprite(px, W, H);
        }
    }
}
