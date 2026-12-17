using System;
using System.Collections.Generic;
using Axiom.Core;
using Axiom.MiniGames.EarthResources;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>Content for "Space Mission" (textbook chapter: people in space).</summary>
    [NoAutoStaticsCleanup] // read-only content, never changes at runtime
    public static class SpaceMissionData
    {
        static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>Things to pack. Natural = true means "needed in space".</summary>
        public static readonly Item[] Gear =
        {
            new Item { Id = "oxygen", Name = "Oxygen tank", Natural = true, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.55f, 0.78f, 0.98f), B = C(0.3f, 0.5f, 0.78f),
                Fact = "There is no air in space. Astronauts carry oxygen so they can breathe!" },
            new Item { Id = "water", Name = "Water", Natural = true, Pattern = Pattern.Waves, Shape = IconShape.Circle,
                A = C(0.25f, 0.6f, 0.95f), B = C(0.6f, 0.85f, 1f),
                Fact = "Astronauts need water to drink. On the space station they even clean it and use it again!" },
            new Item { Id = "spacefood", Name = "Space food", Natural = true, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(1f, 0.7f, 0.35f), B = C(0.85f, 0.45f, 0.15f),
                Fact = "Space food comes in special packets, so crumbs don't float around the rocket!" },
            new Item { Id = "spacesuit", Name = "Space suit", Natural = true, Pattern = Pattern.Fluffy, Shape = IconShape.Tile,
                A = C(0.97f, 0.97f, 0.99f), B = C(0.75f, 0.78f, 0.85f),
                Fact = "A space suit gives the astronaut air and protects from the burning heat and freezing cold of space." },

            new Item { Id = "umbrella", Name = "Umbrella", Natural = false, Pattern = Pattern.Gloss, Shape = IconShape.Circle,
                A = C(0.95f, 0.35f, 0.4f), B = C(0.7f, 0.15f, 0.2f),
                Fact = "It never rains in space, so an umbrella can stay at home!" },
            new Item { Id = "kite", Name = "Kite", Natural = false, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(1f, 0.55f, 0.8f), B = C(0.8f, 0.3f, 0.6f),
                Fact = "A kite needs wind to fly, and there is no air or wind in space." },
            new Item { Id = "fishingrod", Name = "Fishing rod", Natural = false, Pattern = Pattern.Grain, Shape = IconShape.Tile,
                A = C(0.7f, 0.5f, 0.3f), B = C(0.5f, 0.34f, 0.18f),
                Fact = "There are no lakes and no fish in space!" },
            new Item { Id = "flipflops", Name = "Flip-flops", Natural = false, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(1f, 0.85f, 0.3f), B = C(0.85f, 0.6f, 0.1f),
                Fact = "Astronauts wear strong space boots. Flip-flops would float right off their feet!" },
        };

        public static readonly Item Asteroid = new Item
        {
            Id = "asteroid", Name = "Asteroid", Pattern = Pattern.Pores, Shape = IconShape.Blob,
            A = C(0.55f, 0.5f, 0.47f), B = C(0.32f, 0.29f, 0.27f),
        };

        public sealed class Destination
        {
            public string Planet;
            public string Distance;
            public bool CanLand;
            public string Arrival;
        }

        public static readonly Destination[] Destinations =
        {
            new Destination { Planet = "Mars", Distance = "Close", CanLand = true,
                Arrival = "You landed on Mars, the Red Planet!\nMars has the tallest volcano in the Solar System.\nA day on Mars is almost as long as a day on Earth." },
            new Destination { Planet = "Jupiter", Distance = "Far", CanLand = false,
                Arrival = "You can't land on Jupiter: it's a giant ball of gas with no ground!\nYour rocket is flying around it instead.\nJupiter is so big that all the other planets could fit inside it." },
            new Destination { Planet = "Saturn", Distance = "Very far", CanLand = false,
                Arrival = "Saturn is made of gas too, so your rocket is flying around it.\nSaturn is so light that it could float\nin a giant bathtub of water!" },
        };
    }

    /// <summary>
    /// "Space Mission": 1) pack what an astronaut needs, 2) choose a planet, 3) fly there dodging asteroids
    /// and collecting stars (passing the planets in order), 4) land (or orbit a gas giant) and learn a fact.
    /// </summary>
    public sealed class SpaceMissionMode
    {
        const int NeededCount = 4;
        readonly Vector2 backpackPos = new Vector2(560, -60);
        readonly Vector2 backpackSize = new Vector2(520, 600);
        readonly Vector2 cardSize = new Vector2(220, 230);

        readonly GameHub hub;
        readonly Action back;

        RectTransform screen, board, backpack;
        Text status, feedback;
        readonly Dictionary<DragItem, (ItemCard card, Vector2 home)> cards = new Dictionary<DragItem, (ItemCard, Vector2)>();
        int packed, packMistakes;
        bool overBackpack;

        SpaceMissionData.Destination destination;
        PlanetInfo targetPlanet;
        SpaceFlight flight;

        public SpaceMissionMode(GameHub hub, Action back)
        {
            this.hub = hub;
            this.back = back;
        }

        // ---------------- 1. Pack the backpack ----------------

        public void Start()
        {
            screen = hub.NewScreen("SpaceMissionPack", true);
            cards.Clear();
            packed = 0;
            packMistakes = 0;
            overBackpack = false;

            status = UIKit.CreateHeader(screen, "Space Mission", back);
            status.text = "Step 1 / 3";

            var instruction = UIKit.CreateLabel(screen, "Get the astronaut ready! Drag what we need in space into the backpack.",
                34, UIKit.TextDim);
            instruction.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1700, 60));

            feedback = UIKit.CreateLabel(screen, "", 32, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -225), new Vector2(1750, 90));

            board = UIKit.CreateRect("Board", screen).Stretch();

            // backpack
            var bp = UIKit.CreateImage(board, "Backpack", UIKit.Rounded, new Color(0.42f, 0.32f, 0.68f, 0.95f));
            bp.rectTransform.At(backpackPos, backpackSize);
            backpack = bp.rectTransform;
            Tween.MoveFrom(backpack, new Vector2(700, 0), 0.6f, 0.2f);
            var title = UIKit.CreateLabel(backpack, "Space backpack", 40, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.At(new Vector2(0, 245), new Vector2(480, 60));
            for (int i = 0; i < NeededCount; i++)
            {
                var slot = UIKit.CreateImage(backpack, "Slot" + i, UIKit.Ring, new Color(1, 1, 1, 0.3f));
                slot.rectTransform.At(SlotPos(i), new Vector2(170, 170));
            }

            // items, in two rows on the left
            var gear = new List<Item>(SpaceMissionData.Gear);
            UIKit.Shuffle(gear);
            for (int i = 0; i < gear.Count; i++)
            {
                int col = i % 4, row = i / 4;
                var home = new Vector2(-800 + col * 250, 110 - row * 290);
                var card = EarthUI.CreateCard(board, gear[i], home, cardSize, true, true, 28);
                Tween.ScaleFromTo(card.Root, 0f, 1f, 0.45f, 0.3f + i * 0.06f);

                var drag = card.Root.gameObject.AddComponent<DragItem>();
                drag.Area = board;
                drag.Moved = OnMoved;
                drag.Dropped = OnDropped;
                cards[drag] = (card, home);
            }
        }

        static Vector2 SlotPos(int i) => new Vector2(i % 2 == 0 ? -115 : 115, i < 2 ? 75 : -145);

        bool InBackpack(Vector2 p)
        {
            var d = p - backpackPos;
            return Mathf.Abs(d.x) < backpackSize.x * 0.5f + 60f && Mathf.Abs(d.y) < backpackSize.y * 0.5f + 60f;
        }

        void OnMoved(DragItem drag)
        {
            if (UnityEngine.Random.value < 0.5f) Fx.Trail(Fx.PosOf(drag.Rect), new Color(0.7f, 0.85f, 1f));
            bool over = InBackpack(drag.Rect.anchoredPosition);
            if (over == overBackpack) return;
            overBackpack = over;
            Tween.ScaleTo(backpack, over ? 1.05f : 1f, 0.15f);
        }

        void OnDropped(DragItem drag)
        {
            var (card, home) = cards[drag];
            var item = card.Item;
            if (overBackpack)
            {
                overBackpack = false;
                Tween.ScaleTo(backpack, 1f, 0.15f);
            }

            if (!InBackpack(drag.Rect.anchoredPosition))
            {
                Tween.MoveArc(drag.Rect, home, 60f, 0.4f);
                return;
            }

            if (item.Natural)
            {
                drag.Locked = true;
                card.Bg.raycastTarget = false;
                var slotPos = backpackPos + SlotPos(packed);
                packed++;
                Tween.Move(card.Root, slotPos, 0.25f);
                Tween.ScaleTo(card.Root, 0.7f, 0.25f);
                Tween.Delay(card.Root, 0.27f, () =>
                {
                    Tween.Pop(card.Root, 1.15f, 0.35f);
                    var p = Fx.PosOf(card.Root);
                    Fx.Sparkles(p, UIKit.Accent, 20, 450f);
                    Fx.Shockwave(p, UIKit.Good, 300f);
                });
                SetFeedback("Yes! " + item.Fact, UIKit.Good);
                if (packed == NeededCount)
                {
                    Tween.Delay(screen, 0.6f, () =>
                    {
                        Tween.Pop(backpack, 1.12f, 0.45f);
                        Fx.ConfettiBurst(Fx.PosOf(backpack), 60);
                    });
                    Tween.Delay(screen, 2.8f, ChooseDestination);
                }
            }
            else
            {
                packMistakes++;
                Fx.Puff(Fx.PosOf(drag.Rect), UIKit.Bad);
                Tween.MoveArc(drag.Rect, home, 220f, 0.6f);
                Tween.Shake(backpack);
                SetFeedback("Leave it on Earth! " + item.Fact, UIKit.Bad);
            }
        }

        void SetFeedback(string text, Color color)
        {
            feedback.text = text;
            feedback.color = color;
            Tween.ScaleFromTo(feedback.transform, 0.7f, 1f, 0.35f);
        }

        // ---------------- 2. Choose where to fly ----------------

        void ChooseDestination()
        {
            screen = hub.NewScreen("SpaceMissionChoose");
            status = UIKit.CreateHeader(screen, "Space Mission", back);
            status.text = "Step 2 / 3";

            var q = UIKit.CreateLabel(screen, "Where will your rocket fly?", 54, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            q.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -190), new Vector2(1600, 80));
            Tween.ScaleFromTo(q.transform, 0.5f, 1f, 0.5f, 0.15f);

            var dests = SpaceMissionData.Destinations;
            for (int i = 0; i < dests.Length; i++)
            {
                var d = dests[i];
                var p = SolarSystemData.ByName(d.Planet);
                var view = SolarBoard.AddPlanet(screen, p, new Vector2(-520 + i * 520, 0), 1.7f, true);
                Tween.ScaleFromTo(view.Root, 0f, 1f, 0.5f, 0.3f + i * 0.12f);
                var name = SolarBoard.AddNameLabel(view, 44);
                var dist = UIKit.CreateLabel(view.Root, d.Distance, 30, UIKit.TextDim);
                dist.rectTransform.At(name.rectTransform.anchoredPosition + new Vector2(0, -50), new Vector2(300, 44));

                var btn = view.Root.gameObject.AddComponent<Button>();
                btn.transition = Selectable.Transition.None;
                view.Root.gameObject.AddComponent<ButtonFx>();
                btn.onClick.AddListener(() =>
                {
                    destination = d;
                    targetPlanet = p;
                    Fx.Shockwave(Fx.PosOf(view.Root), UIKit.Accent, 420f);
                    Fx.Sparkles(Fx.PosOf(view.Root), UIKit.Accent, 24, 500f);
                    Tween.Pop(view.Root, 1.2f, 0.4f);
                    Tween.Delay(screen, 0.5f, Launch);
                });
            }
        }

        // ---------------- 3. Fly ----------------

        void Launch()
        {
            screen = hub.NewScreen("SpaceFlight", true);
            hub.SetScenery(false); // deep space: no landscape while flying
            status = UIKit.CreateHeader(screen, "Space Mission", back);
            status.text = "Step 3 / 3";

            flight = screen.gameObject.AddComponent<SpaceFlight>();
            flight.Build(screen, targetPlanet);
            flight.Finished = Arrive;

            string[] count = { "3", "2", "1", "Liftoff!" };
            for (int i = 0; i < count.Length; i++)
            {
                string text = count[i];
                bool last = i == count.Length - 1;
                Tween.Delay(screen, 0.6f + i * 0.75f, () =>
                {
                    var l = UIKit.CreateLabel(screen, text, last ? 120 : 160, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                    l.rectTransform.At(new Vector2(0, 60), new Vector2(1000, 220));
                    Tween.ScaleFromTo(l.transform, 2f, 1f, 0.35f, 0f, false);
                    Tween.Delay(l, 0.6f, () => UnityEngine.Object.Destroy(l.gameObject));
                    if (last)
                    {
                        Fx.Shockwave(Fx.PosOf(flight.Rocket), UIKit.Accent, 500f);
                        flight.Begin();
                    }
                });
            }
        }

        // ---------------- 4. Arrive ----------------

        void Arrive(PlanetView planet, int bumps, int stars)
        {
            var rocket = flight.Rocket;
            var planetPos = planet.Root.anchoredPosition;
            float radius = planet.Root.sizeDelta.y * 0.5f;

            if (destination.CanLand)
            {
                Tween.MoveArc(rocket, planetPos + new Vector2(0, radius + 58f), 160f, 1.2f);
                Tween.Rotate(rocket, 0f, 90f, 1.1f); // tail down, nose up
                Tween.ScaleTo(rocket, 0.6f, 1.2f);
                Tween.Delay(screen, 1.25f, () =>
                {
                    var engine = rocket.Find("Flame");
                    if (engine != null) engine.gameObject.SetActive(false);
                    var p = Fx.PosOf(rocket);
                    Fx.Puff(p, new Color(0.8f, 0.45f, 0.3f), 14);
                    Fx.Shockwave(p, UIKit.Accent, 360f);
                    Tween.Shake(planet.Root, 0.3f, 8f);
                    PlantFlag(planet.Root, radius);
                });
            }
            else
            {
                float orbit = radius + 110f;
                Tween.Move(rocket, planetPos + new Vector2(orbit, 0f), 1f);
                Tween.Rotate(rocket, 0f, 90f, 1f);
                Tween.Delay(screen, 1.05f, () =>
                {
                    var pivot = UIKit.CreateRect("Orbit", rocket.parent).At(planetPos, Vector2.zero);
                    rocket.SetParent(pivot, false);
                    rocket.anchoredPosition = new Vector2(orbit, 0f);
                    rocket.localRotation = Quaternion.Euler(0, 0, 90f);
                    pivot.gameObject.AddComponent<Spinner>().DegreesPerSecond = 45f;
                    Fx.Sparkles(Fx.PosOf(planet.Root), UIKit.Accent, 24, 500f);
                });
            }

            Tween.Delay(screen, 2.2f, () => ShowArrival(bumps, stars));
        }

        void PlantFlag(RectTransform planet, float radius)
        {
            var pole = UIKit.CreateImage(planet, "FlagPole", null, new Color(0.9f, 0.9f, 0.92f));
            pole.rectTransform.At(new Vector2(-radius * 0.7f, radius * 0.71f + 40f), new Vector2(6, 90));
            var flag = UIKit.CreateImage(pole.rectTransform, "Flag", UIKit.Rounded, UIKit.Accent);
            flag.rectTransform.At(new Vector2(30, 28), new Vector2(56, 36));
            Tween.ScaleFromTo(pole.transform, 0f, 1f, 0.4f);
        }

        void ShowArrival(int bumps, int stars)
        {
            var panel = UIKit.CreateImage(screen, "ArrivalPanel", UIKit.Rounded, UIKit.Panel);
            panel.rectTransform.At(new Vector2(-470, -30), new Vector2(820, 560));
            Tween.MoveFrom(panel.rectTransform, new Vector2(-900, 0), 0.6f);

            var t = UIKit.CreateLabel(panel.transform, $"Welcome to {targetPlanet.Name}!", 52, UIKit.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(new Vector2(0, 210), new Vector2(780, 70));
            var fact = UIKit.CreateLabel(panel.transform, destination.Arrival, 32, UIKit.TextMain);
            fact.rectTransform.At(new Vector2(0, 40), new Vector2(760, 250));
            var extra = UIKit.CreateLabel(panel.transform, targetPlanet.Fact, 28, UIKit.TextDim);
            extra.rectTransform.At(new Vector2(0, -115), new Vector2(760, 80));

            var done = UIKit.CreateButton(panel.transform, "Finish mission", UIKit.Good, () => Finish(bumps, stars), 40);
            ((RectTransform)done.transform).At(new Vector2(0, -210), new Vector2(420, 100));
            Tween.ScaleFromTo(done.transform, 0f, 1f, 0.45f, 0.5f);
        }

        void Finish(int bumps, int stars)
        {
            int result = SolarBoard.StarsFor(packMistakes + bumps, 2, 5);
            UIKit.ShowResult(screen, "Mission complete!",
                $"You flew all the way to {targetPlanet.Name}!\n" +
                $"Stars collected: {stars}\nAsteroid bumps: {bumps}   Packing mistakes: {packMistakes}",
                result, Start, back);
        }
    }

    /// <summary>The flying part: the rocket follows the pointer (or arrow keys), asteroids and stars scroll past,
    /// and the planets between Earth and the destination fly by in order.</summary>
    public class SpaceFlight : MonoBehaviour
    {
        const float RocketX = -600f, MinY = -360f, MaxY = 320f;
        const float LeadIn = 4f, Segment = 7f;
        const float RocketRadius = 40f;

        sealed class Mover
        {
            public RectTransform Rt;
            public float Speed, Radius, Spin;
            public bool IsStar, IsDeco, IsPlanet;
        }

        sealed class Waypoint
        {
            public float Time;
            public PlanetInfo Planet;
            public bool Done;
        }

        public Action<PlanetView, int, int> Finished;
        public RectTransform Rocket { get; private set; }

        RectTransform board, back, mid, flame, marker;
        CanvasGroup rocketGroup;
        Text starLabel, banner;
        PlanetInfo target;
        readonly List<Mover> movers = new List<Mover>();
        readonly List<Waypoint> waypoints = new List<Waypoint>();
        float duration, time, nextAsteroid, nextStar, targetY, invulnerable, bannerTimer;
        float beltStart = -1f, beltEnd = -1f;
        float progressLeft, progressRight;
        bool running, arriving, beltAnnounced;
        int bumps, stars;
        Vector2 lastPointer;

        public void Build(RectTransform root, PlanetInfo destination)
        {
            target = destination;
            board = UIKit.CreateRect("FlightBoard", root).Stretch();
            board.SetSiblingIndex(0);
            back = UIKit.CreateRect("Back", board).Stretch();
            mid = UIKit.CreateRect("Mid", board).Stretch();

            // speed dust
            for (int i = 0; i < 40; i++)
            {
                float depth = UnityEngine.Random.Range(0.3f, 1f);
                var d = UIKit.CreateImage(back, "Dust", UIKit.Circle, new Color(1, 1, 1, 0.25f + 0.4f * depth));
                d.rectTransform.At(new Vector2(UnityEngine.Random.Range(-1000f, 1000f), UnityEngine.Random.Range(-540f, 540f)),
                    new Vector2(12f * depth + 3f, 3f * depth + 2f));
                movers.Add(new Mover { Rt = d.rectTransform, Speed = 900f * depth, IsDeco = true });
            }

            Rocket = BuildRocket(board, out flame);
            Rocket.anchoredPosition = new Vector2(RocketX, 0f);
            rocketGroup = Rocket.gameObject.AddComponent<CanvasGroup>();
            Tween.MoveFrom(Rocket, new Vector2(-500, 0), 0.8f, 0.2f);

            // planets that lie between Earth and the destination, in order
            var passes = new List<PlanetInfo>();
            foreach (var p in SolarSystemData.Planets)
                if (p.Order > 3 && p.Order < target.Order) passes.Add(p);
            passes.Sort((a, b) => a.Order.CompareTo(b.Order));
            for (int i = 0; i < passes.Count; i++)
            {
                float t = LeadIn + i * Segment;
                waypoints.Add(new Waypoint { Time = t, Planet = passes[i] });
                if (passes[i].Name == "Mars")
                {
                    beltStart = t + 2.5f;
                    beltEnd = t + Segment + 0.5f;
                }
            }
            duration = LeadIn + passes.Count * Segment + Segment;

            BuildHud(passes);
        }

        public void Begin()
        {
            running = true;
            nextAsteroid = 1.5f;
            nextStar = 0.8f;
        }

        public static RectTransform BuildRocket(RectTransform parent, out RectTransform flame)
        {
            var root = UIKit.CreateRect("Rocket", parent).At(Vector2.zero, new Vector2(220, 100));

            var glow = UIKit.CreateImage(root, "Flame", FxArt.Glow, new Color(1f, 0.6f, 0.2f, 0.9f));
            glow.rectTransform.At(new Vector2(-120, 0), new Vector2(150, 80));
            var breathe = glow.gameObject.AddComponent<Breathe>();
            breathe.Speed = 14f;
            breathe.ScaleAmount = 0.2f;
            flame = glow.rectTransform;

            var art = Resources.Load<Sprite>("Items/rocket");
            if (art != null)
            {
                var img = UIKit.CreateImage(root, "Art", art, Color.white);
                img.preserveAspect = true;
                img.rectTransform.At(Vector2.zero, new Vector2(240, 120));
                return root;
            }

            var red = new Color(0.92f, 0.3f, 0.32f);
            var finTop = UIKit.CreateImage(root, "FinTop", UIKit.Rounded, red);
            finTop.rectTransform.At(new Vector2(-60, 38), new Vector2(56, 30));
            var finBottom = UIKit.CreateImage(root, "FinBottom", UIKit.Rounded, red);
            finBottom.rectTransform.At(new Vector2(-60, -38), new Vector2(56, 30));
            var nose = UIKit.CreateImage(root, "Nose", UIKit.Circle, red);
            nose.rectTransform.At(new Vector2(80, 0), new Vector2(66, 66));
            var body = UIKit.CreateImage(root, "Body", UIKit.Rounded, new Color(0.96f, 0.96f, 0.98f));
            body.rectTransform.At(new Vector2(0, 0), new Vector2(170, 70));
            var stripe = UIKit.CreateImage(root, "Stripe", null, new Color(0.3f, 0.45f, 0.9f));
            stripe.rectTransform.At(new Vector2(-45, 0), new Vector2(14, 70));
            var rim = UIKit.CreateImage(root, "WindowRim", UIKit.Circle, new Color(0.35f, 0.38f, 0.48f));
            rim.rectTransform.At(new Vector2(25, 0), new Vector2(46, 46));
            var window = UIKit.CreateImage(root, "Window", UIKit.Circle, new Color(0.55f, 0.85f, 1f));
            window.rectTransform.At(new Vector2(25, 0), new Vector2(34, 34));
            return root;
        }

        void BuildHud(List<PlanetInfo> passes)
        {
            banner = UIKit.CreateLabel(board, "", 42, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            banner.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -170), new Vector2(1500, 70));
            ShowBanner($"Fly to {target.Name}! Move the rocket up and down.");

            var starIcon = UIKit.CreateImage(board, "StarIcon", UIKit.Star, UIKit.Accent);
            starIcon.rectTransform.Anchor(new Vector2(1f, 1f), new Vector2(-230, -160), new Vector2(56, 56));
            starLabel = UIKit.CreateLabel(board, "0", 46, UIKit.TextMain, TextAnchor.MiddleLeft, FontStyle.Bold);
            starLabel.rectTransform.Anchor(new Vector2(1f, 1f), new Vector2(-130, -160), new Vector2(140, 60));

            // route: Earth -> planets on the way -> destination
            progressLeft = -560f;
            progressRight = 560f;
            const float y = -470f;
            var line = UIKit.CreateImage(board, "Route", null, new Color(1, 1, 1, 0.25f));
            line.rectTransform.At(new Vector2(0, y), new Vector2(progressRight - progressLeft, 6));

            AddRouteIcon(SolarSystemData.ByName("Earth"), progressLeft, y);
            foreach (var w in waypoints)
                AddRouteIcon(w.Planet, Mathf.Lerp(progressLeft, progressRight, (w.Time + 7f) / duration), y);
            AddRouteIcon(target, progressRight, y);

            RectTransform unused;
            marker = BuildRocket(board, out unused);
            marker.localScale = Vector3.one * 0.3f;
            marker.anchoredPosition = new Vector2(progressLeft, y + 34f);
        }

        void AddRouteIcon(PlanetInfo p, float x, float y)
        {
            var sprite = PlanetArt.Get(p);
            float h = 46f;
            var img = UIKit.CreateImage(board, "Route" + p.Name, sprite, Color.white);
            img.preserveAspect = true;
            img.rectTransform.At(new Vector2(x, y), new Vector2(h * PlanetArt.Aspect(sprite), h));
            var label = UIKit.CreateLabel(board, p.Name, 22, UIKit.TextDim);
            label.rectTransform.At(new Vector2(x, y - 40f), new Vector2(160, 30));
        }

        void ShowBanner(string text)
        {
            banner.text = text;
            banner.color = UIKit.Accent;
            bannerTimer = 3f;
            Tween.ScaleFromTo(banner.transform, 0.6f, 1f, 0.4f);
        }

        void Update()
        {
            if (!running) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            time += dt;

            ReadInput(dt);
            MoveRocket(dt);
            UpdateMovers(dt);

            if (!arriving)
            {
                Spawn();
                foreach (var w in waypoints)
                {
                    if (w.Done || time < w.Time) continue;
                    w.Done = true;
                    PassPlanet(w.Planet);
                }
                if (!beltAnnounced && beltStart > 0f && time >= beltStart)
                {
                    beltAnnounced = true;
                    ShowBanner("The asteroid belt! It lies between Mars and Jupiter. Watch out!");
                }
                if (time >= duration) Arrive();
            }

            float k = Mathf.Clamp01(time / duration);
            marker.anchoredPosition = new Vector2(Mathf.Lerp(progressLeft, progressRight, k), marker.anchoredPosition.y);

            if (bannerTimer > 0f)
            {
                bannerTimer -= dt;
                var c = banner.color;
                c.a = Mathf.Clamp01(bannerTimer / 0.6f);
                banner.color = c;
            }
        }

        void ReadInput(float dt)
        {
            if (arriving)
            {
                targetY = 0f;
                return;
            }

            var pointer = UnityEngine.InputSystem.Pointer.current;
            if (pointer != null)
            {
                var sp = pointer.position.ReadValue();
                if ((sp - lastPointer).sqrMagnitude > 1f || pointer.press.isPressed)
                {
                    lastPointer = sp;
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(board, sp, null, out var local))
                        targetY = local.y;
                }
            }

            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (kb.upArrowKey.isPressed || kb.wKey.isPressed) targetY += 800f * dt;
                if (kb.downArrowKey.isPressed || kb.sKey.isPressed) targetY -= 800f * dt;
            }
            targetY = Mathf.Clamp(targetY, MinY, MaxY);
        }

        void MoveRocket(float dt)
        {
            var pos = Rocket.anchoredPosition;
            float y = Mathf.Lerp(pos.y, targetY, 1f - Mathf.Exp(-7f * dt));
            float tilt = Mathf.Clamp((y - pos.y) / dt * 0.04f, -20f, 20f);
            Rocket.anchoredPosition = new Vector2(RocketX, y);
            Rocket.localRotation = Quaternion.Euler(0, 0, tilt);

            if (UnityEngine.Random.value < 0.7f) Fx.Trail(Fx.PosOf(flame), new Color(1f, 0.65f, 0.25f));

            if (invulnerable > 0f)
            {
                invulnerable -= dt;
                rocketGroup.alpha = invulnerable > 0f ? (Mathf.Repeat(invulnerable * 8f, 1f) < 0.5f ? 0.35f : 1f) : 1f;
            }
        }

        void Spawn()
        {
            bool belt = time >= beltStart && time < beltEnd;
            if (time >= nextAsteroid)
            {
                nextAsteroid = time + (belt ? UnityEngine.Random.Range(0.6f, 0.9f) : UnityEngine.Random.Range(1.1f, 1.6f));
                float size = UnityEngine.Random.Range(70f, 130f);
                var a = UIKit.CreateImage(mid, "Asteroid", MaterialArt.Get(SpaceMissionData.Asteroid), Color.white);
                a.preserveAspect = true;
                a.rectTransform.At(new Vector2(1100f, UnityEngine.Random.Range(MinY, MaxY)), new Vector2(size, size));
                movers.Add(new Mover
                {
                    Rt = a.rectTransform, Speed = UnityEngine.Random.Range(420f, 620f) * (belt ? 1.15f : 1f),
                    Radius = size * 0.38f, Spin = UnityEngine.Random.Range(-120f, 120f),
                });
            }

            if (time >= nextStar)
            {
                nextStar = time + UnityEngine.Random.Range(0.7f, 1.1f);
                var s = UIKit.CreateImage(mid, "Star", UIKit.Star, UIKit.Accent);
                s.rectTransform.At(new Vector2(1100f, UnityEngine.Random.Range(MinY, MaxY)), new Vector2(64, 64));
                var glow = UIKit.CreateImage(s.rectTransform, "Glow", FxArt.Glow, new Color(1f, 0.85f, 0.3f, 0.5f));
                glow.rectTransform.At(Vector2.zero, new Vector2(130, 130));
                glow.transform.SetAsFirstSibling();
                movers.Add(new Mover { Rt = s.rectTransform, Speed = 400f, Radius = 45f, Spin = 90f, IsStar = true });
            }
        }

        void UpdateMovers(float dt)
        {
            var rocketPos = Rocket.anchoredPosition;
            for (int i = movers.Count - 1; i >= 0; i--)
            {
                var m = movers[i];
                if (m.Rt == null)
                {
                    movers.RemoveAt(i);
                    continue;
                }

                var p = m.Rt.anchoredPosition;
                p.x -= m.Speed * dt;
                if (m.IsDeco)
                {
                    if (p.x < -1000f) p = new Vector2(1000f, UnityEngine.Random.Range(-540f, 540f));
                    m.Rt.anchoredPosition = p;
                    continue;
                }

                m.Rt.anchoredPosition = p;
                if (m.Spin != 0f) m.Rt.Rotate(0f, 0f, m.Spin * dt);

                if (p.x < -1150f)
                {
                    Destroy(m.Rt.gameObject);
                    movers.RemoveAt(i);
                    continue;
                }

                if (arriving || m.IsPlanet || (p - rocketPos).sqrMagnitude > (m.Radius + RocketRadius) * (m.Radius + RocketRadius)) continue;

                var fxPos = Fx.PosOf(m.Rt);
                if (m.IsStar)
                {
                    stars++;
                    starLabel.text = stars.ToString();
                    Tween.Pop(starLabel.transform, 1.5f, 0.3f);
                    Fx.Sparkles(fxPos, UIKit.Accent, 16, 380f);
                }
                else
                {
                    if (invulnerable > 0f) continue;
                    bumps++;
                    invulnerable = 1.2f;
                    Fx.Puff(fxPos, new Color(0.6f, 0.55f, 0.5f), 10);
                    Fx.Shockwave(fxPos, UIKit.Bad, 260f);
                    ShowBanner("Bump! Steer around the asteroids.");
                    banner.color = UIKit.Bad;
                }
                Destroy(m.Rt.gameObject);
                movers.RemoveAt(i);
            }
        }

        void PassPlanet(PlanetInfo p)
        {
            float y = UnityEngine.Random.value < 0.5f ? 300f : -300f;
            var view = SolarBoard.AddPlanet(back, p, new Vector2(1250f, y), 1.6f);
            var label = SolarBoard.AddNameLabel(view, 34);
            label.text = $"#{p.Order} {p.Name}";
            movers.Add(new Mover { Rt = view.Root, Speed = 260f, IsPlanet = true });
            ShowBanner($"You're passing {p.Name}, planet number {p.Order} from the Sun!");
        }

        void Arrive()
        {
            arriving = true;
            for (int i = movers.Count - 1; i >= 0; i--)
            {
                var m = movers[i];
                if (m.IsDeco || m.IsPlanet || m.Rt == null) continue;
                if (!m.IsStar) Fx.Puff(Fx.PosOf(m.Rt), new Color(0.6f, 0.55f, 0.5f), 4);
                Destroy(m.Rt.gameObject);
                movers.RemoveAt(i);
            }

            var view = SolarBoard.AddPlanet(back, target, new Vector2(1400f, 0f), 2.6f);
            Tween.Move(view.Root, new Vector2(330f, 0f), 2.4f);
            ShowBanner($"{target.Name} ahead!");
            Tween.Delay(this, 2.6f, () =>
            {
                running = false;
                rocketGroup.alpha = 1f;
                banner.text = "";
                foreach (var m in movers)
                    if (m.IsDeco && m.Rt != null) Tween.Fade(m.Rt.gameObject.AddComponent<CanvasGroup>(), 0f, 0.8f);
                Finished?.Invoke(view, bumps, stars);
            });
        }
    }
}
