using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Right-to-left display for uGUI Text (Unity's legacy Text only draws left to right).
    /// Put on every label; it does nothing until the text contains Hebrew. Then it:
    ///   1) wraps the text into lines the way Unity would (Hebrew letters keep their widths when reversed),
    ///   2) reverses each line, keeping runs of digits and Latin words (e.g. "1 / 8", "2,000") readable,
    ///   3) mirrors brackets and turns left alignment into right alignment.
    /// Code can keep setting text.text as usual: a new value is picked up in LateUpdate,
    /// before the canvas is drawn, so the reversed text never flashes on screen.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class RtlText : MonoBehaviour
    {
        Text text;
        string logical;   // the text as written (reading order)
        string shown;     // what we put into text.text
        float width = -1f;
        TextAnchor? originalAlign;
        readonly TextGenerator generator = new TextGenerator();

        void Awake() => text = GetComponent<Text>();

        void LateUpdate()
        {
            if (text.text != shown) Refresh(text.text);
            else if (logical != null && Mathf.Abs(text.rectTransform.rect.width - width) > 0.5f) Refresh(logical);
        }

        void Refresh(string value)
        {
            logical = value;
            width = text.rectTransform.rect.width;

            if (!HasHebrew(value))
            {
                if (originalAlign.HasValue) text.alignment = originalAlign.Value;
                shown = value;
                return;
            }

            if (!originalAlign.HasValue) originalAlign = text.alignment;
            text.alignment = Mirror(originalAlign.Value);

            var sb = new StringBuilder(value.Length + 8);
            var paragraphs = value.Split('\n');
            for (int p = 0; p < paragraphs.Length; p++)
            {
                if (p > 0) sb.Append('\n');
                var lines = Wrap(paragraphs[p]);
                for (int l = 0; l < lines.Count; l++)
                {
                    if (l > 0) sb.Append('\n');
                    sb.Append(Visual(lines[l]));
                }
            }
            shown = sb.ToString();
            text.text = shown;
        }

        /// <summary>Splits one paragraph into the lines Unity would draw in this rect.</summary>
        List<string> Wrap(string paragraph)
        {
            var result = new List<string>();
            if (text.horizontalOverflow == HorizontalWrapMode.Overflow || paragraph.Length == 0 || width <= 1f)
            {
                result.Add(paragraph);
                return result;
            }

            var settings = text.GetGenerationSettings(new Vector2(width, 100000f));
            generator.Populate(paragraph, settings);
            var lines = generator.lines;
            for (int i = 0; i < lines.Count; i++)
            {
                int start = Mathf.Clamp(lines[i].startCharIdx, 0, paragraph.Length);
                int end = i + 1 < lines.Count ? Mathf.Clamp(lines[i + 1].startCharIdx, start, paragraph.Length) : paragraph.Length;
                result.Add(paragraph.Substring(start, end - start).Trim());
            }
            if (result.Count == 0) result.Add(paragraph);
            return result;
        }

        /// <summary>Reading order -> drawing order for one line of mostly Hebrew text.</summary>
        static string Visual(string line)
        {
            var chars = line.ToCharArray();
            System.Array.Reverse(chars);

            // put left-to-right runs (numbers, Latin words, with the spaces/symbols between them) back in order
            int i = 0;
            while (i < chars.Length)
            {
                if (!IsLtr(chars[i]))
                {
                    chars[i] = MirrorChar(chars[i]);
                    i++;
                    continue;
                }
                int j = i;
                int lastStrong = i;
                while (j < chars.Length && (IsLtr(chars[j]) || IsJoiner(chars[j])))
                {
                    if (IsLtr(chars[j])) lastStrong = j;
                    j++;
                }
                System.Array.Reverse(chars, i, lastStrong - i + 1);
                for (int k = lastStrong + 1; k < j; k++) chars[k] = MirrorChar(chars[k]);
                i = j;
            }
            return new string(chars);
        }

        static bool HasHebrew(string s)
        {
            foreach (var c in s)
                if (c >= '\u0590' && c <= '\u05FF') return true;
            return false;
        }

        // '#' and '%' stick to their number ("#4", "50%"), so they count as part of a left-to-right run
        static bool IsLtr(char c) => (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '#' || c == '%';

        // symbols that stay inside a number or Latin run: "1 / 8", "2,000", "2.5"
        static bool IsJoiner(char c) => c == ' ' || c == '/' || c == ',' || c == '.' || c == ':' || c == '-';

        static char MirrorChar(char c)
        {
            switch (c)
            {
                case '(': return ')';
                case ')': return '(';
                case '[': return ']';
                case ']': return '[';
                case '<': return '>';
                case '>': return '<';
                default: return c;
            }
        }

        static TextAnchor Mirror(TextAnchor a)
        {
            switch (a)
            {
                case TextAnchor.UpperLeft: return TextAnchor.UpperRight;
                case TextAnchor.MiddleLeft: return TextAnchor.MiddleRight;
                case TextAnchor.LowerLeft: return TextAnchor.LowerRight;
                default: return a;
            }
        }
    }
}
