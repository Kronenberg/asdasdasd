using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Helpers for building uGUI screens from code, plus a few procedural sprites
    /// so the prototype runs without any imported art.
    /// Reference resolution is 1920x1080; positions are relative to the screen centre.
    /// </summary>
    [AutoStaticsCleanup] // cached sprites are rebuilt on every Play
    public static partial class UIKit
    {
        public static readonly Color Background = new Color(0.04f, 0.05f, 0.13f);
        public static readonly Color Panel = new Color(0.13f, 0.16f, 0.34f, 0.96f);
        public static readonly Color ButtonColor = new Color(0.22f, 0.32f, 0.75f);
        public static readonly Color Accent = new Color(1f, 0.78f, 0.22f);
        public static readonly Color Good = new Color(0.32f, 0.86f, 0.45f);
        public static readonly Color Bad = new Color(0.96f, 0.38f, 0.38f);
        public static readonly Color TextMain = Color.white;
        public static readonly Color TextDim = new Color(0.75f, 0.8f, 0.95f);

        static Font font;
        static Sprite rounded, circle, ring, star;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite Rounded => rounded != null ? rounded : (rounded = MakeRounded(64, 24));
        public static Sprite Circle => circle != null ? circle : (circle = MakeCircle(128, 0f));
        public static Sprite Ring => ring != null ? ring : (ring = MakeCircle(128, 0.9f));
        public static Sprite Star => star != null ? star : (star = MakeStar(128));

        // ---------- layout ----------

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static RectTransform Stretch(this RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        /// <summary>Anchors to the parent's centre and places at pos with the given size.</summary>
        public static RectTransform At(this RectTransform rt, Vector2 pos, Vector2 size)
        {
            return rt.Anchor(new Vector2(0.5f, 0.5f), pos, size);
        }

        public static RectTransform Anchor(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // ---------- widgets ----------

        public static Image CreateImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = CreateRect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Text CreateLabel(Transform parent, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, FontStyle style = FontStyle.Normal)
        {
            var rt = CreateRect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button CreateButton(Transform parent, string label, Color color, Action onClick, int fontSize = 40)
        {
            var img = CreateImage(parent, "Button", Rounded, color);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f);
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.6f);
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            img.gameObject.AddComponent<ButtonFx>();

            var text = CreateLabel(img.transform, label, fontSize, TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Stretch();
            text.name = "Text";
            return btn;
        }

        /// <summary>Back button, centred title and a status label (top-right) that the caller can update.</summary>
        public static Text CreateHeader(RectTransform screen, string title, Action onBack)
        {
            var back = CreateButton(screen, "< Back", Panel, onBack, 36);
            ((RectTransform)back.transform).Anchor(new Vector2(0f, 1f), new Vector2(130, -70), new Vector2(200, 86));

            var t = CreateLabel(screen, title, 58, TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -70), new Vector2(1000, 90));

            var status = CreateLabel(screen, "", 40, Accent, TextAnchor.MiddleRight, FontStyle.Bold);
            status.rectTransform.Anchor(new Vector2(1f, 1f), new Vector2(-190, -70), new Vector2(320, 86));
            return status;
        }

        /// <summary>Full-screen result overlay with 1-3 stars and Replay / Menu buttons.</summary>
        public static void ShowResult(RectTransform screen, string title, string message, int stars,
            Action onReplay, Action onMenu)
        {
            var dim = CreateImage(screen, "ResultOverlay", null, new Color(0, 0, 0, 0.65f));
            dim.raycastTarget = true; // block clicks on the game behind
            dim.rectTransform.Stretch();
            var group = dim.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Tween.Fade(group, 1f, 0.3f);

            // soft light behind the panel
            var halo = CreateImage(dim.transform, "Halo", FxArt.Glow, new Color(Accent.r, Accent.g, Accent.b, 0.35f));
            halo.rectTransform.At(new Vector2(0, 180), new Vector2(1100, 700));
            halo.gameObject.AddComponent<Breathe>().Speed = 1.2f;

            var panel = CreateImage(dim.transform, "Panel", Rounded, Panel);
            panel.rectTransform.At(Vector2.zero, new Vector2(1200, 780));
            Tween.ScaleFromTo(panel.transform, 0.4f, 1f, 0.5f);

            var t = CreateLabel(panel.transform, title, 68, Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(new Vector2(0, 300), new Vector2(1100, 100));
            Tween.ScaleFromTo(t.transform, 0f, 1f, 0.45f, 0.15f);

            for (int i = 0; i < 3; i++)
            {
                bool earned = i < stars;
                var s = CreateImage(panel.transform, "Star" + i, Star, earned ? Accent : new Color(1, 1, 1, 0.15f));
                s.rectTransform.At(new Vector2(-150 + i * 150, 180), new Vector2(120, 120));
                float delay = 0.45f + i * 0.3f;
                Tween.ScaleFromTo(s.transform, 0f, 1f, 0.5f, delay);
                if (!earned) continue;

                Tween.Rotate(s.transform, -200f, 0f, 0.6f, delay);
                var star = s.transform;
                Tween.Delay(s, delay + 0.3f, () =>
                {
                    var p = Fx.PosOf(star);
                    Fx.Sparkles(p, Accent, 16, 380f);
                    Fx.Shockwave(p, Accent, 220f);
                });
            }

            var m = CreateLabel(panel.transform, message, 34, TextMain);
            m.rectTransform.At(new Vector2(0, -20), new Vector2(1100, 240));
            Tween.ScaleFromTo(m.transform, 0.8f, 1f, 0.4f, 0.3f);

            var replay = CreateButton(panel.transform, "Play again", Good, onReplay, 40);
            var replayRt = (RectTransform)replay.transform;
            replayRt.At(new Vector2(-220, -295), new Vector2(380, 100));
            Tween.MoveFrom(replayRt, new Vector2(0, -120), 0.5f, 0.6f);
            var menu = CreateButton(panel.transform, "Menu", ButtonColor, onMenu, 40);
            var menuRt = (RectTransform)menu.transform;
            menuRt.At(new Vector2(220, -295), new Vector2(380, 100));
            Tween.MoveFrom(menuRt, new Vector2(0, -120), 0.5f, 0.7f);

            if (stars >= 3) Tween.Delay(panel, 1.3f, () => Fx.ConfettiRain());
        }

        // ---------- procedural sprites ----------

        static Texture2D NewTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            return tex;
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, radius, size - radius);
                float cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                float a = Mathf.Clamp01(radius - d + 0.5f);
                px[y * size + x] = new Color(1, 1, 1, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        /// <summary>Filled circle, or a ring when innerFraction &gt; 0.</summary>
        static Sprite MakeCircle(int size, float innerFraction)
        {
            var tex = NewTexture(size, size);
            var px = new Color32[size * size];
            float r = size * 0.5f - 1f;
            float inner = r * innerFraction;
            var c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                float a = Mathf.Clamp01(r - d + 0.5f);
                if (innerFraction > 0f) a *= Mathf.Clamp01(d - inner + 0.5f);
                px[y * size + x] = new Color(1, 1, 1, a);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static Sprite MakeStar(int size)
        {
            var tex = NewTexture(size, size);
            var pts = new List<Vector2>();
            var c = new Vector2(size * 0.5f, size * 0.5f);
            float outer = size * 0.48f, inner = outer * 0.45f;
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float rad = i % 2 == 0 ? outer : inner;
                pts.Add(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad);
            }

            var px = new Color32[size * size];
            const int ss = 3; // supersampling for smooth edges
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < ss; sy++)
                for (int sx = 0; sx < ss; sx++)
                    if (InPolygon(new Vector2(x + (sx + 0.5f) / ss, y + (sy + 0.5f) / ss), pts)) hits++;
                px[y * size + x] = new Color(1, 1, 1, hits / (float)(ss * ss));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        static bool InPolygon(Vector2 p, List<Vector2> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
            {
                if ((poly[i].y > p.y) != (poly[j].y > p.y) &&
                    p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x)
                    inside = !inside;
            }
            return inside;
        }

        // ---------- misc ----------

        public static void Shuffle<T>(IList<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}
