using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Pictures for the home-screen game cards, drawn in code as chunky pixel art:
    /// shapes are filled on a small grid, shaded (light top-left, dithered shadow bottom-right)
    /// and outlined in ink, then scaled up with point filtering.
    /// </summary>
    [NoAutoStaticsCleanup] // only constant palettes
    public static class CardArt
    {
        // ---------- Earth's Treasures: crystal, stone, gold nugget, leaves ----------

        public static void Treasure(RectTransform area)
        {
            var c = new PixelCanvas(40, 30);
            var leaf = new Color(0.45f, 0.74f, 0.38f);
            c.Ellipse(8.5f, 15.5f, 4.5f, 2.6f, leaf, false);
            c.Ellipse(32f, 15f, 4.5f, 2.6f, leaf, false);
            // big crystal with a pointed top: shaded as facets
            c.Polygon(new[] { new Vector2(15, 4), new Vector2(24, 4), new Vector2(25.5f, 20), new Vector2(20, 28.5f), new Vector2(14.5f, 20) },
                new Color(0.42f, 0.7f, 0.98f), true);
            // small crystal behind the nugget
            c.Polygon(new[] { new Vector2(24, 5), new Vector2(28.5f, 5), new Vector2(29.5f, 14), new Vector2(26.5f, 18.5f), new Vector2(23.5f, 14) },
                new Color(0.55f, 0.8f, 1f), true);
            c.Ellipse(10.5f, 8f, 8.5f, 6.5f, new Color(0.62f, 0.62f, 0.7f), false);   // stone
            c.Ellipse(29.5f, 6.5f, 7.5f, 5.5f, new Color(0.96f, 0.74f, 0.28f), false); // gold nugget
            c.Dots(new Color(0.48f, 0.48f, 0.56f), (6, 6), (13, 10), (9, 11), (15, 5));  // stone speckles
            c.Dots(new Color(1f, 0.95f, 0.7f), (27, 9), (32, 7), (25, 6));               // gold glints

            var img = UIKit.CreateImage(area, "Treasure", c.Bake(), Color.white);
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.rectTransform.At(new Vector2(0, -6), new Vector2(360, 270));
            img.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 5f);
        }

        // ---------- Number Fun: bouncy 1 2 3 ----------

        public static void Numbers(RectTransform area)
        {
            var colors = new[] { new Color(0.45f, 0.68f, 1f), new Color(0.98f, 0.5f, 0.58f), new Color(0.55f, 0.86f, 0.45f) };
            for (int i = 0; i < 3; i++)
            {
                var t = UIKit.CreateLabel(area, (i + 1).ToString(), 130, colors[i], TextAnchor.MiddleCenter, FontStyle.Bold);
                t.raycastTarget = false;
                t.rectTransform.At(new Vector2(-110 + i * 110, i == 1 ? 40 : 10), new Vector2(140, 170));
                t.rectTransform.localRotation = Quaternion.Euler(0, 0, (1 - i) * 8f);
                var bob = t.gameObject.AddComponent<Bob>();
                bob.Amplitude = new Vector2(0f, 6f + i * 2f);
            }
        }

        // ---------- lock for "Coming soon" cards ----------

        static readonly string[] LockRows =
        {
            "...kkkkkk...",
            "..kGGGGGGk..",
            ".kGkkkkkkgk.",
            ".kGk....kgk.",
            ".kGk....kgk.",
            "kkkkkkkkkkkk",
            "kWGGGGGGGGgk",
            "kGGGGGGGGggk",
            "kGGGGkkGGggk",
            "kGGGGkkGGggk",
            "kGGGGGkGGggk",
            "kgggggggggsk",
            "kkkkkkkkkkkk",
        };

        static readonly Dictionary<char, Color> LockPalette = new Dictionary<char, Color>
        {
            { 'k', PixelArt.Ink },
            { 'W', new Color(0.95f, 0.95f, 1f) },
            { 'G', new Color(0.8f, 0.78f, 0.88f) },
            { 'g', new Color(0.62f, 0.6f, 0.74f) },
            { 's', new Color(0.46f, 0.44f, 0.58f) },
        };

        public static Image Lock(RectTransform parent, Vector2 pos, float scale = 11f)
        {
            var img = UIKit.CreateImage(parent, "Lock", FromRows(LockRows, LockPalette), Color.white);
            img.raycastTarget = false;
            img.rectTransform.At(pos, new Vector2(LockRows[0].Length * scale, LockRows.Length * scale));
            return img;
        }

        public static Sprite FromRows(string[] rows, Dictionary<char, Color> palette)
        {
            int h = rows.Length, w = rows[0].Length;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                var row = rows[h - 1 - y]; // rows are written top-down
                for (int x = 0; x < w && x < row.Length; x++)
                    if (palette.TryGetValue(row[x], out var c)) px[y * w + x] = c;
            }
            return PixelArt.ToSprite(px, w, h);
        }

        // ---------- tiny pixel canvas ----------

        internal sealed class PixelCanvas
        {
            readonly int w, h;
            readonly int[] id;          // which shape owns the pixel (0 = empty)
            readonly Color[] baseColor;
            readonly List<(Vector2 centre, Vector2 radius, bool facets)> shapes = new List<(Vector2, Vector2, bool)>();
            readonly Dictionary<int, Color> dots = new Dictionary<int, Color>();

            public PixelCanvas(int w, int h)
            {
                this.w = w;
                this.h = h;
                id = new int[w * h];
                baseColor = new Color[w * h];
            }

            public void Ellipse(float cx, float cy, float rx, float ry, Color color, bool facets)
            {
                shapes.Add((new Vector2(cx, cy), new Vector2(rx, ry), facets));
                int n = shapes.Count;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                    if (dx * dx + dy * dy <= 1f) Set(x, y, n, color);
                }
            }

            public void Polygon(Vector2[] pts, Color color, bool facets)
            {
                var min = pts[0];
                var max = pts[0];
                foreach (var p in pts)
                {
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p);
                }
                shapes.Add(((min + max) * 0.5f, (max - min) * 0.5f, facets));
                int n = shapes.Count;
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (Inside(pts, new Vector2(x + 0.5f, y + 0.5f))) Set(x, y, n, color);
            }

            public void Dots(Color color, params (int x, int y)[] points)
            {
                foreach (var p in points) dots[p.y * w + p.x] = color;
            }

            void Set(int x, int y, int n, Color c)
            {
                id[y * w + x] = n;
                baseColor[y * w + x] = c;
            }

            static bool Inside(Vector2[] poly, Vector2 p)
            {
                bool inside = false;
                for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                {
                    if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                        p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                        inside = !inside;
                }
                return inside;
            }

            int At(int x, int y) => x < 0 || y < 0 || x >= w || y >= h ? 0 : id[y * w + x];

            public Sprite Bake()
            {
                // one pixel of margin for the outline
                int W = w + 2, H = h + 2;
                var px = new Color[W * H];
                for (int y = -1; y <= h; y++)
                for (int x = -1; x <= w; x++)
                {
                    int me = At(x, y);
                    Color c;
                    if (me == 0)
                    {
                        // outline: empty pixel touching a shape
                        if (At(x + 1, y) == 0 && At(x - 1, y) == 0 && At(x, y + 1) == 0 && At(x, y - 1) == 0) continue;
                        c = PixelArt.Ink;
                    }
                    else if (At(x + 1, y) > me || At(x, y - 1) > me || At(x - 1, y) > me || At(x, y + 1) > me)
                    {
                        // edge of a shape that sits behind another one
                        c = PixelArt.Ink;
                    }
                    else
                    {
                        c = Shade(x, y, me);
                        if (dots.TryGetValue(y * w + x, out var d)) c = d;
                    }
                    px[(y + 1) * W + x + 1] = c;
                }
                return PixelArt.ToSprite(px, W, H);
            }

            Color Shade(int x, int y, int n)
            {
                var s = shapes[n - 1];
                var c = baseColor[y * w + x];
                float nx = (x + 0.5f - s.centre.x) / Mathf.Max(1f, s.radius.x);
                float ny = (y + 0.5f - s.centre.y) / Mathf.Max(1f, s.radius.y);
                bool odd = ((x + y) & 1) == 1;

                if (s.facets)
                {
                    // crystal: left facet bright, middle base, right facet dark; a white glint near the top-left
                    if (nx < -0.35f) return Color.Lerp(c, Color.white, nx < -0.7f && ny > 0.2f ? 0.75f : 0.4f);
                    if (nx > 0.3f) return odd && nx < 0.4f ? c : c * new Color(0.72f, 0.72f, 0.82f, 1f);
                    return c;
                }

                // rounded: light from the top-left, dithered shadow on the bottom-right
                float light = -nx * 0.6f + ny * 0.8f;
                if (light > 0.62f && nx < -0.1f) return Color.Lerp(c, Color.white, 0.55f);
                if (light > 0.3f) return Color.Lerp(c, Color.white, 0.18f);
                if (light < -0.55f || (light < -0.35f && odd)) return c * new Color(0.7f, 0.7f, 0.8f, 1f);
                return c;
            }
        }
    }
}
