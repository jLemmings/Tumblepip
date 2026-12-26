using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>The colours of the paper world. Those of the screens are in Style.uss.</summary>
    public static class Palette
    {
        public static readonly Color Background = Hex(0xFFD39B);
        public static readonly Color Sun = Hex(0xFF8F5E);
        public static readonly Color SunGlow = Hex(0xFFB26B);
        public static readonly Color Ink = Hex(0x4B2F57);
        public static readonly Color Sheet = Hex(0xFFF4DE);
        public static readonly Color Leaf = Hex(0x3FA576);
        public static readonly Color LeafShade = Hex(0x26734F);
        public static readonly Color Cheek = Hex(0xF28D8D);
        public static readonly Color Platform = Hex(0xFFEBC8);
        public static readonly Color PlatformEdge = Hex(0xD9A878);
        public static readonly Color DiePip = Hex(0xFFFAF0);

        /// <summary>Paper for good and bad news.</summary>
        public static readonly Color Good = Hex(0xBFE39A);
        public static readonly Color Bad = Hex(0xFFA596);

        /// <summary>Where the next die comes. Not the colour of a number, as that isn't known yet.</summary>
        public static readonly Color NextDie = Ink;

        private static readonly Color[] Hills = { Hex(0xF49A6C), Hex(0xDC6B67), Hex(0x9B4A6D), Hex(0x4B2F57) };
        private static readonly Color[] Cells = { Hex(0xF0DFC4), Hex(0xDCC4A2) };

        /// <summary>Each number has its own colour, so matches are quick to spot.</summary>
        private static readonly Color[] Faces =
        {
            Hex(0xE4475B), Hex(0xF58A3C), Hex(0xF0B92E), Hex(0x3FA576), Hex(0x3F86C9), Hex(0x8D5CC0),
        };

        private static readonly Color[] Players =
        {
            Hex(0xFFF4DE), Hex(0x7FD8EA), Hex(0xFF9CCB), Hex(0xB5E27F),
        };

        public static Color Face(int number) => Faces[number - 1];
        public static Color Player(int id) => Players[id % Players.Length];

        /// <summary>The colour of a player on paper, where Pip's own cream couldn't be seen.</summary>
        public static Color Banner(int id) => id % Players.Length == 0 ? Hex(0xFFD34F) : Player(id);
        public static Color Hill(int index) => Hills[index];
        public static Color Cell(int x, int y) => Cells[(x + y) % 2];

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
