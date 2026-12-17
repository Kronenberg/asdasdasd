using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Axiom.MiniGames.EarthResources
{
    /// <summary>How the placeholder icon is drawn (until real art is added).</summary>
    public enum Pattern { Speckle, Grain, Gloss, Crystals, Waves, Fluffy, Bricks, Lines, Pores, Brushed, Sun }

    public enum IconShape { Blob, Tile, Circle }

    /// <summary>One thing the child can look at: a material, an object, a rock or a step of a process.</summary>
    public sealed class Item
    {
        public string Id;          // also the art file name: Assets/Resources/Items/<Id>.png
        public string Name;
        public Pattern Pattern;
        public IconShape Shape;
        public Color A, B;         // main and detail colour of the placeholder icon
        public string Fact;        // explanation shown after an answer
        public bool Natural;       // Natural or Made?
        public bool Conducts;      // Light the Bulb
        public string Riddle;      // Rock Detective
    }

    /// <summary>Learning content for "Earth's Treasures" (grade 5 unit: Natural resources from the Earth).</summary>
    [NoAutoStaticsCleanup] // read-only content, never changes at runtime
    public static class EarthData
    {
        static Color C(float r, float g, float b) => new Color(r, g, b);

        // ---------- Chapter 1: natural resources and products ----------

        public static readonly Item[] NaturalOrMade =
        {
            new Item { Id = "wood", Name = "Wood", Natural = true, Pattern = Pattern.Grain, Shape = IconShape.Blob,
                A = C(0.62f, 0.42f, 0.24f), B = C(0.45f, 0.28f, 0.14f),
                Fact = "Wood comes from trees. New trees can grow, so wood is a renewable resource." },
            new Item { Id = "stone", Name = "Stone", Natural = true, Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.62f, 0.62f, 0.6f), B = C(0.4f, 0.4f, 0.4f),
                Fact = "Stones and rocks come straight from the ground. We build houses and roads with them." },
            new Item { Id = "sand", Name = "Sand", Natural = true, Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.93f, 0.82f, 0.56f), B = C(0.8f, 0.66f, 0.4f),
                Fact = "Sand is made of tiny bits of rock. We use it to make glass and concrete." },
            new Item { Id = "seawater", Name = "Sea water", Natural = true, Pattern = Pattern.Waves, Shape = IconShape.Blob,
                A = C(0.2f, 0.55f, 0.9f), B = C(0.55f, 0.82f, 1f),
                Fact = "Water is a natural resource we need to live. Sea water also gives us salt." },
            new Item { Id = "oil", Name = "Crude oil", Natural = true, Pattern = Pattern.Gloss, Shape = IconShape.Blob,
                A = C(0.18f, 0.16f, 0.15f), B = C(0.05f, 0.05f, 0.05f),
                Fact = "Crude oil is pumped from deep underground. It took millions of years to form, so it can run out." },
            new Item { Id = "ironore", Name = "Iron ore", Natural = true, Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.55f, 0.3f, 0.22f), B = C(0.75f, 0.75f, 0.78f),
                Fact = "Iron ore is a rock with iron inside. We melt it in a hot furnace to get the metal." },
            new Item { Id = "salt", Name = "Salt", Natural = true, Pattern = Pattern.Crystals, Shape = IconShape.Blob,
                A = C(0.96f, 0.96f, 0.98f), B = C(0.78f, 0.82f, 0.88f),
                Fact = "Salt comes from the sea and from the ground. We get it by letting sea water dry in the sun." },
            new Item { Id = "cotton", Name = "Cotton", Natural = true, Pattern = Pattern.Fluffy, Shape = IconShape.Blob,
                A = C(0.98f, 0.98f, 0.96f), B = C(0.82f, 0.82f, 0.8f),
                Fact = "Cotton grows on a plant. It's a living natural resource that we use to make clothes." },
            new Item { Id = "clay", Name = "Clay", Natural = true, Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.72f, 0.42f, 0.3f), B = C(0.6f, 0.34f, 0.24f),
                Fact = "Clay is a soft, sticky soil. When it's baked it becomes hard, like bricks and pots." },

            new Item { Id = "glass", Name = "Glass jar", Natural = false, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(0.72f, 0.88f, 0.95f), B = C(0.5f, 0.72f, 0.85f),
                Fact = "Glass is made by people: sand is melted at a very high temperature." },
            new Item { Id = "plastic", Name = "Plastic bottle", Natural = false, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(0.35f, 0.75f, 0.95f), B = C(0.15f, 0.45f, 0.8f),
                Fact = "Plastic is made in factories from crude oil." },
            new Item { Id = "paper", Name = "Paper", Natural = false, Pattern = Pattern.Lines, Shape = IconShape.Tile,
                A = C(0.97f, 0.97f, 0.95f), B = C(0.55f, 0.7f, 0.9f),
                Fact = "Paper is made by people from the wood of trees." },
            new Item { Id = "brick", Name = "Brick", Natural = false, Pattern = Pattern.Bricks, Shape = IconShape.Tile,
                A = C(0.75f, 0.32f, 0.22f), B = C(0.85f, 0.8f, 0.72f),
                Fact = "Bricks are made by shaping clay and baking it in a hot oven." },
            new Item { Id = "nail", Name = "Steel nail", Natural = false, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.82f, 0.84f, 0.88f), B = C(0.5f, 0.52f, 0.56f),
                Fact = "Steel is made by people from iron that comes from iron ore." },
            new Item { Id = "tshirt", Name = "T-shirt", Natural = false, Pattern = Pattern.Fluffy, Shape = IconShape.Tile,
                A = C(0.95f, 0.45f, 0.4f), B = C(0.8f, 0.3f, 0.28f),
                Fact = "A T-shirt is sewn by people, often from cotton that grew on a plant." },
            new Item { Id = "coin", Name = "Coin", Natural = false, Pattern = Pattern.Brushed, Shape = IconShape.Circle,
                A = C(0.95f, 0.78f, 0.35f), B = C(0.7f, 0.52f, 0.2f),
                Fact = "Coins are made in a factory from metals that come from rocks in the ground." },
            new Item { Id = "concrete", Name = "Concrete", Natural = false, Pattern = Pattern.Speckle, Shape = IconShape.Tile,
                A = C(0.7f, 0.7f, 0.68f), B = C(0.55f, 0.55f, 0.53f),
                Fact = "Concrete is made by people by mixing cement, sand, small stones and water." },
        };

        // ---------- Chapter 2: rocks of Israel ----------

        public static readonly Item[] Rocks =
        {
            new Item { Id = "basalt", Name = "Basalt", Pattern = Pattern.Pores, Shape = IconShape.Blob,
                A = C(0.22f, 0.22f, 0.24f), B = C(0.08f, 0.08f, 0.09f),
                Riddle = "I'm dark and very hard, sometimes with tiny holes.\nI formed when hot lava from a volcano cooled down.",
                Fact = "Basalt is a dark rock from volcanoes. There is a lot of it in the Golan Heights." },
            new Item { Id = "limestone", Name = "Limestone", Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.9f, 0.85f, 0.72f), B = C(0.78f, 0.72f, 0.58f),
                Riddle = "I'm a light-colored building stone used for many houses in Jerusalem.\nDrop vinegar on me and I fizz!",
                Fact = "Limestone is light and strong. It fizzes in vinegar. Jerusalem stone is a kind of limestone." },
            new Item { Id = "chalk", Name = "Chalk", Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.98f, 0.98f, 0.96f), B = C(0.88f, 0.88f, 0.86f),
                Riddle = "I'm white and very soft.\nYou can scratch me with your fingernail and draw with me.",
                Fact = "Chalk is a soft white rock. It is so soft that it leaves marks when you rub it." },
            new Item { Id = "granite", Name = "Granite", Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.85f, 0.62f, 0.58f), B = C(0.15f, 0.15f, 0.15f),
                Riddle = "I'm speckled with pink, white and black crystals.\nI'm very hard and look shiny when polished.",
                Fact = "Granite is a hard rock full of crystals. In Israel it is found near Eilat." },
            new Item { Id = "flint", Name = "Flint", Pattern = Pattern.Gloss, Shape = IconShape.Blob,
                A = C(0.45f, 0.35f, 0.28f), B = C(0.25f, 0.18f, 0.14f),
                Riddle = "I'm extremely hard and I break into sharp edges.\nAncient people made knives and arrowheads from me.",
                Fact = "Flint breaks with sharp edges, so early humans used it to make tools." },
            new Item { Id = "kurkar", Name = "Kurkar", Pattern = Pattern.Pores, Shape = IconShape.Blob,
                A = C(0.88f, 0.74f, 0.5f), B = C(0.72f, 0.58f, 0.36f),
                Riddle = "I'm made of sand grains stuck together and I crumble easily.\nYou can find me along Israel's coast.",
                Fact = "Kurkar is a sandstone made of sand grains glued together. It forms the cliffs on Israel's coast." },
        };

        // ---------- Chapter 3: metals conduct electricity ----------

        public static readonly Item[] CircuitItems =
        {
            new Item { Id = "nail", Name = "Iron nail", Conducts = true, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.78f, 0.8f, 0.84f), B = C(0.45f, 0.47f, 0.5f),
                Fact = "Iron is a metal. Metals let electricity flow through them." },
            new Item { Id = "foil", Name = "Aluminum foil", Conducts = true, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.9f, 0.92f, 0.95f), B = C(0.65f, 0.68f, 0.72f),
                Fact = "Aluminum is a light, shiny metal, and like all metals it conducts electricity." },
            new Item { Id = "copper", Name = "Copper wire", Conducts = true, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.9f, 0.55f, 0.3f), B = C(0.65f, 0.35f, 0.18f),
                Fact = "Copper conducts electricity very well. That's why electric wires are made of copper!" },
            new Item { Id = "spoon", Name = "Steel spoon", Conducts = true, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.85f, 0.87f, 0.9f), B = C(0.55f, 0.57f, 0.6f),
                Fact = "Steel is made from iron, so a steel spoon conducts electricity." },
            new Item { Id = "paperclip", Name = "Paper clip", Conducts = true, Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.75f, 0.8f, 0.85f), B = C(0.5f, 0.55f, 0.6f),
                Fact = "A paper clip is made of steel wire, a metal, so the bulb lights up." },
            new Item { Id = "coin", Name = "Coin", Conducts = true, Pattern = Pattern.Brushed, Shape = IconShape.Circle,
                A = C(0.95f, 0.78f, 0.35f), B = C(0.7f, 0.52f, 0.2f),
                Fact = "Coins are made of metal, so electricity can pass through them." },
            new Item { Id = "plasticspoon", Name = "Plastic spoon", Conducts = false, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(1f, 0.55f, 0.3f), B = C(0.85f, 0.35f, 0.15f),
                Fact = "Plastic does not let electricity through. That's why wires are covered in plastic, to keep us safe!" },
            new Item { Id = "stick", Name = "Wooden stick", Conducts = false, Pattern = Pattern.Grain, Shape = IconShape.Tile,
                A = C(0.75f, 0.55f, 0.32f), B = C(0.55f, 0.38f, 0.2f),
                Fact = "Dry wood does not conduct electricity, so the bulb stays dark." },
            new Item { Id = "marble", Name = "Glass marble", Conducts = false, Pattern = Pattern.Gloss, Shape = IconShape.Circle,
                A = C(0.55f, 0.85f, 0.75f), B = C(0.25f, 0.6f, 0.55f),
                Fact = "Glass is an insulator: electricity cannot flow through it." },
            new Item { Id = "eraser", Name = "Rubber eraser", Conducts = false, Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(1f, 0.6f, 0.7f), B = C(0.85f, 0.4f, 0.5f),
                Fact = "Rubber blocks electricity. Electricians wear rubber gloves for safety." },
            new Item { Id = "stone", Name = "Stone", Conducts = false, Pattern = Pattern.Speckle, Shape = IconShape.Blob,
                A = C(0.62f, 0.62f, 0.6f), B = C(0.4f, 0.4f, 0.4f),
                Fact = "A stone is not a metal. It doesn't let electricity flow." },
        };

        // ---------- Chapter 4: salt ----------

        /// <summary>How table salt is made from sea water, in the right order.</summary>
        public static readonly Item[] SaltSteps =
        {
            new Item { Id = "step_pump", Name = "Sea water is pumped into big, shallow pools.", Pattern = Pattern.Waves, Shape = IconShape.Tile,
                A = C(0.2f, 0.55f, 0.9f), B = C(0.55f, 0.82f, 1f) },
            new Item { Id = "step_sun", Name = "The hot sun heats the water and it evaporates.", Pattern = Pattern.Sun, Shape = IconShape.Circle,
                A = C(1f, 0.85f, 0.3f), B = C(1f, 0.55f, 0.1f) },
            new Item { Id = "step_crystals", Name = "Salt crystals are left at the bottom of the pools.", Pattern = Pattern.Crystals, Shape = IconShape.Tile,
                A = C(0.96f, 0.96f, 0.98f), B = C(0.78f, 0.82f, 0.88f) },
            new Item { Id = "step_collect", Name = "Machines collect the salt and wash it.", Pattern = Pattern.Brushed, Shape = IconShape.Tile,
                A = C(0.95f, 0.75f, 0.2f), B = C(0.6f, 0.45f, 0.1f) },
            new Item { Id = "step_pack", Name = "The salt is dried, packed and sent to stores.", Pattern = Pattern.Gloss, Shape = IconShape.Tile,
                A = C(0.3f, 0.6f, 0.95f), B = C(0.15f, 0.35f, 0.75f) },
        };
    }
}
