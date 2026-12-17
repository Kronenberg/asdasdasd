using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// Planet and Sun sprites. If an image exists at Assets/Resources/Planets/&lt;Name&gt;.png
    /// (e.g. "Mars.png", "Sun.png", imported as Sprite) it is used; otherwise a placeholder is drawn in code.
    /// This is where ComfyUI art plugs in later.
    /// </summary>
    [AutoStaticsCleanup] // sprite cache is rebuilt on every Play
    public static partial class PlanetArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(PlanetInfo p)
        {
            if (cache.TryGetValue(p.Name, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Planets/" + p.Name);
            if (s == null) s = Generate(p);
            cache[p.Name] = s;
            return s;
        }

        public static Sprite Sun()
        {
            if (cache.TryGetValue("Sun", out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Planets/Sun");
            if (s == null) s = GenerateSun(256);
            cache["Sun"] = s;
            return s;
        }

        /// <summary>Width / height of the sprite (Saturn is wider because of its rings).</summary>
        public static float Aspect(Sprite s) => s.rect.width / s.rect.height;

        /// <summary>On-screen height in reference pixels. Sizes are exaggerated so small planets stay tappable.</summary>
        public static float DisplayHeight(PlanetInfo p) => 70f + 90f * p.Size;

        // ---------- generators ----------

        static Sprite GenerateSun(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                Color c;
                if (d <= 0.78f)
                {
                    float n = Mathf.PerlinNoise(x * 0.06f, y * 0.06f) * 0.15f;
                    c = Color.Lerp(new Color(1f, 0.96f, 0.65f), new Color(1f, 0.62f, 0.12f), d / 0.78f + n);
                    c.a = Mathf.Clamp01((0.78f - d) * half + 0.5f) * 0.4f + 0.6f;
                }
                else
                {
                    float g = Mathf.Clamp01(1f - (d - 0.78f) / 0.22f);
                    c = new Color(1f, 0.6f, 0.1f, g * g * 0.55f);
                }
                px[y * size + x] = c;
            }
            Object.Destroy(tex);
            return Axiom.Core.PixelArt.Pixelate(px, size, size, PixelHeight);
        }

        /// <summary>Procedural planets are drawn smooth, then downscaled to this many pixels high (Cozy Dusk Pixel look).</summary>
        const int PixelHeight = 44;

        static Sprite Generate(PlanetInfo p)
        {
            const int h = 256;
            bool ringed = p.Style == PlanetStyle.Ringed;
            int w = ringed ? Mathf.RoundToInt(h * 1.6f) : h;
            var tex = NewTexture(w, h);
            var px = new Color[w * h];

            float r = h * 0.5f - 2f;
            var centre = new Vector2(w * 0.5f, h * 0.5f);
            float seed = p.Order * 17.3f;
            var light = new Vector3(-0.5f, 0.5f, 0.7f).normalized;

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x + 0.5f - centre.x, dy = y + 0.5f - centre.y;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                // ring (Saturn): ellipse band; the lower half is drawn in front of the planet
                Color ring = Color.clear;
                bool ringFront = false;
                if (ringed)
                {
                    float rx = w * 0.5f - 2f, ry = h * 0.17f;
                    float e = Mathf.Sqrt((dx / rx) * (dx / rx) + (dy / ry) * (dy / ry));
                    if (e >= 0.6f && e <= 1f)
                    {
                        float a = (e > 0.78f && e < 0.81f) ? 0.15f : 0.85f; // Cassini gap
                        float edge = Mathf.Clamp01((1f - e) * 40f) * Mathf.Clamp01((e - 0.6f) * 40f);
                        ring = Color.Lerp(p.Detail, p.Base, Mathf.PerlinNoise(e * 30f, 0.5f));
                        ring.a = a * edge;
                        ringFront = dy < 0f;
                    }
                }

                Color col = Color.clear;
                if (!ringFront) col = Over(col, ring);

                float cover = Mathf.Clamp01(r - d + 0.5f);
                if (cover > 0f)
                {
                    float nx = dx / r, ny = dy / r;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - nx * nx - ny * ny));
                    float shade = Mathf.Clamp01(0.35f + 0.75f * Vector3.Dot(new Vector3(nx, ny, nz), light));
                    Color surface = Surface(p, nx, ny, seed);
                    Color lit = surface * shade;
                    lit.a = cover;
                    col = Over(col, lit);
                }

                if (ringFront) col = Over(col, ring);
                px[y * w + x] = col;
            }

            Object.Destroy(tex);
            return Axiom.Core.PixelArt.Pixelate(px, w, h, PixelHeight);
        }

        static Color Surface(PlanetInfo p, float nx, float ny, float seed)
        {
            switch (p.Style)
            {
                case PlanetStyle.Earth:
                {
                    float n = Mathf.PerlinNoise(nx * 2.6f + seed, ny * 2.6f + seed);
                    Color c = n > 0.55f ? p.Detail : p.Base;
                    if (Mathf.Abs(ny) > 0.86f) c = Color.white; // polar ice
                    float cloud = Mathf.PerlinNoise(nx * 4f + 50f, ny * 7f + seed);
                    if (cloud > 0.68f) c = Color.Lerp(c, Color.white, 0.6f);
                    return c;
                }
                case PlanetStyle.Banded:
                case PlanetStyle.Ringed:
                {
                    float freq = p.Style == PlanetStyle.Banded ? 14f : 9f;
                    float wobble = Mathf.PerlinNoise(nx * 3f + seed, ny * 3f) * 2f;
                    float t = 0.5f + 0.5f * Mathf.Sin(ny * freq + wobble);
                    Color c = Color.Lerp(p.Base, p.Detail, t * (p.Style == PlanetStyle.Banded ? 0.9f : 0.5f));
                    if (p.Style == PlanetStyle.Banded)
                    {
                        // Great Red Spot
                        float sx = (nx - 0.3f) / 0.22f, sy = (ny + 0.32f) / 0.11f;
                        if (sx * sx + sy * sy < 1f) c = Color.Lerp(c, new Color(0.78f, 0.32f, 0.2f), 0.85f);
                    }
                    return c;
                }
                case PlanetStyle.Plain:
                {
                    float t = Mathf.PerlinNoise(nx * 1.5f + seed, ny * 6f) * 0.6f;
                    return Color.Lerp(p.Base, p.Detail, t);
                }
                default: // Rocky
                {
                    float n = Mathf.PerlinNoise(nx * 3.5f + seed, ny * 3.5f + seed);
                    float craters = Mathf.PerlinNoise(nx * 9f + seed, ny * 9f);
                    Color c = Color.Lerp(p.Base, p.Detail, Mathf.SmoothStep(0.35f, 0.75f, n));
                    if (craters > 0.7f) c = Color.Lerp(c, p.Detail, 0.5f);
                    return c;
                }
            }
        }

        static Color Over(Color dst, Color src)
        {
            float a = src.a + dst.a * (1f - src.a);
            if (a <= 0f) return Color.clear;
            Color c = (src * src.a + dst * dst.a * (1f - src.a)) / a;
            c.a = a;
            return c;
        }

        static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }
    }
}
