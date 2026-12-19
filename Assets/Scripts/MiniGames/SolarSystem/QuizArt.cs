using System.Collections.Generic;
using Axiom.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// Pictures for the Space Quiz answer cards (universe, galaxy, telescope, rover...), drawn in code in the
    /// "Cozy Dusk Pixel" style. Planets, the Sun and some Space Mission items reuse the existing art.
    /// </summary>
    [AutoStaticsCleanup] // sprite cache
    public static partial class QuizArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

        static Color Ink => PixelArt.Ink;

        public static Sprite Get(string id)
        {
            if (cache.TryGetValue(id, out var s) && s != null) return s;
            s = Make(id);
            cache[id] = s;
            return s;
        }

        static Sprite Make(string id)
        {
            switch (id)
            {
                case "sun":
                case "star": return PlanetArt.Sun();
                case "planet": return PlanetArt.Get(SolarSystemData.ByName("Saturn"));
                case "earth": return PlanetArt.Get(SolarSystemData.ByName("Earth"));
                case "moon": return Moon();
                case "galaxy": return Galaxy();
                case "universe": return Universe();
                case "solarsystem": return SolarSystemPicture();
                case "telescope": return Telescope();
                case "satellite": return SpaceFlight.SatelliteSprite();
                case "rover": return Rover();
                case "station": return Station();
                case "spacesuit": return Resources.Load<Sprite>("Items/spacesuit");
                case "rocket": return Resources.Load<Sprite>("Items/rocket");
                case "true": return CardArt.FromRows(CheckRows, Marks);
                case "false": return CardArt.FromRows(CrossRows, Marks);
            }
            Debug.LogWarning($"QuizArt: no picture for '{id}'");
            return UIKit.Star;
        }

        // ---------- shapes on a pixel canvas ----------

        static Sprite Moon()
        {
            var c = new CardArt.PixelCanvas(32, 32);
            c.Ellipse(16, 16, 15, 15, new Color(0.8f, 0.8f, 0.86f), false);
            var crater = new Color(0.62f, 0.62f, 0.72f);
            c.Dots(crater, (10, 20), (11, 20), (10, 21), (11, 21), (19, 11), (20, 11), (21, 11), (20, 12), (20, 10),
                (22, 22), (23, 22), (8, 12), (15, 6), (24, 16), (25, 16), (14, 25));
            return c.Bake();
        }

        static Sprite Telescope()
        {
            var c = new CardArt.PixelCanvas(42, 36);
            var leg = new Color(0.55f, 0.42f, 0.32f);
            c.Polygon(new[] { new Vector2(19, 15), new Vector2(22, 15), new Vector2(11, 0), new Vector2(8, 0) }, leg, false);
            c.Polygon(new[] { new Vector2(20, 15), new Vector2(23, 15), new Vector2(31, 0), new Vector2(28, 0) }, leg, false);
            c.Polygon(new[] { new Vector2(20, 15), new Vector2(22, 15), new Vector2(21.5f, 0), new Vector2(20, 0) },
                leg * new Color(0.8f, 0.8f, 0.8f, 1f), false);
            // tube, pointing up to the right, with a wide front end
            c.Polygon(new[] { new Vector2(4, 16), new Vector2(31, 31), new Vector2(35, 24), new Vector2(7, 10) },
                new Color(0.42f, 0.55f, 0.95f), false);
            c.Polygon(new[] { new Vector2(29, 34), new Vector2(39, 23), new Vector2(36, 21), new Vector2(26.5f, 32) },
                new Color(1f, 0.8f, 0.36f), false);
            c.Ellipse(21, 16, 3.2f, 3.2f, new Color(1f, 0.8f, 0.36f), false); // mount
            c.Dots(new Color(0.75f, 0.85f, 1f), (10, 15), (13, 17), (16, 19), (19, 21)); // shine along the tube
            return c.Bake();
        }

        static Sprite Rover()
        {
            var c = new CardArt.PixelCanvas(46, 34);
            c.Polygon(new[] { new Vector2(3, 20), new Vector2(40, 20), new Vector2(40, 23), new Vector2(3, 23) },
                new Color(0.42f, 0.55f, 0.95f), false); // solar panel
            c.Polygon(new[] { new Vector2(28, 23), new Vector2(30, 23), new Vector2(30, 29), new Vector2(28, 29) },
                new Color(0.75f, 0.75f, 0.82f), false); // mast
            c.Polygon(new[] { new Vector2(25, 28), new Vector2(34, 28), new Vector2(34, 33), new Vector2(25, 33) },
                new Color(0.92f, 0.92f, 0.96f), false); // camera head
            c.Polygon(new[] { new Vector2(7, 9), new Vector2(37, 9), new Vector2(37, 19), new Vector2(7, 19) },
                new Color(0.93f, 0.86f, 0.72f), false); // body
            var wheel = new Color(0.45f, 0.43f, 0.55f);
            c.Ellipse(10, 5.5f, 5, 5, wheel, false);
            c.Ellipse(22, 5.5f, 5, 5, wheel, false);
            c.Ellipse(34, 5.5f, 5, 5, wheel, false);
            c.Dots(new Color(0.3f, 0.3f, 0.4f), (32, 30), (33, 30));        // camera eyes
            c.Dots(new Color(1f, 0.75f, 0.3f), (12, 14), (13, 14), (14, 14)); // little light
            return c.Bake();
        }

        // ---------- drawn pixel by pixel ----------

        static Sprite Galaxy()
        {
            const int s = 48;
            var px = new Color[s * s];
            var core = new Color(1f, 0.95f, 0.8f);
            var inner = new Color(1f, 0.7f, 0.8f);
            var outer = new Color(0.62f, 0.58f, 0.98f);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - s / 2f, dy = (y + 0.5f - s / 2f) * 1.35f; // a little tilted (flattened)
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 23f) continue;
                float a = Mathf.Atan2(dy, dx);
                float arm = Mathf.Cos(2f * (a - r * 0.3f));
                float threshold = 0.25f + r / 23f * 0.5f + (PixelArt.Dither(x, y) - 0.5f) * 0.3f;
                if (r < 4.5f) px[y * s + x] = core;
                else if (r < 7f) px[y * s + x] = Color.Lerp(core, inner, 0.6f);
                else if (arm > threshold) px[y * s + x] = Color.Lerp(inner, outer, Mathf.InverseLerp(7f, 22f, r));
            }
            Sparkle(px, s, s, (6, 40), (41, 9), (40, 38), (8, 8));
            return PixelArt.ToSprite(px, s, s);
        }

        static Sprite Universe()
        {
            const int s = 56;
            var px = new Color[s * s];
            var deep = new Color(0.2f, 0.17f, 0.45f);
            var edge = new Color(0.3f, 0.26f, 0.6f);
            var rnd = new System.Random(7);
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r > 27f) continue;
                px[y * s + x] = r > 25.5f ? Ink : r > 23f ? edge : deep;
            }
            // little galaxies and many stars of different colours inside
            MiniGalaxy(px, s, 20, 33, new Color(1f, 0.72f, 0.82f));
            MiniGalaxy(px, s, 36, 20, new Color(0.62f, 0.8f, 1f));
            MiniGalaxy(px, s, 37, 38, new Color(1f, 0.86f, 0.5f));
            var colors = new[] { Color.white, new Color(1f, 0.9f, 0.6f), new Color(0.7f, 0.85f, 1f), new Color(1f, 0.7f, 0.8f) };
            for (int i = 0; i < 40; i++)
            {
                int x = rnd.Next(6, s - 6), y = rnd.Next(6, s - 6);
                float dx = x + 0.5f - s / 2f, dy = y + 0.5f - s / 2f;
                if (dx * dx + dy * dy > 21f * 21f || px[y * s + x] != deep) continue;
                px[y * s + x] = colors[rnd.Next(colors.Length)];
            }
            return PixelArt.ToSprite(px, s, s);
        }

        static void MiniGalaxy(Color[] px, int w, int cx, int cy, Color c)
        {
            for (int y = -5; y <= 5; y++)
            for (int x = -6; x <= 6; x++)
            {
                float r = Mathf.Sqrt(x * x + y * y * 1.8f);
                if (r > 6f) continue;
                float a = Mathf.Atan2(y * 1.3f, x);
                bool on = r < 1.6f || Mathf.Cos(2f * (a - r * 0.5f)) > 0.45f;
                if (on) px[(cy + y) * w + cx + x] = r < 1.6f ? Color.white : c;
            }
        }

        static Sprite SolarSystemPicture()
        {
            const int w = 72, h = 44;
            var px = new Color[w * h];
            float cx = w / 2f, cy = h / 2f;

            // bodies first: the Sun and four planets on their orbits, each with an ink outline
            Body(px, w, h, cx, cy, 6.5f, new Color(1f, 0.8f, 0.3f));
            var radii = new[] { 12f, 19f, 26f, 33f };
            var angles = new[] { 2.4f, -0.5f, 1.2f, 3.6f };
            var colors = new[]
            {
                new Color(0.85f, 0.7f, 0.55f), new Color(0.35f, 0.6f, 1f),
                new Color(0.92f, 0.45f, 0.35f), new Color(0.95f, 0.75f, 0.55f),
            };
            var sizes = new[] { 2.2f, 3f, 2.6f, 4.2f };
            for (int i = 0; i < 4; i++)
                Body(px, w, h, cx + Mathf.Cos(angles[i]) * radii[i], cy + Mathf.Sin(angles[i]) * radii[i] * 0.55f,
                    sizes[i], colors[i]);

            // dotted orbits only where nothing is drawn yet
            var dot = new Color(0.75f, 0.72f, 0.95f);
            foreach (float r in radii)
            {
                int steps = Mathf.RoundToInt(r * 2.2f);
                for (int k = 0; k < steps; k++)
                {
                    float a = k * Mathf.PI * 2f / steps;
                    int x = Mathf.FloorToInt(cx + Mathf.Cos(a) * r), y = Mathf.FloorToInt(cy + Mathf.Sin(a) * r * 0.55f);
                    if (x >= 0 && y >= 0 && x < w && y < h && px[y * w + x].a == 0f) px[y * w + x] = dot;
                }
            }
            return PixelArt.ToSprite(px, w, h);
        }

        /// <summary>Shaded disc with a 1-pixel ink outline.</summary>
        static void Body(Color[] px, int w, int h, float cx, float cy, float r, Color c)
        {
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > r + 1f) continue;
                if (d > r) { px[y * w + x] = Ink; continue; }
                float light = (-dx + dy) / Mathf.Max(1f, r);
                px[y * w + x] = light > 0.7f ? Color.Lerp(c, Color.white, 0.45f)
                    : light < -0.6f ? c * new Color(0.72f, 0.72f, 0.82f, 1f) : c;
            }
        }

        static void Sparkle(Color[] px, int w, int h, params (int x, int y)[] points)
        {
            var c = new Color(1f, 0.95f, 0.7f);
            foreach (var p in points)
            {
                px[p.y * w + p.x] = c;
                if (p.x > 0) px[p.y * w + p.x - 1] = c;
                if (p.x < w - 1) px[p.y * w + p.x + 1] = c;
                if (p.y > 0) px[(p.y - 1) * w + p.x] = c;
                if (p.y < h - 1) px[(p.y + 1) * w + p.x] = c;
            }
        }

        // ---------- row pictures ----------

        static Sprite Station() => CardArt.FromRows(new[]
        {
            "kkkkkkkkk.........kkkkkkkkk",
            "kbkbkbkbk.........kbkbkbkbk",
            "kkkkkkkkk.........kkkkkkkkk",
            "kbkbkbkbk...kkk...kbkbkbkbk",
            "kkkkkkkkkkkkwwwkkkkkkkkkkkk",
            "kbkbkbkbk.kkwwwkk.kbkbkbkbk",
            "kkkkkkkkkkwwwywwwkkkkkkkkkk",
            "kbkbkbkbk.kkwwwkk.kbkbkbkbk",
            "kkkkkkkkkkkkwwwkkkkkkkkkkkk",
            "kbkbkbkbk...kgk...kbkbkbkbk",
            "kkkkkkkkk...kgk...kkkkkkkkk",
            "kbkbkbkbk...kgk...kbkbkbkbk",
            "kkkkkkkkk...kkk...kkkkkkkkk",
        }, StationColors);

        static readonly Dictionary<char, Color> StationColors = new Dictionary<char, Color>
        {
            { 'k', PixelArt.Ink },
            { 'b', new Color(0.42f, 0.6f, 0.98f) },
            { 'w', new Color(0.92f, 0.92f, 0.96f) },
            { 'g', new Color(0.75f, 0.75f, 0.82f) },
            { 'y', new Color(1f, 0.82f, 0.4f) },
        };

        static readonly string[] CheckRows =
        {
            "..........kkk",
            ".........kGGk",
            "........kGGk.",
            ".kkk...kGGk..",
            "kGGGk.kGGk...",
            ".kGGGkGGk....",
            "..kGGGGk.....",
            "...kGGk......",
            "....kk.......",
        };

        static readonly string[] CrossRows =
        {
            ".kkk...kkk.",
            "kRRRk.kRRRk",
            ".kRRRkRRRk.",
            "..kRRRRRk..",
            "...kRRRk...",
            "..kRRRRRk..",
            ".kRRRkRRRk.",
            "kRRRk.kRRRk",
            ".kkk...kkk.",
        };

        static readonly Dictionary<char, Color> Marks = new Dictionary<char, Color>
        {
            { 'k', PixelArt.Ink },
            { 'G', new Color(0.36f, 0.78f, 0.5f) },
            { 'R', new Color(0.95f, 0.42f, 0.5f) },
        };
    }
}
