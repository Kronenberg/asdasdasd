using System;
using System.Collections.Generic;
using Axiom.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.MiniGames.SolarSystem
{
    /// <summary>
    /// The Space topic map ("map inside the map"): a journey through the Solar System that scrolls sideways.
    /// It starts at the orbiting Solar System and visits six floating islands (Earth and Moon, Mars, the asteroid belt,
    /// Jupiter, Saturn, the galaxy). Every stop has 4 levels: 1 on a stepping rock on the way and 3 on the island;
    /// the finale (level 25) floats after the galaxy. The journey is split into 3 difficulty tiers (Cadet, Explorer,
    /// Astronaut): each tier has its colour on the level rings, 1-3 pips on the coins and a sign where it starts.
    /// Levels open one after another; stars are kept by LevelProgress. Stops, levels, tiers: Resources/Data/space_map.json.
    /// In Hebrew the journey runs from right to left.
    /// </summary>
    [AutoStaticsCleanup] // loaded data and the last current level are dropped on every Play
    public static partial class SpaceMap
    {
        const float Texel = 6f;          // screen pixels per texel of a big island
        const float RockTexel = 1.9f;    // ... of a stepping rock under a level
        const float BeltTexel = 3f;      // ... of an asteroid in the belt
        const float NodeSize = 88f;
        const float Parallax = 0.3f;     // far planets move this much slower
        static readonly Vector2 OrbitAt = new Vector2(280f, -10f);
        const float OrbitScale = 0.5f;
        const float OrbitEdge = 220f;    // half width of the small solar system

        [Serializable]
        public class LevelJson
        {
            public string mode; // order, find, quiz, mission; empty = not made yet
        }

        [Serializable]
        public class StopJson
        {
            public string id;
            public LocText title;
            public float x, y;
            public string top = "#7BC86A";
            public LevelJson[] levels;
        }

        [Serializable]
        public class TierJson
        {
            public LocText title;
            public string color = "#7BD88F";
            public int from; // index of the first level of the tier
        }

        [Serializable]
        public class FileJson
        {
            public float width = 5300f;
            public StopJson[] stops;
            public LevelJson final;  // the last level, after the last stop
            public TierJson[] tiers;
        }

        static FileJson file;

        static FileJson File
        {
            get
            {
                if (file == null)
                {
                    var asset = Resources.Load<TextAsset>("Data/space_map");
                    file = asset != null ? JsonUtility.FromJson<FileJson>(asset.text) : new FileJson();
                    if (asset == null) Debug.LogError("Resources/Data/space_map.json not found");
                }
                return file;
            }
        }

        static int currentBeforePlay = -1; // the cat walks from here to the next level after a win

        enum State { Done, Current, Open, Locked, Soon } // Open: unlocked by dev mode, not played yet

        sealed class Level
        {
            public int Index;
            public int Tier;
            public string Mode;
            public Vector2 Pos;
            public State State;
            public int Stars;
        }

        // ---------- layout helpers ----------

        static float width;
        static bool rtl;

        /// <summary>Journey coordinates (x from the start, y from the middle) to the content's local position.</summary>
        static Vector2 P(float x, float y) => new Vector2((rtl ? width - x : x) - width * 0.5f, y);

        /// <summary>An offset in journey coordinates (mirrored in Hebrew).</summary>
        static Vector2 Off(float dx, float dy) => new Vector2(rtl ? -dx : dx, dy);

        static string Key(int index) => "space." + (index + 1);

        // ---------- screen ----------

        public static void Show(GameHub hub, bool warp)
        {
            LevelProgress.End();
            string bg = Scenery.LoadBackground("BackgroundSpaceMap") != null ? "BackgroundSpaceMap" : "BackgroundMap";
            var s = hub.NewScreen("SpaceMap", warp, bg);

            var data = File;
            var stops = data.stops ?? new StopJson[0];
            width = Mathf.Max(data.width, 2000f);
            rtl = Loc.Rtl;
            float viewW = s.rect.width > 100f ? s.rect.width : 1920f;

            // far layer: small planets and sparkles that move slower than the map
            var far = UIKit.CreateRect("Far", s);
            SideAnchor(far, viewW + (width - viewW) * Parallax);
            BuildFar(far);

            // the scrolling map
            var view = UIKit.CreateImage(s, "Scroll", null, new Color(0f, 0f, 0f, 0f));
            view.raycastTarget = true; // drag anywhere
            view.rectTransform.Stretch();
            var content = UIKit.CreateRect("Content", view.rectTransform);
            SideAnchor(content, width);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view.rectTransform;
            scroll.horizontal = true;
            scroll.vertical = false;
            scroll.movementType = ScrollRect.MovementType.Elastic;
            scroll.elasticity = 0.12f;
            scroll.inertia = true;
            scroll.decelerationRate = 0.12f;
            scroll.scrollSensitivity = 60f;
            scroll.onValueChanged.AddListener(_ => far.anchoredPosition = content.anchoredPosition * Parallax);

            var back = UIKit.CreateRect("Back", content).Stretch();
            var land = UIKit.CreateRect("Islands", content).Stretch();
            var paths = UIKit.CreateRect("Paths", content).Stretch();
            var nodes = UIKit.CreateRect("Levels", content).Stretch();
            var top = UIKit.CreateRect("Top", content).Stretch();

            // the journey starts at the Sun: the orbiting Solar System from the old menu
            var orbit = OrbitSystem.Create(back, P(OrbitAt.x, OrbitAt.y));
            orbit.transform.localScale = Vector3.one * OrbitScale;

            // levels: 1 on a stepping rock on the way to every stop, then 3 on the stop itself
            var levels = new List<Level>();
            Vector2 prevExit = new Vector2(OrbitAt.x + OrbitEdge, OrbitAt.y); // journey coordinates
            for (int i = 0; i < stops.Length; i++)
            {
                var st = stops[i];
                bool belt = st.id == "asteroids";
                var spots = belt
                    ? new[] { new Vector2(-170f, 40f), new Vector2(0f, -50f), new Vector2(170f, 30f) }
                    : new[] { new Vector2(-140f, 55f), new Vector2(0f, 15f), new Vector2(140f, 55f) }; // on the near half of the grass
                var onIsland = new Vector2[3];
                for (int k = 0; k < 3; k++) // belt spots are asteroids: the level sits on top of each
                    onIsland[k] = belt ? spots[k] + new Vector2(0f, 15f * BeltTexel) : spots[k];

                var c = new Vector2(st.x, st.y);
                var p = Vector2.Lerp(prevExit, c + onIsland[0], 0.5f) + new Vector2(0f, -60f);
                StepRock(land, p, new Color(0.66f, 0.62f, 0.8f), RockTexel, 40 + i);
                AddLevel(levels, ModeOf(st, 0), p);

                BuildStop(back, land, top, st, i, belt, spots);
                for (int k = 0; k < 3; k++) AddLevel(levels, ModeOf(st, k + 1), c + onIsland[k]);
                prevExit = c + onIsland[2];
            }

            // the finale: a golden rock floating after the last stop
            if (stops.Length > 0)
            {
                var lastStop = stops[stops.Length - 1];
                var fp = new Vector2(lastStop.x + 420f, lastStop.y + 170f);
                var halo = UIKit.CreateImage(back, "FinaleGlow", FxArt.Glow, new Color(1f, 0.8f, 0.35f, 0.5f));
                halo.rectTransform.At(P(fp.x, fp.y), new Vector2(420f, 420f));
                halo.gameObject.AddComponent<Breathe>().Speed = 1.2f;
                StepRock(land, fp, new Color(1f, 0.82f, 0.4f), 2.6f, 99);
                AddLevel(levels, data.final != null ? data.final.mode : "", fp);
            }

            var tiers = data.tiers ?? new TierJson[0];
            foreach (var lv in levels)
                for (int t = 0; t < tiers.Length; t++)
                    if (lv.Index >= tiers[t].from) lv.Tier = t;
            tierColors = new Color[Mathf.Max(1, tiers.Length)];
            tierColors[0] = new Color(0.48f, 0.85f, 0.56f);
            for (int t = 0; t < tiers.Length; t++) tierColors[t] = Loc.Hex(tiers[t].color);
            BuildTiers(back, top, levels, tiers);

            // which levels are done, open or locked
            int current = -1;
            for (int i = 0; i < levels.Count; i++)
            {
                var lv = levels[i];
                lv.Stars = LevelProgress.Stars(Key(i));
                bool unlocked = i == 0 || levels[i - 1].Stars > 0 || DevMode.UnlockAll;
                if (string.IsNullOrEmpty(lv.Mode)) lv.State = State.Soon;
                else if (lv.Stars > 0) lv.State = State.Done;
                else if (unlocked && current < 0) { lv.State = State.Current; current = i; }
                else lv.State = unlocked ? State.Open : State.Locked;
            }

            DrawPath(paths, new Vector2(OrbitAt.x + OrbitEdge * 0.7f, OrbitAt.y), levels);
            foreach (var lv in levels)
            {
                var level = lv;
                BuildNode(nodes, level, levels.Count, () => OnLevel(hub, nodes, level, current));
            }

            // the astronaut cat stands at the current level and walks on after a win
            var catAt = current >= 0 ? current : LastDone(levels);
            if (catAt >= 0) PlaceCat(top, scroll, levels, catAt);
            currentBeforePlay = -1;

            // open the map at the current level
            float focus = catAt >= 0 ? levels[catAt].Pos.x + width * 0.5f : 0f;
            if (rtl) focus = width - focus;
            float offset = Mathf.Clamp(focus - viewW * 0.5f, 0f, Mathf.Max(0f, width - viewW));
            content.anchoredPosition = new Vector2(rtl ? offset : -offset, 0f);
            far.anchoredPosition = content.anchoredPosition * Parallax;

            UIKit.CreateHeader(s, Loc.T("space.map.title"), hub.ShowHome);
            if (DevMode.Available) BuildDevButtons(hub, s);
        }

        /// <summary>Anchors a rect to the side the journey starts from (left, or right in Hebrew), full height.</summary>
        static void SideAnchor(RectTransform rt, float w)
        {
            float side = rtl ? 1f : 0f;
            rt.anchorMin = new Vector2(side, 0f);
            rt.anchorMax = new Vector2(side, 1f);
            rt.pivot = new Vector2(side, 0.5f);
            rt.sizeDelta = new Vector2(w, 0f);
            rt.anchoredPosition = Vector2.zero;
        }

        static string ModeOf(StopJson st, int k) => st.levels != null && k < st.levels.Length ? st.levels[k].mode : "";

        static void AddLevel(List<Level> levels, string mode, Vector2 journeyPos)
        {
            levels.Add(new Level { Index = levels.Count, Mode = mode, Pos = P(journeyPos.x, journeyPos.y) });
        }

        /// <summary>A small floating rock with a level standing on it (journey coordinates of the level).</summary>
        static void StepRock(RectTransform parent, Vector2 level, Color top, float texel, int seed)
        {
            var rock = UIKit.CreateImage(parent, "Rock", IslandArt.Island(top, seed), Color.white);
            rock.rectTransform.At(P(level.x, level.y) - new Vector2(0f, 15f * texel + 10f),
                new Vector2(IslandArt.IslandW, IslandArt.IslandH) * texel);
            var bob = rock.gameObject.AddComponent<Bob>();
            bob.Amplitude = new Vector2(0f, 3f);
            bob.Speed = 0.7f + (seed % 3) * 0.2f;
        }

        // ---------- difficulty tiers ----------

        static Color[] tierColors;

        static Color TierColor(int tier) =>
            tierColors != null && tier >= 0 && tier < tierColors.Length ? tierColors[tier] : new Color(0.48f, 0.85f, 0.56f);

        /// <summary>A soft coloured glow behind each tier and a sign on a pole where the tier starts.</summary>
        static void BuildTiers(RectTransform back, RectTransform top, List<Level> levels, TierJson[] tiers)
        {
            for (int t = 0; t < tiers.Length; t++)
            {
                var color = TierColor(t);
                Level first = null;
                float minX = float.MaxValue, maxX = float.MinValue;
                foreach (var lv in levels)
                {
                    if (lv.Tier != t) continue;
                    if (first == null) first = lv;
                    minX = Mathf.Min(minX, lv.Pos.x);
                    maxX = Mathf.Max(maxX, lv.Pos.x);
                }
                if (first == null) continue;

                var zone = UIKit.CreateImage(back, "TierZone", FxArt.Glow, new Color(color.r, color.g, color.b, 0.16f));
                zone.rectTransform.At(new Vector2((minX + maxX) * 0.5f, -60f), new Vector2(maxX - minX + 700f, 1000f));
                zone.transform.SetAsFirstSibling();

                // sign: the tier name and 1-3 pips, on a pole above the first level of the tier
                var signPos = first.Pos + new Vector2(0f, 175f);
                var pole = UIKit.CreateImage(top, "Pole", null, UIKit.Ink);
                pole.rectTransform.At((first.Pos + signPos) * 0.5f + new Vector2(0f, 20f), new Vector2(6f, signPos.y - first.Pos.y - 40f));
                var sign = UIKit.CreatePanel(top, "TierSign", color);
                sign.raycastTarget = false;
                var label = UIKit.CreateInkLabel(sign.transform, tiers[t].title?.Get() ?? "", 32);
                label.rectTransform.Stretch();
                label.rectTransform.offsetMin = new Vector2(0f, 26f);
                float w = Mathf.Max(170f, label.preferredWidth + 60f);
                sign.rectTransform.At(signPos, new Vector2(w, 92f));
                Pips(sign.rectTransform, t + 1, new Vector2(0f, -22f), 16f);
                var wave = sign.gameObject.AddComponent<Bob>();
                wave.Amplitude = new Vector2(0f, 3f);
                wave.Speed = 1.1f + t * 0.2f;
            }
        }

        /// <summary>1-3 small round pips with an ink rim, centred on pos.</summary>
        static void Pips(RectTransform parent, int count, Vector2 pos, float size)
        {
            for (int k = 0; k < count; k++)
            {
                float x = (k - (count - 1) * 0.5f) * (size + 5f);
                var rim = UIKit.CreateImage(parent, "Pip", UIKit.Circle, UIKit.Ink);
                rim.rectTransform.At(pos + new Vector2(x, 0f), new Vector2(size, size));
                var dot = UIKit.CreateImage(rim.rectTransform, "Dot", UIKit.Circle, Color.white);
                dot.rectTransform.At(Vector2.zero, new Vector2(size - 6f, size - 6f));
            }
        }

        static int LastDone(List<Level> levels)
        {
            for (int i = levels.Count - 1; i >= 0; i--)
                if (levels[i].State == State.Done) return i;
            return levels.Count > 0 ? 0 : -1;
        }

        // ---------- stops ----------

        static void BuildStop(RectTransform back, RectTransform land, RectTransform top, StopJson st, int index, bool belt,
            Vector2[] spots)
        {
            var c = P(st.x, st.y);
            var surface = c + new Vector2(0f, 15f * Texel);
            var tint = Loc.Hex(st.top);

            // the planet of the stop floats behind its island
            switch (st.id)
            {
                case "earth":
                    BackPlanet(back, PlanetArt.Get(SolarSystemData.ByName("Earth")), c + Off(150f, 250f), 210f, new Color(0.4f, 0.7f, 1f));
                    BackPlanet(back, QuizArt.Get("moon"), c + Off(300f, 320f), 80f, new Color(0.85f, 0.85f, 0.95f));
                    break;
                case "mars":
                    BackPlanet(back, PlanetArt.Get(SolarSystemData.ByName("Mars")), c + Off(160f, 230f), 230f, new Color(1f, 0.5f, 0.35f));
                    break;
                case "jupiter":
                    BackPlanet(back, PlanetArt.Get(SolarSystemData.ByName("Jupiter")), c + Off(170f, 230f), 330f, new Color(1f, 0.75f, 0.5f));
                    break;
                case "saturn":
                    BackPlanet(back, PlanetArt.Get(SolarSystemData.ByName("Saturn")), c + Off(150f, 250f), 190f, new Color(1f, 0.85f, 0.55f));
                    break;
                case "galaxy":
                {
                    var g = BackPlanet(back, QuizArt.Get("galaxy"), c + Off(170f, 240f), 330f, new Color(0.8f, 0.6f, 1f));
                    g.gameObject.AddComponent<Spinner>().DegreesPerSecond = rtl ? 4f : -4f;
                    break;
                }
            }

            if (belt)
            {
                for (int k = 0; k < spots.Length; k++)
                {
                    var rock = UIKit.CreateImage(land, "Asteroid", IslandArt.Island(tint, 70 + k), Color.white);
                    rock.rectTransform.At(c + Off(spots[k].x, spots[k].y), new Vector2(IslandArt.IslandW, IslandArt.IslandH) * BeltTexel);
                    var bob = rock.gameObject.AddComponent<Bob>();
                    bob.Amplitude = new Vector2(0f, 4f);
                    bob.Speed = 0.5f + k * 0.15f;
                }
                // a few loose rocks around
                var loose = new[] { new Vector2(-280f, 190f), new Vector2(260f, 220f), new Vector2(60f, 260f), new Vector2(-60f, -230f) };
                for (int k = 0; k < loose.Length; k++)
                {
                    var r = UIKit.CreateImage(back, "Pebble", IslandArt.Island(new Color(0.6f, 0.57f, 0.72f), 90 + k), new Color(1f, 1f, 1f, 0.8f));
                    r.rectTransform.At(c + Off(loose[k].x, loose[k].y), new Vector2(IslandArt.IslandW, IslandArt.IslandH) * (1.1f + k * 0.25f));
                    var drift = r.gameObject.AddComponent<Bob>();
                    drift.Amplitude = new Vector2(5f, 4f);
                    drift.Speed = 0.4f + k * 0.1f;
                }
            }
            else
            {
                var generated = Resources.Load<Sprite>("Map/space_" + st.id);
                if (generated != null)
                {
                    var img = UIKit.CreateImage(land, "Picture", generated, Color.white);
                    img.preserveAspect = true;
                    float w = 480f;
                    float h = w * generated.rect.height / generated.rect.width;
                    // the grass of a generated island is about 60% up the picture: put it where the levels stand
                    img.rectTransform.At(c + new Vector2(0f, h * 0.5f - h * 0.6f + 15f * Texel), new Vector2(w, h));
                }
                else
                {
                    var island = UIKit.CreateImage(land, "Island", IslandArt.Island(tint, 20 + index), Color.white);
                    island.rectTransform.At(c, new Vector2(IslandArt.IslandW, IslandArt.IslandH) * Texel);
                    AddProps(land, st.id, surface);
                }
            }

            // name plaque under the stop
            var plaque = UIKit.CreatePanel(top, "Plaque", UIKit.Cream);
            plaque.raycastTarget = false;
            var label = UIKit.CreateInkLabel(plaque.transform, st.title?.Get() ?? st.id, 30);
            label.rectTransform.Stretch();
            label.rectTransform.offsetMin = new Vector2(0f, 7f);
            float below = belt ? 190f : 235f;
            plaque.rectTransform.At(c + new Vector2(0f, -below), new Vector2(Mathf.Max(160f, label.preferredWidth + 60f), 62f));
        }

        static RectTransform BackPlanet(RectTransform parent, Sprite sprite, Vector2 pos, float height, Color glow)
        {
            var root = UIKit.CreateRect("Planet", parent);
            float w = sprite != null ? height * sprite.rect.width / sprite.rect.height : height;
            root.At(pos, new Vector2(w, height));
            var halo = UIKit.CreateImage(root, "Halo", FxArt.Glow, new Color(glow.r, glow.g, glow.b, 0.35f));
            halo.rectTransform.At(Vector2.zero, new Vector2(height * 1.8f, height * 1.8f));
            halo.gameObject.AddComponent<Breathe>().Speed = 0.9f;
            var img = UIKit.CreateImage(root, "Body", sprite, Color.white);
            img.preserveAspect = true;
            img.rectTransform.Stretch();
            var bob = root.gameObject.AddComponent<Bob>();
            bob.Amplitude = new Vector2(0f, 6f);
            bob.Speed = 0.5f;
            return root;
        }

        /// <summary>Buildings and things standing on a stop's island (behind the levels).</summary>
        static void AddProps(RectTransform parent, string id, Vector2 surface)
        {
            var back = surface + new Vector2(0f, 30f); // the far half of the grass: levels stand in front
            switch (id)
            {
                case "earth":
                    Prop(parent, IslandArt.Building("space"), back + Off(40f, 0f), 170f);
                    var rocket = Resources.Load<Sprite>("Items/rocket");
                    if (rocket != null)
                    {
                        var r = UIKit.CreateImage(parent, "Rocket", rocket, Color.white);
                        r.preserveAspect = true;
                        r.rectTransform.At(back + Off(-120f, 60f), new Vector2(130f, 65f));
                        r.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f);
                    }
                    break;
                case "mars":
                    Prop(parent, Domes, back + Off(60f, 0f), 80f);
                    Prop(parent, QuizArt.Get("rover"), back + Off(-120f, -5f), 85f);
                    break;
                case "jupiter":
                    Prop(parent, QuizArt.Get("station"), back + new Vector2(0f, 10f), 150f);
                    break;
                case "saturn":
                    Prop(parent, QuizArt.Get("telescope"), back + Off(20f, 0f), 160f);
                    break;
                case "galaxy":
                {
                    var crystals = Prop(parent, IslandArt.Building("earth"), back, 170f);
                    crystals.color = new Color(0.9f, 0.75f, 1f);
                    var crown = UIKit.CreateImage(parent, "Crown", UIKit.Star, UIKit.Accent);
                    crown.rectTransform.At(back + new Vector2(0f, 225f), new Vector2(80f, 80f));
                    crown.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 8f);
                    crown.gameObject.AddComponent<Breathe>().ScaleAmount = 0.12f;
                    break;
                }
            }
        }

        static Image Prop(RectTransform parent, Sprite sprite, Vector2 bottom, float height)
        {
            var img = UIKit.CreateImage(parent, "Prop", sprite, Color.white);
            img.preserveAspect = true;
            float w = sprite != null ? height * sprite.rect.width / sprite.rect.height : height;
            img.rectTransform.pivot = new Vector2(0.5f, 0f);
            img.rectTransform.anchoredPosition = bottom;
            img.rectTransform.sizeDelta = new Vector2(w, height);
            return img;
        }

        static Sprite domes;

        /// <summary>Two glass domes of a Mars base.</summary>
        static Sprite Domes
        {
            get
            {
                if (domes != null) return domes;
                var c = new CardArt.PixelCanvas(40, 16);
                var glass = new Color(0.72f, 0.9f, 1f);
                c.Ellipse(12, 0, 11, 13, glass, false);
                c.Ellipse(30, 0, 8, 9, new Color(0.8f, 0.94f, 1f), false);
                c.Dots(new Color(1f, 1f, 1f), (7, 7), (8, 8), (9, 9), (27, 5), (28, 6));
                c.Dots(new Color(1f, 0.84f, 0.45f), (12, 2), (13, 2), (12, 3), (13, 3));
                domes = c.Bake();
                return domes;
            }
        }

        // ---------- far layer ----------

        static void BuildFar(RectTransform far)
        {
            float w = far.sizeDelta.x;
            Vector2 F(float x, float y) => new Vector2((rtl ? w - x : x) - w * 0.5f, y);
            var picks = new[] { ("Neptune", 0.12f, 330f, 70f), ("Uranus", 0.45f, -360f, 80f), ("Venus", 0.78f, 340f, 55f), ("Mercury", 0.95f, -330f, 40f) };
            foreach (var (name, fx, y, size) in picks)
            {
                var info = SolarSystemData.ByName(name);
                if (info == null) continue;
                var img = UIKit.CreateImage(far, name, PlanetArt.Get(info), new Color(1f, 1f, 1f, 0.7f));
                img.preserveAspect = true;
                img.rectTransform.At(F(fx * w, y), new Vector2(size, size));
                img.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 4f);
            }
            var rnd = new System.Random(7);
            for (int i = 0; i < 18; i++)
            {
                var sp = UIKit.CreateImage(far, "Sparkle", UIKit.SparkleIcon, new Color(1f, 1f, 1f, 0.8f));
                float size = 14f + (float)rnd.NextDouble() * 16f;
                sp.rectTransform.At(F((float)rnd.NextDouble() * w, -400f + (float)rnd.NextDouble() * 760f), new Vector2(size, size));
                var br = sp.gameObject.AddComponent<Breathe>();
                br.Speed = 1f + (float)rnd.NextDouble() * 2f;
                br.ScaleAmount = 0.3f;
            }
        }

        // ---------- path and levels ----------

        static void DrawPath(RectTransform parent, Vector2 startJourney, List<Level> levels)
        {
            var from = P(startJourney.x, startJourney.y);
            for (int i = 0; i < levels.Count; i++)
            {
                var to = levels[i].Pos;
                bool lit = levels[i].State == State.Done || levels[i].State == State.Current || levels[i].State == State.Open;
                float dist = Vector2.Distance(from, to);
                int count = Mathf.FloorToInt((dist - NodeSize) / 30f);
                for (int k = 1; k <= count; k++)
                {
                    float t = (NodeSize * 0.5f + k * (dist - NodeSize) / (count + 1)) / dist;
                    var dot = UIKit.CreateImage(parent, "Dot", UIKit.Circle,
                        lit ? new Color(1f, 0.93f, 0.7f) : new Color(0.85f, 0.82f, 0.98f, 0.5f));
                    dot.rectTransform.At(Vector2.Lerp(from, to, t), new Vector2(13f, 13f));
                    if (lit)
                    {
                        var glow = UIKit.CreateImage(dot.rectTransform, "Glow", FxArt.Glow, new Color(1f, 0.85f, 0.4f, 0.4f));
                        glow.rectTransform.At(Vector2.zero, new Vector2(40f, 40f));
                        glow.transform.SetAsFirstSibling();
                    }
                }
                from = to;
            }
        }

        static void BuildNode(RectTransform parent, Level lv, int total, Action onClick)
        {
            bool last = lv.Index == total - 1;
            float size = last ? NodeSize * 1.25f : NodeSize;
            var root = UIKit.CreateRect("Level" + (lv.Index + 1), parent);
            root.At(lv.Pos, new Vector2(size, size));

            if (lv.State == State.Current)
            {
                var glow = UIKit.CreateImage(root, "Glow", FxArt.Glow, new Color(1f, 0.85f, 0.4f, 0.7f));
                glow.rectTransform.At(Vector2.zero, new Vector2(size * 2.2f, size * 2.2f));
                glow.gameObject.AddComponent<Breathe>().Speed = 2f;
            }

            // ink rim, a ring in the colour of the difficulty tier, then the coin
            var tier = TierColor(lv.Tier);
            bool open = lv.State == State.Done || lv.State == State.Current || lv.State == State.Open;
            var ringColor = open ? tier : Color.Lerp(tier, new Color(0.55f, 0.52f, 0.72f), 0.55f);
            var rim = UIKit.CreateImage(root, "Rim", UIKit.Circle, UIKit.Ink);
            rim.rectTransform.At(new Vector2(0f, -5f), new Vector2(size + 8f, size + 8f));
            var ring = UIKit.CreateImage(root, "Ring", UIKit.Circle, ringColor);
            ring.raycastTarget = true;
            ring.rectTransform.At(Vector2.zero, new Vector2(size, size));
            Color fill;
            switch (lv.State)
            {
                case State.Done: fill = UIKit.Accent; break;
                case State.Current:
                case State.Open: fill = UIKit.Cream; break;
                case State.Locked: fill = new Color(0.8f, 0.78f, 0.92f); break;
                default: fill = new Color(0.66f, 0.63f, 0.82f); break;
            }
            float inner = size - 18f;
            var coinRim = UIKit.CreateImage(ring.rectTransform, "CoinRim", UIKit.Circle, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, 0.5f));
            coinRim.rectTransform.At(Vector2.zero, new Vector2(inner + 4f, inner + 4f));
            var coin = UIKit.CreateImage(ring.rectTransform, "Coin", UIKit.Circle, fill);
            coin.rectTransform.At(Vector2.zero, new Vector2(inner, inner));
            var shine = UIKit.CreateImage(coin.rectTransform, "Shine", UIKit.Circle, new Color(1f, 1f, 1f, 0.35f));
            shine.rectTransform.At(new Vector2(-inner * 0.22f, inner * 0.24f), new Vector2(inner * 0.28f, inner * 0.2f));

            float dim = open ? 1f : 0.5f;
            if (last)
            {
                var star = UIKit.CreateImage(coin.rectTransform, "Crown", UIKit.Star, new Color(UIKit.Ink.r, UIKit.Ink.g, UIKit.Ink.b, dim));
                star.rectTransform.At(new Vector2(0f, 6f), new Vector2(inner * 0.55f, inner * 0.55f));
            }
            else
            {
                var num = UIKit.CreateInkLabel(coin.transform, (lv.Index + 1).ToString(), 36);
                num.fontStyle = FontStyle.Bold;
                num.rectTransform.Stretch();
                num.rectTransform.offsetMin = new Vector2(0f, 18f);
                num.color = new Color(num.color.r, num.color.g, num.color.b, dim);
            }
            // difficulty pips under the number
            Pips(coin.rectTransform, lv.Tier + 1, new Vector2(0f, -inner * 0.27f), 11f);

            // corner badge: which game the level is, or a padlock for a level that is not made yet
            var icon = ModeIcon(lv.Mode);
            bool soon = lv.State == State.Soon;
            if (soon || icon != null || lv.Mode == "quiz")
            {
                var badge = UIKit.CreateImage(root, "ModeRim", UIKit.Circle, UIKit.Ink);
                var corner = new Vector2(size * 0.4f * (rtl ? -1f : 1f), size * 0.4f);
                badge.rectTransform.At(corner, new Vector2(42f, 42f));
                var innerBadge = UIKit.CreateImage(badge.rectTransform, "Mode", UIKit.Circle, soon ? new Color(0.8f, 0.78f, 0.92f) : UIKit.Lavender);
                innerBadge.rectTransform.At(Vector2.zero, new Vector2(36f, 36f));
                if (soon)
                {
                    CardArt.Lock(innerBadge.rectTransform, new Vector2(0f, -1f), 2f);
                }
                else if (icon != null)
                {
                    var pic = UIKit.CreateImage(innerBadge.rectTransform, "Icon", icon, Color.white);
                    pic.preserveAspect = true;
                    pic.rectTransform.At(Vector2.zero, new Vector2(26f, 26f));
                }
                else
                {
                    var q = UIKit.CreateInkLabel(innerBadge.transform, "?", 26);
                    q.fontStyle = FontStyle.Bold;
                    q.rectTransform.Stretch();
                    q.rectTransform.offsetMin = new Vector2(0f, 4f);
                }
            }

            // stars earned
            if (lv.State == State.Done)
            {
                for (int k = 0; k < 3; k++)
                {
                    var st = UIKit.CreateImage(root, "Star", UIKit.Star, k < lv.Stars ? UIKit.Accent : new Color(0.45f, 0.42f, 0.6f));
                    float x = (k - 1) * 30f;
                    st.rectTransform.At(new Vector2(x, -size * 0.5f - 18f + (k == 1 ? -6f : 0f)), new Vector2(30f, 30f));
                }
            }

            var button = ring.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            ring.gameObject.AddComponent<ButtonFx>();
            button.onClick.AddListener(() => onClick());

            Tween.ScaleFromTo(root, 0.2f, 1f, 0.45f, 0.05f + (lv.Index % 5) * 0.04f);
        }

        static Sprite ModeIcon(string mode)
        {
            switch (mode)
            {
                case "find": return UIKit.MagnifierIcon;
                case "mission": return UIKit.RocketIcon;
                case "order": return PlanetArt.Get(SolarSystemData.ByName("Earth"));
            }
            return null;
        }

        static void OnLevel(GameHub hub, RectTransform nodes, Level lv, int current)
        {
            var root = nodes.Find("Level" + (lv.Index + 1)) as RectTransform;
            switch (lv.State)
            {
                case State.Done:
                case State.Current:
                case State.Open:
                    if (root != null) Tween.Pop(root, 1.2f, 0.25f);
                    currentBeforePlay = current;
                    LevelProgress.Begin(Key(lv.Index));
                    StartMode(hub, lv.Mode, () => Show(hub, false));
                    break;
                case State.Locked:
                    Sfx.Play("sfx_wrong", 0.45f);
                    if (root != null) Tween.Shake(root, 0.3f, 8f);
                    WorldMap.Toast(nodes, lv.Pos + new Vector2(0f, -110f), Loc.T("map.locked"));
                    break;
                default:
                    Sfx.Play("sfx_wrong", 0.45f);
                    if (root != null) Tween.Shake(root, 0.3f, 8f);
                    WorldMap.Toast(nodes, lv.Pos + new Vector2(0f, -110f), Loc.T("home.comingSoon"));
                    break;
            }
        }

        static void StartMode(GameHub hub, string mode, Action back)
        {
            switch (mode)
            {
                case "order": new PlanetOrderMode(hub, back).Start(); break;
                case "find": new FindPlanetMode(hub, back).Start(); break;
                case "quiz": new SpaceQuizMode(hub, back).Start(); break;
                case "mission": new SpaceMissionMode(hub, back).Start(); break;
                default: Debug.LogWarning("Unknown level mode: " + mode); LevelProgress.End(); break;
            }
        }

        // ---------- developer buttons (editor and Development builds only) ----------

        static void BuildDevButtons(GameHub hub, RectTransform s)
        {
            float side = rtl ? 1f : 0f;
            float dir = rtl ? -1f : 1f;
            bool on = DevMode.UnlockAll;
            var unlock = UIKit.CreateInkButton(s, on ? "DEV: all open" : "DEV: unlock all",
                on ? UIKit.Mint : UIKit.Lavender, () =>
                {
                    DevMode.UnlockAll = !DevMode.UnlockAll;
                    Show(hub, false);
                }, 28);
            ((RectTransform)unlock.transform).Anchor(new Vector2(side, 0f), new Vector2(160f * dir, 55f), new Vector2(270f, 70f));

            var reset = UIKit.CreateInkButton(s, "DEV: reset stars", UIKit.Peach, () =>
            {
                for (int i = 0; i < 40; i++) LevelProgress.Clear(Key(i));
                Show(hub, false);
            }, 28);
            ((RectTransform)reset.transform).Anchor(new Vector2(side, 0f), new Vector2(450f * dir, 55f), new Vector2(270f, 70f));
        }

        // ---------- cat ----------

        static Vector2 CatSpot(Level lv) => lv.Pos + Off(-70f, 30f);

        static void PlaceCat(RectTransform parent, Component host, List<Level> levels, int at)
        {
            // the holder walks, the picture inside hops
            var holder = UIKit.CreateRect("Cat", parent);
            holder.pivot = new Vector2(0.5f, 0f);
            holder.sizeDelta = new Vector2(16f, 15f) * 5f;
            var cat = UIKit.CreateImage(holder, "Picture", IslandArt.Cat, Color.white);
            cat.rectTransform.Stretch();
            if (rtl) cat.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            var hop = cat.gameObject.AddComponent<Bob>();
            hop.Amplitude = new Vector2(0f, 5f);
            hop.Speed = 2.2f;

            int from = currentBeforePlay;
            if (from >= 0 && from < at)
            {
                // a level was just won: walk on to the next one
                holder.anchoredPosition = CatSpot(levels[from]);
                Tween.Delay(host, 0.6f, () =>
                {
                    if (holder == null) return;
                    Tween.MoveArc(holder, CatSpot(levels[at]), 90f, 0.7f);
                    Sfx.Sparkle();
                });
            }
            else holder.anchoredPosition = CatSpot(levels[at]);
        }
    }
}
