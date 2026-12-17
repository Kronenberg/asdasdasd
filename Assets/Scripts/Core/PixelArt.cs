using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Tools for the "Cozy Dusk Pixel" look (see Design/StyleGuide.md): turns smooth procedural pictures
    /// into chunky pixel art with a dark indigo outline, gentle dithering and point filtering.
    /// </summary>
    [NoAutoStaticsCleanup] // only a constant dither table
    public static class PixelArt
    {
        /// <summary>Outline / dark text colour of the style (never pure black).</summary>
        public static Color Ink => new Color(0.16f, 0.14f, 0.31f);

        static readonly int[] Bayer4 = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };

        /// <summary>Ordered-dither threshold in 0..1 for pixel (x, y).</summary>
        public static float Dither(int x, int y) => (Bayer4[(y & 3) * 4 + (x & 3)] + 0.5f) / 16f;

        public static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Point;
            return tex;
        }

        public static Sprite ToSprite(Color[] px, int w, int h)
        {
            var tex = NewTexture(w, h);
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
        }

        /// <summary>
        /// Box-downscales a smooth picture to targetHeight pixels (keeping the aspect), makes alpha hard,
        /// reduces colours with gentle dithering and adds a 1-pixel ink outline. Output has a 1-pixel margin.
        /// </summary>
        public static Color[] Downscale(Color[] src, int w, int h, int targetHeight, out int outW, out int outH,
            bool outline = true, int levels = 9)
        {
            int tw = Mathf.Max(1, Mathf.RoundToInt(w * (float)targetHeight / h));
            int th = targetHeight;
            outW = tw + 2;
            outH = th + 2;
            var dst = new Color[outW * outH];
            float bx = (float)w / tw, by = (float)h / th;

            for (int ty = 0; ty < th; ty++)
            for (int tx = 0; tx < tw; tx++)
            {
                int x0 = Mathf.FloorToInt(tx * bx), x1 = Mathf.Max(x0 + 1, Mathf.FloorToInt((tx + 1) * bx));
                int y0 = Mathf.FloorToInt(ty * by), y1 = Mathf.Max(y0 + 1, Mathf.FloorToInt((ty + 1) * by));
                float r = 0, g = 0, b = 0, a = 0;
                int n = 0;
                for (int y = y0; y < y1 && y < h; y++)
                for (int x = x0; x < x1 && x < w; x++)
                {
                    var c = src[y * w + x];
                    r += c.r * c.a;
                    g += c.g * c.a;
                    b += c.b * c.a;
                    a += c.a;
                    n++;
                }
                if (n == 0 || a / n < 0.5f) continue;

                float d = Dither(tx, ty) - 0.5f;
                var col = new Color(Quant(r / a, levels, d), Quant(g / a, levels, d), Quant(b / a, levels, d), 1f);
                dst[(ty + 1) * outW + tx + 1] = col;
            }

            if (outline) AddOutline(dst, outW, outH, Ink);
            return dst;
        }

        static float Quant(float v, int levels, float dither) =>
            Mathf.Clamp01(Mathf.Round(v * levels + dither * 0.9f) / levels);

        /// <summary>Paints every transparent pixel that touches an opaque one (4-neighbourhood).</summary>
        public static void AddOutline(Color[] px, int w, int h, Color ink)
        {
            var copy = (Color[])px.Clone();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (copy[y * w + x].a > 0f) continue;
                bool edge = (x > 0 && copy[y * w + x - 1].a > 0.5f) || (x < w - 1 && copy[y * w + x + 1].a > 0.5f) ||
                            (y > 0 && copy[(y - 1) * w + x].a > 0.5f) || (y < h - 1 && copy[(y + 1) * w + x].a > 0.5f);
                if (edge) px[y * w + x] = ink;
            }
        }

        public static Sprite Pixelate(Color[] src, int w, int h, int targetHeight, bool outline = true)
        {
            var px = Downscale(src, w, h, targetHeight, out int ow, out int oh, outline);
            return ToSprite(px, ow, oh);
        }

        public static void Set(Color[] px, int w, int h, int x, int y, Color c)
        {
            if (x < 0 || y < 0 || x >= w || y >= h) return;
            px[y * w + x] = c;
        }
    }
}
