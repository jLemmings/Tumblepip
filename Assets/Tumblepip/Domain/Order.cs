using System;
using System.IO;

namespace Tumblepip.Domain
{
    /// <summary>In <see cref="GameMode.Orders"/>: sink this many dice of one number in time.</summary>
    public readonly struct Order
    {
        public Order(int number, int count, int sunk, int ticks, int ticksLeft)
        {
            Number = number;
            Count = count;
            Sunk = sunk;
            Ticks = ticks;
            TicksLeft = ticksLeft;
        }

        /// <summary>2 to 6, because 1s can't match by themselves.</summary>
        public int Number { get; }
        public int Count { get; }
        public int Sunk { get; }

        /// <summary>The time it had at first.</summary>
        public int Ticks { get; }
        public int TicksLeft { get; }

        public int Bonus => Number * Count * 5;

        internal Order With(int sunk, int ticksLeft) => new Order(Number, Count, sunk, Ticks, ticksLeft);

        internal void Write(BinaryWriter w)
        {
            w.Write((byte)Number);
            w.Write((byte)Count);
            w.Write((byte)Sunk);
            w.Write((ushort)Ticks);
            w.Write((ushort)TicksLeft);
        }

        internal static Order Read(BinaryReader r)
        {
            var order = new Order(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadUInt16(), r.ReadUInt16());
            return order.Number >= 1 && order.Number <= 6 && order.Count > 0 && order.Ticks > 0
                ? order
                : throw new FormatException("Not a possible order.");
        }
    }

    /// <summary>In <see cref="GameMode.Blueprint"/>: a cell that needs a die with this number on top.</summary>
    public readonly struct Goal
    {
        public Goal(int x, int y, int number)
        {
            X = x;
            Y = y;
            Number = number;
        }

        public int X { get; }
        public int Y { get; }
        public int Number { get; }

        internal void Write(BinaryWriter w)
        {
            w.Write((byte)X);
            w.Write((byte)Y);
            w.Write((byte)Number);
        }

        internal static Goal Read(BinaryReader r)
        {
            var goal = new Goal(r.ReadByte(), r.ReadByte(), r.ReadByte());
            return goal.Number >= 1 && goal.Number <= 6 ? goal : throw new FormatException("No such number.");
        }
    }
}
