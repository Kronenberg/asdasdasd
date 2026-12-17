using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.MiniGames.SolarSystem
{
    public enum PlanetStyle { Rocky, Earth, Banded, Ringed, Plain }

    public sealed class PlanetInfo
    {
        public readonly string Name;
        public readonly int Order;          // 1 = closest to the Sun
        public readonly float Size;         // relative display size 0..1 (not to scale!)
        public readonly Color Base;
        public readonly Color Detail;
        public readonly PlanetStyle Style;
        public readonly string Fact;        // shown when the planet is placed / found
        public readonly string Hint;        // shown after a wrong guess in "Find the Planet"

        public PlanetInfo(string name, int order, float size, Color baseColor, Color detail, PlanetStyle style,
            string fact, string hint)
        {
            Name = name;
            Order = order;
            Size = size;
            Base = baseColor;
            Detail = detail;
            Style = style;
            Fact = fact;
            Hint = hint;
        }
    }

    public sealed class QuizQuestion
    {
        public readonly string Text;
        public readonly string Answer;      // planet name
        public readonly string Explanation;

        public QuizQuestion(string text, string answer, string explanation)
        {
            Text = text;
            Answer = answer;
            Explanation = explanation;
        }
    }

    /// <summary>All learning content for the Solar System mini-game. Edit texts here.</summary>
    [NoAutoStaticsCleanup] // read-only content, never changes at runtime
    public static class SolarSystemData
    {
        public static readonly PlanetInfo[] Planets =
        {
            new PlanetInfo("Mercury", 1, 0.38f, new Color(0.62f, 0.60f, 0.58f), new Color(0.40f, 0.38f, 0.36f), PlanetStyle.Rocky,
                "It's the smallest planet and the closest to the Sun.",
                "It's the smallest planet, right next to the Sun."),
            new PlanetInfo("Venus", 2, 0.58f, new Color(0.95f, 0.82f, 0.52f), new Color(0.85f, 0.65f, 0.35f), PlanetStyle.Rocky,
                "It's the hottest planet, covered in thick clouds.",
                "It's the hottest planet, second from the Sun."),
            new PlanetInfo("Earth", 3, 0.60f, new Color(0.15f, 0.42f, 0.88f), new Color(0.25f, 0.66f, 0.30f), PlanetStyle.Earth,
                "Our home! It's the only planet we know has life.",
                "It's our home, the blue and green planet."),
            new PlanetInfo("Mars", 4, 0.46f, new Color(0.82f, 0.38f, 0.20f), new Color(0.56f, 0.22f, 0.12f), PlanetStyle.Rocky,
                "The Red Planet is covered in rusty red dust.",
                "It's called the Red Planet."),
            new PlanetInfo("Jupiter", 5, 1.00f, new Color(0.87f, 0.72f, 0.54f), new Color(0.66f, 0.46f, 0.30f), PlanetStyle.Banded,
                "It's the biggest planet, with a giant storm called the Great Red Spot.",
                "It's the biggest planet of all."),
            new PlanetInfo("Saturn", 6, 0.86f, new Color(0.94f, 0.84f, 0.60f), new Color(0.78f, 0.66f, 0.42f), PlanetStyle.Ringed,
                "It's famous for its beautiful rings made of ice and rock.",
                "It has big, beautiful rings."),
            new PlanetInfo("Uranus", 7, 0.72f, new Color(0.62f, 0.88f, 0.90f), new Color(0.46f, 0.76f, 0.82f), PlanetStyle.Plain,
                "It's an icy giant that spins on its side.",
                "It's a pale blue ice giant, 7th from the Sun."),
            new PlanetInfo("Neptune", 8, 0.70f, new Color(0.26f, 0.44f, 0.92f), new Color(0.16f, 0.28f, 0.70f), PlanetStyle.Plain,
                "It's the farthest planet, with super-fast winds.",
                "It's the farthest planet from the Sun."),
        };

        public static readonly QuizQuestion[] Questions =
        {
            new QuizQuestion("Which planet is closest to the Sun?", "Mercury",
                "Mercury is the closest planet to the Sun. A year there lasts only 88 days!"),
            new QuizQuestion("Which planet is the smallest?", "Mercury",
                "Mercury is the smallest planet. It is only a little bigger than our Moon."),
            new QuizQuestion("Which planet is the hottest?", "Venus",
                "Venus is the hottest planet. Its thick clouds trap heat like a blanket."),
            new QuizQuestion("On which planet does the Sun rise in the west?", "Venus",
                "Venus spins backwards, so the Sun rises in the west and sets in the east!"),
            new QuizQuestion("Which planet do we live on?", "Earth",
                "We live on Earth, the third planet from the Sun."),
            new QuizQuestion("Which is the only planet we know has life?", "Earth",
                "Earth has air, liquid water and life. It's our home!"),
            new QuizQuestion("Which planet is called the Red Planet?", "Mars",
                "Mars looks red because it is covered in rusty dust."),
            new QuizQuestion("Which planet has the tallest volcano?", "Mars",
                "Olympus Mons on Mars is about 2.5 times taller than Mount Everest!"),
            new QuizQuestion("Which planet is the biggest?", "Jupiter",
                "Jupiter is so big that more than 1,000 Earths could fit inside it!"),
            new QuizQuestion("Which planet has a giant storm called the Great Red Spot?", "Jupiter",
                "The Great Red Spot on Jupiter is a storm bigger than the whole Earth!"),
            new QuizQuestion("Which planet has big, beautiful rings?", "Saturn",
                "Saturn's rings are made of countless chunks of ice and rock."),
            new QuizQuestion("Which planet spins on its side?", "Uranus",
                "Uranus is tipped over, so it rolls around the Sun on its side."),
            new QuizQuestion("Which planet is farthest from the Sun?", "Neptune",
                "Neptune is the farthest planet. It takes 165 years to go around the Sun!"),
            new QuizQuestion("Which planet has the strongest winds?", "Neptune",
                "Winds on Neptune can blow faster than 2,000 km per hour!"),
        };

        public static PlanetInfo ByName(string name)
        {
            foreach (var p in Planets)
                if (p.Name == name) return p;
            return null;
        }
    }
}
