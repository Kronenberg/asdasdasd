using System;
using System.Collections.Generic;
using Axiom.Core;
using Axiom.MiniGames.EarthResources;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// Content for "Space Mission" (textbook chapter: people in space), read from the "gear", "asteroid" and
    /// "destinations" parts of Resources/Data/solar_system.json. Rebuilt when the language changes.
    /// </summary>
    [AutoStaticsCleanup] // built objects are dropped on every Play
    public static partial class SpaceMissionData
    {
        public sealed class Destination
        {
            public string Planet;   // planet Id
            public string Distance;
            public bool CanLand;
            public string Arrival;
        }

        static Item[] gear;
        static Item asteroid;
        static Destination[] destinations;
        static Lang builtFor;

        /// <summary>Things to pack. Natural = true means "needed in space".</summary>
        public static Item[] Gear
        {
            get
            {
                Build();
                return gear;
            }
        }

        public static Item Asteroid
        {
            get
            {
                Build();
                return asteroid;
            }
        }

        public static Destination[] Destinations
        {
            get
            {
                Build();
                return destinations;
            }
        }

        static void Build()
        {
            if (gear != null && builtFor == Loc.Current) return;
            builtFor = Loc.Current;
            var f = SolarSystemData.File;

            var g = f.gear ?? new SolarSystemData.ItemJson[0];
            gear = new Item[g.Length];
            for (int i = 0; i < g.Length; i++) gear[i] = ToItem(g[i]);
            asteroid = f.asteroid != null ? ToItem(f.asteroid) : new Item { Id = "asteroid", Name = "Asteroid" };

            var d = f.destinations ?? new SolarSystemData.DestinationJson[0];
            destinations = new Destination[d.Length];
            for (int i = 0; i < d.Length; i++)
                destinations[i] = new Destination
                {
                    Planet = d[i].planet,
                    CanLand = d[i].canLand,
                    Distance = d[i].distance?.Get() ?? "",
                    Arrival = d[i].arrival?.Get() ?? "",
                };
        }

        static Item ToItem(SolarSystemData.ItemJson j)
        {
            Enum.TryParse(j.pattern, out Pattern pattern);
            Enum.TryParse(j.shape, out IconShape shape);
            return new Item
            {
                Id = j.id,
                Name = j.name?.Get() ?? j.id,
                Fact = j.fact?.Get() ?? "",
                Natural = j.needed,
                Pattern = pattern,
                Shape = shape,
                A = Loc.Hex(j.colorA),
                B = Loc.Hex(j.colorB),
            };
        }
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

            status = UIKit.CreateHeader(screen, Loc.T("solar.mission.title"), back);
            status.text = Loc.T("mission.step", 1);

            var instruction = UIKit.CreateLabel(screen, Loc.T("mission.packInstruction"),
                34, UIKit.TextDim);
            instruction.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -150), new Vector2(1700, 60));

            feedback = UIKit.CreateLabel(screen, "", 32, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIKit.MakePill(feedback);
            feedback.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0, -225), new Vector2(1750, 90));

            board = UIKit.CreateRect("Board", screen).Stretch();

            // backpack
            var bp = UIKit.CreateImage(board, "Backpack", UIKit.Rounded, new Color(0.42f, 0.32f, 0.68f, 0.95f));
            bp.rectTransform.At(backpackPos, backpackSize);
            backpack = bp.rectTransform;
            Tween.MoveFrom(backpack, new Vector2(700, 0), 0.6f, 0.2f);
            var title = UIKit.CreateLabel(backpack, Loc.T("mission.backpack"), 40, UIKit.TextMain, TextAnchor.MiddleCenter, FontStyle.Bold);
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
                    Sfx.Play("sfx_pack");
                    Fx.Shockwave(p, UIKit.Good, 300f);
                });
                SetFeedback(Loc.T("mission.packYes", item.Fact), UIKit.Good);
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
                Sfx.Wrong();
                Fx.Puff(Fx.PosOf(drag.Rect), UIKit.Bad);
                Tween.MoveArc(drag.Rect, home, 220f, 0.6f);
                Tween.Shake(backpack);
                SetFeedback(Loc.T("mission.packNo", item.Fact), UIKit.Bad);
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
            status = UIKit.CreateHeader(screen, Loc.T("solar.mission.title"), back);
            status.text = Loc.T("mission.step", 2);

            var q = UIKit.CreateLabel(screen, Loc.T("mission.where"), 54, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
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
                    Sfx.Sparkle();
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
            status = UIKit.CreateHeader(screen, Loc.T("solar.mission.title"), back);
            status.text = Loc.T("mission.step", 3);

            flight = screen.gameObject.AddComponent<SpaceFlight>();
            flight.Build(screen, targetPlanet);
            flight.Finished = Arrive;

            string[] count = { "3", "2", "1", Loc.T("mission.liftoff") };
            for (int i = 0; i < count.Length; i++)
            {
                string text = count[i];
                bool last = i == count.Length - 1;
                Tween.Delay(screen, 0.6f + i * 0.75f, () =>
                {
                    if (!last) Sfx.Play("sfx_click", 1f, 0f);
                    var l = UIKit.CreateLabel(screen, text, last ? 120 : 160, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
                    l.rectTransform.At(new Vector2(0, 60), new Vector2(1000, 220));
                    Tween.ScaleFromTo(l.transform, 2f, 1f, 0.35f, 0f, false);
                    Tween.Delay(l, 0.6f, () => UnityEngine.Object.Destroy(l.gameObject));
                    if (last)
                    {
                        Sfx.Play("sfx_launch");
                        Sfx.StartLoop("sfx_engine", flight.gameObject, 0.7f);
                        Fx.Shockwave(Fx.PosOf(flight.Rocket), UIKit.Accent, 500f);
                        flight.Begin();
                    }
                });
            }
        }

        // ---------------- 4. Arrive ----------------

        void Arrive(PlanetView planet, int bumps, int stars)
        {
            Sfx.StopLoop();
            Sfx.PlayLater(screen, 1.1f, "sfx_arrive");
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

            var t = UIKit.CreateLabel(panel.transform, Loc.T("mission.welcome", targetPlanet.Name), 52, UIKit.Accent,
                TextAnchor.MiddleCenter, FontStyle.Bold);
            t.rectTransform.At(new Vector2(0, 210), new Vector2(780, 70));
            var fact = UIKit.CreateLabel(panel.transform, destination.Arrival, 32, UIKit.TextMain);
            fact.rectTransform.At(new Vector2(0, 40), new Vector2(760, 250));
            var extra = UIKit.CreateLabel(panel.transform, targetPlanet.Fact, 28, UIKit.TextDim);
            extra.rectTransform.At(new Vector2(0, -115), new Vector2(760, 80));

            var done = UIKit.CreateButton(panel.transform, Loc.T("mission.finish"), UIKit.Good, () => Finish(bumps, stars), 40);
            ((RectTransform)done.transform).At(new Vector2(0, -210), new Vector2(420, 100));
            Tween.ScaleFromTo(done.transform, 0f, 1f, 0.45f, 0.5f);
        }

        void Finish(int bumps, int stars)
        {
            int result = SolarBoard.StarsFor(packMistakes + bumps, 2, 5);
            UIKit.ShowResult(screen, Loc.T("mission.resultTitle"),
                Loc.T("mission.resultText", targetPlanet.Name, stars, bumps, packMistakes),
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
            public bool IsStar, IsDeco, IsPlanet, Passed;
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
        bool running, arriving, beltAnnounced, satelliteShown;
        int bumps, stars, combo;
        RocketFlame engine;
        RectTransform shield;
        float rocketY, kick, turbo, surge, speedMul = 1f;
        const int TurboCombo = 5;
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
            engine = flame.gameObject.AddComponent<RocketFlame>();
            engine.Init(-94f);

            // turbo shield: a glowing bubble around the rocket, shown only during turbo
            var shieldGlow = UIKit.CreateImage(Rocket, "Shield", FxArt.Glow, new Color(0.5f, 0.8f, 1f, 0.35f));
            shieldGlow.raycastTarget = false;
            shieldGlow.rectTransform.At(new Vector2(-10f, 0f), new Vector2(330f, 230f));
            var ring = UIKit.CreateImage(shieldGlow.rectTransform, "Ring", FxArt.ThinRing, new Color(0.7f, 0.92f, 1f, 0.9f));
            ring.raycastTarget = false;
            ring.rectTransform.At(Vector2.zero, new Vector2(270f, 200f));
            var pulse = shieldGlow.gameObject.AddComponent<Breathe>();
            pulse.Speed = 6f;
            pulse.ScaleAmount = 0.05f;
            shield = shieldGlow.rectTransform;
            shield.gameObject.SetActive(false);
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
                if (passes[i].Id == "Mars")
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
            engine.Power = 1f;
            kick = 1f; // big burst of fire at liftoff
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
            ShowBanner(Loc.T("flight.start", target.Name));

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
            UpdateTurbo(dt);
            MoveRocket(dt);
            UpdateMovers(dt);
            if (!satelliteShown && time >= 3.5f && !arriving)
            {
                satelliteShown = true;
                SpawnSatellite();
            }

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
                    ShowBanner(Loc.T("flight.belt"));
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
            float prev = rocketY;
            rocketY = Mathf.Lerp(rocketY, targetY, 1f - Mathf.Exp(-7f * dt));
            float vy = (rocketY - prev) / dt;

            // gentle floating bob and sway, plus a surge forward during turbo
            surge = Mathf.MoveTowards(surge, turbo > 0f ? 140f : 0f, dt * 220f);
            float bob = Mathf.Sin(time * 3.2f) * 6f;
            float x = RocketX + surge + Mathf.Sin(time * 1.3f) * 8f;
            float tilt = Mathf.Clamp(vy * 0.04f, -20f, 20f) + Mathf.Sin(time * 2.1f) * 1.5f;
            Rocket.anchoredPosition = new Vector2(x, rocketY + bob);
            Rocket.localRotation = Quaternion.Euler(0, 0, tilt);

            // the flame answers the steering
            kick = Mathf.Max(0f, kick - dt * 0.7f);
            engine.Thrust = Mathf.Clamp01(Mathf.Abs(vy) / 900f + kick);
            engine.Boost = Mathf.MoveTowards(engine.Boost, turbo > 0f ? 1f : 0f, dt * 4f);

            if (invulnerable > 0f)
            {
                invulnerable -= dt;
                rocketGroup.alpha = invulnerable > 0f ? (Mathf.Repeat(invulnerable * 8f, 1f) < 0.5f ? 0.35f : 1f) : 1f;
            }
        }

        void UpdateTurbo(float dt)
        {
            speedMul = Mathf.MoveTowards(speedMul, turbo > 0f ? 1.8f : 1f, dt * 3f);
            if (turbo <= 0f) return;
            turbo -= dt;
            if (turbo > 0f) return;
            Tween.ScaleTo(shield, 0f, 0.25f);
            Tween.Delay(this, 0.26f, () => { if (shield != null) shield.gameObject.SetActive(false); });
        }

        void StartTurbo()
        {
            turbo = 4f;
            combo = 0;
            invulnerable = 0f;
            rocketGroup.alpha = 1f;
            shield.gameObject.SetActive(true);
            Tween.ScaleFromTo(shield, 0.2f, 1f, 0.4f);
            ShowBanner(Loc.T("flight.turbo", TurboCombo));
            Sfx.Play("sfx_whoosh");
            Sfx.Play("sfx_correct", 1f, 0f);
            var p = Fx.PosOf(Rocket);
            Fx.Shockwave(p, new Color(0.6f, 0.85f, 1f), 520f);
            Fx.Sparkles(p, new Color(0.7f, 0.9f, 1f), 30, 650f);
        }

        /// <summary>A short word that pops up near the rocket and floats away ("x3", "Close one!").</summary>
        void FloatText(string text, Vector2 pos, Color color, int size = 44)
        {
            var l = UIKit.CreateLabel(board, text, size, color, TextAnchor.MiddleCenter, FontStyle.Bold);
            l.raycastTarget = false;
            l.rectTransform.At(pos, new Vector2(500, 80));
            var g = l.gameObject.AddComponent<CanvasGroup>();
            Tween.ScaleFromTo(l.transform, 0.4f, 1f, 0.3f);
            Tween.Move(l.rectTransform, pos + new Vector2(0f, 90f), 0.9f);
            Tween.Fade(g, 0f, 0.4f, 0.55f, () => Destroy(l.gameObject));
        }

        void SpawnSatellite()
        {
            var img = UIKit.CreateImage(back, "Satellite", SatelliteSprite(), Color.white);
            img.raycastTarget = false;
            img.rectTransform.At(new Vector2(1150f, UnityEngine.Random.value < 0.5f ? 330f : -300f), new Vector2(147f, 63f));
            var light = UIKit.CreateImage(img.rectTransform, "Light", FxArt.Glow, new Color(1f, 0.35f, 0.35f, 0.9f));
            light.raycastTarget = false;
            light.rectTransform.At(new Vector2(0f, 38f), new Vector2(30f, 30f));
            var blink = light.gameObject.AddComponent<Breathe>();
            blink.Speed = 5f;
            blink.AlphaAmount = 0.9f;
            movers.Add(new Mover { Rt = img.rectTransform, Speed = 200f, Spin = 8f, IsPlanet = true });
            ShowBanner(Loc.T("flight.satellite"));
        }

        internal static Sprite SatelliteSprite()
        {
            string[] rows =
            {
                "..........k..........",
                "..........k..........",
                "kkkkkkk..kkk..kkkkkkk",
                "kbkbkbk.kyyyk.kbkbkbk",
                "kkkkkkkkkyyykkkkkkkkk",
                "kbkbkbk.kyyyk.kbkbkbk",
                "kkkkkkk..kkk..kkkkkkk",
                ".........kwk.........",
                "........kwwwk........",
            };
            int h = rows.Length, w = rows[0].Length;
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                var row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    switch (row[x])
                    {
                        case 'k': px[y * w + x] = PixelArt.Ink; break;
                        case 'b': px[y * w + x] = new Color(0.42f, 0.6f, 0.98f); break;
                        case 'y': px[y * w + x] = new Color(1f, 0.82f, 0.4f); break;
                        case 'w': px[y * w + x] = new Color(0.92f, 0.92f, 0.96f); break;
                    }
                }
            }
            return PixelArt.ToSprite(px, w, h);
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
                p.x -= m.Speed * speedMul * dt;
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

                // an asteroid that slipped past very close: praise the pilot
                if (!m.IsStar && !m.IsPlanet && !m.Passed && p.x < rocketPos.x - m.Radius - RocketRadius)
                {
                    m.Passed = true;
                    if (!arriving && turbo <= 0f && invulnerable <= 0f &&
                        Mathf.Abs(p.y - rocketPos.y) < m.Radius + RocketRadius + 55f)
                    {
                        FloatText(Loc.T("flight.closeOne"), rocketPos + new Vector2(60f, 95f), new Color(0.7f, 0.95f, 1f), 40);
                        Fx.Sparkles(Fx.PosOf(Rocket), new Color(0.7f, 0.95f, 1f), 10, 300f);
                        Sfx.Sparkle();
                    }
                }

                if (arriving || m.IsPlanet || (p - rocketPos).sqrMagnitude > (m.Radius + RocketRadius) * (m.Radius + RocketRadius)) continue;

                var fxPos = Fx.PosOf(m.Rt);
                if (m.IsStar)
                {
                    stars++;
                    starLabel.text = stars.ToString();
                    Sfx.Play("sfx_star", 0.7f);
                    Tween.Pop(starLabel.transform, 1.5f, 0.3f);
                    Fx.Sparkles(fxPos, UIKit.Accent, 16, 380f);
                    if (turbo <= 0f)
                    {
                        combo++;
                        if (combo >= TurboCombo) StartTurbo();
                        else if (combo >= 2) FloatText("x" + combo, rocketPos + new Vector2(40f, 95f), UIKit.Accent, 52);
                    }
                }
                else if (turbo > 0f)
                {
                    // the turbo shield smashes asteroids into sparkly pebbles
                    Sfx.Play("sfx_drop");
                    Fx.Puff(fxPos, new Color(0.6f, 0.55f, 0.5f), 12);
                    Fx.Sparkles(fxPos, new Color(0.7f, 0.9f, 1f), 14, 420f);
                    FloatText(Loc.T("flight.smash"), rocketPos + new Vector2(60f, 95f), new Color(0.7f, 0.92f, 1f), 42);
                }
                else
                {
                    if (invulnerable > 0f) continue;
                    combo = 0;
                    Tween.Shake(board, 0.3f, 12f);
                    bumps++;
                    invulnerable = 1.2f;
                    Sfx.Play("sfx_wrong", 0.7f);
                    Fx.Puff(fxPos, new Color(0.6f, 0.55f, 0.5f), 10);
                    Fx.Shockwave(fxPos, UIKit.Bad, 260f);
                    ShowBanner(Loc.T("flight.bump"));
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
            ShowBanner(Loc.T("flight.passing", p.Name, p.Order));
        }

        void Arrive()
        {
            arriving = true;
            if (turbo > 0f) turbo = 0.01f; // let the turbo end before the landing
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
            ShowBanner(Loc.T("flight.ahead", target.Name));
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
