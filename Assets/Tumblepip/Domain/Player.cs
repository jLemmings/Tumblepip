using System.IO;

namespace Tumblepip.Domain
{
    public sealed class Player
    {
        public Player(int id, int x, int y)
        {
            Id = id;
            X = x;
            Y = y;
        }

        public int Id { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }

        /// <summary>Ticks until this player can act again.</summary>
        public int BusyTicks { get; internal set; }
        public int Score { get; internal set; }
        public int BestChain { get; internal set; }

        /// <summary>Steps, rolls and pushes that worked.</summary>
        public int Moves { get; internal set; }

        /// <summary>The way the player faces and last moved.</summary>
        public Direction Heading { get; internal set; } = Direction.South;

        internal void Write(BinaryWriter w)
        {
            w.Write((byte)Id);
            w.Write((byte)X);
            w.Write((byte)Y);
            w.Write((ushort)BusyTicks);
            w.Write(Score);
            w.Write((ushort)BestChain);
            w.Write(Moves);
            w.Write((byte)Heading);
        }

        internal static Player Read(BinaryReader r) =>
            new Player(r.ReadByte(), r.ReadByte(), r.ReadByte())
            {
                BusyTicks = r.ReadUInt16(),
                Score = r.ReadInt32(),
                BestChain = r.ReadUInt16(),
                Moves = r.ReadInt32(),
                Heading = (Direction)r.ReadByte(),
            };
    }
}
