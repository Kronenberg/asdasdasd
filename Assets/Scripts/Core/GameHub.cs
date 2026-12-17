using System.Collections.Generic;
using Axiom.MiniGames.SolarSystem;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Axiom.Core
{
    /// <summary>
    /// Entry point: builds the canvas, the star background and the home screen with all mini-games.
    /// Created automatically when any scene starts, so pressing Play is enough.
    /// </summary>
    public class GameHub : MonoBehaviour
    {
        RectTransform screens;
        RectTransform current;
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
            games.Add(new ComingSoonGame("Number Fun", "Count, add and compare", new Color(0.75f, 0.35f, 0.6f)));
        }

        /// <summary>
        /// Starts a new full-screen container. The old screen fades out and zooms away, the new one fades in.
        /// warp = true adds a hyperspace streak effect (used when entering a game).
        /// </summary>
        public RectTransform NewScreen(string name, bool warp = false)
        {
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
            return current;
        }

        public void ShowHome()
        {
            var s = NewScreen("Home");

            var title = UIKit.CreateLabel(s, "Axiom Playground", 96, UIKit.Accent, TextAnchor.MiddleCenter, FontStyle.Bold);
            title.rectTransform.At(new Vector2(0, 330), new Vector2(1600, 140));
            Tween.ScaleFromTo(title.transform, 0.5f, 1f, 0.6f, 0.1f);
            title.gameObject.AddComponent<Bob>().Amplitude = new Vector2(0f, 8f);

            var glow = UIKit.CreateImage(s, "TitleGlow", FxArt.Glow, new Color(1f, 0.7f, 0.25f, 0.25f));
            glow.rectTransform.At(new Vector2(0, 330), new Vector2(1300, 300));
            glow.rectTransform.SetSiblingIndex(0);
            glow.gameObject.AddComponent<Breathe>();

            var sub = UIKit.CreateLabel(s, "Pick a game and start learning!", 44, UIKit.TextDim);
            sub.rectTransform.At(new Vector2(0, 220), new Vector2(1600, 70));
            Tween.ScaleFromTo(sub.transform, 0f, 1f, 0.4f, 0.3f);

            const float cardW = 520f, cardH = 360f, gap = 50f;
            float startX = -(games.Count - 1) * (cardW + gap) * 0.5f;
            for (int i = 0; i < games.Count; i++)
            {
                var game = games[i];
                var card = UIKit.CreateButton(s, game.Title, game.Color, () => game.Open(this), 50);
                var rt = (RectTransform)card.transform;
                rt.At(new Vector2(startX + i * (cardW + gap), -60), new Vector2(cardW, cardH));
                Tween.MoveFrom(rt, new Vector2(0, -500), 0.6f, 0.25f + i * 0.1f);

                var titleText = card.GetComponentInChildren<Text>();
                titleText.rectTransform.Anchor(new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(cardW - 40, 90));

                var desc = UIKit.CreateLabel(card.transform, game.IsAvailable ? game.Subtitle : "Coming soon", 32,
                    new Color(1, 1, 1, 0.85f));
                desc.rectTransform.At(new Vector2(0, -50), new Vector2(cardW - 60, 120));

                card.interactable = game.IsAvailable;
            }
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
            BuildNebula(bg.rectTransform);
            BuildStars(bg.rectTransform, 160);
            var backFx = UIKit.CreateRect("BackFx", canvasGo.transform).Stretch();

            screens = UIKit.CreateRect("Screens", canvasGo.transform).Stretch();

            var frontFx = UIKit.CreateRect("FrontFx", canvasGo.transform).Stretch();
            UIParticles.CreateLayers(backFx, frontFx);
            backFx.gameObject.AddComponent<CometSpawner>();
        }

        /// <summary>Big, very soft coloured clouds that drift slowly behind the stars.</summary>
        static void BuildNebula(RectTransform parent)
        {
            var clouds = new[]
            {
                (pos: new Vector2(-620, 260), size: 1300f, color: new Color(0.45f, 0.25f, 0.85f, 0.22f)),
                (pos: new Vector2(700, -280), size: 1500f, color: new Color(0.15f, 0.45f, 0.9f, 0.2f)),
                (pos: new Vector2(250, 380), size: 900f, color: new Color(0.9f, 0.3f, 0.6f, 0.12f)),
                (pos: new Vector2(-500, -380), size: 1000f, color: new Color(0.1f, 0.7f, 0.75f, 0.12f)),
            };
            foreach (var c in clouds)
            {
                var img = UIKit.CreateImage(parent, "Nebula", FxArt.Glow, c.color);
                img.rectTransform.At(c.pos, new Vector2(c.size * 1.3f, c.size));
                var bob = img.gameObject.AddComponent<Bob>();
                bob.Amplitude = new Vector2(90f, 60f);
                bob.Speed = 0.12f;
                var breathe = img.gameObject.AddComponent<Breathe>();
                breathe.Speed = 0.25f;
                breathe.ScaleAmount = 0.08f;
                breathe.AlphaAmount = 0.4f;
            }
        }

        static void BuildStars(RectTransform parent, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float size = Random.Range(2f, 6f);
                var star = UIKit.CreateImage(parent, "Star", UIKit.Circle, Color.white);
                var rt = star.rectTransform;
                var anchor = new Vector2(Random.value, Random.value);
                rt.Anchor(anchor, Vector2.zero, new Vector2(size, size));

                var tw = star.gameObject.AddComponent<Twinkle>();
                tw.Init(star, Random.Range(0.3f, 0.9f), Random.Range(0.5f, 2f));
            }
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
