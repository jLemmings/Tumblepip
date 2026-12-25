namespace Tumblepip.Domain
{
    /// <summary>A direction on the board. North is away from the camera.</summary>
    public enum Direction : byte
    {
        North,
        East,
        South,
        West,
    }

    public static class Directions
    {
        public static readonly Direction[] All =
            { Direction.North, Direction.East, Direction.South, Direction.West };

        public static int Dx(this Direction d) =>
            d == Direction.East ? 1 : d == Direction.West ? -1 : 0;

        /// <summary>Rows count downwards, so north is negative.</summary>
        public static int Dy(this Direction d) =>
            d == Direction.South ? 1 : d == Direction.North ? -1 : 0;
    }
}
