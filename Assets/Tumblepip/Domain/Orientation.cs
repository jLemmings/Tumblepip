using System;
using System.Collections.Generic;

namespace Tumblepip.Domain
{
    /// <summary>
    /// Which way up a die is. Opposite faces add up to 7, so three faces
    /// describe all six.
    /// </summary>
    public readonly struct Orientation : IEquatable<Orientation>
    {
        public Orientation(int top, int north, int east)
        {
            Top = top;
            North = north;
            East = east;
        }

        public static readonly Orientation Initial = new Orientation(1, 2, 3);

        /// <summary>All 24 orientations a real die can reach by rolling.</summary>
        public static readonly IReadOnlyList<Orientation> All = Reachable();

        public int Top { get; }
        public int North { get; }
        public int East { get; }
        public int Bottom => 7 - Top;
        public int South => 7 - North;
        public int West => 7 - East;

        public Orientation Roll(Direction d) => d switch
        {
            Direction.North => new Orientation(South, Top, East),
            Direction.South => new Orientation(North, Bottom, East),
            Direction.East => new Orientation(West, North, Top),
            _ => new Orientation(East, North, Bottom),
        };

        private static List<Orientation> Reachable()
        {
            var found = new List<Orientation> { new Orientation(1, 2, 3) };
            for (var i = 0; i < found.Count; i++)
            {
                foreach (var d in Directions.All)
                {
                    var next = found[i].Roll(d);
                    if (!found.Contains(next)) found.Add(next);
                }
            }
            return found;
        }

        public bool Equals(Orientation o) => Top == o.Top && North == o.North && East == o.East;
        public override bool Equals(object obj) => obj is Orientation o && Equals(o);
        public override int GetHashCode() => (Top * 100) + (North * 10) + East;
        public override string ToString() => $"top {Top}, north {North}, east {East}";
    }
}
