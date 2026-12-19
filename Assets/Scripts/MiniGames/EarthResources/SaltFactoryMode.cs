using System;
using System.Collections.Generic;
using Axiom.Core;
using Axiom.MiniGames.SolarSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>
    /// "From the sea to the salt shaker": drag the 5 step cards into the right order.
    /// Wrong cards are thrown back with a hint; finishing shows where salt is made in Israel.
    /// </summary>
    public sealed class SaltFactoryMode
    {
        const float SlotY = 70f, TrayY = -320f, SnapDistance = 160f;
        readonly Vector2 cardSize = new Vector2(300, 270);

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, board;
        Text status, feedback;
        Image[] slots;
        bool[] filled;
        int hovered = -1;
        readonly Dictionary<DragItem, (ItemCard card, int order, Vector2 home)> items =
            new Dictionary<DragItem, (ItemCard, int, Vector2)>();
        readonly List<ItemCard> placedCards = new List<ItemCard>();
        int placed, mistakes;

        public SaltFactoryMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        static Vector2 SlotPos(int i) => new Vector2(-720f + i * 360f, SlotY);

        Color SlotIdle => new Color(1, 1, 1, 0.12f);

        public void Start()
        {
            screen = hub.NewScreen("SaltFactory", true);
            items.Clear();
            placedCards.Clear();
            placed = 0;
            mistakes = 0;
            hovered = -1;

            status = UIKit.CreateHeader(screen, "Salt from the Sea", back);

            var instruction = UIKit.CreateLabel(screen, "How does sea water become kitchen salt? Put the steps in order!",
                36, UIKit.TextDim);
            instruction.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1600, 60));

            feedback = UIKit.CreateLabel(screen, "", 34, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakePill(feedback);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(1600, 60));

            board = UIKit.CreateRect("Board", screen).Stretch();

            var steps = EarthData.SaltSteps;
            slots = new Image[steps.Length];
            filled = new bool[steps.Length];
            for (int i = 0; i < steps.Length; i++)
            {
                var slot = UIKit.CreateImage(board, "Slot" + (i + 1), UIKit.Rounded, SlotIdle);
                slot.rectTransform.At(SlotPos(i), cardSize + new Vector2(16, 16));
                Tween.ScaleFromTo(slot.transform, 0f, 1f, 0.45f, 0.2f + i * 0.06f);
                slots[i] = slot;

                var num = UIKit.CreateLabel(slot.transform, "Step " + (i + 1), 34, new Color(1, 1, 1, 0.4f),
                    TextAnchor.MiddleCenter, FontStyle.Bold);
                num.rectTransform.Stretch();

                if (i < steps.Length - 1)
                {
                    var arrow = UIKit.CreateLabel(board, ">", 60, new Color(1, 1, 1, 0.35f), TextAnchor.MiddleCenter, FontStyle.Bold);
                    arrow.rectTransform.At(SlotPos(i) + new Vector2(180, 0), new Vector2(40, 80));
                }
            }

            var order = new List<int> { 0, 1, 2, 3, 4 };
            UIKit.Shuffle(order);
            for (int i = 0; i < order.Count; i++)
            {
                var step = steps[order[i]];
                var home = new Vector2(-720f + i * 360f, TrayY);
                var card = CreateStepCard(step, home);
                Tween.MoveFrom(card.Root, new Vector2(0, -450), 0.7f, 0.4f + i * 0.08f);

                var drag = card.Root.gameObject.AddComponent<DragItem>();
                drag.Area = board;
                drag.Moved = OnMoved;
                drag.Dropped = OnDropped;
                items[drag] = (card, order[i], home);
            }
            UpdateStatus();
        }

        ItemCard CreateStepCard(Item step, Vector2 pos)
        {
            var bg = UIKit.CreateImage(board, step.Id, UIKit.Rounded, EarthUI.CardColor);
            bg.raycastTarget = true;
            bg.rectTransform.At(pos, cardSize);

            var icon = UIKit.CreateImage(bg.rectTransform, "Icon", MaterialArt.Get(step), Color.white);
            icon.preserveAspect = true;
            icon.rectTransform.At(new Vector2(0, 62), new Vector2(110, 110));
            icon.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0, 4);

            var text = UIKit.CreateLabel(bg.rectTransform, step.Name, 26, EarthUI.CardText, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.At(new Vector2(0, -60), new Vector2(cardSize.x - 30, 130));
            return new ItemCard { Item = step, Root = bg.rectTransform, Bg = bg, Icon = icon, Label = text };
        }

        int NearestFreeSlot(Vector2 pos)
        {
            int nearest = -1;
            float best = SnapDistance;
            for (int i = 0; i < slots.Length; i++)
            {
                if (filled[i]) continue;
                float d = Vector2.Distance(pos, SlotPos(i));
                if (d < best)
                {
                    best = d;
                    nearest = i;
                }
            }
            return nearest;
        }

        void OnMoved(DragItem item)
        {
            if (UnityEngine.Random.value < 0.5f) Fx.Trail(Fx.PosOf(item.Rect), new Color(0.6f, 0.85f, 1f));
            int index = NearestFreeSlot(item.Rect.anchoredPosition);
            if (index == hovered) return;
            if (hovered >= 0 && !filled[hovered])
            {
                slots[hovered].color = SlotIdle;
                Tween.ScaleTo(slots[hovered].transform, 1f, 0.15f);
            }
            hovered = index;
            if (hovered >= 0)
            {
                slots[hovered].color = new Color(1, 1, 1, 0.35f);
                Tween.ScaleTo(slots[hovered].transform, 1.06f, 0.15f);
            }
        }

        void OnDropped(DragItem drag)
        {
            var (card, order, home) = items[drag];
            int target = NearestFreeSlot(drag.Rect.anchoredPosition);
            if (hovered >= 0 && !filled[hovered])
            {
                slots[hovered].color = SlotIdle;
                Tween.ScaleTo(slots[hovered].transform, 1f, 0.15f);
            }
            hovered = -1;

            if (target < 0)
            {
                Tween.MoveArc(drag.Rect, home, 60f, 0.4f);
                return;
            }

            if (target == order)
            {
                filled[target] = true;
                drag.Locked = true;
                card.Bg.raycastTarget = false;
                placedCards.Add(card);
                Tween.Move(drag.Rect, SlotPos(target), 0.15f);
                Tween.Pop(drag.Rect, 1.15f, 0.4f);
                slots[target].color = new Color(UIKit.Good.r, UIKit.Good.g, UIKit.Good.b, 0.8f);
                var p = Fx.PosOf(slots[target].transform);
                Fx.Sparkles(p, new Color(0.85f, 0.95f, 1f), 22, 480f);
                Sfx.Correct();
                Fx.Shockwave(p, UIKit.Good, 420f);
                SetFeedback($"Step {target + 1}: correct!", UIKit.Good);
                placed++;
                UpdateStatus();
                if (placed == slots.Length) Tween.Delay(screen, 0.7f, Celebrate);
            }
            else
            {
                mistakes++;
                Sfx.Wrong();
                Fx.Puff(Fx.PosOf(drag.Rect), UIKit.Bad);
                Tween.MoveArc(drag.Rect, home, 220f, 0.6f);
                Tween.Shake(slots[target].rectTransform);
                Tween.Flash(slots[target], UIKit.Bad, SlotIdle);
                SetFeedback(target < order ? "Hmm, something has to happen before that. Try again!"
                                           : "This one happens earlier. Try again!", UIKit.Bad);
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
            status.text = $"{placed} / {slots.Length}";
            Tween.Pop(status.transform, 1.3f, 0.3f);
        }

        /// <summary>The cards light up one after another, like the salt moving down the factory line.</summary>
        void Celebrate()
        {
            SetFeedback("From the sea to your salt shaker!", UIKit.Accent);
            placedCards.Sort((a, b) => a.Root.anchoredPosition.x.CompareTo(b.Root.anchoredPosition.x));
            for (int i = 0; i < placedCards.Count; i++)
            {
                var c = placedCards[i];
                Tween.Delay(screen, i * 0.18f, () =>
                {
                    Tween.Pop(c.Root, 1.2f, 0.4f);
                    Fx.Sparkles(Fx.PosOf(c.Root), Color.white, 14, 380f);
                });
            }
            Tween.Delay(screen, placedCards.Count * 0.18f + 0.2f, () => Fx.ConfettiBurst(Vector2.zero, 90));
            Tween.Delay(screen, placedCards.Count * 0.18f + 1.4f, Finish);
        }

        void Finish()
        {
            int stars = SolarBoard.StarsFor(mistakes, 0, 2);
            UIKit.ShowResult(screen, "Salt master!",
                "In Israel we get salt from the sea at Atlit\nand from the Dead Sea.\n\n" +
                "Salt is not only for cooking!\nPotash from the Dead Sea helps plants grow,\nand salt keeps food fresh for a long time.",
                stars, Start, back);
        }
    }
}
