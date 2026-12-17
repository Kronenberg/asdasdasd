using System;
using System.Collections.Generic;
using Axiom.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// 8 random questions, each with 4 planet picture answers.
    /// Cards are dealt in, the right answer bursts with sparkles, a wrong one shakes,
    /// and after every answer the child sees a short explanation, then taps Next.
    /// </summary>
    public sealed class SpaceQuizMode
    {
        const int QuestionCount = 8;
        const int OptionCount = 4;

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, questionRoot;
        Text status;
        readonly List<QuizQuestion> questions = new List<QuizQuestion>();
        int index, score;
        bool answered;

        sealed class Card
        {
            public Button Button;
            public Image Bg;
            public PlanetView View;
        }

        public SpaceQuizMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("SpaceQuiz", true);
            status = UIKit.CreateHeader(screen, "Space Quiz", back);
            questionRoot = null;
            index = 0;
            score = 0;

            var pool = new List<QuizQuestion>(SolarSystemData.Questions);
            UIKit.Shuffle(pool);
            questions.Clear();
            questions.AddRange(pool.GetRange(0, Mathf.Min(QuestionCount, pool.Count)));

            ShowQuestion();
        }

        void ShowQuestion()
        {
            // the previous question flies away to the left
            if (questionRoot != null)
            {
                var old = questionRoot;
                var oldGroup = old.gameObject.AddComponent<CanvasGroup>();
                oldGroup.blocksRaycasts = false;
                Tween.Move(old, new Vector2(-700, 0), 0.35f);
                Tween.Fade(oldGroup, 0f, 0.3f, 0f, () => UnityEngine.Object.Destroy(old.gameObject));
            }

            questionRoot = UIKit.CreateRect("Question", screen).Stretch();
            answered = false;

            var q = questions[index];
            status.text = $"{index + 1} / {questions.Count}";
            Tween.Pop(status.transform, 1.3f, 0.3f);

            var text = UIKit.CreateLabel(questionRoot, q.Text, 52, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -180), new Vector2(1600, 120));
            Tween.ScaleFromTo(text.transform, 0.4f, 1f, 0.5f, 0.1f);

            var options = PickOptions(q);
            var cards = new List<Card>();
            for (int i = 0; i < options.Count; i++)
            {
                var p = options[i];
                var button = UIKit.CreateButton(questionRoot, "", UIKit.Panel, null);
                var rt = (RectTransform)button.transform;
                rt.At(new Vector2(-630f + i * 420f, -20f), new Vector2(360, 420));
                Tween.MoveFrom(rt, new Vector2(0, -700), 0.6f, 0.15f + i * 0.08f);
                Tween.Rotate(rt, i % 2 == 0 ? -12f : 12f, 0f, 0.6f, 0.15f + i * 0.08f);

                var view = SolarBoard.AddPlanet(rt, p, new Vector2(0, 40), 1.25f);
                var name = UIKit.CreateLabel(rt, p.Name, 40, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
                name.rectTransform.At(new Vector2(0, -150), new Vector2(340, 60));

                cards.Add(new Card { Button = button, Bg = (Image)button.targetGraphic, View = view });
            }

            foreach (var c in cards)
            {
                var chosen = c;
                c.Button.onClick.AddListener(() => Choose(q, chosen, cards));
            }
        }

        List<PlanetInfo> PickOptions(QuizQuestion q)
        {
            var answer = SolarSystemData.ByName(q.Answer);
            var others = new List<PlanetInfo>();
            foreach (var p in SolarSystemData.Planets)
                if (p != answer) others.Add(p);
            UIKit.Shuffle(others);

            var options = new List<PlanetInfo> { answer };
            options.AddRange(others.GetRange(0, OptionCount - 1));
            UIKit.Shuffle(options);
            return options;
        }

        void Choose(QuizQuestion q, Card chosen, List<Card> cards)
        {
            if (answered) return;
            answered = true;

            bool correct = chosen.View.Planet.Name == q.Answer;
            if (correct) score++;

            foreach (var c in cards)
            {
                // keep the card colours visible while disabled
                var colors = c.Button.colors;
                colors.disabledColor = Color.white;
                c.Button.colors = colors;
                c.Button.interactable = false;

                if (c.View.Planet.Name == q.Answer)
                {
                    c.Bg.color = UIKit.Good;
                    Tween.Pop(c.Bg.transform, 1.12f, 0.45f);
                    Tween.Pop(c.View.Root, 1.3f, 0.5f);
                    var p = Fx.PosOf(c.View.Root);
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
                    c.Bg.color = new Color(UIKit.Panel.r, UIKit.Panel.g, UIKit.Panel.b, 0.55f);
                }
            }

            if (!correct)
            {
                chosen.Bg.color = UIKit.Bad;
                Tween.Shake(chosen.Bg.rectTransform, 0.45f, 24f);
                Fx.Puff(Fx.PosOf(chosen.Bg.transform), UIKit.Bad);
            }

            string lead = correct ? "Correct! " : $"Oops! The answer is {q.Answer}. ";
            var explain = UIKit.CreateLabel(questionRoot, lead + q.Explanation, 36,
                correct ? UIKit.Good : UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            explain.rectTransform.At(new Vector2(0, -330), new Vector2(1600, 100));
            Tween.ScaleFromTo(explain.transform, 0.6f, 1f, 0.4f, 0.15f);

            bool last = index + 1 >= questions.Count;
            var next = UIKit.CreateButton(questionRoot, last ? "See results" : "Next >", UIKit.Accent, () =>
            {
                index++;
                if (index >= questions.Count) Finish();
                else ShowQuestion();
            }, 40);
            var nextRt = (RectTransform)next.transform;
            nextRt.At(new Vector2(0, -445), new Vector2(360, 96));
            next.GetComponentInChildren<Text>().color = new Color(0.15f, 0.12f, 0.05f);
            Tween.MoveFrom(nextRt, new Vector2(0, -200), 0.5f, 0.35f);

            var glow = UIKit.CreateImage(questionRoot, "NextGlow", FxArt.Glow, new Color(1f, 0.78f, 0.22f, 0.4f));
            glow.rectTransform.At(new Vector2(0, -445), new Vector2(620, 220));
            glow.rectTransform.SetSiblingIndex(nextRt.GetSiblingIndex());
            glow.gameObject.AddComponent<Breathe>().Speed = 2.5f;
        }

        void Finish()
        {
            int stars = SolarBoard.StarsFor(questions.Count - score, 1, 3);
            string title = score == questions.Count ? "Perfect score!" : "Well done!";
            UIKit.ShowResult(screen, title, $"You got {score} out of {questions.Count} questions right!",
                stars, Start, back);
        }
    }
}
