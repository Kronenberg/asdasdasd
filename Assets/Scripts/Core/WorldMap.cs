using System;
using System.Collections.Generic;
using Axiom.MiniGames.SolarSystem;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Home screen: the "Science" world map. Floating islands, one per topic, hang in the dusk sky and are
    /// joined by glowing dotted paths. Tapping an open island opens its game; locked islands sit in mist.
    /// Islands, their order and positions come from Resources/Data/world_map.json.
    /// A generated picture in Resources/Map/island_&lt;id&gt;.png replaces the island drawn in code.
    /// </summary>
    [AutoStaticsCleanup] // loaded data is dropped on every Play
    public static partial class WorldMap
    {
        const float Texel = 5f;          // screen pixels per pixel-art texel
        const float PictureWidth = 400f; // width of a generated island at scale 1

        [Serializable]
        public class IslandJson
        {
            public string id;      // building to draw: space, earth, tech, life, energy
            public string game;    // MiniGame.Id that opens; empty = locked
            public LocText title;
            public float x, y;     // centre on a 1920x1080 screen
            public float scale = 1f;
            public string grass = "#7BC86A";
        }

        [Serializable]
        public class FileJson
        {
            public IslandJson[] islands;
        }

        static FileJson file;

        static FileJson File
        {
            get
            {
                if (file == null)
                {
                    var asset = Resources.Load<TextAsset>("Data/world_map");
                    file = asset != null ? JsonUtility.FromJson<FileJson>(asset.text) : new FileJson();
                    if (asset == null) Debug.LogError("Resources/Data/world_map.json not found");
                }
                return file;
            }
        }

        sealed class Placed
        {
            public IslandJson Data;
            public RectTransform Root;
            public MiniGame Game;
        }

        public static void Build(GameHub hub, RectTransform screen, IList<MiniGame> games)
        {
            var islands = File.islands ?? new IslandJson[0];

            var paths = UIKit.CreateRect("Paths", screen).Stretch();
            var land = UIKit.CreateRect("Islands", screen).Stretch();

            // Space starts the journey: stepping stones rise from its island to Saturn
            var placed = new List<Placed>();
            for (int i = 0; i < islands.Length; i++)
            {
                var data = islands[i];
                MiniGame game = null;
                foreach (var g in games)
                    if (!string.IsNullOrEmpty(data.game) && g.Id == data.game && g.IsAvailable) game = g;
                placed.Add(new Placed { Data = data, Game = game, Root = BuildIsland(hub, land, data, game, i) });
            }

            for (int i = 0; i + 1 < placed.Count; i++)
                DottedPath(paths, Anchor(placed[i]), Anchor(placed[i + 1]), i, placed[i + 1].Game == null);

            if (placed.Count > 0 && placed[0].Data.id == "space") SpaceTrail(paths, placed[0]);

            BuildHeader(screen);
        }

        static Vector2 Anchor(Placed p) => new Vector2(p.Data.x, p.Data.y + 40f * p.Data.scale);

        // ---------- one island ----------

        static RectTransform BuildIsland(GameHub hub, RectTransform parent, IslandJson d, MiniGame game, int index)
        {
            bool open = game != null;
            float s = d.scale <= 0f ? 1f : d.scale;
            var generated = Resources.Load<Sprite>("Map/island_" + d.id);
            var root = UIKit.CreateRect("Island_" + d.id, parent);
            root.anchoredPosition = new Vector2(d.x, d.y);
            root.sizeDelta = generated != null
                ? new Vector2(PictureWidth, PictureWidth * generated.rect.height / generated.rect.width) * s
                : new Vector2(IslandArt.IslandW, IslandArt.IslandH) * Texel * s;

            // everything that floats together lives in "Float"
            var floater = UIKit.CreateRect("Float", root).Stretch();
            var bob = floater.gameObject.AddComponent<Bob>();
            bob.Amplitude = new Vector2(0f, 7f);
            bob.Speed = 0.6f + index * 0.13f;

            var tint = open ? Color.white : new Color(0.8f, 0.78f, 0.92f);
            Vector2 surface;
            float top; // how far above the centre the picture ends: the name badge goes above it
            if (generated != null)
            {
                // a generated island already has its buildings, trees and details
                var img = UIKit.CreateImage(floater, "Picture", generated, tint);
                img.preserveAspect = true;
                img.rectTransform.Stretch();
                surface = new Vector2(0f, root.sizeDelta.y * 0.05f);
                top = root.sizeDelta.y * 0.5f;
            }
            else
            {
                var island = UIKit.CreateImage(floater, "Island", IslandArt.Island(Loc.Hex(d.grass), index + 1), tint);
                island.rectTransform.Stretch();
                surface = (IslandArt.Surface - new Vector2(IslandArt.IslandW, IslandArt.IslandH) * 0.5f) * Texel * s;
                AddBuilding(floater, d.id, surface, s, tint);
                top = root.sizeDelta.y * 0.5f + 120f * s;
            }

            if (open) AddCat(floater, surface, s);
            else AddMist(root, s, index);

            Badge(root, d, top + 30f, open);

            // the whole island is one big button
            var hit = UIKit.CreateImage(root, "Hit", null, new Color(0f, 0f, 0f, 0f));
            hit.raycastTarget = true;
            hit.rectTransform.Stretch();
            hit.rectTransform.offsetMax = new Vector2(0f, top - root.sizeDelta.y * 0.5f);
            var button = hit.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            hit.gameObject.AddComponent<ButtonFx>();
            button.onClick.AddListener(() =>
            {
                if (open)
                {
                    Tween.Pop(floater, 1.15f, 0.3f);
                    Fx.Sparkles(Fx.PosOf(root), UIKit.Accent, 20, 420f);
                    game.Open(hub);
                }
                else
                {
                    Sfx.Play("sfx_wrong", 0.45f);
                    Tween.Shake(root, 0.35f, 10f);
                    Toast(parent, root.anchoredPosition + new Vector2(0f, -150f * s), Loc.T("home.comingSoon"));
                }
            });

            Tween.ScaleFromTo(root, 0.3f, 1f, 0.6f, 0.1f + index * 0.08f);
            return root;
        }

        static void AddBuilding(RectTransform parent, string id, Vector2 surface, float s, Color tint)
        {
            var sprite = IslandArt.Building(id);
            var b = UIKit.CreateImage(parent, "Building", sprite, tint);
            b.rectTransform.pivot = new Vector2(0.5f, 0f);
            b.rectTransform.anchoredPosition = surface + new Vector2(0f, -6f * s);
            b.rectTransform.sizeDelta = new Vector2(sprite.rect.width, sprite.rect.height) * Texel * s;
            var size = b.rectTransform.sizeDelta;

            switch (id)
            {
                case "space":
                {
                    var rocket = Resources.Load<Sprite>("Items/rocket");
                    if (rocket != null)
                    {
                        var r = UIKit.CreateImage(parent, "Rocket", rocket, tint);
                        r.preserveAspect = true;
                        r.rectTransform.At(surface + new Vector2(130f * s, 45f * s), new Vector2(110f, 55f) * s);
                        r.rectTransform.localRotation = Quaternion.Euler(0, 0, 90f); // nose up
                    }
                    break;
                }
                case "tech":
                    Spinning(parent, IslandArt.Gear, surface + new Vector2(-40f * s, size.y + 10f * s), 85f * s, 40f, tint);
                    Spinning(parent, IslandArt.Gear, surface + new Vector2(15f * s, size.y + 35f * s), 60f * s, -60f, tint);
                    break;
                case "life":
                {
                    var cloud = UIKit.CreateImage(parent, "RainCloud", IslandArt.RainCloud, tint);
                    cloud.rectTransform.At(surface + new Vector2(-10f * s, size.y + 50f * s), new Vector2(16f, 9f) * Texel * s);
                    cloud.gameObject.AddComponent<Bob>().Amplitude = new Vector2(6f, 3f);
                    break;
                }
                case "energy":
                {
                    // blade hub in the windmill sprite's texels, measured from its bottom centre
                    var hub = new Vector2(IslandArt.WindmillHub.x - sprite.rect.width * 0.5f, IslandArt.WindmillHub.y) * Texel * s;
                    Spinning(parent, IslandArt.Blades, b.rectTransform.anchoredPosition + hub, 35f * Texel * s, -45f, tint);
                    break;
                }
            }
        }

        static void Spinning(RectTransform parent, Sprite sprite, Vector2 pos, float size, float speed, Color tint)
        {
            var img = UIKit.CreateImage(parent, "Spin", sprite, tint);
            img.rectTransform.At(pos, new Vector2(size, size));
            img.gameObject.AddComponent<Spinner>().DegreesPerSecond = speed;
        }

        static void AddCat(RectTransform parent, Vector2 surface, float s)
        {
            var cat = UIKit.CreateImage(parent, "Cat", IslandArt.Cat, Color.white);
            cat.rectTransform.pivot = new Vector2(0.5f, 0f);
            cat.rectTransform.anchoredPosition = surface + new Vector2(-120f * s, -22f * s);
            cat.rectTransform.sizeDelta = new Vector2(16f, 15f) * Texel * s;
            var hop = cat.gameObject.AddComponent<Bob>();
            hop.Amplitude = new Vector2(0f, 5f);
            hop.Speed = 2.2f;
        }

        static void AddMist(RectTransform parent, float s, int index)
        {
            var spots = new[] { new Vector2(-120f, -20f), new Vector2(110f, 60f), new Vector2(0f, -110f) };
            for (int i = 0; i < spots.Length; i++)
            {
                var c = UIKit.CreateImage(parent, "Mist", IslandArt.Cloud, new Color(1f, 1f, 1f, 0.82f));
                c.rectTransform.At(spots[i] * s, new Vector2(42f, 18f) * Texel * s * (i == 2 ? 1.1f : 0.85f));
                var drift = c.gameObject.AddComponent<Bob>();
                drift.Amplitude = new Vector2(14f, 3f);
                drift.Speed = 0.35f + i * 0.11f + index * 0.05f;
            }
            var lockImg = CardArt.Lock(parent, new Vector2(0f, 60f * s), 9f * s);
            lockImg.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 5f);
        }

        /// <summary>Cream name chip with a gold star above the island.</summary>
        static void Badge(RectTransform parent, IslandJson d, float y, bool open)
        {
            var chip = UIKit.CreatePanel(parent, "Badge", open ? UIKit.Cream : UIKit.Lavender);
            chip.rectTransform.At(new Vector2(0f, y), new Vector2(240, 72));
            var label = UIKit.CreateInkLabel(chip.transform, d.title?.Get() ?? d.id, 34);
            label.rectTransform.Stretch();
            label.rectTransform.offsetMin = new Vector2(Loc.Rtl ? 20f : 62f, 8f);
            label.rectTransform.offsetMax = new Vector2(Loc.Rtl ? -62f : -20f, 0f);
            float w = label.preferredWidth + 100f;
            chip.rectTransform.sizeDelta = new Vector2(Mathf.Max(170f, w), 72f);

            var star = UIKit.CreateImage(chip.rectTransform, "Star", UIKit.Star, open ? UIKit.Accent : new Color(0.7f, 0.68f, 0.82f));
            star.rectTransform.Anchor(new Vector2(Loc.Rtl ? 1f : 0f, 0.5f), new Vector2(Loc.Rtl ? -36f : 36f, 4f), new Vector2(40, 40));
            if (open)
            {
                var glow = UIKit.CreateImage(parent, "BadgeGlow", FxArt.Glow, new Color(1f, 0.8f, 0.3f, 0.35f));
                glow.rectTransform.At(chip.rectTransform.anchoredPosition, new Vector2(420, 170));
                glow.rectTransform.SetSiblingIndex(chip.rectTransform.GetSiblingIndex());
                glow.gameObject.AddComponent<Breathe>();
            }
        }

        internal static void Toast(RectTransform parent, Vector2 pos, string text)
        {
            var pill = UIKit.CreatePanel(parent, "Toast", UIKit.Lavender);
            pill.raycastTarget = false;
            var label = UIKit.CreateInkLabel(pill.transform, text, 34);
            label.rectTransform.Stretch();
            label.rectTransform.offsetMin = new Vector2(0f, 8f);
            pill.rectTransform.At(pos, new Vector2(label.preferredWidth + 70f, 70f));
            Tween.ScaleFromTo(pill.transform, 0.3f, 1f, 0.3f);
            var group = pill.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            Tween.Fade(group, 0f, 0.4f, 1.2f, () => UnityEngine.Object.Destroy(pill.gameObject));
        }

        // ---------- paths ----------

        /// <summary>Glowing dots along a gentle curve that sags between two islands.</summary>
        static void DottedPath(RectTransform parent, Vector2 a, Vector2 b, int index, bool dim)
        {
            var mid = (a + b) * 0.5f + new Vector2(0f, -90f);
            float length = Vector2.Distance(a, mid) + Vector2.Distance(mid, b);
            int count = Mathf.Max(4, Mathf.RoundToInt(length / 34f));
            var color = dim ? new Color(0.85f, 0.82f, 0.98f, 0.55f) : new Color(1f, 0.93f, 0.7f);
            for (int i = 1; i < count; i++)
            {
                float t = (float)i / count;
                var p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * mid + t * t * b;
                var dot = UIKit.CreateImage(parent, "Dot", UIKit.Circle, color);
                dot.rectTransform.At(p, new Vector2(15, 15));
                if (!dim)
                {
                    var glow = UIKit.CreateImage(dot.rectTransform, "Glow", FxArt.Glow, new Color(1f, 0.85f, 0.4f, 0.45f));
                    glow.rectTransform.At(Vector2.zero, new Vector2(46, 46));
                    glow.transform.SetAsFirstSibling();
                }
                var br = dot.gameObject.AddComponent<Breathe>();
                br.Speed = 2f + (i + index * 3) * 0.35f;
                br.ScaleAmount = 0.15f;
            }
        }

        /// <summary>Stepping stones from the Space island up to Saturn in the sky.</summary>
        static void SpaceTrail(RectTransform parent, Placed space)
        {
            var saturnInfo = SolarSystemData.ByName("Saturn");
            if (saturnInfo == null) return;
            var target = new Vector2(space.Data.x - 150f, 300f);
            var saturn = UIKit.CreateImage(parent, "Saturn", PlanetArt.Get(saturnInfo), Color.white);
            saturn.preserveAspect = true;
            saturn.rectTransform.At(target, new Vector2(260f, 130f));
            saturn.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 6f);

            var start = new Vector2(space.Data.x - 175f, space.Data.y + 200f * space.Data.scale);
            var stoneColor = new Color(0.78f, 0.75f, 0.9f);
            for (int i = 0; i < 6; i++)
            {
                float t = (i + 0.5f) / 6f;
                var p = Vector2.Lerp(start, target + new Vector2(20f, -75f), t) + new Vector2(Mathf.Sin(t * 6f) * 25f, 0f);
                var stone = UIKit.CreateImage(parent, "Stone", UIKit.Rounded, stoneColor);
                stone.rectTransform.At(p, new Vector2(54f - i * 4f, 30f - i * 2f));
                var bob = stone.gameObject.AddComponent<Bob>();
                bob.Amplitude = new Vector2(0f, 4f);
                bob.Speed = 1f + i * 0.2f;
            }
        }

        // ---------- title ----------

        static void BuildHeader(RectTransform screen)
        {
            var banner = UIKit.CreatePanel(screen, "TitleBanner");
            banner.rectTransform.Anchor(new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(460f, 110f));
            var title = UIKit.CreateInkLabel(banner.transform, Loc.T("home.title"), 66);
            title.fontStyle = FontStyle.Bold;
            title.rectTransform.Stretch();
            title.rectTransform.offsetMin = new Vector2(20f, 12f);
            banner.rectTransform.sizeDelta = new Vector2(Mathf.Max(380f, title.preferredWidth + 120f), 110f);
            Tween.ScaleFromTo(banner.transform, 0.4f, 1f, 0.5f, 0.05f);

            foreach (float side in new[] { -1f, 1f })
            {
                var sp = UIKit.CreateImage(screen, "TitleSparkle", UIKit.SparkleIcon, Color.white);
                sp.rectTransform.Anchor(new Vector2(0.5f, 1f),
                    new Vector2(side * (banner.rectTransform.sizeDelta.x * 0.5f + 40f), -78f), new Vector2(30, 30));
                sp.gameObject.AddComponent<Breathe>().ScaleAmount = 0.2f;
            }

        }
    }
}
