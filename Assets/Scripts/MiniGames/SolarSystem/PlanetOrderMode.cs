using System;
using System.Collections.Generic;
using Axiom.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// Drag the 8 planets from the tray onto their orbit positions, closest to the Sun first.
    /// Juice: planets fly in, leave a sparkle trail while dragged, the nearest slot lights up,
    /// correct drops burst with sparkles and a shockwave, wrong drops are thrown back on an arc,
    /// and finishing triggers a planet "wave" and confetti.
    /// </summary>
    public sealed class PlanetOrderMode
    {
        const float TrayY = -330f;
        const float SnapDistance = 120f;
        readonly Color SlotIdle = new Color(1, 1, 1, 0.3f);
        readonly Color SlotHover = new Color(1, 1, 1, 0.75f);

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, board;
        Text status, feedback;
        Image[] slots;
        bool[] filled;
        int hovered = -1;
        readonly Dictionary<DragItem, (PlanetView view, Vector2 home)> items =
            new Dictionary<DragItem, (PlanetView, Vector2)>();
        readonly List<PlanetView> placedViews = new List<PlanetView>();
        int placed, mistakes;

        public PlanetOrderMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("PlanetOrder", true);
            items.Clear();
            placedViews.Clear();
            placed = 0;
            mistakes = 0;
            hovered = -1;

            status = UIKit.CreateHeader(screen, "Planet Order", back);

            var instruction = UIKit.CreateLabel(screen,
                "Drag each planet to its place. Start with the one closest to the Sun!", 36, UIKit.TextDim);
            instruction.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1500, 60));

            feedback = UIKit.CreateLabel(screen, "", 34, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -215), new Vector2(1600, 60));

            board = UIKit.CreateRect("Board", screen).Stretch();
            SolarBoard.AddSun(board);

            int count = SolarSystemData.Planets.Length;
            slots = new Image[count];
            filled = new bool[count];
            for (int i = 0; i < count; i++)
            {
                var pos = SolarBoard.SlotPosition(i);
                var slot = UIKit.CreateImage(board, "Slot" + (i + 1), UIKit.Ring, SlotIdle);
                slot.rectTransform.At(pos, new Vector2(SolarBoard.SlotSize, SolarBoard.SlotSize));
                Tween.ScaleFromTo(slot.transform, 0f, 1f, 0.45f, 0.2f + i * 0.05f);
                slots[i] = slot;

                var number = UIKit.CreateLabel(board, (i + 1).ToString(), 30, UIKit.TextDim);
                number.rectTransform.At(pos + new Vector2(0, 118), new Vector2(80, 44));
                Tween.ScaleFromTo(number.transform, 0f, 1f, 0.4f, 0.3f + i * 0.05f);
            }

            var shuffled = new List<PlanetInfo>(SolarSystemData.Planets);
            UIKit.Shuffle(shuffled);
            for (int i = 0; i < shuffled.Count; i++)
            {
                var p = shuffled[i];
                var home = new Vector2(-770f + i * 220f, TrayY);
                var view = SolarBoard.AddPlanet(board, p, home, 1f, true);
                SolarBoard.AddNameLabel(view);
                Tween.MoveFrom(view.Root, new Vector2(0, -420), 0.7f, 0.35f + i * 0.07f);

                var drag = view.Root.gameObject.AddComponent<DragItem>();
                drag.Area = board;
                drag.Dropped = OnDropped;
                drag.Moved = OnMoved;
                items[drag] = (view, home);
            }

            UpdateStatus();
        }

        int NearestFreeSlot(Vector2 pos)
        {
            int nearest = -1;
            float best = SnapDistance;
            for (int i = 0; i < slots.Length; i++)
            {
                if (filled[i]) continue;
                float d = Vector2.Distance(pos, SolarBoard.SlotPosition(i));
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
            var view = items[item].view;
            if (UnityEngine.Random.value < 0.6f) Fx.Trail(Fx.PosOf(item.Rect), view.Planet.Base);
            SetHovered(NearestFreeSlot(item.Rect.anchoredPosition));
        }

        /// <summary>The slot under the dragged planet glows, so it is clear where it will land.</summary>
        void SetHovered(int index)
        {
            if (index == hovered) return;
            if (hovered >= 0 && !filled[hovered])
            {
                slots[hovered].color = SlotIdle;
                Tween.ScaleTo(slots[hovered].transform, 1f, 0.15f);
            }
            hovered = index;
            if (hovered >= 0)
            {
                slots[hovered].color = SlotHover;
                Tween.ScaleTo(slots[hovered].transform, 1.15f, 0.15f);
            }
        }

        void OnDropped(DragItem item)
        {
            var (view, home) = items[item];
            var planet = view.Planet;
            int target = NearestFreeSlot(item.Rect.anchoredPosition);
            SetHovered(-1);

            if (target < 0)
            {
                Tween.MoveArc(item.Rect, home, 60f, 0.4f);
                return;
            }

            int correct = planet.Order - 1;
            var slot = slots[target];
            if (target == correct)
            {
                filled[target] = true;
                item.Locked = true;
                view.Hit.raycastTarget = false;
                placedViews.Add(view);

                Tween.Move(item.Rect, SolarBoard.SlotPosition(target), 0.15f);
                Tween.Pop(item.Rect, 1.3f, 0.4f);
                slot.color = new Color(UIKit.Good.r, UIKit.Good.g, UIKit.Good.b, 0.85f);
                Tween.ScaleFromTo(slot.transform, 1.5f, 1f, 0.4f);

                var p = Fx.PosOf(slot.transform);
                Fx.Shockwave(p, planet.Base, 280f);
                Fx.Sparkles(p, UIKit.Accent, 22, 480f);

                SetFeedback($"Yes! {planet.Name} is planet number {planet.Order}. {planet.Fact}", UIKit.Good);
                placed++;
                UpdateStatus();
                if (placed == slots.Length) Tween.Delay(screen, 0.8f, Celebrate);
            }
            else
            {
                mistakes++;
                Fx.Puff(Fx.PosOf(item.Rect), UIKit.Bad);
                Tween.MoveArc(item.Rect, home, 220f, 0.6f);
                Tween.Shake(slot.rectTransform);
                Tween.Flash(slot, UIKit.Bad, SlotIdle);
                string where = target < correct ? "farther from" : "closer to";
                SetFeedback($"Not quite! {planet.Name} is {where} the Sun. Try again!", UIKit.Bad);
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

        /// <summary>Planets jump one after another from the Sun outwards, then confetti and the result screen.</summary>
        void Celebrate()
        {
            SetFeedback("You built the whole Solar System!", UIKit.Accent);
            placedViews.Sort((a, b) => a.Planet.Order.CompareTo(b.Planet.Order));
            for (int i = 0; i < placedViews.Count; i++)
            {
                var v = placedViews[i];
                Tween.Delay(screen, i * 0.12f, () =>
                {
                    Tween.Pop(v.Root, 1.45f, 0.45f);
                    Fx.Sparkles(Fx.PosOf(v.Root), v.Planet.Base, 12, 350f);
                });
            }
            Tween.Delay(screen, placedViews.Count * 0.12f + 0.2f, () => Fx.ConfettiBurst(Vector2.zero, 90));
            Tween.Delay(screen, placedViews.Count * 0.12f + 1.4f, Finish);
        }

        void Finish()
        {
            int stars = SolarBoard.StarsFor(mistakes, 1, 4);
            UIKit.ShowResult(screen, "Amazing!",
                "You put all 8 planets in order!\n\nA trick to remember them:\n" +
                "My Very Educated Mother Just Served Us Noodles\n(Mercury, Venus, Earth, Mars, Jupiter, Saturn, Uranus, Neptune)",
                stars, Start, back);
        }
    }
}
