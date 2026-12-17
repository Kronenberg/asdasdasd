using UnityEngine;

namespace Axiom.Core
{
    /// <summary>
    /// Base class for every mini-game shown on the home screen.
    /// To add a new mini-game: subclass this and register it in GameHub.RegisterGames().
    /// </summary>
    public abstract class MiniGame
    {
        public abstract string Title { get; }
        public abstract string Subtitle { get; }
        public abstract Color Color { get; }
        public virtual bool IsAvailable => true;

        /// <summary>Build the mini-game's first screen with hub.NewScreen(). Return to home with hub.ShowHome().</summary>
        public abstract void Open(GameHub hub);
    }

    /// <summary>Placeholder card for mini-games that are not built yet.</summary>
    public sealed class ComingSoonGame : MiniGame
    {
        readonly string title, subtitle;
        readonly Color color;

        public ComingSoonGame(string title, string subtitle, Color color)
        {
            this.title = title;
            this.subtitle = subtitle;
            this.color = color;
        }

        public override string Title => title;
        public override string Subtitle => subtitle;
        public override Color Color => color;
        public override bool IsAvailable => false;
        public override void Open(GameHub hub) { }
    }
}
