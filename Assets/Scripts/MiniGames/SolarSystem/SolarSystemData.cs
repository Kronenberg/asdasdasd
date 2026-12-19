using System;
using Axiom.Core;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.MiniGames.SolarSystem
{
    public enum PlanetStyle { Rocky, Earth, Banded, Ringed, Plain }

    public sealed class PlanetInfo
    {
        public readonly string Id;          // English name: used in code and for the art file Planets/<Id>.png
        public readonly string Name;        // shown to the player, in the current language
        public readonly int Order;          // 1 = closest to the Sun
        public readonly float Size;         // relative display size 0..1 (not to scale!)
        public readonly Color Base;
        public readonly Color Detail;
        public readonly PlanetStyle Style;
        public readonly string Fact;        // shown when the planet is placed / found
        public readonly string Hint;        // shown after a wrong guess in "Find the Planet"

        public PlanetInfo(string id, string name, int order, float size, Color baseColor, Color detail, PlanetStyle style,
            string fact, string hint)
        {
            Id = id;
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

    /// <summary>
    /// All learning content for the Solar System mini-game, read from Resources/Data/solar_system.json
    /// (every text in English and Hebrew side by side). Edit the texts there, not here.
    /// The objects are rebuilt when the language changes.
    /// </summary>
    [AutoStaticsCleanup] // loaded data is dropped on every Play
    public static partial class SolarSystemData
    {
        [Serializable]
        public class PlanetJson
        {
            public string id, baseColor, detailColor, style;
            public int order;
            public float size;
            public LocText name, fact, hint;
        }

        [Serializable]
        public class ItemJson
        {
            public string id, pattern, shape, colorA, colorB;
            public bool needed;
            public LocText name, fact;
        }

        [Serializable]
        public class DestinationJson
        {
            public string planet;
            public bool canLand;
            public LocText distance, arrival;
        }

        [Serializable]
        public class FileJson
        {
            public PlanetJson[] planets;
            public ItemJson[] gear;
            public ItemJson asteroid;
            public DestinationJson[] destinations;
        }

        static FileJson file;
        static PlanetInfo[] planets;
        static Lang builtFor;

        /// <summary>The raw data file (also used by Space Mission).</summary>
        public static FileJson File
        {
            get
            {
                if (file == null)
                {
                    var asset = Resources.Load<TextAsset>("Data/solar_system");
                    file = asset != null ? JsonUtility.FromJson<FileJson>(asset.text) : new FileJson();
                    if (asset == null) Debug.LogError("Resources/Data/solar_system.json not found");
                }
                return file;
            }
        }

        public static PlanetInfo[] Planets
        {
            get
            {
                Build();
                return planets;
            }
        }

        public static PlanetInfo ByName(string id)
        {
            foreach (var p in Planets)
                if (p.Id == id) return p;
            return null;
        }

        static void Build()
        {
            if (planets != null && builtFor == Loc.Current) return;
            builtFor = Loc.Current;
            var f = File;

            var ps = f.planets ?? new PlanetJson[0];
            planets = new PlanetInfo[ps.Length];
            for (int i = 0; i < ps.Length; i++)
            {
                var p = ps[i];
                Enum.TryParse(p.style, out PlanetStyle style);
                planets[i] = new PlanetInfo(p.id, p.name?.Get() ?? p.id, p.order, p.size, Loc.Hex(p.baseColor),
                    Loc.Hex(p.detailColor), style, p.fact?.Get() ?? "", p.hint?.Get() ?? "");
            }
        }
    }
}
