using Tumblepip.Session;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>The colours of the paper world. Those of the screens are in Style.uss.</summary>
    public static class Palette
    {
        private static WorldLook _used;
        private static WorldLook Used => _used ??= WorldLook.Of(World.Sunset);

        /// <summary>What is built afterwards has the colours of this landscape.</summary>
        public static void Use(World world) => _used = WorldLook.Of(world);

        public static Color Background => Used.Sky;
        public static Color Sun => Used.Sun;
        public static Color SunGlow => Used.SunGlow;
        public static Color Cloud => Used.Cloud;
        public static Color Tree => Used.Tree;
        public static Color TreeShade => Used.TreeShade;
        public static Color Platform => Used.Platform;
        public static Color PlatformEdge => Used.PlatformEdge;

        /// <summary>For lines and text on the sky.</summary>
        public static Color OnSky => Used.IsDark ? Sheet : Ink;
        public static bool IsDark => Used.IsDark;
        public static readonly Color Ink = Hex(0x4B2F57);
        public static readonly Color Sheet = Hex(0xFFF4DE);
        public static readonly Color Leaf = Hex(0x3FA576);
        public static readonly Color LeafShade = Hex(0x26734F);
        public static readonly Color Cheek = Hex(0xF28D8D);
        public static readonly Color Acorn = Hex(0x9A6236);
        public static readonly Color Straw = Hex(0xEDC56B);
        public static readonly Color Gold = Hex(0xF5C02E);
        public static readonly Color DiePip = Hex(0xFFFAF0);

        /// <summary>Paper for good and bad news.</summary>
        public static readonly Color Good = Hex(0xBFE39A);
        public static readonly Color Bad = Hex(0xFFA596);

        /// <summary>Where the next die comes. Not the colour of a number, as that isn't known yet.</summary>
        public static readonly Color NextDie = Ink;

        /// <summary>The colours of paper, one for each number. Dice may have others, see <see cref="DieArt.ColourOf"/>.</summary>
        private static readonly Color[] Faces =
        {
            Hex(0xE4475B), Hex(0xF58A3C), Hex(0xF0B92E), Hex(0x3FA576), Hex(0x3F86C9), Hex(0x8D5CC0),
        };

        private static readonly Color[] Players =
        {
            Hex(0xFFF4DE), Hex(0x7FD8EA), Hex(0xFF9CCB), Hex(0xB5E27F),
        };

        /// <summary>A lighter and a darker leaf for each of <see cref="Leaves"/>.</summary>
        private static readonly (Color, Color)[] LeafColours =
        {
            (Leaf, LeafShade), (Hex(0xEE8A32), Hex(0xB9551E)), (Hex(0xF7A3C6), Hex(0xDB6A9C)),
            (Hex(0x93D8EC), Hex(0x4F9FC4)), (Hex(0xFAD04A), Hex(0xCB9620)),
        };

        public static (Color Light, Color Dark) LeavesOf(Leaves leaves) => LeafColours[(int)leaves];
        public static Color Face(int number) => Faces[number - 1];
        public static Color Player(int id) => Players[id % Players.Length];

        /// <summary>The colour of a player on paper, where Pip's own cream couldn't be seen.</summary>
        public static Color Banner(int id) => id % Players.Length == 0 ? Hex(0xFFD34F) : Player(id);
        public static Color Hill(int index) => Used.Hills[index];
        public static Color Cell(int x, int y) => Used.Cells[(x + y) % 2];

        internal static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
