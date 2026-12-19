using System;
using System.Collections.Generic;
using Axiom.Core;
using Axiom.MiniGames.SolarSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>
    /// A simple electric circuit with a gap. For each object the child predicts: will the bulb light up?
    /// The object flies into the gap; metals close the circuit and the bulb shines.
    /// Tested objects go to the "Conductors" or "Insulators" shelf.
    /// </summary>
    public sealed class CircuitLabMode
    {
        const int Rounds = 8;

        // circuit geometry (reference pixels from the screen centre)
        const float Left = -800f, Right = -260f, Top = 190f, Bottom = -250f, Wire = 12f;
        static Vector2 GapPos => new Vector2(Right, -30f);
        static Vector2 BulbPos => new Vector2((Left + Right) * 0.5f, 265f);
        static Vector2 CardPos => new Vector2(240f, 70f);

        static Color WireColor => new Color(0.88f, 0.55f, 0.28f);
        static Color GlowOff => new Color(1f, 0.85f, 0.35f, 0f);
        static Color GlowOn => new Color(1f, 0.85f, 0.35f, 0.95f);
        static Color GlassOff => new Color(0.85f, 0.9f, 1f, 0.35f);
        static Color GlassOn => new Color(1f, 0.95f, 0.65f, 1f);

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, board;
        Text status, question, feedback;
        Image glow, rays, glass, filament;
        Button yes, no;
        RectTransform conductorShelf, insulatorShelf;
        int conductorCount, insulatorCount;
        readonly List<Item> deck = new List<Item>();
        ItemCard current;
        int index, score;

        public CircuitLabMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        public void Start()
        {
            screen = hub.NewScreen("CircuitLab", true);
            index = 0;
            score = 0;
            conductorCount = 0;
            insulatorCount = 0;

            status = UIKit.CreateHeader(screen, "Light the Bulb", back);
            board = UIKit.CreateRect("Board", screen).Stretch();

            question = UIKit.CreateLabel(screen, "", 42, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            question.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -160), new Vector2(1700, 70));

            feedback = UIKit.CreateLabel(screen, "", 32, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakePill(feedback);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 0f), new Vector2(0, 110), new Vector2(1750, 110));

            BuildCircuit();
            conductorShelf = BuildShelf("Conductors", "Electricity flows", new Vector2(700, 120), UIKit.Good);
            insulatorShelf = BuildShelf("Insulators", "Electricity is blocked", new Vector2(700, -180), UIKit.Bad);

            yes = UIKit.CreateButton(board, "Yes!", UIKit.Good, () => Answer(true), 46);
            ((RectTransform)yes.transform).At(new Vector2(120, -200), new Vector2(220, 100));
            no = UIKit.CreateButton(board, "No", UIKit.Bad, () => Answer(false), 46);
            ((RectTransform)no.transform).At(new Vector2(360, -200), new Vector2(220, 100));
            SetButtons(false);

            var conductors = new List<Item>();
            var insulators = new List<Item>();
            foreach (var i in EarthData.CircuitItems) (i.Conducts ? conductors : insulators).Add(i);
            UIKit.Shuffle(conductors);
            UIKit.Shuffle(insulators);
            deck.Clear();
            deck.AddRange(conductors.GetRange(0, Rounds / 2));
            deck.AddRange(insulators.GetRange(0, Rounds / 2));
            UIKit.Shuffle(deck);

            Tween.Delay(screen, 0.8f, ShowItem);
        }

        // ---------- scene ----------

        void AddWire(Vector2 from, Vector2 to)
        {
            var w = UIKit.CreateImage(board, "Wire", null, WireColor);
            var size = new Vector2(Mathf.Abs(to.x - from.x) + Wire, Mathf.Abs(to.y - from.y) + Wire);
            w.rectTransform.At((from + to) * 0.5f, size);
            Tween.ScaleFromTo(w.transform, 0f, 1f, 0.4f, 0.15f, false);
        }

        void BuildCircuit()
        {
            float gapTop = GapPos.y + 75f, gapBottom = GapPos.y - 75f;
            AddWire(new Vector2(Left, Top), new Vector2(Right, Top));
            AddWire(new Vector2(Left, Bottom), new Vector2(Right, Bottom));
            AddWire(new Vector2(Left, Top), new Vector2(Left, Bottom));
            AddWire(new Vector2(Right, Top), new Vector2(Right, gapTop));
            AddWire(new Vector2(Right, gapBottom), new Vector2(Right, Bottom));

            foreach (float y in new[] { gapTop, gapBottom })
            {
                var clip = UIKit.CreateImage(board, "Clip", UIKit.Circle, new Color(0.3f, 0.32f, 0.36f));
                clip.rectTransform.At(new Vector2(Right, y), new Vector2(34, 34));
            }

            // battery
            var battery = UIKit.CreateImage(board, "Battery", UIKit.Rounded, new Color(0.18f, 0.2f, 0.24f));
            battery.rectTransform.At(new Vector2((Left + Right) * 0.5f, Bottom), new Vector2(240, 110));
            var band = UIKit.CreateImage(battery.transform, "Band", UIKit.Rounded, new Color(0.95f, 0.7f, 0.15f));
            band.rectTransform.At(new Vector2(70, 0), new Vector2(90, 110));
            var plus = UIKit.CreateLabel(battery.transform, "+", 54, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            plus.rectTransform.At(new Vector2(70, 0), new Vector2(80, 100));
            var minus = UIKit.CreateLabel(battery.transform, "-", 54, Color.white, TextAnchor.MiddleCenter, FontStyle.Bold);
            minus.rectTransform.At(new Vector2(-80, 0), new Vector2(80, 100));
            var bl = UIKit.CreateLabel(board, "Battery", 26, UIKit.TextDim);
            bl.rectTransform.At(new Vector2((Left + Right) * 0.5f, Bottom - 85f), new Vector2(240, 40));

            // bulb
            glow = UIKit.CreateImage(board, "BulbGlow", FxArt.Glow, GlowOff);
            glow.rectTransform.At(BulbPos, new Vector2(700, 700));
            rays = UIKit.CreateImage(board, "BulbRays", FxArt.Rays, GlowOff);
            rays.rectTransform.At(BulbPos, new Vector2(440, 440));
            rays.gameObject.AddComponent<Spinner>().DegreesPerSecond = 25f;

            var socket = UIKit.CreateImage(board, "Socket", UIKit.Rounded, new Color(0.55f, 0.57f, 0.6f));
            socket.rectTransform.At(new Vector2(BulbPos.x, Top + 10f), new Vector2(70, 50));
            glass = UIKit.CreateImage(board, "Glass", UIKit.Circle, GlassOff);
            glass.rectTransform.At(BulbPos, new Vector2(150, 150));
            filament = UIKit.CreateImage(glass.transform, "Filament", UIKit.Ring, new Color(0.5f, 0.35f, 0.25f));
            filament.rectTransform.At(new Vector2(0, -10), new Vector2(50, 50));
        }

        RectTransform BuildShelf(string title, string subtitle, Vector2 pos, Color color)
        {
            var shelf = UIKit.CreateImage(board, title, UIKit.Rounded, new Color(color.r, color.g, color.b, 0.25f));
            shelf.rectTransform.At(pos, new Vector2(380, 270));
            Tween.MoveFrom(shelf.rectTransform, new Vector2(500, 0), 0.6f, 0.2f);
            var t = UIKit.CreateLabel(shelf.transform, title, 36, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(new Vector2(0, 105), new Vector2(360, 50));
            var s = UIKit.CreateLabel(shelf.transform, subtitle, 24, UIKit.TextDim);
            s.rectTransform.At(new Vector2(0, 72), new Vector2(360, 36));
            return shelf.rectTransform;
        }

        void SetBulb(bool on)
        {
            Tween.Flash(glow, on ? GlowOff : GlowOn, on ? GlowOn : GlowOff, on ? 0.25f : 0.5f);
            Tween.Flash(rays, on ? GlowOff : GlowOn, on ? new Color(1f, 0.9f, 0.5f, 0.7f) : GlowOff, on ? 0.25f : 0.5f);
            glass.color = on ? GlassOn : GlassOff;
            filament.color = on ? Color.white : new Color(0.5f, 0.35f, 0.25f);
            if (on) Tween.Pop(glass.transform, 1.25f, 0.4f);
        }

        void SetButtons(bool on)
        {
            yes.interactable = on;
            no.interactable = on;
            if (on)
            {
                Tween.ScaleFromTo(yes.transform, 0.5f, 1f, 0.4f);
                Tween.ScaleFromTo(no.transform, 0.5f, 1f, 0.4f, 0.06f);
            }
        }

        // ---------- flow ----------

        void ShowItem()
        {
            if (index >= deck.Count)
            {
                Fx.ConfettiBurst(Vector2.zero, 80);
                Tween.Delay(screen, 1.2f, Finish);
                return;
            }

            var item = deck[index];
            status.text = $"{index + 1} / {deck.Count}";
            question.text = $"Will the bulb light up with the {item.Name.ToLower()}?";
            Tween.ScaleFromTo(question.transform, 0.6f, 1f, 0.4f);
            feedback.text = "";

            current = EarthUI.CreateCard(board, item, CardPos, new Vector2(300, 320), false, true, 32);
            Tween.ScaleFromTo(current.Root, 0f, 1f, 0.5f);
            Tween.Rotate(current.Root, 20f, 0f, 0.5f);
            SetButtons(true);
        }

        void Answer(bool predictedOn)
        {
            if (current == null || !yes.interactable) return;
            SetButtons(false);
            var card = current;
            var item = card.Item;

            Tween.MoveArc(card.Root, GapPos, 160f, 0.6f);
            Tween.ScaleTo(card.Root, 0.45f, 0.6f);

            Tween.Delay(screen, 0.7f, () =>
            {
                bool correct = predictedOn == item.Conducts;
                Sfx.Play(correct ? "sfx_correct" : "sfx_wrong");
                if (correct) score++;

                if (item.Conducts)
                {
                    SetBulb(true);
                    Fx.Sparkles(Fx.PosOf(glass.transform), UIKit.Accent, 30, 600f);
                    Fx.Shockwave(Fx.PosOf(glass.transform), UIKit.Accent, 420f);
                    Fx.Sparkles(Fx.PosOf(card.Root), new Color(0.6f, 0.85f, 1f), 14, 300f);
                }
                else
                {
                    Fx.Puff(Fx.PosOf(card.Root), new Color(0.6f, 0.6f, 0.65f), 6);
                    Tween.Shake(glass.rectTransform, 0.3f, 8f);
                }

                string lead = correct ? "Correct! " : "Not quite! ";
                string result = item.Conducts ? "The bulb lights up. " : "The bulb stays dark. ";
                feedback.text = lead + result + item.Fact;
                feedback.color = correct ? UIKit.Good : UIKit.TextMain;
                Tween.ScaleFromTo(feedback.transform, 0.7f, 1f, 0.35f);

                Tween.Delay(screen, 2.8f, () => Shelve(card));
            });
        }

        void Shelve(ItemCard card)
        {
            if (card.Item.Conducts) SetBulb(false);

            var shelf = card.Item.Conducts ? conductorShelf : insulatorShelf;
            int n = card.Item.Conducts ? conductorCount++ : insulatorCount++;
            var target = shelf.anchoredPosition + new Vector2(-120f + (n % 4) * 80f, -10f - (n / 4) * 90f);
            Tween.MoveArc(card.Root, target, 120f, 0.5f);
            Tween.ScaleTo(card.Root, 0.24f, 0.5f);
            Tween.Delay(screen, 0.55f, () => Fx.Sparkles(Fx.PosOf(card.Root), Color.white, 6, 200f));

            current = null;
            index++;
            Tween.Delay(screen, 0.7f, ShowItem);
        }

        void Finish()
        {
            int stars = SolarBoard.StarsFor(deck.Count - score, 1, 3);
            UIKit.ShowResult(screen, "Bright idea!",
                $"You predicted {score} out of {deck.Count} correctly!\n\n" +
                "Metals let electricity flow: they are conductors.\n" +
                "Plastic, wood, glass and rubber block it: they are insulators.",
                stars, Start, back);
        }
    }
}
