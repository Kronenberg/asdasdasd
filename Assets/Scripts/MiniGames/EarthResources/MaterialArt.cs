using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>
    /// Icons for materials, objects and rocks. If Assets/Resources/Items/&lt;Id&gt;.png exists (imported as Sprite),
    /// it is used. Otherwise a placeholder is painted in code from the item's pattern and colours.
    /// </summary>
    [AutoStaticsCleanup] // sprite cache is rebuilt on every Play
    public static partial class MaterialArt
    {
        const int Size = 256;
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        public static Sprite Get(Item item)
        {
            if (cache.TryGetValue(item.Id, out var s) && s != null) return s;
            s = Resources.Load<Sprite>("Items/" + item.Id);
            if (s == null) s = Generate(item);
            cache[item.Id] = s;
            return s;
        }

        static float Hash(float x, float y)
        {
            float h = Mathf.Sin(x * 12.9898f + y * 78.233f) * 43758.5453f;
            return h - Mathf.Floor(h);
        }

        static Sprite Generate(Item item)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            var px = new Color[Size * Size];
            float seed = Hash(item.Id.Length, item.Id[0]) * 100f;

            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + 0.5f) / Size * 2f - 1f;
                float v = (y + 0.5f) / Size * 2f - 1f;

                float inside = Mask(item, u, v, seed, out float edge);
                if (inside <= 0f)
                {
                    px[y * Size + x] = Color.clear;
                    continue;
                }

                Color c = Paint(item, u, v, seed);

                // light from the top-left, darker rim
                float shade = 1.08f - 0.22f * (u - v) * 0.5f - 0.15f * (u * u + v * v);
                c *= shade * Mathf.Lerp(0.72f, 1f, edge);

                if (item.Pattern == Pattern.Gloss || item.Pattern == Pattern.Brushed || item.Shape == IconShape.Circle)
                {
                    float hx = (u + 0.35f) / 0.32f, hy = (v - 0.4f) / 0.18f;
                    float hl = Mathf.Clamp01(1f - (hx * hx + hy * hy));
                    c = Color.Lerp(c, Color.white, hl * 0.55f);
                }

                c.a = inside;
                px[y * Size + x] = c;
            }

            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Coverage (0..1, antialiased) and how far from the rim we are (edge, 0 at rim).</summary>
        static float Mask(Item item, float u, float v, float seed, out float edge)
        {
            const float px = 2f / Size;
            float dist; // signed distance, positive inside (in uv units)

            if (item.Pattern == Pattern.Fluffy && item.Shape == IconShape.Blob)
            {
                // cotton ball: a cluster of circles
                dist = -1f;
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Mathf.PI / 3f;
                    float cx = Mathf.Cos(a) * 0.38f, cy = Mathf.Sin(a) * 0.38f;
                    dist = Mathf.Max(dist, 0.42f - Mathf.Sqrt((u - cx) * (u - cx) + (v - cy) * (v - cy)));
                }
                dist = Mathf.Max(dist, 0.5f - Mathf.Sqrt(u * u + v * v));
            }
            else
            {
                switch (item.Shape)
                {
                    case IconShape.Tile:
                    {
                        const float half = 0.8f, r = 0.22f;
                        float qx = Mathf.Abs(u) - (half - r), qy = Mathf.Abs(v) - (half - r);
                        float outside = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude
                                        + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
                        dist = -outside;
                        break;
                    }
                    case IconShape.Circle:
                        dist = 0.85f - Mathf.Sqrt(u * u + v * v);
                        break;
                    default:
                    {
                        // irregular rock outline
                        float ang = Mathf.Atan2(v, u);
                        float n = Mathf.PerlinNoise(Mathf.Cos(ang) * 1.3f + seed, Mathf.Sin(ang) * 1.3f + seed);
                        float radius = 0.72f + (n - 0.5f) * 0.32f;
                        dist = radius - Mathf.Sqrt(u * u + v * v * 1.15f);
                        break;
                    }
                }
            }

            edge = Mathf.Clamp01(dist / 0.12f);
            return Mathf.Clamp01(dist / px + 0.5f);
        }

        static Color Paint(Item item, float u, float v, float seed)
        {
            Color a = item.A, b = item.B;
            switch (item.Pattern)
            {
                case Pattern.Grain:
                {
                    float w = Mathf.PerlinNoise(u * 2f + seed, v * 6f) * 2.5f;
                    float t = 0.5f + 0.5f * Mathf.Sin((u * 3f + w) * 8f);
                    return Color.Lerp(a, b, t * 0.8f);
                }
                case Pattern.Gloss:
                    return Color.Lerp(b, a, (v + 1f) * 0.5f);
                case Pattern.Crystals:
                {
                    float cx = Mathf.Floor((u + 1f) * 4f), cy = Mathf.Floor((v + 1f) * 4f);
                    float fx = (u + 1f) * 4f - cx, fy = (v + 1f) * 4f - cy;
                    bool line = fx < 0.08f || fy < 0.08f;
                    Color cell = Color.Lerp(a, b, Hash(cx + seed, cy) * 0.7f);
                    return line ? b * 0.85f : cell;
                }
                case Pattern.Waves:
                {
                    float t = 0.5f + 0.5f * Mathf.Sin(v * 14f + Mathf.Sin(u * 4f + seed) * 1.5f);
                    return Color.Lerp(a, b, t * t);
                }
                case Pattern.Fluffy:
                {
                    float n = Mathf.PerlinNoise(u * 6f + seed, v * 6f);
                    return Color.Lerp(a, b, n * 0.6f);
                }
                case Pattern.Bricks:
                {
                    float row = Mathf.Floor((v + 1f) * 3f);
                    float off = row % 2f == 0f ? 0f : 0.5f;
                    float fx = ((u + 1f) * 1.5f + off) % 1f;
                    float fy = ((v + 1f) * 3f) % 1f;
                    bool mortar = fx < 0.06f || fy < 0.1f;
                    return mortar ? b : Color.Lerp(a, a * 0.85f, Hash(Mathf.Floor((u + 1f) * 1.5f + off), row));
                }
                case Pattern.Lines:
                {
                    float fy = ((v + 1f) * 6f) % 1f;
                    bool line = fy < 0.06f && v < 0.6f;
                    bool margin = Mathf.Abs(u + 0.5f) < 0.015f;
                    if (margin) return new Color(0.9f, 0.4f, 0.4f);
                    return line ? b : a;
                }
                case Pattern.Pores:
                {
                    float cell = 0.16f;
                    float cx = Mathf.Floor(u / cell), cy = Mathf.Floor(v / cell);
                    float ox = (Hash(cx + seed, cy) - 0.5f) * cell * 0.6f, oy = (Hash(cx, cy + seed) - 0.5f) * cell * 0.6f;
                    float dx = u - (cx + 0.5f) * cell - ox, dy = v - (cy + 0.5f) * cell - oy;
                    bool hole = Hash(cx * 3f, cy * 7f + seed) > 0.55f && dx * dx + dy * dy < 0.0016f;
                    float n = Mathf.PerlinNoise(u * 5f + seed, v * 5f);
                    return hole ? b : Color.Lerp(a, b, n * 0.35f);
                }
                case Pattern.Brushed:
                {
                    float t = (u + 1f) * 0.5f + Mathf.Sin(v * 90f + seed) * 0.03f;
                    return Color.Lerp(a, b, Mathf.Abs(t - 0.5f) * 1.4f);
                }
                case Pattern.Sun:
                {
                    float d = Mathf.Sqrt(u * u + v * v);
                    return Color.Lerp(new Color(1f, 0.97f, 0.7f), Color.Lerp(a, b, d), Mathf.Clamp01(d * 1.3f));
                }
                default: // Speckle
                {
                    float n = Hash(Mathf.Floor((u + 1f) * 38f) + seed, Mathf.Floor((v + 1f) * 38f));
                    float soft = Mathf.PerlinNoise(u * 4f + seed, v * 4f);
                    Color c = Color.Lerp(a, b, soft * 0.3f);
                    return n > 0.8f ? b : c;
                }
            }
        }
    }
}
