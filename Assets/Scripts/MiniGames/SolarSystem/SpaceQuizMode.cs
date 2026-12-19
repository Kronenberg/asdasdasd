using System;
using System.Collections.Generic;
using Axiom.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>One quiz question, already in the current language.</summary>
    public sealed class QuizQuestion
    {
        public string Category;      // planets, table, starOrPlanet, trueOrFalse, universe, technology
        public string Type;          // "planet" (answers are planets) or "object" (pictures: star, galaxy, true/false...)
        public int Difficulty;       // 1 easy .. 3 hard
        public string Answer;        // planet Id or object id
        public string[] Options;     // fixed answers; empty = the answer + 3 random planets
        public bool Table;           // show the planet data table from the textbook
        public string Text;
        public string Explanation;
    }

    /// <summary>
    /// Space Quiz content, read from Resources/Data/space_quiz.json (English and Hebrew side by side).
    /// Built on the 5th grade textbook unit "the universe and the solar system" (Design/CurriculumSpace.md).
    /// </summary>
    [AutoStaticsCleanup] // loaded data is dropped on every Play
    public static partial class SpaceQuizData
    {
        [Serializable]
        public class QuestionJson
        {
            public string category;
            public string type;
            public int difficulty;
            public string answer;
            public string[] options;
            public bool table;
            public LocText text;
            public LocText explanation;
        }

        [Serializable]
        public class ObjectJson
        {
            public string id;
            public LocText name;
        }

        [Serializable]
        public class RowJson
        {
            public string planet;
            public LocText[] cells;
        }

        [Serializable]
        public class TableJson
        {
            public LocText[] headers;
            public RowJson[] rows;
        }

        [Serializable]
        public class FileJson
        {
            public TableJson table;
            public ObjectJson[] objects;
            public QuestionJson[] questions;
        }

        static FileJson file;

        public static FileJson File
        {
            get
            {
                if (file == null)
                {
                    var asset = Resources.Load<TextAsset>("Data/space_quiz");
                    file = asset != null ? JsonUtility.FromJson<FileJson>(asset.text) : new FileJson();
                    if (asset == null) Debug.LogError("Resources/Data/space_quiz.json not found");
                }
                return file;
            }
        }

        public static List<QuizQuestion> Questions()
        {
            var list = new List<QuizQuestion>();
            foreach (var q in File.questions ?? new QuestionJson[0])
            {
                list.Add(new QuizQuestion
                {
                    Category = string.IsNullOrEmpty(q.category) ? q.type : q.category,
                    Type = q.type,
                    Difficulty = Mathf.Clamp(q.difficulty, 1, 3),
                    Answer = q.answer,
                    Options = q.options ?? new string[0],
                    Table = q.table,
                    Text = q.text?.Get() ?? "",
                    Explanation = q.explanation?.Get() ?? "",
                });
            }
            return list;
        }

        /// <summary>Name shown under a picture answer (e.g. "galaxy" → "Galaxy" / "גלקסיה").</summary>
        public static string ObjectName(string id)
        {
            foreach (var o in File.objects ?? new ObjectJson[0])
                if (o.id == id) return o.name?.Get() ?? id;
            return id;
        }
    }

    /// <summary>
    /// A round of 10 questions that get harder (3 easy, 4 medium, 3 hard) and mix six kinds of questions:
    /// planet cards, "star or planet?", "true or false?", reading a data table, "what is inside what"
    /// and space technology. Cards are dealt in, the right one bursts with sparkles, a wrong one shakes,
    /// and after every answer the child reads a short explanation. Right answers in a row build a streak.
    /// </summary>
    public sealed class SpaceQuizMode
    {
        static readonly int[] RoundPlan = { 1, 1, 1, 2, 2, 2, 2, 3, 3, 3 }; // difficulty of each question in a round

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, questionRoot;
        Text status;
        readonly List<QuizQuestion> questions = new List<QuizQuestion>();
        int index, score, streak, bestStreak;
        bool answered;

        sealed class Card
        {
            public string Id;
            public string Label;
            public Button Button;
            public Image Bg;
            public Transform Picture;
        }

        public SpaceQuizMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("SpaceQuiz", true, "BackgroundQuiz");
            status = UIKit.CreateHeader(screen, Loc.T("solar.quiz.title"), back);
            questionRoot = null;
            index = score = streak = bestStreak = 0;
            BuildRound();
            ShowQuestion();
        }

        /// <summary>
        /// Easy questions first, hard ones last; every kind of question appears at least once, two questions
        /// of the same kind never come one after another, and each kind is used at most twice.
        /// A random round is tried until it fits these rules.
        /// </summary>
        void BuildRound()
        {
            var all = SpaceQuizData.Questions();
            var kinds = new HashSet<string>();
            foreach (var q in all) kinds.Add(q.Category);

            for (int attempt = 0; attempt < 300; attempt++)
            {
                if (TryRound(all, kinds, true)) return;
            }
            // the content cannot meet every rule (e.g. after editing the file): keep only the difficulty order
            TryRound(all, kinds, false);
        }

        bool TryRound(List<QuizQuestion> all, HashSet<string> kinds, bool strict)
        {
            questions.Clear();
            var used = new Dictionary<string, int>();
            var candidates = new List<QuizQuestion>();
            string previous = null;

            for (int slot = 0; slot < RoundPlan.Length; slot++)
            {
                int missing = 0;
                foreach (var k in kinds)
                    if (!used.ContainsKey(k)) missing++;
                bool mustFillMissing = strict && RoundPlan.Length - slot <= missing;

                candidates.Clear();
                foreach (var q in all)
                {
                    if (questions.Contains(q) || q.Difficulty != RoundPlan[slot]) continue;
                    used.TryGetValue(q.Category, out int times);
                    if (strict && (q.Category == previous || times >= 2)) continue;
                    if (q.Category == "table" && times >= 1) continue;
                    if (mustFillMissing && times > 0) continue;
                    candidates.Add(q);
                }
                if (candidates.Count == 0) return false;

                var pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
                questions.Add(pick);
                used.TryGetValue(pick.Category, out int count);
                used[pick.Category] = count + 1;
                previous = pick.Category;
            }
            return !strict || used.Count == kinds.Count;
        }

        void ShowQuestion()
        {
            // the previous question flies away
            if (questionRoot != null)
            {
                var old = questionRoot;
                var oldGroup = old.gameObject.AddComponent<CanvasGroup>();
                oldGroup.blocksRaycasts = false;
                Tween.Move(old, new Vector2(Loc.Rtl ? 700 : -700, 0), 0.35f);
                Tween.Fade(oldGroup, 0f, 0.3f, 0f, () => UnityEngine.Object.Destroy(old.gameObject));
            }

            questionRoot = UIKit.CreateRect("Question", screen).Stretch();
            answered = false;

            var q = questions[index];
            status.text = $"{index + 1} / {questions.Count}";
            Tween.Pop(status.transform, 1.3f, 0.3f);

            // the question on a cream pixel panel
            var questionPanel = UIKit.CreatePanel(questionRoot, "QuestionPanel");
            questionPanel.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -210), new Vector2(1300, 150));
            var text = UIKit.CreateInkLabel(questionPanel.transform, q.Text, 50);
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 32;
            text.resizeTextMaxSize = 50;
            text.verticalOverflow = VerticalWrapMode.Truncate; // best fit only shrinks text that is not allowed to overflow
            text.rectTransform.Stretch();
            text.rectTransform.offsetMin = new Vector2(40f, 14f);
            text.rectTransform.offsetMax = new Vector2(-40f, -6f);
            Tween.ScaleFromTo(questionPanel.transform, 0.4f, 1f, 0.5f, 0.1f);

            if (q.Table) BuildTable();

            var ids = PickOptions(q);
            var cards = new List<Card>();
            for (int i = 0; i < ids.Count; i++)
                cards.Add(BuildCard(q, ids[i], i, ids.Count));

            foreach (var c in cards)
            {
                var chosen = c;
                c.Button.onClick.AddListener(() => Choose(q, chosen, cards));
            }
        }

        List<string> PickOptions(QuizQuestion q)
        {
            var options = new List<string>();
            if (q.Options.Length > 0)
            {
                options.AddRange(q.Options);
                // "star / planet" and "true / false" keep their order; other answers are shuffled
                if (options.Count > 2) UIKit.Shuffle(options);
                return options;
            }

            var others = new List<string>();
            foreach (var p in SolarSystemData.Planets)
                if (p.Id != q.Answer) others.Add(p.Id);
            UIKit.Shuffle(others);
            options.Add(q.Answer);
            options.AddRange(others.GetRange(0, 3));
            UIKit.Shuffle(options);
            return options;
        }

        static string LabelOf(QuizQuestion q, string id)
        {
            if (q.Type == "planet") return SolarSystemData.ByName(id)?.Name ?? id;
            return SpaceQuizData.ObjectName(id);
        }

        Card BuildCard(QuizQuestion q, string id, int i, int count)
        {
            // layout: 4 tall cards, 2 wide cards, or a shorter row under the data table
            bool small = q.Table;
            float width = count == 2 ? 440f : small ? 330f : 360f;
            float height = small ? 240f : 420f;
            float gap = count == 2 ? 520f : small ? 380f : 420f;
            float y = small ? -165f : -20f;
            int slot = Loc.Rtl ? count - 1 - i : i; // in Hebrew the first answer is on the right
            float x = (slot - (count - 1) * 0.5f) * gap;

            var button = UIKit.CreateInkButton(questionRoot, "", UIKit.Cream, null);
            var rt = (RectTransform)button.transform;
            rt.At(new Vector2(x, y), new Vector2(width, height));
            Tween.MoveFrom(rt, new Vector2(0, -700), 0.6f, 0.15f + i * 0.08f);
            Tween.Rotate(rt, i % 2 == 0 ? -12f : 12f, 0f, 0.6f, 0.15f + i * 0.08f);

            float picH = small ? 130f : 230f;
            float picY = small ? 28f : 38f;
            Transform picture;
            if (q.Type == "planet")
            {
                var p = SolarSystemData.ByName(id);
                float aspect = PlanetArt.Aspect(PlanetArt.Get(p));
                float targetH = Mathf.Min(picH, (width - 60f) / aspect);
                picture = SolarBoard.AddPlanet(rt, p, new Vector2(0, picY), targetH / PlanetArt.DisplayHeight(p)).Root;
            }
            else
            {
                var img = UIKit.CreateImage(rt, "Picture", QuizArt.Get(id), Color.white);
                img.preserveAspect = true;
                img.rectTransform.At(new Vector2(0, picY), new Vector2(width - 70f, picH));
                img.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 4f);
                picture = img.transform;
            }

            string label = LabelOf(q, id);
            var name = UIKit.CreateInkLabel(rt, label, small ? 36 : 44);
            name.resizeTextForBestFit = true;
            name.resizeTextMinSize = 26;
            name.resizeTextMaxSize = small ? 36 : 44;
            name.verticalOverflow = VerticalWrapMode.Truncate;
            name.rectTransform.At(new Vector2(0, small ? -90 : -150), new Vector2(width - 30f, 64));

            return new Card { Id = id, Label = label, Button = button, Bg = (Image)button.targetGraphic, Picture = picture };
        }

        /// <summary>The textbook table: distance from the Sun, average temperature and length of a year.</summary>
        void BuildTable()
        {
            var data = SpaceQuizData.File.table;
            if (data == null || data.headers == null || data.rows == null) return;

            var panel = UIKit.CreatePanel(questionRoot, "DataTable");
            // hangs right under the question panel (both measured from the top), so it never covers the question
            panel.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -405), new Vector2(1250, 200));
            Tween.ScaleFromTo(panel.transform, 0.5f, 1f, 0.45f, 0.2f);

            float[] widths = { 250f, 360f, 330f, 270f };
            float total = widths[0] + widths[1] + widths[2] + widths[3];
            const float rowH = 34f, top = 74f;
            for (int r = -1; r < data.rows.Length; r++)
            {
                float y = top - (r + 1) * rowH;
                if (r >= 0 && r % 2 == 0)
                {
                    var tint = new Color(UIKit.Lavender.r, UIKit.Lavender.g, UIKit.Lavender.b, 0.25f);
                    var stripe = UIKit.CreateImage(panel.rectTransform, "Stripe", null, tint);
                    stripe.rectTransform.At(new Vector2(0, y), new Vector2(total - 10f, rowH));
                }

                float left = -total * 0.5f;
                for (int c = 0; c < data.headers.Length && c < widths.Length; c++)
                {
                    string value;
                    if (r < 0) value = data.headers[c]?.Get() ?? "";
                    else if (c == 0) value = SolarSystemData.ByName(data.rows[r].planet)?.Name ?? data.rows[r].planet;
                    else
                    {
                        var cells = data.rows[r].cells;
                        value = cells != null && c - 1 < cells.Length ? cells[c - 1].Get() : "";
                    }

                    float centre = left + widths[c] * 0.5f;
                    left += widths[c];
                    if (Loc.Rtl) centre = -centre; // Hebrew tables read from the right

                    var cell = UIKit.CreateInkLabel(panel.transform, value, r < 0 ? 26 : 30);
                    if (r < 0 || c == 0) cell.fontStyle = FontStyle.Bold;
                    if (r < 0) cell.color = new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.75f);
                    cell.rectTransform.At(new Vector2(centre, y), new Vector2(widths[c] - 10f, rowH));
                }
            }
        }

        void Choose(QuizQuestion q, Card chosen, List<Card> cards)
        {
            if (answered) return;
            answered = true;

            bool correct = chosen.Id == q.Answer;
            Sfx.Play(correct ? "sfx_correct" : "sfx_wrong");
            if (correct)
            {
                score++;
                streak++;
                bestStreak = Mathf.Max(bestStreak, streak);
                if (streak >= 3) ShowStreak();
            }
            else streak = 0;

            Card right = null;
            foreach (var c in cards)
            {
                // keep the card colours visible while disabled
                var colors = c.Button.colors;
                colors.disabledColor = Color.white;
                c.Button.colors = colors;
                c.Button.interactable = false;

                if (c.Id == q.Answer)
                {
                    right = c;
                    c.Bg.color = UIKit.Mint;
                    Tween.Pop(c.Bg.transform, 1.12f, 0.45f);
                    Tween.Pop(c.Picture, 1.3f, 0.5f);
                    var p = Fx.PosOf(c.Picture);
                    Fx.Sparkles(p, UIKit.Accent, correct ? 28 : 12, correct ? 560f : 380f);
                    if (correct)
                    {
                        Fx.Shockwave(p, UIKit.Good, 360f);
                        Fx.ConfettiBurst(Fx.PosOf(c.Bg.transform), 35);
                    }
                }
                else if (c != chosen)
                {
                    Tween.ScaleTo(c.Bg.transform, 0.92f, 0.3f);
                    c.Bg.color = new Color(UIKit.Cream.r, UIKit.Cream.g, UIKit.Cream.b, 0.55f);
                }
            }

            if (!correct)
            {
                chosen.Bg.color = Color.Lerp(UIKit.Bad, UIKit.Cream, 0.3f);
                Tween.Shake(chosen.Bg.rectTransform, 0.45f, 24f);
                Fx.Puff(Fx.PosOf(chosen.Bg.transform), UIKit.Bad);
            }

            string lead = correct ? Loc.T("quiz.correct") : Loc.T("quiz.wrong", right != null ? right.Label : LabelOf(q, q.Answer));
            var explain = UIKit.CreateLabel(questionRoot, lead + q.Explanation, 34,
                correct ? UIKit.Good : UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            explain.rectTransform.At(new Vector2(0, -335), new Vector2(1600, 100));
            UIKit.MakePill(explain);
            Tween.ScaleFromTo(explain.transform, 0.6f, 1f, 0.4f, 0.15f);

            bool last = index + 1 >= questions.Count;
            var next = UIKit.CreateButton(questionRoot, Loc.T(last ? "quiz.seeResults" : "quiz.next"), UIKit.Accent, () =>
            {
                index++;
                if (index >= questions.Count) Finish();
                else ShowQuestion();
            }, 40);
            var nextRt = (RectTransform)next.transform;
            nextRt.At(new Vector2(0, -455), new Vector2(360, 96));
            Tween.MoveFrom(nextRt, new Vector2(0, -200), 0.5f, 0.35f);

            var glow = UIKit.CreateImage(questionRoot, "NextGlow", FxArt.Glow, new Color(1f, 0.78f, 0.22f, 0.4f));
            glow.rectTransform.At(new Vector2(0, -455), new Vector2(620, 220));
            glow.rectTransform.SetSiblingIndex(nextRt.GetSiblingIndex());
            glow.gameObject.AddComponent<Breathe>().Speed = 2.5f;
        }

        /// <summary>Gold "Streak x3!" badge under the counter chip; it pops in and fades away.</summary>
        void ShowStreak()
        {
            var badge = UIKit.CreatePanel(screen, "Streak", UIKit.Accent);
            badge.rectTransform.At(new Vector2(Loc.Rtl ? -760f : 760f, 400f), new Vector2(300, 76));
            badge.rectTransform.localRotation = Quaternion.Euler(0, 0, Loc.Rtl ? 6f : -6f);
            var label = UIKit.CreateInkLabel(badge.transform, Loc.T("quiz.streak", streak), 36);
            label.rectTransform.Stretch();
            label.rectTransform.offsetMin = new Vector2(10f, 8f);
            Tween.ScaleFromTo(badge.transform, 0.2f, 1f, 0.4f);
            Fx.Sparkles(Fx.PosOf(badge.transform), UIKit.Accent, 16, 300f);
            Sfx.Sparkle();

            var group = badge.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Tween.Fade(group, 0f, 0.5f, 1.6f, () => UnityEngine.Object.Destroy(badge.gameObject));
        }

        void Finish()
        {
            int stars = SolarBoard.StarsFor(questions.Count - score, 1, 3);
            string title = Loc.T(score == questions.Count ? "quiz.perfect" : "quiz.wellDone");
            UIKit.ShowResult(screen, title, Loc.T("quiz.resultText", score, questions.Count, bestStreak),
                stars, Start, back);
        }
    }
}
