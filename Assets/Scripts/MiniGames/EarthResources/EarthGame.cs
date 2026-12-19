using System;
using System.Collections.Generic;
using Axiom.Core;
using Axiom.MiniGames.SolarSystem;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>"Earth's Treasures": natural resources, rocks, metals and salt (grade 5, unit 1).</summary>
    public sealed class EarthGame : MiniGame
    {
        public override string Id => "earth";
        public override string Title => Loc.T("game.earth.title");
        public override string Subtitle => Loc.T("game.earth.subtitle");
        public override Color Color => new Color(0.78f, 0.5f, 0.2f);
        // Locked for now: the card shows "Coming soon". All modes stay in the project; set to true to unlock.
        public override bool IsAvailable => false;
        public override Color CardColor => new Color(0.97f, 0.7f, 0.36f);
        public override void DrawCardArt(RectTransform area) => CardArt.Treasure(area);

        public override void Open(GameHub hub) => ShowMenu(hub, true);

        static void ShowMenu(GameHub hub, bool warp)
        {
            var s = hub.NewScreen("EarthMenu", warp);
            UIKit.CreateHeader(s, "Earth's Treasures", hub.ShowHome);

            TreasureCarousel.Create(s, new Vector2(-470, -40));

            void Back() => ShowMenu(hub, false);
            AddModeButton(s, 0, "Natural or Made?", "Sort things from nature and things people made",
                new Color(0.25f, 0.65f, 0.38f), () => new NaturalOrMadeMode(hub, Back).Start());
            AddModeButton(s, 1, "Rock Detective", "Solve riddles about the rocks of Israel",
                new Color(0.55f, 0.45f, 0.38f), () => new RockDetectiveMode(hub, Back).Start());
            AddModeButton(s, 2, "Light the Bulb", "Which materials let electricity through?",
                new Color(0.95f, 0.62f, 0.15f), () => new CircuitLabMode(hub, Back).Start());
            AddModeButton(s, 3, "Salt from the Sea", "Put the steps of making salt in order",
                new Color(0.25f, 0.55f, 0.9f), () => new SaltFactoryMode(hub, Back).Start());
        }

        static void AddModeButton(RectTransform s, int index, string title, string subtitle, Color color, Action onClick)
        {
            // soft pastel version of the mode colour, ink text like the reference menus
            var fill = Color.Lerp(color, UIKit.Cream, 0.4f);
            var b = UIKit.CreateMenuButton(s, title, subtitle, fill, null, onClick);
            var rt = (RectTransform)b.transform;
            rt.At(new Vector2(450, 255 - index * 175), new Vector2(760, 150));
            Tween.MoveFrom(rt, new Vector2(900, 0), 0.6f, 0.2f + index * 0.08f);
        }
    }

    /// <summary>A card with an item picture and its name.</summary>
    public sealed class ItemCard
    {
        public Item Item;
        public RectTransform Root;
        public Image Bg;
        public Image Icon;
        public Text Label;
    }

    public static class EarthUI
    {
        public static Color CardColor => new Color(0.96f, 0.94f, 0.88f);
        public static Color CardText => new Color(0.18f, 0.16f, 0.22f);

        public static ItemCard CreateCard(RectTransform parent, Item item, Vector2 pos, Vector2 size,
            bool interactive, bool showName = true, int fontSize = 30)
        {
            var bg = UIKit.CreateImage(parent, item.Id, UIKit.Rounded, CardColor);
            bg.raycastTarget = interactive;
            bg.rectTransform.At(pos, size);

            float iconSize = Mathf.Min(size.x, size.y) * (showName ? 0.6f : 0.8f);
            var icon = UIKit.CreateImage(bg.rectTransform, "Icon", MaterialArt.Get(item), Color.white);
            icon.preserveAspect = true;
            icon.rectTransform.At(new Vector2(0, showName ? size.y * 0.1f : 0f), new Vector2(iconSize, iconSize));
            var bob = icon.gameObject.AddComponent<Bob>();
            bob.Amplitude = new Vector2(0f, 4f);

            Text label = null;
            if (showName)
            {
                label = UIKit.CreateInkLabel(bg.rectTransform, item.Name, fontSize + 2); // plain ink: an outline makes dark text unreadable
                label.rectTransform.At(new Vector2(0, -size.y * 0.5f + fontSize + 6f), new Vector2(size.x - 20f, fontSize * 2.4f));
            }

            return new ItemCard { Item = item, Root = bg.rectTransform, Bg = bg, Icon = icon, Label = label };
        }
    }

    /// <summary>The Earth with treasure icons circling around it (menu decoration).</summary>
    public class TreasureCarousel : MonoBehaviour
    {
        sealed class Orbiter
        {
            public RectTransform Rt;
            public float Angle;
            public bool InFront;
        }

        const float Rx = 360f, Ry = 120f, Speed = 18f;
        readonly List<Orbiter> orbiters = new List<Orbiter>();
        RectTransform back, front;

        public static void Create(RectTransform parent, Vector2 center)
        {
            var root = UIKit.CreateRect("TreasureCarousel", parent).At(center, Vector2.zero);
            root.gameObject.AddComponent<TreasureCarousel>().Build(root);
        }

        void Build(RectTransform root)
        {
            var path = UIKit.CreateImage(root, "Path", FxArt.ThinRing, new Color(1, 1, 1, 0.15f));
            path.rectTransform.At(Vector2.zero, new Vector2(Rx * 2f, Ry * 2f));

            back = UIKit.CreateRect("Back", root).At(Vector2.zero, Vector2.zero);
            var earth = SolarBoard.AddPlanet(root, SolarSystemData.ByName("Earth"), Vector2.zero, 2.1f);
            Tween.ScaleFromTo(earth.Root, 0f, 1f, 0.8f, 0.1f);
            front = UIKit.CreateRect("Front", root).At(Vector2.zero, Vector2.zero);

            var picks = new List<Item>(EarthData.NaturalOrMade);
            picks.RemoveAll(i => !i.Natural);
            picks.Add(EarthData.Rocks[0]);
            picks.Add(EarthData.CircuitItems[2]);
            for (int i = 0; i < picks.Count; i++)
            {
                var img = UIKit.CreateImage(front, picks[i].Id, MaterialArt.Get(picks[i]), Color.white);
                img.preserveAspect = true;
                img.rectTransform.At(Vector2.zero, new Vector2(84, 84));
                orbiters.Add(new Orbiter { Rt = img.rectTransform, Angle = i * 360f / picks.Count, InFront = true });
            }
            Place(0f);
        }

        void Update() => Place(Time.deltaTime);

        void Place(float dt)
        {
            foreach (var o in orbiters)
            {
                o.Angle = (o.Angle + Speed * dt) % 360f;
                float a = o.Angle * Mathf.Deg2Rad;
                float depth = Mathf.Sin(a);
                o.Rt.anchoredPosition = new Vector2(Mathf.Cos(a) * Rx, depth * Ry);
                o.Rt.localScale = Vector3.one * (1f - 0.25f * depth);
                o.Rt.localRotation = Quaternion.Euler(0, 0, o.Angle * 0.5f);

                bool inFront = depth < 0f;
                if (inFront != o.InFront)
                {
                    o.InFront = inFront;
                    o.Rt.SetParent(inFront ? front : back, false);
                }
            }
        }
    }
}
