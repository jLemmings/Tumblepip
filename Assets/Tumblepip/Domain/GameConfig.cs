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

        /// <summary>Sinking dice colour their cells. Whoever has the most cells when the time is up wins.</summary>
        Territory,

        /// <summary>The clock runs down, and every match adds time.</summary>
        Countdown,

        /// <summary>Sink the dice that are asked for, or extra ones arrive. Alone or together.</summary>
        Orders,

        /// <summary>Roll dice onto marked cells with the right number up. Without matches or hurry.</summary>
        Blueprint,
    }

    /// <summary>Durations are in ticks.</summary>
    public sealed class GameConfig
    {
        public const int TicksPerSecond = 30;

        /// <summary>What the clock starts with and can't exceed in <see cref="GameMode.Countdown"/>.</summary>
        public const int CountdownTicks = 60 * TicksPerSecond;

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

        /// <summary>Length of a game against others.</summary>
        public int VersusTicks = 180 * TicksPerSecond;

        /// <summary>For puzzles. 0 for a board to try things out, which never ends.</summary>
        public int MaxMoves;

        public static GameConfig For(GameMode mode) => mode == GameMode.Countdown
            // More dice, because there is no time to go looking for them.
            ? new GameConfig { Mode = mode, InitialDice = 26, SpawnTicks = 100 }
            : new GameConfig { Mode = mode };

        /// <summary>Players compete for a fixed time.</summary>
        public bool IsVersus => Mode == GameMode.Versus || Mode == GameMode.Territory;

        /// <summary>Time only passes while someone moves.</summary>
        public bool IsCalm => Mode == GameMode.Puzzle || Mode == GameMode.Blueprint;

        /// <summary>For one that comes from the network or a saved game.</summary>
        internal bool IsPossible(int maxSize) =>
            Mode <= GameMode.Blueprint && Width > 0 && Width <= maxSize && Height > 0 && Height <= maxSize
            && MoveTicks > 0 && RiseTicks > 0 && SinkTicks > 0 && LevelTicks > 0;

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
