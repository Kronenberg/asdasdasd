using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// The "Cozy Dusk Pixel" background (Design/StyleGuide.md): a dithered dusk sky, pixel clouds, a spiral galaxy,
    /// twinkling stars and a landscape strip at the bottom (mountains, a lake, pines, an observatory, a lantern).
    /// Everything is painted in code at low resolution and shown with point filtering.
    /// </summary>
    public static class Scenery
    {
        const int SkyW = 160, SkyH = 90;
        const int LandW = 320, LandH = 180;

        static Color C(float r, float g, float b) => new Color(r, g, b);

        // ---------------- sky ----------------

        // ---------------- painted backgrounds ----------------
        // Optional art in Assets/Resources/Backgrounds/. If a file is missing, the code-drawn version is used.
        //   BackgroundMission.png - deep space, the bottom layer (seen alone while flying in Space Mission)
        //   Background.png        - dusk sky with the lake landscape, laid over it on all other screens

        //   BackgroundOrder/Find/Quiz.png - per-mode backgrounds, shown over Background.png (GameHub.NewScreen)

        public static Sprite LoadBackground(string name) => Resources.Load<Sprite>("Backgrounds/" + name);

        /// <summary>Full-screen picture that keeps its aspect and covers the whole screen (edges may be cropped).</summary>
        public static Image FullScreen(RectTransform parent, string name, Sprite sprite)
        {
            var img = UIKit.CreateImage(parent, name, sprite, Color.white);
            img.raycastTarget = false;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            var fit = img.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = sprite.rect.width / sprite.rect.height;
            return img;
        }

        /// <summary>
        /// The painted dusk background with the landscape, or null if there is no Background.png.
        /// Returns its root so the hub can fade it out (Space Mission) like the code-drawn landscape.
        /// </summary>
        public static RectTransform BuildPaintedScenery(RectTransform parent)
        {
            var sprite = LoadBackground("Background");
            if (sprite == null) return null;

            var root = UIKit.CreateRect("PaintedScenery", parent).Stretch();
            var img = FullScreen(root, "Background", sprite);

            // warm pulsing glow on the lantern and the observatory windows (positions in the picture, 0..1)
            AddLight(img.rectTransform, new Vector2(0.212f, 0.08f), 110f);
            AddLight(img.rectTransform, new Vector2(0.838f, 0.14f), 170f);
            return root;
        }

        public static void BuildSky(RectTransform parent)
        {
            var space = LoadBackground("BackgroundMission");
            if (space != null)
            {
                FullScreen(parent, "Sky", space);
                return;
            }

            var sky = UIKit.CreateImage(parent, "Sky", MakeSky(), Color.white);
            sky.rectTransform.Stretch();

            // galaxy, squashed into an ellipse and slowly turning
            var holder = UIKit.CreateRect("GalaxyHolder", parent).Anchor(new Vector2(0.82f, 0.82f), Vector2.zero, new Vector2(300, 300));
            holder.localScale = new Vector3(1f, 0.55f, 1f);
            holder.localRotation = Quaternion.Euler(0, 0, -20f);
            var galaxy = UIKit.CreateImage(holder, "Galaxy", MakeGalaxy(64), new Color(1, 1, 1, 0.9f));
            galaxy.rectTransform.Stretch();
            galaxy.gameObject.AddComponent<Spinner>().DegreesPerSecond = -3f;

            BuildStars(parent);
            BuildClouds(parent);
        }

        static Sprite MakeSky()
        {
            var stops = new[]
            {
                (t: 0.00f, c: C(0.96f, 0.72f, 0.62f)),
                (t: 0.20f, c: C(0.86f, 0.56f, 0.66f)),
                (t: 0.40f, c: C(0.47f, 0.37f, 0.64f)),
                (t: 0.68f, c: C(0.25f, 0.23f, 0.47f)),
                (t: 1.00f, c: C(0.14f, 0.14f, 0.32f)),
            };
            var px = new Color[SkyW * SkyH];
            for (int y = 0; y < SkyH; y++)
            {
                float t = (y + 0.5f) / SkyH;
                Color c = stops[stops.Length - 1].c;
                for (int i = 0; i < stops.Length - 1; i++)
                {
                    if (t > stops[i + 1].t) continue;
                    c = Color.Lerp(stops[i].c, stops[i + 1].c, (t - stops[i].t) / (stops[i + 1].t - stops[i].t));
                    break;
                }
                for (int x = 0; x < SkyW; x++)
                {
                    float d = PixelArt.Dither(x, y) - 0.5f;
                    const float levels = 14f;
                    px[y * SkyW + x] = new Color(
                        Mathf.Round(c.r * levels + d) / levels,
                        Mathf.Round(c.g * levels + d) / levels,
                        Mathf.Round(c.b * levels + d) / levels, 1f);
                }
            }
            return PixelArt.ToSprite(px, SkyW, SkyH);
        }

        static Sprite MakeGalaxy(int s)
        {
            var px = new Color[s * s];
            float half = s * 0.5f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f - half) / half, dy = (y + 0.5f - half) / half;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 1f) continue;
                float ang = Mathf.Atan2(dy, dx);
                // two logarithmic spiral arms
                float arm = 0f;
                for (int k = 0; k < 2; k++)
                {
                    float target = 3.2f * Mathf.Log(r + 0.05f) + k * Mathf.PI;
                    float diff = Mathf.Repeat(ang - target + Mathf.PI, Mathf.PI * 2f) - Mathf.PI;
                    arm = Mathf.Max(arm, Mathf.Exp(-diff * diff * 3.5f));
                }
                float core = Mathf.Exp(-r * r * 30f);
                float v = Mathf.Clamp01(arm * (1f - r) * 1.2f + core * 1.3f);
                if (v < 0.12f + PixelArt.Dither(x, y) * 0.25f) continue;
                Color c = Color.Lerp(C(0.62f, 0.5f, 0.88f), C(1f, 0.86f, 0.82f), Mathf.Clamp01(v * 1.2f));
                if (core > 0.5f) c = C(1f, 0.95f, 0.85f);
                px[y * s + x] = c;
            }
            return PixelArt.ToSprite(px, s, s);
        }

        static void BuildStars(RectTransform parent)
        {
            // little square pixels
            for (int i = 0; i < 110; i++)
            {
                float size = Random.value < 0.75f ? 4f : 7f;
                var star = UIKit.CreateImage(parent, "Star", null, Random.value < 0.8f ? Color.white : UIKit.Accent);
                star.rectTransform.Anchor(new Vector2(Random.value, Random.Range(0.4f, 1f)), Vector2.zero, new Vector2(size, size));
                star.gameObject.AddComponent<Twinkle>().Init(star, Random.Range(0.4f, 0.95f), Random.Range(0.6f, 2.2f));
            }
            // four-pointed sparkles
            for (int i = 0; i < 14; i++)
            {
                float size = Random.Range(22f, 38f);
                var s = UIKit.CreateImage(parent, "Sparkle", FxArt.Sparkle, Color.Lerp(UIKit.Accent, Color.white, Random.value * 0.6f));
                s.rectTransform.Anchor(new Vector2(Random.value, Random.Range(0.45f, 0.97f)), Vector2.zero, new Vector2(size, size));
                s.gameObject.AddComponent<Twinkle>().Init(s, Random.Range(0.6f, 1f), Random.Range(0.4f, 1.2f));
            }
        }

        static void BuildClouds(RectTransform parent)
        {
            var cloud = MakeCloud();
            var clouds = new[]
            {
                (pos: new Vector2(0.10f, 0.78f), w: 420f, c: C(0.72f, 0.62f, 0.9f)),
                (pos: new Vector2(0.90f, 0.55f), w: 520f, c: C(0.86f, 0.62f, 0.82f)),
                (pos: new Vector2(0.30f, 0.50f), w: 330f, c: C(0.66f, 0.58f, 0.88f)),
                (pos: new Vector2(0.62f, 0.90f), w: 300f, c: C(0.6f, 0.55f, 0.86f)),
                (pos: new Vector2(0.06f, 0.42f), w: 380f, c: C(0.9f, 0.66f, 0.8f)),
            };
            foreach (var c in clouds)
            {
                var img = UIKit.CreateImage(parent, "Cloud", cloud, new Color(c.c.r, c.c.g, c.c.b, 0.85f));
                img.rectTransform.Anchor(c.pos, Vector2.zero, new Vector2(c.w, c.w / 3f));
                var bob = img.gameObject.AddComponent<Bob>();
                bob.Amplitude = new Vector2(40f, 4f);
                bob.Speed = Random.Range(0.05f, 0.1f);
            }
        }

        static Sprite MakeCloud()
        {
            const int w = 48, h = 16;
            var px = new Color[w * h];
            var puffs = new[] { new Vector3(11, 5, 5), new Vector3(20, 8, 7.5f), new Vector3(31, 7, 6), new Vector3(39, 4, 4.5f) };
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (y < 1 || x < 3 || x > 45) continue;
                bool inside = y < 4;
                float best = 9f;
                foreach (var p in puffs)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(p.x, p.y)) / p.z;
                    best = Mathf.Min(best, d);
                }
                if (best <= 1f) inside = true;
                if (!inside) continue;
                bool lit = best < 0.75f && y > 5;
                px[y * w + x] = lit ? Color.white : new Color(0.84f, 0.84f, 0.9f);
            }
            return PixelArt.ToSprite(px, w, h);
        }

        // ---------------- landscape ----------------

        /// <summary>The landscape strip along the bottom of the screen. Returns its root (fade it with a CanvasGroup).</summary>
        public static RectTransform BuildLandscape(RectTransform parent)
        {
            var land = UIKit.CreateImage(parent, "Landscape", MakeLandscape(), Color.white);
            land.rectTransform.Stretch();

            // a warm pulsing glow around the lantern and the observatory windows
            AddLight(land.rectTransform, new Vector2(99f / LandW, 32f / LandH), 120f);
            AddLight(land.rectTransform, new Vector2(283f / LandW, 51f / LandH), 140f);
            return land.rectTransform;
        }

        static void AddLight(RectTransform parent, Vector2 anchor, float size)
        {
            var glow = UIKit.CreateImage(parent, "Light", FxArt.Glow, new Color(1f, 0.78f, 0.4f, 0.55f));
            glow.rectTransform.Anchor(anchor, Vector2.zero, new Vector2(size, size));
            var b = glow.gameObject.AddComponent<Breathe>();
            b.Speed = 1.6f;
            b.ScaleAmount = 0.1f;
        }

        static Sprite MakeLandscape()
        {
            var px = new Color[LandW * LandH];
            const int lakeTop = 36, lakeBottom = 14;

            // far mountains
            for (int x = 0; x < LandW; x++)
            {
                int top = Mathf.RoundToInt(48 + 20 * Mathf.PerlinNoise(x * 0.018f, 1.3f) + 9 * Mathf.PerlinNoise(x * 0.07f, 7.1f));
                for (int y = lakeTop; y <= top; y++)
                {
                    float k = (float)(y - lakeTop) / Mathf.Max(1, top - lakeTop);
                    Color c = Color.Lerp(C(0.36f, 0.29f, 0.55f), C(0.5f, 0.39f, 0.66f), k);
                    if (y >= top - 1) c = C(0.62f, 0.5f, 0.76f);
                    px[y * LandW + x] = c;
                }
                // nearer hills
                int hill = Mathf.RoundToInt(40 + 9 * Mathf.PerlinNoise(x * 0.03f, 20.5f));
                for (int y = lakeTop; y <= hill; y++) px[y * LandW + x] = C(0.27f, 0.23f, 0.45f);
            }

            // lake: mirrors the dusk colours with glittering lines
            for (int y = lakeBottom; y < lakeTop; y++)
            for (int x = 0; x < LandW; x++)
            {
                float t = (float)(lakeTop - y) / (lakeTop - lakeBottom);
                Color c = Color.Lerp(C(0.78f, 0.52f, 0.62f), C(0.3f, 0.26f, 0.5f), t);
                if (Mathf.PerlinNoise(x * 0.25f, y * 1.7f) > 0.72f && (x + y * 3) % 5 != 0)
                    c = Color.Lerp(c, C(1f, 0.82f, 0.72f), 0.6f);
                px[y * LandW + x] = c;
            }

            // shores (higher ground on both sides) and the dark foreground
            for (int x = 0; x < LandW; x++)
            {
                float left = x < 110 ? (110 - x) * 0.42f : 0f;
                float right = x > 215 ? (x - 215) * 0.42f : 0f;
                int top = Mathf.RoundToInt(lakeBottom + Mathf.Max(left, right) + 2 * Mathf.PerlinNoise(x * 0.2f, 3f));
                for (int y = 0; y <= top; y++)
                {
                    Color c = C(0.14f, 0.15f, 0.29f);
                    if (y >= top - 1 && top > lakeBottom + 1) c = C(0.24f, 0.3f, 0.4f); // grass rim
                    px[y * LandW + x] = c;
                }
            }

            int Ground(int x)
            {
                for (int y = LandH - 1; y >= 0; y--)
                    if (px[y * LandW + x].a > 0f && px[y * LandW + x].b < 0.42f && y < 64) return y;
                return lakeBottom;
            }

            // pines
            int[] pines = { 6, 18, 31, 45, 58, 74, 232, 247, 300, 312 };
            foreach (int px0 in pines)
            {
                int baseY = Ground(px0);
                int height = 14 + (px0 * 7) % 12;
                for (int dy = 0; dy < height; dy++)
                {
                    int half = Mathf.Max(0, Mathf.RoundToInt((height - dy) * 0.32f + ((dy % 4 == 0) ? 1 : 0)));
                    for (int dx = -half; dx <= half; dx++)
                    {
                        Color c = dx < 0 ? C(0.16f, 0.22f, 0.32f) : C(0.11f, 0.15f, 0.26f);
                        PixelArt.Set(px, LandW, LandH, px0 + dx, baseY + 2 + dy, c);
                    }
                }
                PixelArt.Set(px, LandW, LandH, px0, baseY + 1, C(0.2f, 0.15f, 0.2f));
            }

            // observatory on the right shore
            {
                const int ox = 283;
                int baseY = Ground(ox) + 1;
                for (int y = baseY; y < baseY + 13; y++)
                for (int x = ox - 10; x <= ox + 10; x++)
                    PixelArt.Set(px, LandW, LandH, x, y, x < ox - 6 ? C(0.42f, 0.4f, 0.6f) : C(0.34f, 0.32f, 0.52f));
                int domeY = baseY + 13;
                for (int y = 0; y <= 10; y++)
                for (int x = -10; x <= 10; x++)
                {
                    if (x * x + y * y > 104) continue;
                    Color c = x < -2 ? C(0.62f, 0.6f, 0.78f) : C(0.5f, 0.48f, 0.68f);
                    if (x >= 1 && x <= 2 && y > 2) c = C(0.2f, 0.18f, 0.34f); // telescope slit
                    PixelArt.Set(px, LandW, LandH, ox + x, domeY + y, c);
                }
                foreach (int wx in new[] { ox - 5, ox + 3 })
                for (int y = baseY + 4; y < baseY + 9; y++)
                for (int x = wx; x < wx + 3; x++)
                    PixelArt.Set(px, LandW, LandH, x, y, C(1f, 0.82f, 0.45f));
            }

            // lantern on the left shore
            {
                const int lx = 99;
                int baseY = Ground(lx) + 1;
                for (int y = baseY; y < baseY + 9; y++) PixelArt.Set(px, LandW, LandH, lx, y, C(0.22f, 0.18f, 0.25f));
                for (int y = baseY + 9; y < baseY + 13; y++)
                for (int x = lx - 1; x <= lx + 1; x++)
                    PixelArt.Set(px, LandW, LandH, x, y, C(1f, 0.85f, 0.5f));
            }

            return PixelArt.ToSprite(px, LandW, LandH);
        }
    }
}
