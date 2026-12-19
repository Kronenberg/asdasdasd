using System;
using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Base class for every mini-game shown on the home screen.
    /// To add a new mini-game: subclass this and register it in GameHub.RegisterGames().
    /// </summary>
    public abstract class MiniGame
    {
        /// <summary>Id used by the world map (Resources/Data/world_map.json, field "game").</summary>
        public virtual string Id => GetType().Name;

        public abstract string Title { get; }
        public abstract string Subtitle { get; }
        public abstract Color Color { get; }
        public virtual bool IsAvailable => true;

        /// <summary>Fill of the home-screen card.</summary>
        public virtual Color CardColor => Color;

        /// <summary>Draws the picture in the middle of the home-screen card (about 380x280).</summary>
        public virtual void DrawCardArt(RectTransform area) { }

        /// <summary>Build the mini-game's first screen with hub.NewScreen(). Return to home with hub.ShowHome().</summary>
        public abstract void Open(GameHub hub);
    }

    /// <summary>Placeholder card for mini-games that are not built yet.</summary>
    public sealed class ComingSoonGame : MiniGame
    {
        readonly string title, subtitle;
        readonly Color color;
        readonly Action<RectTransform> art;

        public ComingSoonGame(string title, string subtitle, Color color, Action<RectTransform> art = null)
        {
            this.title = title;
            this.subtitle = subtitle;
            this.color = color;
            this.art = art;
        }

        // title and subtitle are keys in Resources/Localization/strings.json
        public override string Title => Loc.T(title);
        public override string Subtitle => Loc.T(subtitle);
        public override Color Color => color;
        public override bool IsAvailable => false;
        public override void DrawCardArt(RectTransform area) => art?.Invoke(area);
        public override void Open(GameHub hub) { }
    }
}
