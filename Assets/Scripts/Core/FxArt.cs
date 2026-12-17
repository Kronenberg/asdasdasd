using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.Core
{
    /// <summary>Procedural sprites for effects: soft glow, sparkle, streak, thin ring and sun rays.</summary>
    [AutoStaticsCleanup] // cached sprites are rebuilt on every Play
    public static partial class FxArt
    {
        static Sprite glow, sparkle, streak, thinRing, rays;

        public static Sprite Glow => glow != null ? glow : (glow = MakeGlow(128));
        public static Sprite Sparkle => sparkle != null ? sparkle : (sparkle = MakePixelSparkle());
        public static Sprite Streak => streak != null ? streak : (streak = MakeStreak(256, 24));
        public static Sprite ThinRing => thinRing != null ? thinRing : (thinRing = MakeRing(512, 0.985f));
        public static Sprite Rays => rays != null ? rays : (rays = MakeRays(256, 14));

        static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        static Sprite Finish(Texture2D tex, Color32[] px)
        {
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeGlow(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float a = Mathf.Clamp01(1f - d);
                px[y * size + x] = new Color(1, 1, 1, a * a * a);
            }
            return Finish(tex, px);
        }

        /// <summary>Four-pointed pixel twinkle (11x11) with a bright core, like the sparkles in the style references.</summary>
        static Sprite MakePixelSparkle()
        {
            const int s = 11, c = 5;
            var px = new Color[s * s];
            for (int i = 0; i < s; i++)
            {
                int d = Mathf.Abs(i - c);
                var arm = new Color(1, 1, 1, d <= 2 ? 1f : 0.75f);
                px[c * s + i] = arm;
                px[i * s + c] = arm;
            }
            for (int y = c - 1; y <= c + 1; y++)
            for (int x = c - 1; x <= c + 1; x++)
                px[y * s + x] = Color.white;
            return PixelArt.ToSprite(px, s, s);
        }

        /// <summary>Four-pointed twinkle star with a soft core.</summary>
        static Sprite MakeSparkle(int size)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float au = Mathf.Abs(u), av = Mathf.Abs(v);
                float cross = Mathf.Exp(-au * 14f) * (1f - av) + Mathf.Exp(-av * 14f) * (1f - au);
                float d = Mathf.Sqrt(u * u + v * v);
                float core = Mathf.Pow(Mathf.Clamp01(1f - d * 1.6f), 2f);
                px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(cross + core));
            }
            return Finish(tex, px);
        }

        /// <summary>Horizontal light streak: bright head on the right, fading tail on the left.</summary>
        static Sprite MakeStreak(int w, int h)
        {
            var tex = NewTexture(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float t = (x + 0.5f) / w;
                float v = Mathf.Abs((y + 0.5f) / h * 2f - 1f);
                float head = Mathf.Clamp01((1f - t) * 12f);           // round off the very tip
                float a = t * t * head * Mathf.Pow(1f - v, 2.5f);
                px[y * w + x] = new Color(1, 1, 1, a);
            }
            return Finish(tex, px);
        }

        static Sprite MakeRing(int size, float innerFraction)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f - 1f, inner = r * innerFraction;
            var c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a = Mathf.Clamp01(r - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                px[y * size + x] = new Color(1, 1, 1, a);
            }
            return Finish(tex, px);
        }

        /// <summary>Radial sun rays that fade out towards the edge.</summary>
        static Sprite MakeRays(int size, int count)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - half, dy = y + 0.5f - half;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / half;
                float ang = Mathf.Atan2(dy, dx);
                float ray = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ang * count * 0.5f)), 8f);
                float fade = Mathf.Clamp01(1f - d) * Mathf.Clamp01((d - 0.2f) * 4f);
                px[y * size + x] = new Color(1, 1, 1, ray * fade);
            }
            return Finish(tex, px);
        }
    }
}
