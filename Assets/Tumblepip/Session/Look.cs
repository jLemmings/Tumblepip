using System;

namespace Tumblepip.Session
{
    public enum Hat : byte
    {
        None,
        Acorn,
        Party,
        Straw,
        TopHat,
        Crown,
    }

    public enum Leaves : byte
    {
        Green,
        Autumn,
        Blossom,
        Frost,
        Gold,
    }

    /// <summary>What a player's Pip wears.</summary>
    public readonly struct Look : IEquatable<Look>
    {
        public Look(Hat hat, Leaves leaves)
        {
            Hat = hat;
            Leaves = leaves;
        }

        public Hat Hat { get; }
        public Leaves Leaves { get; }

        public byte ToByte() => (byte)((int)Hat | ((int)Leaves << 4));

        /// <summary>From anywhere: what doesn't exist becomes the plain look.</summary>
        public static Look FromByte(byte value)
        {
            var hat = (Hat)(value & 15);
            var leaves = (Leaves)(value >> 4);
            return new Look(hat <= Hat.Crown ? hat : Hat.None, leaves <= Leaves.Gold ? leaves : Leaves.Green);
        }

        public bool Equals(Look other) => Hat == other.Hat && Leaves == other.Leaves;
        public override bool Equals(object obj) => obj is Look other && Equals(other);
        public override int GetHashCode() => ToByte();
    }
}
