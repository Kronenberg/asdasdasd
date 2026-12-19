using System;
using System.Collections.Generic;
using Axiom.Core;
using Axiom.MiniGames.SolarSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>
    /// Six rocks of Israel are on the table. A riddle describes one of them (colour, hardness, how it formed,
    /// what it is used for) and the child taps the matching rock.
    /// </summary>
    public sealed class RockDetectiveMode
    {
        readonly GameHub hub;
        readonly Action back;

        RectTransform screen;
        Text status, riddle, feedback;
        readonly Dictionary<Item, ItemCard> cards = new Dictionary<Item, ItemCard>();
        readonly List<Item> rounds = new List<Item>();
        readonly HashSet<Item> solved = new HashSet<Item>();
        Item target;
        int round, score;
        bool firstTry, busy;

        public RockDetectiveMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("RockDetective", true);
            cards.Clear();
            solved.Clear();
            round = 0;
            score = 0;
            busy = true;

            status = UIKit.CreateHeader(screen, "Rock Detective", back);

            var panel = UIKit.CreateImage(screen, "RiddlePanel", UIKit.Rounded, UIKit.Panel);
            panel.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -225), new Vector2(1560, 170));
            Tween.ScaleFromTo(panel.transform, 0f, 1f, 0.5f, 0.1f);

            riddle = UIKit.CreateLabel(panel.transform, "", 34, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            riddle.rectTransform.At(new Vector2(0, 18), new Vector2(1500, 110));
            var who = UIKit.CreateLabel(panel.transform, "Who am I?", 32, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            who.rectTransform.At(new Vector2(0, -60), new Vector2(600, 44));

            feedback = UIKit.CreateLabel(screen, "", 34, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakePill(feedback);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 0f), new Vector2(0, 60), new Vector2(1700, 90));

            var rocks = EarthData.Rocks;
            for (int i = 0; i < rocks.Length; i++)
            {
                int col = i % 3, row = i / 3;
                var pos = new Vector2(-420 + col * 420, 30 - row * 295);
                var card = EarthUI.CreateCard(screen, rocks[i], pos, new Vector2(300, 280), true);
                Tween.ScaleFromTo(card.Root, 0f, 1f, 0.5f, 0.3f + i * 0.07f);

                var btn = card.Root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                var rock = rocks[i];
                btn.onClick.AddListener(() => OnTap(rock));
                card.Root.gameObject.AddComponent<ButtonFx>();
                cards[rock] = card;
            }

            rounds.Clear();
            rounds.AddRange(rocks);
            UIKit.Shuffle(rounds);
            Tween.Delay(screen, 1f, NextRound);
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
            riddle.text = target.Riddle;
            feedback.text = "";
            status.text = $"{round + 1} / {rounds.Count}";
            Tween.ScaleFromTo(riddle.transform, 0.6f, 1f, 0.45f);
        }

        void OnTap(Item rock)
        {
            if (busy) return;
            var card = cards[rock];
            var pos = Fx.PosOf(card.Root);

            if (rock == target)
            {
                busy = true;
                if (firstTry) score++;
                solved.Add(rock);
                card.Bg.color = new Color(0.75f, 0.95f, 0.78f);
                Tween.Pop(card.Root, 1.2f, 0.45f);
                Sfx.Correct();
                Fx.Shockwave(pos, UIKit.Good, 380f);
                Fx.Sparkles(pos, UIKit.Accent, 24, 500f);
                SetFeedback($"Yes, I'm {rock.Name}! {rock.Fact}", UIKit.Good);
                round++;
                Tween.Delay(screen, 3f, NextRound);
            }
            else
            {
                firstTry = false;
                Tween.Shake(card.Root, 0.4f, 22f);
                Sfx.Wrong();
                Fx.Puff(pos, UIKit.Bad, 6);
                SetFeedback($"Not me! {rock.Fact}", UIKit.Bad);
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
            int stars = SolarBoard.StarsFor(rounds.Count - score, 0, 2);
            UIKit.ShowResult(screen, "Super detective!",
                $"You solved all {rounds.Count} rock riddles!\nSolved on the first try: {score} out of {rounds.Count}",
                stars, Start, back);
        }
    }
}
