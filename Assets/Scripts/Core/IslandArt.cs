using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Pixel art for the world map, drawn in code: floating islands with a cut of soil and roots underneath,
    /// the buildings standing on them (observatory, crystal cave, workshop, greenhouse, windmill), spinning
    /// gears and windmill blades, mist clouds and the astronaut cat. Every picture is 1 texel = 1 sprite pixel;
    /// the map shows them at a few screen pixels per texel.
    /// </summary>
    [AutoStaticsCleanup] // sprite cache
    public static partial class IslandArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Color Ink => PixelArt.Ink;

        static Sprite Cached(string key, System.Func<Sprite> make)
        {
            if (cache.TryGetValue(key, out var s) && s != null) return s;
            s = make();
            cache[key] = s;
            return s;
        }

        // ---------- the floating island ----------

        public const int IslandW = 76, IslandH = 64;

        /// <summary>Where the grass top is (in texels from the sprite's bottom-left): buildings stand here.</summary>
        public static readonly Vector2 Surface = new Vector2(38f, 47f);

        public static Sprite Island(Color grass, int seed) => Cached($"island{grass}{seed}", () => MakeIsland(grass, seed));

        static Sprite MakeIsland(Color grass, int seed)
        {
            const int w = IslandW, h = IslandH;
            const float cx = 38f, cy = 46f, rx = 35f, ry = 14f, depth = 40f;
            var px = new Color[w * h];
            var soilA = new Color(0.58f, 0.39f, 0.3f);
            var soilB = new Color(0.47f, 0.31f, 0.27f);
            var stone = new Color(0.55f, 0.53f, 0.66f);
            var grassSide = grass * new Color(0.68f, 0.72f, 0.82f, 1f);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                float dx = fx - cx;
                float ex = dx / rx, ey = (fy - cy) / ry;
                bool top = ex * ex + ey * ey <= 1f;

                // soil: narrows towards a ragged point at the bottom
                float t = (cy - fy) / depth;
                float wobble = (Hash(0, y, seed) - 0.5f) * 2.4f;
                float half = t >= 0f && t <= 1f ? rx * Mathf.Pow(1f - t, 0.8f) + wobble : -1f;
                bool body = t >= 0f && Mathf.Abs(dx) <= half;

                if (top)
                {
                    float light = -ex * 0.5f + ey * 0.7f;
                    Color c = light > 0.45f ? Color.Lerp(grass, Color.white, 0.22f) : light < -0.55f ? grassSide : grass;
                    float n = Hash(x, y, seed + 1);
                    if (n > 0.93f) c = grass * new Color(0.8f, 0.85f, 0.85f, 1f);                 // grass tufts
                    else if (n < 0.012f) c = new Color(1f, 0.85f, 0.95f);                        // tiny flowers
                    px[y * w + x] = c;
                }
                else if (body)
                {
                    // just under the front edge of the grass: a band of darker grass
                    float edge = 1f - ex * ex;
                    float lowerEdge = edge > 0f ? cy - ry * Mathf.Sqrt(edge) : cy;
                    Color c;
                    if (fy >= lowerEdge - 3f) c = grassSide;
                    else
                    {
                        int band = Mathf.FloorToInt((cy - fy + wobble) / 6f);
                        c = band % 2 == 0 ? soilA : soilB;
                        if (Hash(x / 3, y / 2, seed + 2) > 0.86f) c = stone;                     // pebbles
                        if (dx > half * 0.35f) c *= new Color(0.82f, 0.82f, 0.9f, 1f);          // shade on the right
                        if (dx < -half * 0.6f && ((x + y) & 1) == 0) c = Color.Lerp(c, Color.white, 0.12f);
                    }
                    px[y * w + x] = c;
                }
            }

            // a warm little window in the rock and some dangling roots
            for (int i = 0; i < 2; i++)
            for (int j = 0; j < 2; j++)
                px[(30 + j) * w + 24 + i] = new Color(1f, 0.82f, 0.42f);
            var root = new Color(0.36f, 0.26f, 0.24f);
            for (int r = 0; r < 4; r++)
            {
                int x = Mathf.RoundToInt(cx - 9f + r * 6f + (Hash(r, 0, seed + 3) - 0.5f) * 4f);
                int y = Lowest(px, w, h, x);
                int len = 3 + Mathf.FloorToInt(Hash(r, 1, seed + 3) * 6f);
                for (int k = 1; k <= len && y - k >= 1; k++)
                {
                    int xx = x + (k > len / 2 && r % 2 == 0 ? 1 : 0);
                    px[(y - k) * w + xx] = root;
                }
            }

            Outline(px, w, h);
            return PixelArt.ToSprite(px, w, h);
        }

        static int Lowest(Color[] px, int w, int h, int x)
        {
            for (int y = 0; y < h; y++)
                if (px[y * w + x].a > 0f) return y;
            return h / 2;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int n = x * 73856093 ^ y * 19349663 ^ seed * 83492791;
                n = (n << 13) ^ n;
                return ((n * (n * n * 15731 + 789221) + 1376312589) & 0x7fffffff) / 2147483647f;
            }
        }

        /// <summary>Ink pixel on every empty pixel that touches a coloured one.</summary>
        static void Outline(Color[] px, int w, int h)
        {
            var copy = (Color[])px.Clone();
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (copy[y * w + x].a > 0f) continue;
                bool near = (x > 0 && copy[y * w + x - 1].a > 0.5f) || (x < w - 1 && copy[y * w + x + 1].a > 0.5f) ||
                            (y > 0 && copy[(y - 1) * w + x].a > 0.5f) || (y < h - 1 && copy[(y + 1) * w + x].a > 0.5f);
                if (near) px[y * w + x] = Ink;
            }
        }

        // ---------- buildings ----------

        /// <summary>The building of a topic, drawn standing on its bottom edge.</summary>
        public static Sprite Building(string id) => Cached("b_" + id, () => MakeBuilding(id));

        static Sprite MakeBuilding(string id)
        {
            switch (id)
            {
                case "space": return Observatory();
                case "earth": return CrystalCave();
                case "tech": return Workshop();
                case "life": return Greenhouse();
                case "energy": return Windmill();
            }
            return Observatory();
        }

        static Sprite Observatory()
        {
            var c = new CardArt.PixelCanvas(40, 38);
            c.Ellipse(20, 15, 13, 13, new Color(0.86f, 0.87f, 0.96f), false);                  // dome
            c.Polygon(new[] { new Vector2(17, 21), new Vector2(31, 33), new Vector2(34, 30), new Vector2(20, 18) },
                new Color(0.58f, 0.6f, 0.78f), false);                                           // telescope
            c.Polygon(new[] { new Vector2(5, 0), new Vector2(35, 0), new Vector2(35, 14), new Vector2(5, 14) },
                new Color(0.72f, 0.68f, 0.9f), false);                                           // walls
            c.Polygon(new[] { new Vector2(17, 0), new Vector2(23, 0), new Vector2(23, 9), new Vector2(17, 9) },
                new Color(0.38f, 0.33f, 0.6f), false);                                           // door
            var warm = new Color(1f, 0.84f, 0.45f);
            c.Dots(warm, (9, 7), (10, 7), (9, 8), (10, 8), (29, 7), (30, 7), (29, 8), (30, 8), (21, 4));
            c.Dots(new Color(0.62f, 0.64f, 0.8f), (14, 18), (14, 19), (14, 20), (14, 21), (14, 22));
            return c.Bake();
        }

        static Sprite CrystalCave()
        {
            var c = new CardArt.PixelCanvas(46, 40);
            c.Polygon(new[] { new Vector2(5, 6), new Vector2(13, 6), new Vector2(13, 20), new Vector2(9, 26), new Vector2(5, 20) },
                new Color(0.5f, 0.88f, 0.95f), true);
            c.Polygon(new[] { new Vector2(25, 6), new Vector2(32, 6), new Vector2(33, 22), new Vector2(29, 28), new Vector2(25, 20) },
                new Color(0.55f, 0.8f, 1f), true);
            c.Polygon(new[] { new Vector2(13, 6), new Vector2(26, 6), new Vector2(27, 28), new Vector2(19.5f, 38), new Vector2(12, 28) },
                new Color(0.42f, 0.66f, 0.98f), true);
            c.Ellipse(19.5f, 3.5f, 8, 6.5f, new Color(0.24f, 0.2f, 0.42f), false);               // cave mouth
            // mine cart with gold
            c.Ellipse(36, 10, 2.6f, 2.2f, new Color(1f, 0.8f, 0.3f), false);
            c.Ellipse(40, 11, 3f, 2.6f, new Color(0.98f, 0.74f, 0.26f), false);
            c.Ellipse(43, 10, 2.2f, 2f, new Color(1f, 0.82f, 0.34f), false);
            c.Polygon(new[] { new Vector2(33, 2), new Vector2(46, 2), new Vector2(46, 9), new Vector2(33, 9) },
                new Color(0.62f, 0.42f, 0.3f), false);
            c.Ellipse(35.5f, 1.5f, 1.8f, 1.8f, new Color(0.35f, 0.33f, 0.45f), false);
            c.Ellipse(43.5f, 1.5f, 1.8f, 1.8f, new Color(0.35f, 0.33f, 0.45f), false);
            c.Dots(new Color(1f, 0.95f, 0.7f), (38, 12), (41, 13));
            return c.Bake();
        }

        static Sprite Workshop()
        {
            var c = new CardArt.PixelCanvas(40, 32);
            c.Polygon(new[] { new Vector2(26, 20), new Vector2(30, 20), new Vector2(30, 30), new Vector2(26, 30) },
                new Color(0.6f, 0.58f, 0.7f), false);                                           // chimney
            c.Polygon(new[] { new Vector2(2, 15), new Vector2(38, 15), new Vector2(32, 25), new Vector2(8, 25) },
                new Color(0.56f, 0.42f, 0.68f), false);                                          // roof
            c.Polygon(new[] { new Vector2(5, 0), new Vector2(35, 0), new Vector2(35, 15), new Vector2(5, 15) },
                new Color(0.88f, 0.58f, 0.46f), false);                                          // walls
            c.Polygon(new[] { new Vector2(8, 0), new Vector2(15, 0), new Vector2(15, 10), new Vector2(8, 10) },
                new Color(0.5f, 0.34f, 0.3f), false);                                            // big door
            var warm = new Color(1f, 0.84f, 0.45f);
            var dots = new List<(int, int)>();
            for (int x = 20; x <= 31; x++)
            for (int y = 6; y <= 10; y++)
                if (x != 25 && x != 26) dots.Add((x, y));
            c.Dots(warm, dots.ToArray());
            return c.Bake();
        }

        static Sprite Greenhouse()
        {
            var c = new CardArt.PixelCanvas(46, 34);
            c.Polygon(new[] { new Vector2(38, 0), new Vector2(41, 0), new Vector2(41, 14), new Vector2(38, 14) },
                new Color(0.6f, 0.58f, 0.7f), false);                                           // water tower leg
            c.Ellipse(39.5f, 19f, 5.5f, 5.5f, new Color(0.5f, 0.68f, 0.96f), false);           // tank
            c.Polygon(new[] { new Vector2(3, 14), new Vector2(33, 14), new Vector2(28, 25), new Vector2(8, 25) },
                new Color(0.74f, 0.92f, 1f), false);                                             // glass roof
            c.Polygon(new[] { new Vector2(3, 0), new Vector2(33, 0), new Vector2(33, 14), new Vector2(3, 14) },
                new Color(0.6f, 0.86f, 0.96f), false);                                           // glass walls
            var frame = new List<(int, int)>();
            foreach (int x in new[] { 10, 17, 24 })
                for (int y = 1; y < 24; y++) frame.Add((x, y));
            for (int x = 4; x < 33; x++) frame.Add((x, 7));
            c.Dots(new Color(0.95f, 0.98f, 1f), frame.ToArray());
            c.Dots(new Color(0.38f, 0.72f, 0.4f), (5, 1), (6, 2), (7, 1), (13, 2), (14, 3), (15, 1), (20, 2), (21, 1), (28, 3), (29, 2), (30, 1));
            return c.Bake();
        }

        static Sprite Windmill()
        {
            var c = new CardArt.PixelCanvas(44, 40);
            // small solar panel on the right
            c.Polygon(new[] { new Vector2(35, 0), new Vector2(37, 0), new Vector2(37, 6), new Vector2(35, 6) },
                new Color(0.6f, 0.58f, 0.7f), false);
            c.Polygon(new[] { new Vector2(29, 5), new Vector2(42, 9), new Vector2(44, 5), new Vector2(31, 1) },
                new Color(0.35f, 0.5f, 0.95f), false);
            c.Polygon(new[] { new Vector2(8, 0), new Vector2(24, 0), new Vector2(20, 30), new Vector2(12, 30) },
                new Color(0.95f, 0.93f, 0.97f), false);                                          // tower
            c.Polygon(new[] { new Vector2(10, 29), new Vector2(22, 29), new Vector2(19, 36), new Vector2(13, 36) },
                new Color(0.9f, 0.46f, 0.42f), false);                                           // cap
            c.Polygon(new[] { new Vector2(14, 0), new Vector2(18, 0), new Vector2(18, 7), new Vector2(14, 7) },
                new Color(0.5f, 0.34f, 0.3f), false);
            c.Dots(new Color(1f, 0.84f, 0.45f), (15, 16), (16, 16), (15, 17), (16, 17));
            return c.Bake();
        }

        /// <summary>Where the windmill blades turn, in texels of the windmill sprite (with its 1-texel margin).</summary>
        public static readonly Vector2 WindmillHub = new Vector2(17f, 34f);

        // ---------- moving parts and decorations ----------

        public static Sprite Gear => Cached("gear", MakeGear);

        static Sprite MakeGear()
        {
            const int s = 26;
            var px = new Color[s * s];
            var c = new Color(0.9f, 0.6f, 0.28f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx);
                bool tooth = r < 11.5f && Mathf.Cos(8f * a) > 0.25f;
                if (r < 3f || !(r < 8.5f || tooth)) continue;
                float light = (-dx + dy) / 11f;
                px[y * s + x] = light > 0.4f ? Color.Lerp(c, Color.white, 0.3f) : light < -0.4f ? c * new Color(0.75f, 0.72f, 0.8f, 1f) : c;
            }
            Outline(px, s, s);
            return PixelArt.ToSprite(px, s, s);
        }

        public static Sprite Blades => Cached("blades", MakeBlades);

        static Sprite MakeBlades()
        {
            const int s = 35, m = 17;
            var px = new Color[s * s];
            var sail = new Color(0.97f, 0.95f, 1f);
            var spar = new Color(0.62f, 0.5f, 0.45f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int dx = x - m, dy = y - m;
                bool sparPix = (dx == 0 && Mathf.Abs(dy) <= 15) || (dy == 0 && Mathf.Abs(dx) <= 15);
                bool sailPix = (dx >= 1 && dx <= 4 && dy >= 4 && dy <= 15) || (dy <= -1 && dy >= -4 && dx >= 4 && dx <= 15) ||
                               (dx <= -1 && dx >= -4 && dy <= -4 && dy >= -15) || (dy >= 1 && dy <= 4 && dx <= -4 && dx >= -15);
                if (Mathf.Abs(dx) <= 1 && Mathf.Abs(dy) <= 1) px[y * s + x] = new Color(0.9f, 0.46f, 0.42f);
                else if (sparPix) px[y * s + x] = spar;
                else if (sailPix) px[y * s + x] = sail;
            }
            Outline(px, s, s);
            return PixelArt.ToSprite(px, s, s);
        }

        public static Sprite Cloud => Cached("cloud", () =>
        {
            var c = new CardArt.PixelCanvas(42, 18);
            var col = new Color(0.88f, 0.85f, 0.98f);
            c.Ellipse(10, 7, 9, 6, col, false);
            c.Ellipse(22, 9, 11, 8, col, false);
            c.Ellipse(33, 6.5f, 8, 5.5f, col, false);
            return c.Bake();
        });

        public static Sprite RainCloud => Cached("rain", () => CardArt.FromRows(new[]
        {
            "....kkkk........",
            "...kwwwwk.kkk...",
            ".kkwwwwwwkwwwk..",
            "kwwwwwwwwwwwwwk.",
            "kwwwwwwwwwwwwwwk",
            ".kkkkkkkkkkkkkk.",
            "..b...b...b...b.",
            ".b...b...b...b..",
            "...b...b...b....",
        }, CloudColors));

        static readonly Dictionary<char, Color> CloudColors = new Dictionary<char, Color>
        {
            { 'k', PixelArt.Ink },
            { 'w', new Color(0.96f, 0.96f, 1f) },
            { 'b', new Color(0.5f, 0.75f, 1f) },
        };

        /// <summary>Little astronaut cat in a white suit with a red flag.</summary>
        public static Sprite Cat => Cached("cat", () => CardArt.FromRows(new[]
        {
            "...........kkkk.",
            ".k.....k...kRRRk",
            "kwk...kwk..kRRk.",
            "kwwkkkkwwk.kRk..",
            "kwwwwwwwwwkkk...",
            "kwwkwwwkwwk.k...",
            "kwwwwpwwwwk.k...",
            ".kwwwwwwwk..k...",
            "..kkkkkkk...k...",
            ".kwwwwwwwkkkk...",
            ".kwwbbbwwwwwk...",
            ".kwwbbbwwkkk....",
            ".kwwwwwwwk..k...",
            "..kwk.kwk...k...",
            "..kkk.kkk...k...",
        }, CatColors));

        static readonly Dictionary<char, Color> CatColors = new Dictionary<char, Color>
        {
            { 'k', PixelArt.Ink },
            { 'w', new Color(0.97f, 0.96f, 1f) },
            { 'p', new Color(0.98f, 0.62f, 0.72f) },
            { 'b', new Color(0.5f, 0.72f, 1f) },
            { 'R', new Color(0.93f, 0.36f, 0.38f) },
        };
    }
}
