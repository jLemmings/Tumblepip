using UnityEngine;

namespace Tumblepip.View
{
    public static class Palette
    {
        public static readonly Color Background = Hex(0x12131A);
        public static readonly Color Platform = Hex(0x20222E);
        public static readonly Color Cell = Hex(0x2C2F3E);
        public static readonly Color DiePip = Hex(0xFFF8EA);

        /// <summary>Each number has its own colour, so matches are quick to spot.</summary>
        private static readonly Color[] Faces =
        {
            Hex(0xD9485F), Hex(0xE58A2F), Hex(0xC7A51F), Hex(0x3E9E62), Hex(0x3579C6), Hex(0x7E57C2),
        };

        private static readonly Color[] Players =
        {
            Hex(0xFFE9B8), Hex(0x7FE3F2), Hex(0xFF9CCB), Hex(0xB8F28A),
        };

        public static Color Face(int number) => Faces[number - 1];
        public static Color Player(int id) => Players[id % Players.Length];

        private static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
