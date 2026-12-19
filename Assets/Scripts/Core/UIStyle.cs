using System;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// "Cozy Dusk Pixel" UI pieces from the reference screens (Design/reference): cream panels with dark ink text,
    /// lavender chips (Back, counter), menu buttons with an icon on the left, and small pixel icons.
    /// </summary>
    public static partial class UIKit
    {
        public static readonly Color Cream = new Color(0.965f, 0.933f, 0.863f);    // #F6EEDC
        public static readonly Color Lavender = new Color(0.863f, 0.835f, 0.941f); // #DCD5F0
        public static Color Ink => PixelArt.Ink;                                   // #2A2550

        // menu button fills from the style guide
        public static readonly Color Peach = new Color(0.957f, 0.635f, 0.494f);   // #F4A27E
        public static readonly Color Mint = new Color(0.62f, 0.875f, 0.659f);     // #9EDFA8
        public static readonly Color Lilac = new Color(0.78f, 0.65f, 0.94f);      // #C7A6F0
        public static readonly Color Honey = new Color(0.949f, 0.769f, 0.369f);   // #F2C45E

        /// <summary>Dark ink text without an outline, for cream and pastel surfaces.</summary>
        public static Text CreateInkLabel(Transform parent, string text, int size, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var t = CreateLabel(parent, text, size, Ink, align);
            var shadow = t.GetComponent<Shadow>();
            if (shadow != null) UnityEngine.Object.Destroy(shadow);
            return t;
        }

        /// <summary>Cream pixel panel (ink border, darker bottom bevel), e.g. behind a quiz question.</summary>
        public static Image CreatePanel(Transform parent, string name, Color? fill = null)
        {
            return CreateImage(parent, name, Rounded, fill ?? Cream);
        }

        /// <summary>A pressable panel with dark ink text: Back button, answer cards, small chips.</summary>
        public static Button CreateInkButton(Transform parent, string label, Color fill, Action onClick, int fontSize = 40)
        {
            var img = CreateImage(parent, "Button", Rounded, fill);
            img.raycastTarget = true;
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var colors = btn.colors;
            colors.highlightedColor = new Color(1.06f, 1.06f, 1.06f);
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = Color.white;
            btn.colors = colors;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            img.gameObject.AddComponent<ButtonFx>();

            var text = CreateInkLabel(img.transform, label, fontSize);
            text.rectTransform.Stretch();
            text.name = "Text";
            return btn;
        }

        /// <summary>Menu button from the reference: pastel panel, icon on the left, ink title and subtitle.</summary>
        public static Button CreateMenuButton(Transform parent, string title, string subtitle, Color fill,
            Sprite icon, Action onClick, string iconGlyph = null)
        {
            var btn = CreateInkButton(parent, "", fill, onClick);
            var rt = (RectTransform)btn.transform;
            UnityEngine.Object.Destroy(btn.transform.Find("Text").gameObject);

            // icon area on the left
            var iconRoot = CreateRect("Icon", rt);
            bool rtl = Loc.Rtl; // in Hebrew the icon sits on the right and the text is right-aligned
            iconRoot.anchorMin = iconRoot.anchorMax = new Vector2(rtl ? 1f : 0f, 0.5f);
            iconRoot.pivot = new Vector2(0.5f, 0.5f);
            iconRoot.anchoredPosition = new Vector2(rtl ? -78f : 78f, 4f);
            iconRoot.sizeDelta = new Vector2(104f, 104f);
            if (icon != null)
            {
                var img = CreateImage(iconRoot, "Picture", icon, Color.white);
                img.preserveAspect = true;
                img.rectTransform.Stretch();
            }
            else if (!string.IsNullOrEmpty(iconGlyph))
            {
                var g = CreateLabel(iconRoot, iconGlyph, 96, Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                g.rectTransform.Stretch();
            }
            iconRoot.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 4f);
            float iconSide = icon != null || !string.IsNullOrEmpty(iconGlyph) ? 150f : 34f;
            float left = rtl ? 20f : iconSide, right = rtl ? iconSide : 20f;

            var t = CreateInkLabel(rt, title, 46, TextAnchor.LowerLeft);
            t.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            t.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            t.rectTransform.pivot = new Vector2(0f, 0f);
            t.rectTransform.offsetMin = new Vector2(left, 2f);
            t.rectTransform.offsetMax = new Vector2(-right, 62f);

            var s = CreateInkLabel(rt, subtitle, 26, TextAnchor.UpperLeft);
            s.color = new Color(Ink.r, Ink.g, Ink.b, 0.85f);
            s.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            s.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            s.rectTransform.pivot = new Vector2(0f, 1f);
            s.rectTransform.offsetMin = new Vector2(left, -44f);
            s.rectTransform.offsetMax = new Vector2(-right, -4f);
            return btn;
        }

        /// <summary>
        /// Turns a feedback line into a pill: a panel appears behind the text, tinted with the colour the game
        /// gives the text (green = right, red = wrong), while the text itself turns dark ink. Hidden while empty.
        /// </summary>
        public static void MakePill(Text label)
        {
            foreach (var e in label.GetComponents<Shadow>()) UnityEngine.Object.Destroy(e); // Outline is a Shadow too
            label.gameObject.AddComponent<FeedbackPill>();
        }

        public class FeedbackPill : MonoBehaviour
        {
            Text text;
            Image panel;
            string lastText;
            Color lastColor;

            void Awake()
            {
                text = GetComponent<Text>();
                panel = CreatePanel(transform.parent, "FeedbackPill", Cream);
                panel.raycastTarget = false;
                panel.transform.SetSiblingIndex(transform.GetSiblingIndex()); // just behind the text
            }

            void OnDestroy()
            {
                if (panel != null) Destroy(panel.gameObject);
            }

            void LateUpdate()
            {
                // the game sets a colour on the text: use it to tint the pill, draw the text in ink
                if (text.color != Ink && text.color != lastColor)
                {
                    var tone = text.color;
                    panel.color = tone == TextMain || tone == Accent ? Cream : Color.Lerp(tone, Cream, 0.55f);
                    text.color = Ink;
                }
                lastColor = text.color;

                bool empty = string.IsNullOrEmpty(text.text);
                panel.enabled = !empty;
                if (empty) return;

                // follow the text (position, animation) and fit its size
                var src = text.rectTransform;
                var dst = panel.rectTransform;
                dst.anchorMin = src.anchorMin;
                dst.anchorMax = src.anchorMax;
                dst.pivot = src.pivot;
                dst.anchoredPosition = src.anchoredPosition + new Vector2(0f, -4f);
                dst.localScale = src.localScale;
                if (text.text != lastText || dst.sizeDelta.x <= 0f)
                {
                    lastText = text.text;
                    float w = Mathf.Min(text.preferredWidth, src.rect.width) + 70f;
                    float h = text.preferredHeight + 40f;
                    dst.sizeDelta = new Vector2(w, h);
                }
            }
        }

        /// <summary>Keeps a chip as wide as its label and hides it while the label is empty.</summary>
        public class ChipFit : MonoBehaviour
        {
            Text text;
            Image chip;
            string last;

            void Awake()
            {
                text = GetComponent<Text>();
                chip = transform.parent.GetComponent<Image>();
            }

            void LateUpdate()
            {
                if (text.text == last) return;
                last = text.text;
                bool empty = string.IsNullOrEmpty(last);
                chip.enabled = !empty;
                var rt = chip.rectTransform;
                if (!empty) rt.sizeDelta = new Vector2(Mathf.Max(150f, text.preferredWidth + 56f), rt.sizeDelta.y);
            }
        }

        // ---------- pixel icons ----------

        static Sprite arrowIcon, magnifierIcon, rocketIcon, sparkleIcon;

        public static Sprite ArrowIcon => arrowIcon != null ? arrowIcon : (arrowIcon = MakeIcon(ArrowRows, false));
        public static Sprite MagnifierIcon => magnifierIcon != null ? magnifierIcon : (magnifierIcon = MakeIcon(MagnifierRows, true));
        public static Sprite RocketIcon => rocketIcon != null ? rocketIcon : (rocketIcon = MakeIcon(RocketRows, true));
        public static Sprite SparkleIcon => sparkleIcon != null ? sparkleIcon : (sparkleIcon = MakeIcon(SparkleRows, false));

        // '.' empty, 'k' ink, 'w' white, 'c' cream, 'g' glass blue, 'h' handle brown, 'r' red, 'o' orange, 'y' gold
        static readonly string[] ArrowRows =
        {
            "...k......",
            "..kk......",
            ".kkkkkkkkk",
            "kkkkkkkkkk",
            ".kkkkkkkkk",
            "..kk......",
            "...k......",
        };

        static readonly string[] SparkleRows =
        {
            "...y...",
            "...y...",
            "..yyy..",
            "yyyyyyy",
            "..yyy..",
            "...y...",
            "...y...",
        };

        static readonly string[] MagnifierRows =
        {
            "....kkkkk.......",
            "..kkcccccckk....",
            ".kccggggggcck...",
            ".kcgwwggggggck..",
            "kcgwwgggggggcck.",
            "kcgwggggggggggk.",
            "kcggggggggggggk.",
            "kcggggggggggggk.",
            "kccggggggggggck.",
            ".kcggggggggggk..",
            ".kccggggggccck..",
            "..kkccccccckkhk.",
            "....kkkkkkk.hhhk",
            "............khhhk",
            ".............khhk",
            "..............kk.",
        };

        static readonly string[] RocketRows =
        {
            ".......kk.......",
            "......krrk......",
            ".....krrrrk.....",
            ".....kccccck....",
            "....kccccccck...",
            "....kccgggcck...",
            "....kccgwgcck...",
            "....kccgggcck...",
            "....kccccccck...",
            "...krkcccccckrk.",
            "..krrkcccccckrrk",
            "..krrkcccccckrrk",
            "..kkkkkkkkkkkkkk",
            ".....kyoooyk....",
            "......kyoyk.....",
            ".......kyk......",
        };

        static Sprite MakeIcon(string[] rows, bool shade)
        {
            int h = rows.Length, w = 0;
            foreach (var r in rows) w = Mathf.Max(w, r.Length);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                var row = rows[h - 1 - y]; // rows are written top-down
                for (int x = 0; x < row.Length; x++)
                {
                    Color c;
                    switch (row[x])
                    {
                        case 'k': c = Ink; break;
                        case 'w': c = Color.white; break;
                        case 'c': c = new Color(0.94f, 0.92f, 0.96f); break;
                        case 'g': c = new Color(0.56f, 0.78f, 0.95f); break;
                        case 'h': c = new Color(0.72f, 0.45f, 0.28f); break;
                        case 'r': c = new Color(0.93f, 0.42f, 0.45f); break;
                        case 'o': c = new Color(0.98f, 0.6f, 0.25f); break;
                        case 'y': c = new Color(1f, 0.85f, 0.4f); break;
                        default: continue;
                    }
                    if (shade && row[x] != 'k' && x > w * 0.6f) c *= new Color(0.88f, 0.88f, 0.9f, 1f);
                    px[y * w + x] = c;
                }
            }
            return PixelArt.ToSprite(px, w, h);
        }
    }
}
