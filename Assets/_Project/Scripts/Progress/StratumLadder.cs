using UnityEngine;

namespace Sandglass.Progress
{
    /// <summary>
    /// The sand strata as data: each layer has a colour, a depth band, a story line and
    /// the find table that spawns in it. Digging deeper changes the look of the sand and
    /// tells one short line of the story.
    /// </summary>
    public static class StratumLadder
    {
        public sealed class Stratum
        {
            public string Name;
            public string Look;
            public float Depth;
            public Color SandColor;
            public string Line;
            public string[] Finds;
        }

        public static readonly Stratum[] All =
        {
            new Stratum
            {
                Name = "Surface",
                Look = "pale dry sand",
                Depth = 0f,
                SandColor = new Color(0.90f, 0.82f, 0.66f),
                Line = "It is just a normal beach. Shells, a shoe, a bottle.",
                Finds = new[] { "Shell", "Sunglasses", "Green bottle", "Lost coin", "Old shoe" }
            },
            new Stratum
            {
                Name = "Old dune",
                Look = "grey wet sand",
                Depth = 0.15f,
                SandColor = new Color(0.80f, 0.76f, 0.66f),
                Line = "Under the dry sand the dune turns grey. Someone made glass here before you.",
                Finds = new[] { "Sea glass", "Marble", "Brass key", "Toy soldier", "Earring" }
            },
            new Stratum
            {
                Name = "Timbers",
                Look = "dark packed sand",
                Depth = 0.75f,
                SandColor = new Color(0.63f, 0.55f, 0.44f),
                Line = "Rope, nails, brass. There was a pier here, and the sea took it.",
                Finds = new[] { "Rope coil", "Brass fitting", "Ship nail", "Nameplate" }
            },
            new Stratum
            {
                Name = "Glassworks",
                Look = "black green sand",
                Depth = 1.6f,
                SandColor = new Color(0.48f, 0.50f, 0.42f),
                Line = "Fire cracked glass and a clay mould. The old glassworks burned right here.",
                Finds = new[] { "Glass cullet", "Clay mould", "Ledger" }
            }
        };

        public static int Count => All.Length;

        public static int IndexFor(float depth)
        {
            var index = 0;
            for (var i = 0; i < All.Length; i++)
                if (depth >= All[i].Depth) index = i;
            return index;
        }

        public static Stratum At(int index) => All[Mathf.Clamp(index, 0, All.Length - 1)];

        public static Stratum ForDepth(float depth) => At(IndexFor(depth));
    }
}
