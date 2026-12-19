using System;
using System.Collections.Generic;
using Axiom.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// All planets are shown in order without names. The game asks "Find Mars!" and the child taps a planet.
    /// A wrong tap shows that planet's name for a moment plus a hint. Each planet is asked once.
    /// </summary>
    public sealed class FindPlanetMode
    {
        readonly GameHub hub;
        readonly Action back;

        RectTransform screen;
        Text status, prompt, feedback;
        readonly Dictionary<PlanetInfo, PlanetView> views = new Dictionary<PlanetInfo, PlanetView>();
        readonly List<PlanetInfo> rounds = new List<PlanetInfo>();
        readonly HashSet<PlanetInfo> found = new HashSet<PlanetInfo>();
        PlanetInfo target;
        int round, score;
        bool firstTry, busy;

        public FindPlanetMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("FindPlanet", true, "BackgroundFind");
            views.Clear();
            found.Clear();
            round = 0;
            score = 0;
            busy = true; // until the planets have flown in

            status = UIKit.CreateHeader(screen, Loc.T("solar.find.title"), back);

            var promptGlow = UIKit.CreateImage(screen, "PromptGlow", FxArt.Glow, new Color(1f, 0.75f, 0.2f, 0.25f));
            promptGlow.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(900, 200));
            promptGlow.gameObject.AddComponent<Breathe>();

            prompt = UIKit.CreateLabel(screen, "", 60, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            prompt.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(1400, 90));

            feedback = UIKit.CreateLabel(screen, "", 36, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakePill(feedback);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 0f), new Vector2(0, 180), new Vector2(1600, 120));

            var board = UIKit.CreateRect("Board", screen).Stretch();
            SolarBoard.AddSun(board);

            foreach (var p in SolarSystemData.Planets)
            {
                var view = SolarBoard.AddPlanet(board, p, SolarBoard.SlotPosition(p.Order - 1), 1f, true);
                Tween.ScaleFromTo(view.Root, 0f, 1f, 0.5f, 0.25f + p.Order * 0.08f);

                var btn = view.Root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                btn.targetGraphic = view.Hit;
                var planet = p;
                btn.onClick.AddListener(() => OnTap(planet));
                view.Root.gameObject.AddComponent<ButtonFx>();

                SolarBoard.AddNameLabel(view).enabled = false;
                views[p] = view;
            }

            rounds.Clear();
            rounds.AddRange(SolarSystemData.Planets);
            UIKit.Shuffle(rounds);
            Tween.Delay(screen, 1.1f, NextRound);
        }

        void NextRound()
        {
            if (round >= rounds.Count)
            {
                Fx.ConfettiBurst(Vector2.zero, 70);
                Tween.Delay(screen, 1.2f, Finish);
                return;
            }

            target = rounds[round];
            firstTry = true;
            busy = false;
            prompt.text = Loc.T("find.prompt", target.Name);
            feedback.text = "";
            status.text = $"{round + 1} / {rounds.Count}";
            Tween.ScaleFromTo(prompt.transform, 0.3f, 1f, 0.5f);
        }

        void OnTap(PlanetInfo p)
        {
            if (busy) return;
            var view = views[p];
            var pos = Fx.PosOf(view.Root);

            if (p == target)
            {
                busy = true;
                if (firstTry) score++;
                found.Add(p);

                view.Label.enabled = true;
                view.Label.color = UIKit.Good;
                Tween.ScaleFromTo(view.Label.transform, 0f, 1f, 0.4f);
                Tween.Pop(view.Root, 1.4f, 0.5f);
                view.Halo.color = new Color(UIKit.Good.r, UIKit.Good.g, UIKit.Good.b, 0.6f);

                Sfx.Correct();
                Fx.Shockwave(pos, p.Base, 320f);
                Fx.Sparkles(pos, UIKit.Accent, 26, 520f);
                if (firstTry) Fx.ConfettiBurst(pos, 25);

                SetFeedback(Loc.T("find.correct", p.Name, p.Fact), UIKit.Good);
                round++;
                Tween.Delay(screen, 2.4f, NextRound);
            }
            else
            {
                firstTry = false;
                Tween.Shake(view.Root, 0.4f, 22f);
                Sfx.Wrong();
                Fx.Puff(pos, UIKit.Bad, 6);
                SetFeedback(Loc.T("find.wrong", p.Name, target.Hint), UIKit.Bad);

                if (!found.Contains(p))
                {
                    var label = view.Label;
                    label.enabled = true;
                    label.color = UIKit.Bad;
                    Tween.ScaleFromTo(label.transform, 0f, 1f, 0.3f);
                    Tween.Delay(label, 1.6f, () =>
                    {
                        if (!found.Contains(p)) label.enabled = false;
                    });
                }
            }
        }

        void SetFeedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            Tween.ScaleFromTo(feedback.transform, 0.7f, 1f, 0.35f);
        }

        void Finish()
        {
            int mistakes = rounds.Count - score;
            int stars = SolarBoard.StarsFor(mistakes, 0, 2);
            UIKit.ShowResult(screen, Loc.T("find.resultTitle"), Loc.T("find.resultText", rounds.Count, score),
                stars, Start, back);
        }
    }
}
