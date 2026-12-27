using Tumblepip.Session;
using UnityEngine;

namespace Tumblepip.View
{
    /// <summary>The colours of a landscape and the board in it.</summary>
    internal sealed class WorldLook
    {
        public Color Sky { get; private set; }
        public Color SunGlow { get; private set; }
        public Color Sun { get; private set; }
        public Color Cloud { get; private set; } = Hex(0xFFF4DE);

        /// <summary>From the back to the front. The last is always dark, because light text stands on it.</summary>
        public Color[] Hills { get; private set; }
        public Color Tree { get; private set; } = Hex(0x3FA576);
        public Color TreeShade { get; private set; } = Hex(0x26734F);
        public Color Platform { get; private set; } = Hex(0xFFEBC8);
        public Color PlatformEdge { get; private set; } = Hex(0xD9A878);
        public Color[] Cells { get; private set; } = { Hex(0xF0DFC4), Hex(0xDCC4A2) };

        /// <summary>Text on the sky has to be light.</summary>
        public bool IsDark { get; private set; }

        private static readonly WorldLook[] All =
        {
            new WorldLook
            {
                Sky = Hex(0xFFD39B), SunGlow = Hex(0xFFB26B), Sun = Hex(0xFF8F5E),
                Hills = new[] { Hex(0xF49A6C), Hex(0xDC6B67), Hex(0x9B4A6D), Hex(0x4B2F57) },
            },
            new WorldLook
            {
                Sky = Hex(0xBFE6F2), SunGlow = Hex(0xFFF0B8), Sun = Hex(0xFFD54A), Cloud = Hex(0xFFFFFF),
                Hills = new[] { Hex(0xB5DB7C), Hex(0x86C266), Hex(0x4C9A5A), Hex(0x1F4A3C) },
                Tree = Hex(0x2F8A5B), TreeShade = Hex(0x1D6242),
            },
            new WorldLook
            {
                Sky = Hex(0xD5E3F3), SunGlow = Hex(0xFFF1D6), Sun = Hex(0xFFD9A0), Cloud = Hex(0xFFFFFF),
                Hills = new[] { Hex(0xF6FAFF), Hex(0xC9DCF0), Hex(0x8FB0D3), Hex(0x2C4468) },
                Tree = Hex(0x5E9C94), TreeShade = Hex(0x3B7272),
                Platform = Hex(0xF4F8FD), PlatformEdge = Hex(0x9DB8D6), Cells = new[] { Hex(0xE2ECF6), Hex(0xC4D6E8) },
            },
            new WorldLook
            {
                Sky = Hex(0xB8ECE6), SunGlow = Hex(0xFFE6A6), Sun = Hex(0xFFB84D), Cloud = Hex(0xFFFFFF),
                Hills = new[] { Hex(0xF6DDA0), Hex(0x54C4C6), Hex(0x2794AE), Hex(0x14466B) },
                PlatformEdge = Hex(0xCFA064), Cells = new[] { Hex(0xF7E6BE), Hex(0xE6CB94) },
            },
            new WorldLook
            {
                Sky = Hex(0x2B2F63), SunGlow = Hex(0x474C8C), Sun = Hex(0xFFF1C4), Cloud = Hex(0x6A6FAE),
                Hills = new[] { Hex(0x4B4A8F), Hex(0x3B3A78), Hex(0x2A2A5E), Hex(0x171638) },
                Tree = Hex(0x3C7D86), TreeShade = Hex(0x275660),
                Platform = Hex(0xDCD8F2), PlatformEdge = Hex(0x7F78B5), Cells = new[] { Hex(0xC9C4E6), Hex(0xAAA4D2) }, IsDark = true,
            },
        };

        public static WorldLook Of(World world) => All[(int)world];

        private static Color Hex(int rgb) => Palette.Hex(rgb);
    }

    /// <summary>The colours and the pattern of dice. Every number keeps a colour of its own.</summary>
    internal sealed class DiceLook
    {
        private delegate Color Pattern(Color paper, Vector2 at, int number);

        private Color[] _faces;
        private Color? _dots;
        private Color[] _dotColours;
        private Color _edge = Color.white;
        private float _edgeShare = 0.45f;
        private Pattern _pattern = (paper, at, number) => paper;

        private static readonly DiceLook[] All =
        {
            new DiceLook { _faces = Colours(0xE4475B, 0xF58A3C, 0xF0B92E, 0x3FA576, 0x3F86C9, 0x8D5CC0) },
            new DiceLook
            {
                _faces = Colours(0xF7A3A8, 0xFBC48F, 0xF8E58C, 0xA5DDB4, 0xA3CDF0, 0xCDB3EA),
                _dots = Palette.Ink, _edgeShare = 0.6f,
            },
            new DiceLook
            {
                _faces = Colours(0xE4475B, 0xF58A3C, 0xE3A81F, 0x3FA576, 0x3F86C9, 0x8D5CC0),
                _pattern = (paper, at, number) => Mathf.Repeat((at.x + at.y) * 5, 1) < 0.5f ? paper : Color.Lerp(paper, Color.white, 0.27f),
            },
            new DiceLook
            {
                _faces = Colours(0xD63B57, 0xE8762B, 0xDB9E14, 0x2F9368, 0x2F74B8, 0x7B4BB0),
                _pattern = Sprinkle,
            },
            new DiceLook
            {
                _faces = Colours(0x3A2440, 0x3D2A33, 0x383348, 0x1F3A42, 0x1E3054, 0x30245A),
                _dotColours = Colours(0xFF6E83, 0xFFA45C, 0xFFDF5E, 0x5FE3A1, 0x69BDFF, 0xC79BFF), _edgeShare = 0.9f,
            },
            new DiceLook
            {
                _faces = Colours(0x9E1B3C, 0xB5541C, 0x8A7A1E, 0x1B6B4C, 0x1D4C94, 0x5A2C8C),
                _dots = Palette.Hex(0xFFD766), _edge = Palette.Hex(0xF5C02E), _edgeShare = 0.95f,
                _pattern = (paper, at, number) => Mathf.Abs(Mathf.Repeat((at.x + at.y) * 4, 1) - 0.5f) < 0.04f
                    || Mathf.Abs(Mathf.Repeat((at.x - at.y) * 4, 1) - 0.5f) < 0.04f ? Color.Lerp(paper, Color.white, 0.16f) : paper,
            },
        };

        /// <summary>What the numbers are known by, also where there is no die.</summary>
        public Color ColourOf(int number) => (_dotColours ?? _faces)[number - 1];

        public static DiceLook Of(DiceSkin skin) => All[(int)skin];

        /// <param name="at">From 0 to 1 on the side.</param>
        /// <param name="dot">How much of a dot is here, from 0 to 1.</param>
        /// <param name="grain">Random, for the paper.</param>
        public Color At(int number, Vector2 at, float dot, float grain)
        {
            var paper = _pattern(_faces[number - 1], at, number);
            // The edge where the paper is folded.
            var edge = Mathf.Min(Mathf.Min(at.x, 1 - at.x), Mathf.Min(at.y, 1 - at.y));
            paper = edge < 0.035f
                ? Color.Lerp(paper, _dotColours == null ? _edge : _dotColours[number - 1], _edgeShare)
                : Color.Lerp(paper, Color.white, grain * 0.05f);
            return Color.Lerp(paper, _dotColours == null ? _dots ?? Palette.DiePip : _dotColours[number - 1], dot);
        }

        /// <summary>One snippet of paper in each square of a grid.</summary>
        private static Color Sprinkle(Color paper, Vector2 at, int number)
        {
            const int grid = 7;
            int column = Mathf.FloorToInt(at.x * grid), row = Mathf.FloorToInt(at.y * grid);
            var hash = unchecked((uint)((column * 73856093) ^ (row * 19349663) ^ (number * 83492791)));
            hash = unchecked((hash ^ (hash >> 13)) * 1274126177);
            float Part(int shift) => ((hash >> shift) & 255) / 255f;
            var middle = new Vector2((column + 0.3f + (0.4f * Part(0))) / grid, (row + 0.3f + (0.4f * Part(8))) / grid);
            var turned = (Vector2)(Quaternion.Euler(0, 0, Part(16) * 180) * (at - middle));
            if (Mathf.Abs(turned.x) > 0.034f || Mathf.Abs(turned.y) > 0.013f) return paper;
            return Color.Lerp(All[0]._faces[(hash >> 24) % 6], Color.white, 0.45f);
        }

        private static Color[] Colours(params int[] colours) => System.Array.ConvertAll(colours, Palette.Hex);
    }
}
