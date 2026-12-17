using System;
using Axiom.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>Solar System mini-game: a menu with a live orbiting solar system and three learning modes.</summary>
    public sealed class SolarSystemGame : MiniGame
    {
        public override string Title => "Solar System";
        public override string Subtitle => "Explore the planets around our Sun";
        public override Color Color => new Color(0.24f, 0.34f, 0.85f);

        public override void Open(GameHub hub) => ShowMenu(hub, true);

        static void ShowMenu(GameHub hub, bool warp)
        {
            var s = hub.NewScreen("SolarSystemMenu", warp);
            UIKit.CreateHeader(s, "Solar System", hub.ShowHome);

            OrbitSystem.Create(s, new Vector2(-470, -40));

            void Back() => ShowMenu(hub, false);
            AddModeButton(s, 0, "Planet Order", "Put the planets in order from the Sun",
                new Color(0.95f, 0.55f, 0.2f), () => new PlanetOrderMode(hub, Back).Start());
            AddModeButton(s, 1, "Find the Planet", "Can you spot the right planet?",
                new Color(0.25f, 0.68f, 0.5f), () => new FindPlanetMode(hub, Back).Start());
            AddModeButton(s, 2, "Space Quiz", "Answer fun questions about space",
                new Color(0.62f, 0.38f, 0.85f), () => new SpaceQuizMode(hub, Back).Start());
            AddModeButton(s, 3, "Space Mission", "Pack, launch and fly to a planet!",
                new Color(0.9f, 0.35f, 0.45f), () => new SpaceMissionMode(hub, Back).Start());
        }

        static void AddModeButton(RectTransform s, int index, string title, string subtitle, Color color, Action onClick)
        {
            var b = UIKit.CreateButton(s, title, color, onClick, 46);
            var rt = (RectTransform)b.transform;
            rt.At(new Vector2(450, 255 - index * 175), new Vector2(720, 150));
            Tween.MoveFrom(rt, new Vector2(900, 0), 0.6f, 0.2f + index * 0.1f);

            var t = b.GetComponentInChildren<Text>();
            t.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0, 24), new Vector2(680, 60));
            var sub = UIKit.CreateLabel(b.transform, subtitle, 28, new Color(1, 1, 1, 0.85f));
            sub.rectTransform.At(new Vector2(0, -34), new Vector2(680, 44));
        }
    }

    /// <summary>A planet on screen: an invisible hit area (root) holding a glow halo and a gently floating picture.</summary>
    public sealed class PlanetView
    {
        public PlanetInfo Planet;
        public RectTransform Root;   // move / drag / shake this
        public Image Hit;            // raycast target (invisible)
        public Image Visual;         // the planet picture (floats a little)
        public Image Halo;           // atmosphere glow
        public Text Label;
    }

    /// <summary>Shared layout and visuals: the animated Sun and 8 orbit positions in a row.</summary>
    public static class SolarBoard
    {
        public const float RowY = 60f;
        public const float SlotSize = 170f;

        public static Vector2 SlotPosition(int index) => new Vector2(-600f + index * 210f, RowY);

        /// <summary>The Sun with two layers of slowly turning rays and a pulsing glow.</summary>
        public static RectTransform AddSunVisual(RectTransform parent, Vector2 pos, float size)
        {
            var root = UIKit.CreateRect("Sun", parent).At(pos, new Vector2(size, size));

            var glow = UIKit.CreateImage(root, "Glow", FxArt.Glow, new Color(1f, 0.6f, 0.15f, 0.55f));
            glow.rectTransform.At(Vector2.zero, new Vector2(size * 1.9f, size * 1.9f));
            glow.gameObject.AddComponent<Breathe>().Speed = 1.1f;

            var rays1 = UIKit.CreateImage(root, "Rays", FxArt.Rays, new Color(1f, 0.75f, 0.25f, 0.55f));
            rays1.rectTransform.At(Vector2.zero, new Vector2(size * 1.75f, size * 1.75f));
            rays1.gameObject.AddComponent<Spinner>().DegreesPerSecond = 6f;

            var rays2 = UIKit.CreateImage(root, "Rays2", FxArt.Rays, new Color(1f, 0.9f, 0.5f, 0.35f));
            rays2.rectTransform.At(Vector2.zero, new Vector2(size * 1.5f, size * 1.5f));
            rays2.rectTransform.localRotation = Quaternion.Euler(0, 0, 13f);
            rays2.gameObject.AddComponent<Spinner>().DegreesPerSecond = -4f;

            var body = UIKit.CreateImage(root, "Body", PlanetArt.Sun(), Color.white);
            body.rectTransform.At(Vector2.zero, new Vector2(size, size));
            var breathe = body.gameObject.AddComponent<Breathe>();
            breathe.ScaleAmount = 0.02f;
            breathe.AlphaAmount = 0f;
            breathe.Speed = 2f;
            return root;
        }

        public static void AddSun(RectTransform board)
        {
            var path = UIKit.CreateImage(board, "OrbitPath", null, new Color(1, 1, 1, 0.12f));
            path.rectTransform.At(new Vector2(150f, RowY), new Vector2(1640, 4));

            AddSunVisual(board, new Vector2(-960f, RowY), 640f);
        }

        /// <summary>Creates a planet view. Saturn keeps its wide ring aspect.</summary>
        public static PlanetView AddPlanet(RectTransform parent, PlanetInfo p, Vector2 pos, float scale = 1f,
            bool interactive = false)
        {
            var sprite = PlanetArt.Get(p);
            float h = PlanetArt.DisplayHeight(p) * scale;
            float w = h * PlanetArt.Aspect(sprite);

            var hit = UIKit.CreateImage(parent, p.Name, null, new Color(1, 1, 1, 0f));
            hit.raycastTarget = interactive;
            hit.rectTransform.At(pos, new Vector2(Mathf.Max(w, h), h));

            var halo = UIKit.CreateImage(hit.rectTransform, "Halo", FxArt.Glow,
                new Color(p.Base.r, p.Base.g, p.Base.b, 0.45f));
            halo.rectTransform.At(Vector2.zero, new Vector2(h * 1.8f, h * 1.8f));
            halo.gameObject.AddComponent<Breathe>().Speed = 1.3f;

            var visual = UIKit.CreateImage(hit.rectTransform, "Visual", sprite, Color.white);
            visual.preserveAspect = true;
            visual.rectTransform.At(Vector2.zero, new Vector2(w, h));
            var bob = visual.gameObject.AddComponent<Bob>();
            bob.Amplitude = new Vector2(0f, 5f * scale);
            bob.Speed = UnityEngine.Random.Range(1.2f, 1.8f);

            return new PlanetView { Planet = p, Root = hit.rectTransform, Hit = hit, Visual = visual, Halo = halo };
        }

        public static Text AddNameLabel(PlanetView view, int fontSize = 30)
        {
            var label = UIKit.CreateLabel(view.Root, view.Planet.Name, fontSize, UIKit.TextMain, TextAnchor.MiddleCenter,
                FontStyle.Bold);
            float below = view.Root.sizeDelta.y * 0.5f + 26f;
            label.rectTransform.At(new Vector2(0, -below), new Vector2(260, 44));
            view.Label = label;
            return label;
        }

        public static int StarsFor(int mistakes, int okMistakes, int fineMistakes)
        {
            if (mistakes <= okMistakes) return 3;
            return mistakes <= fineMistakes ? 2 : 1;
        }
    }
}
