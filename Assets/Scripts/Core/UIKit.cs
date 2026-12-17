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
        // "Cozy Dusk Pixel" palette (Design/StyleGuide.md)
        public static readonly Color Background = new Color(0.17f, 0.17f, 0.36f);
        public static readonly Color Panel = new Color(0.31f, 0.27f, 0.53f, 0.97f);
        public static readonly Color ButtonColor = new Color(0.45f, 0.5f, 0.86f);
        public static readonly Color Accent = new Color(0.98f, 0.83f, 0.45f);
        public static readonly Color Good = new Color(0.42f, 0.8f, 0.55f);
        public static readonly Color Bad = new Color(0.94f, 0.47f, 0.5f);
        public static readonly Color TextMain = new Color(0.99f, 0.96f, 0.88f);
        public static readonly Color TextDim = new Color(0.82f, 0.78f, 0.96f);

        /// <summary>Each texel of the pixel panel sprite is drawn this many reference pixels wide.</summary>
        const float PanelPixelSize = 5f;

        static Font font;
        static Sprite rounded, circle, ring, star;

        /// <summary>The first font found in Assets/Resources/Fonts (e.g. Pixelify Sans), else the built-in one.</summary>
        public static Font Font
        {
            get
            {
                if (font != null) return font;
                var fonts = Resources.LoadAll<Font>("Fonts");
                font = fonts.Length > 0 ? fonts[0] : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        /// <summary>Pixel panel: rounded corners, ink outline, darker bottom edge and a top highlight. Tint with Image.color.</summary>
        public static Sprite Rounded => rounded != null ? rounded : (rounded = MakePixelPanel());
        public static Sprite Circle => circle != null ? circle : (circle = MakePixelCircle(24, 0));
        public static Sprite Ring => ring != null ? ring : (ring = MakePixelCircle(32, 2));
        public static Sprite Star => star != null ? star : (star = MakePixelStar(26));

        /// <summary>Softens saturated colours into the pastel palette.</summary>
        public static Color Pastel(Color c)
        {
            var p = Color.Lerp(c, new Color(1f, 0.94f, 0.88f), 0.2f);
            p.a = c.a;
            return p;
        }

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
            if (sprite != null && sprite == rounded) img.pixelsPerUnitMultiplier = 1f / PanelPixelSize;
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

            // titles: cream with a thick ink outline; body text: a soft ink drop shadow
            if (style == FontStyle.Bold)
            {
                var o = rt.gameObject.AddComponent<Outline>();
                float d = Mathf.Clamp(size / 16f, 2f, 5f);
                o.effectColor = new Color(0.16f, 0.14f, 0.31f, 0.95f);
                o.effectDistance = new Vector2(d, -d);
            }
            else
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(0.16f, 0.14f, 0.31f, 0.6f);
                s.effectDistance = new Vector2(0f, -2f);
            }
            return t;
        }

        public static Button CreateButton(Transform parent, string label, Color color, Action onClick, int fontSize = 40)
        {
            var img = CreateImage(parent, "Button", Rounded, Pastel(color));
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
            var dim = CreateImage(screen, "ResultOverlay", null, new Color(0.08f, 0.07f, 0.18f, 0.7f));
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

        /// <summary>16x16 nine-slice pixel panel: ink outline, stepped corners, darker bottom bevel, top highlight.</summary>
        static Sprite MakePixelPanel()
        {
            const int s = 16;
            var px = new Color[s * s];
            var ink = PixelArt.Ink;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, 3.5f, s - 3.5f);
                float cy = Mathf.Clamp(y + 0.5f, 3.5f, s - 3.5f);
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                if (d > 3.6f) continue;

                Color c;
                if (d > 2.6f || x == 0 || y == 0 || x == s - 1 || y == s - 1) c = ink;
                else if (y <= 2) c = new Color(0.74f, 0.74f, 0.8f);  // bottom bevel
                else if (y == s - 2) c = Color.white;                 // top highlight
                else c = new Color(0.93f, 0.93f, 0.93f);
                px[y * s + x] = c;
            }
            var tex = PixelArt.NewTexture(s, s);
            tex.SetPixels(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(5, 5, 5, 5));
        }

        /// <summary>Hard-edged pixel circle, or a ring of the given thickness in pixels.</summary>
        static Sprite MakePixelCircle(int size, int ringThickness)
        {
            var px = new Color[size * size];
            float r = size * 0.5f - 0.5f;
            var c = new Vector2(size * 0.5f, size * 0.5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                bool inside = d <= r && (ringThickness <= 0 || d > r - ringThickness);
                if (inside) px[y * size + x] = Color.white;
            }
            return PixelArt.ToSprite(px, size, size);
        }

        /// <summary>Five-pointed pixel star with an ink outline.</summary>
        static Sprite MakePixelStar(int size)
        {
            var pts = new List<Vector2>();
            var c = new Vector2(size * 0.5f, size * 0.5f - 0.5f);
            float outer = size * 0.46f, inner = outer * 0.47f;
            for (int i = 0; i < 10; i++)
            {
                float ang = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float rad = i % 2 == 0 ? outer : inner;
                pts.Add(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * rad);
            }

            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                if (!InPolygon(new Vector2(x + 0.5f, y + 0.5f), pts)) continue;
                // lighter upper-left half gives the star a little volume
                px[y * size + x] = (x + (size - y)) < size ? Color.white : new Color(0.86f, 0.86f, 0.86f);
            }
            PixelArt.AddOutline(px, size, size, PixelArt.Ink);
            return PixelArt.ToSprite(px, size, size);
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
