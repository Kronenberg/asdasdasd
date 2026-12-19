using System.Collections.Generic;
using Axiom.MiniGames.SolarSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Entry point: builds the canvas, the star background and the home screen (the world map of all topics).
    /// Created automatically when any scene starts, so pressing Play is enough.
    /// </summary>
    public class GameHub : MonoBehaviour
    {
        RectTransform screens;
        RectTransform current;
        CanvasGroup landscape;
        RectTransform modeLayer;
        CanvasGroup modeBackground;
        string modeBackgroundName;
        readonly List<MiniGame> games = new List<MiniGame>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if (FindAnyObjectByType<GameHub>() == null)
                new GameObject("GameHub").AddComponent<GameHub>();
        }

        void Awake()
        {
            EnsureEventSystem();
            BuildCanvas();
            RegisterGames();
            ShowHome();
        }

        void RegisterGames()
        {
            games.Add(new SolarSystemGame());
            games.Add(new Axiom.MiniGames.EarthResources.EarthGame());
        }

        /// <summary>
        /// Starts a new full-screen container. The old screen fades out and zooms away, the new one fades in.
        /// warp = true adds a hyperspace streak effect (used when entering a game).
        /// </summary>
        /// <summary>Which music track (Resources/Audio/Music) plays on a screen.</summary>
        static string MusicFor(string screen)
        {
            switch (screen)
            {
                case "Home":
                case "SolarSystemMenu":
                case "SpaceMap":
                case "EarthMenu":
                    return "music_menu";
                case "SpaceFlight":
                    return "music_flight";
                case "PlanetOrder":
                case "FindPlanet":
                case "SpaceQuiz":
                case "SpaceMissionPack":
                case "SpaceMissionChoose":
                    return "music_solar";
                default:
                    return "music_earth";
            }
        }

        public RectTransform NewScreen(string name, bool warp = false, string background = null)
        {
            SetModeBackground(background);
            Sfx.Music(MusicFor(name));

            if (current != null)
            {
                var old = current;
                var oldGroup = old.GetComponent<CanvasGroup>();
                oldGroup.blocksRaycasts = false;
                Tween.ScaleTo(old, warp ? 1.25f : 1.06f, 0.3f);
                Tween.Fade(oldGroup, 0f, 0.25f, 0f, () => Destroy(old.gameObject));
            }

            current = UIKit.CreateRect(name, screens).Stretch();
            var group = current.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            Tween.Fade(group, 1f, 0.35f, warp ? 0.12f : 0.05f);
            Tween.ScaleFromTo(current, warp ? 0.85f : 0.96f, 1f, 0.45f, warp ? 0.12f : 0.05f, false);
            if (warp) Fx.Warp();
            if (landscape != null && landscape.alpha < 1f) SetScenery(true);
            return current;
        }

        /// <summary>
        /// Cross-fades to a mode's own background (Resources/Backgrounds/&lt;name&gt;.png) laid over the main one.
        /// null, or a missing file, fades back to the main background.
        /// </summary>
        public void SetModeBackground(string name)
        {
            if (modeLayer == null || name == modeBackgroundName) return;
            modeBackgroundName = name;

            if (modeBackground != null)
            {
                var old = modeBackground;
                Tween.Fade(old, 0f, 0.4f, 0f, () => Destroy(old.gameObject));
                modeBackground = null;
            }

            var sprite = string.IsNullOrEmpty(name) ? null : Scenery.LoadBackground(name);
            if (sprite == null) return;

            var img = Scenery.FullScreen(modeLayer, name, sprite);
            modeBackground = img.gameObject.AddComponent<CanvasGroup>();
            modeBackground.alpha = 0f;
            Tween.Fade(modeBackground, 1f, 0.4f);
        }

        /// <summary>Home screen: the "Science" world map with one floating island per topic.</summary>
        public void ShowHome()
        {
            var s = NewScreen("Home", false, "BackgroundMap");
            WorldMap.Build(this, s, games);

            // language switch: shows the other language's name; the whole home screen is rebuilt in it
            var lang = UIKit.CreateInkButton(s, Loc.T("home.switchLanguage"), UIKit.Lavender, () =>
            {
                Loc.Set(Loc.Current == Lang.En ? Lang.He : Lang.En);
                ShowHome();
            }, 36);
            bool rtl = Loc.Rtl;
            ((RectTransform)lang.transform).Anchor(new Vector2(rtl ? 0f : 1f, 1f), new Vector2(rtl ? 150f : -150f, -70f),
                new Vector2(220f, 84f));
        }

        void BuildCanvas()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var bg = UIKit.CreateImage(canvasGo.transform, "Background", null, UIKit.Background);
            bg.rectTransform.Stretch();
            Scenery.BuildSky(bg.rectTransform);
            // A painted background (Resources/Backgrounds/Background.png) replaces the sky and the landscape.
            // It sits under BackFx so comets still fly over it, and fades out in deep space like the landscape.
            var painted = Scenery.BuildPaintedScenery(bg.rectTransform);
            modeLayer = UIKit.CreateRect("ModeBackground", bg.rectTransform).Stretch();
            var backFx = UIKit.CreateRect("BackFx", canvasGo.transform).Stretch();

            var land = painted != null
                ? painted
                : Scenery.BuildLandscape(UIKit.CreateRect("Scenery", canvasGo.transform).Stretch());
            landscape = land.gameObject.AddComponent<CanvasGroup>();

            screens = UIKit.CreateRect("Screens", canvasGo.transform).Stretch();

            var frontFx = UIKit.CreateRect("FrontFx", canvasGo.transform).Stretch();
            UIParticles.CreateLayers(backFx, frontFx);
            backFx.gameObject.AddComponent<CometSpawner>();
        }

        /// <summary>Shows or hides the landscape strip (hidden while flying through space). New screens show it again.</summary>
        public void SetScenery(bool visible)
        {
            if (landscape == null) return;
            Tween.Fade(landscape, visible ? 1f : 0f, 0.5f);
        }

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.SetActive(false);
            go.AddComponent<EventSystem>();
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
            go.SetActive(true);
        }
    }

    /// <summary>Gently pulses a star's alpha.</summary>
    public class Twinkle : MonoBehaviour
    {
        Image image;
        float baseAlpha, speed, phase;

        public void Init(Image img, float alpha, float spd)
        {
            image = img;
            baseAlpha = alpha;
            speed = spd;
            phase = Random.value * Mathf.PI * 2f;
        }

        void Update()
        {
            if (image == null) return;
            var c = image.color;
            c.a = baseAlpha * (0.55f + 0.45f * Mathf.Sin(Time.time * speed + phase));
            image.color = c;
        }
    }
}
