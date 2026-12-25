using System.IO;

namespace Tumblepip.Domain
{
    public enum DiePhase : byte
    {
        Rising,
        Solid,
        Moving,
        Sinking,
    }

    public sealed class Die
    {
        public Die(int id, int x, int y, Orientation orientation,
            DiePhase phase = DiePhase.Solid, int ticksLeft = 0, int chain = 0)
        {
            Id = id;
            X = x;
            Y = y;
            Orientation = orientation;
            Phase = phase;
            TicksLeft = ticksLeft;
            Chain = chain;
        }

        public int Id { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public Orientation Orientation { get; internal set; }
        public DiePhase Phase { get; internal set; }

        /// <summary>Ticks until the phase ends. Unused while solid.</summary>
        public int TicksLeft { get; internal set; }

        /// <summary>1 for a fresh match, 2 and up when it extended one.</summary>
        public int Chain { get; internal set; }

        /// <summary>Who moved it last and gets the points for a match.</summary>
        public int MovedBy { get; internal set; }

        /// <summary>The way it last moved, for drawing the move.</summary>
        public Direction Heading { get; internal set; }

        /// <summary>Whether that move was a roll rather than a push.</summary>
        public bool Rolled { get; internal set; }

        public int Top => Orientation.Top;

        internal void Write(BinaryWriter w)
        {
            w.Write(Id);
            w.Write((byte)X);
            w.Write((byte)Y);
            w.Write((byte)Orientation.Top);
            w.Write((byte)Orientation.North);
            w.Write((byte)Orientation.East);
            w.Write((byte)Phase);
            w.Write((ushort)TicksLeft);
            w.Write((ushort)Chain);
            w.Write((byte)MovedBy);
            w.Write((byte)Heading);
            w.Write(Rolled);
        }

        internal static Die Read(BinaryReader r) => new Die(
            r.ReadInt32(), r.ReadByte(), r.ReadByte(),
            new Orientation(r.ReadByte(), r.ReadByte(), r.ReadByte()),
            (DiePhase)r.ReadByte(), r.ReadUInt16(), r.ReadUInt16())
        {
            MovedBy = r.ReadByte(),
            Heading = (Direction)r.ReadByte(),
            Rolled = r.ReadBoolean(),
        };
    }
}
