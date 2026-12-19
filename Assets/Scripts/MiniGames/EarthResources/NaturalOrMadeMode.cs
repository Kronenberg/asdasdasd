using System;
using System.Collections.Generic;
using Axiom.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>
    /// One card at a time: drag it into "From nature" or "Made by people".
    /// After each correct answer the child learns where the thing comes from or what it is made of.
    /// </summary>
    public sealed class NaturalOrMadeMode
    {
        const int Rounds = 10;
        readonly Vector2 cardHome = new Vector2(0, 90);
        readonly Vector2 cardSize = new Vector2(280, 300);
        readonly Vector2 binSize = new Vector2(640, 330);

        sealed class Bin
        {
            public bool Natural;
            public Image Image;
            public Image Glow;
            public Text Count;
            public int Items;
            public Color Color;
        }

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, board;
        Text status, feedback;
        Bin natureBin, madeBin, hovered;
        readonly List<Item> deck = new List<Item>();
        ItemCard current;
        int round, score;
        bool firstTry;

        public NaturalOrMadeMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("NaturalOrMade", true);
            round = 0;
            score = 0;
            hovered = null;

            status = UIKit.CreateHeader(screen, "Natural or Made?", back);

            var instruction = UIKit.CreateLabel(screen, "Drag each card into the right box!", 36, UIKit.TextDim);
            instruction.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1500, 60));

            feedback = UIKit.CreateLabel(screen, "", 34, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakePill(feedback);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(1700, 60));

            board = UIKit.CreateRect("Board", screen).Stretch();
            natureBin = CreateBin(true, new Vector2(-500, -280), "From nature", "Natural resources",
                new Color(0.22f, 0.62f, 0.35f));
            madeBin = CreateBin(false, new Vector2(500, -280), "Made by people", "Products we make from them",
                new Color(0.26f, 0.42f, 0.85f));

            var naturals = new List<Item>();
            var made = new List<Item>();
            foreach (var i in EarthData.NaturalOrMade) (i.Natural ? naturals : made).Add(i);
            UIKit.Shuffle(naturals);
            UIKit.Shuffle(made);
            deck.Clear();
            deck.AddRange(naturals.GetRange(0, Rounds / 2));
            deck.AddRange(made.GetRange(0, Rounds / 2));
            UIKit.Shuffle(deck);

            UpdateStatus();
            Tween.Delay(screen, 0.6f, NextCard);
        }

        Bin CreateBin(bool natural, Vector2 pos, string title, string subtitle, Color color)
        {
            var glow = UIKit.CreateImage(board, "BinGlow", FxArt.Glow, new Color(color.r, color.g, color.b, 0f));
            glow.rectTransform.At(pos, binSize * 1.5f);

            var img = UIKit.CreateImage(board, title, UIKit.Rounded, new Color(color.r, color.g, color.b, 0.9f));
            img.rectTransform.At(pos, binSize);
            Tween.MoveFrom(img.rectTransform, new Vector2(0, -400), 0.6f, natural ? 0.15f : 0.25f);

            var t = UIKit.CreateLabel(img.transform, title, 50, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(new Vector2(0, 100), new Vector2(600, 70));
            var s = UIKit.CreateLabel(img.transform, subtitle, 28, new Color(1, 1, 1, 0.85f));
            s.rectTransform.At(new Vector2(0, 50), new Vector2(600, 44));
            var count = UIKit.CreateLabel(img.transform, "0", 90, new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter, FontStyle.Bold);
            count.rectTransform.At(new Vector2(0, -60), new Vector2(300, 120));

            return new Bin { Natural = natural, Image = img, Glow = glow, Count = count, Color = color };
        }

        void NextCard()
        {
            if (round >= deck.Count)
            {
                Fx.ConfettiBurst(Vector2.zero, 80);
                Tween.Delay(screen, 1.2f, Finish);
                return;
            }

            firstTry = true;
            current = EarthUI.CreateCard(board, deck[round], cardHome, cardSize, true, true, 34);
            Tween.ScaleFromTo(current.Root, 0f, 1f, 0.5f);
            Tween.Rotate(current.Root, -25f, 0f, 0.5f);
            Fx.Sparkles(Fx.PosOf(current.Root), UIKit.Accent, 10, 300f);

            var drag = current.Root.gameObject.AddComponent<DragItem>();
            drag.Area = board;
            drag.Moved = OnMoved;
            drag.Dropped = OnDropped;
        }

        Bin BinAt(Vector2 pos)
        {
            foreach (var b in new[] { natureBin, madeBin })
            {
                var d = pos - b.Image.rectTransform.anchoredPosition;
                if (Mathf.Abs(d.x) < binSize.x * 0.5f + 40f && Mathf.Abs(d.y) < binSize.y * 0.5f + 80f) return b;
            }
            return null;
        }

        void OnMoved(DragItem item)
        {
            if (UnityEngine.Random.value < 0.5f) Fx.Trail(Fx.PosOf(item.Rect), current.Item.A);
            SetHovered(BinAt(item.Rect.anchoredPosition));
        }

        void SetHovered(Bin bin)
        {
            if (bin == hovered) return;
            if (hovered != null)
            {
                Tween.ScaleTo(hovered.Image.transform, 1f, 0.15f);
                hovered.Glow.color = new Color(hovered.Color.r, hovered.Color.g, hovered.Color.b, 0f);
            }
            hovered = bin;
            if (hovered != null)
            {
                Tween.ScaleTo(hovered.Image.transform, 1.06f, 0.15f);
                hovered.Glow.color = new Color(hovered.Color.r, hovered.Color.g, hovered.Color.b, 0.7f);
            }
        }

        void OnDropped(DragItem drag)
        {
            var bin = BinAt(drag.Rect.anchoredPosition);
            SetHovered(null);
            var item = current.Item;

            if (bin == null)
            {
                Tween.MoveArc(drag.Rect, cardHome, 60f, 0.4f);
                return;
            }

            if (bin.Natural == item.Natural)
            {
                drag.Locked = true;
                if (firstTry) score++;
                round++;

                var card = current;
                Tween.Move(card.Root, bin.Image.rectTransform.anchoredPosition + new Vector2(0, -40), 0.3f);
                Tween.ScaleTo(card.Root, 0.15f, 0.3f);
                Tween.Delay(card.Root, 0.32f, () => UnityEngine.Object.Destroy(card.Root.gameObject));

                bin.Items++;
                bin.Count.text = bin.Items.ToString();
                Tween.Pop(bin.Image.transform, 1.1f, 0.35f);
                Tween.Pop(bin.Count.transform, 1.5f, 0.4f);
                var p = Fx.PosOf(bin.Image.transform);
                Fx.Sparkles(p, UIKit.Accent, 22, 500f);
                Sfx.Correct();
                Fx.Shockwave(p, bin.Color, 420f);

                SetFeedback((firstTry ? "Great! " : "Yes! ") + item.Fact, UIKit.Good);
                UpdateStatus();
                Tween.Delay(screen, 1.6f, NextCard);
            }
            else
            {
                firstTry = false;
                Sfx.Wrong();
                Fx.Puff(Fx.PosOf(drag.Rect), UIKit.Bad);
                Tween.MoveArc(drag.Rect, cardHome, 200f, 0.6f);
                Tween.Shake(bin.Image.rectTransform);
                Tween.Flash(bin.Image, UIKit.Bad, new Color(bin.Color.r, bin.Color.g, bin.Color.b, 0.9f));
                string hint = item.Natural
                    ? $"Hmm... does {item.Name.ToLower()} come straight from nature? Try the other box!"
                    : $"Hmm... did people make {item.Name.ToLower()}? Try the other box!";
                SetFeedback(hint, UIKit.Bad);
            }
        }

        void SetFeedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            Tween.ScaleFromTo(feedback.transform, 0.7f, 1f, 0.35f);
        }

        void UpdateStatus()
        {
            status.text = $"{round} / {deck.Count}";
            Tween.Pop(status.transform, 1.3f, 0.3f);
        }

        void Finish()
        {
            int stars = SolarSystem.SolarBoard.StarsFor(deck.Count - score, 1, 3);
            UIKit.ShowResult(screen, "Treasure sorter!",
                $"You sorted all {deck.Count} cards!\nRight on the first try: {score} out of {deck.Count}\n\n" +
                "Remember: people make products from natural resources.\nSand becomes glass, wood becomes paper, oil becomes plastic.",
                stars, Start, back);
        }
    }
}
