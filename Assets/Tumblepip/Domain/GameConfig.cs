using System.IO;

namespace Tumblepip.Domain
{
    public enum GameMode : byte
    {
        /// <summary>Alone or together, until the board is full.</summary>
        Endless,

        /// <summary>The highest score when the time is up wins.</summary>
        Versus,

        /// <summary>
        /// Time only passes while a player moves, so there is no hurry. With
        /// <see cref="GameConfig.MaxMoves"/>, all dice must go in that many moves.
        /// </summary>
        Puzzle,
    }

    /// <summary>Durations are in ticks.</summary>
    public sealed class GameConfig
    {
        public const int TicksPerSecond = 30;

        public GameMode Mode = GameMode.Endless;
        public int Width = 7;
        public int Height = 7;
        public int InitialDice = 20;
        public int MoveTicks = 6;
        public int RiseTicks = 60;
        public int SinkTicks = 240;

        /// <summary>Time between new dice at level 1. 0 turns them off.</summary>
        public int SpawnTicks = 120;

        /// <summary>Endless games speed up this often.</summary>
        public int LevelTicks = 30 * TicksPerSecond;

        /// <summary>Length of a versus game.</summary>
        public int VersusTicks = 180 * TicksPerSecond;

        /// <summary>For puzzles. 0 for a board to try things out, which never ends.</summary>
        public int MaxMoves;

        internal void Write(BinaryWriter w)
        {
            w.Write((byte)Mode);
            w.Write((byte)Width);
            w.Write((byte)Height);
            w.Write((byte)InitialDice);
            w.Write((ushort)MoveTicks);
            w.Write((ushort)RiseTicks);
            w.Write((ushort)SinkTicks);
            w.Write((ushort)SpawnTicks);
            w.Write((ushort)LevelTicks);
            w.Write((ushort)VersusTicks);
            w.Write((ushort)MaxMoves);
        }

        internal static GameConfig Read(BinaryReader r) => new GameConfig
        {
            Mode = (GameMode)r.ReadByte(),
            Width = r.ReadByte(),
            Height = r.ReadByte(),
            InitialDice = r.ReadByte(),
            MoveTicks = r.ReadUInt16(),
            RiseTicks = r.ReadUInt16(),
            SinkTicks = r.ReadUInt16(),
            SpawnTicks = r.ReadUInt16(),
            LevelTicks = r.ReadUInt16(),
            VersusTicks = r.ReadUInt16(),
            MaxMoves = r.ReadUInt16(),
        };
    }
}
