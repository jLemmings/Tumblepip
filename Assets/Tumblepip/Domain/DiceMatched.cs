using System.Collections.Generic;

namespace Tumblepip.Domain
{
    /// <summary>Dice that just started sinking, for sounds and score popups.</summary>
    public sealed class DiceMatched
    {
        public DiceMatched(int playerId, int x, int y, IReadOnlyList<int> dieIds, int chain, int points, int seconds = 0)
        {
            PlayerId = playerId;
            X = x;
            Y = y;
            DieIds = dieIds;
            Chain = chain;
            Points = points;
            Seconds = seconds;
        }

        public int PlayerId { get; }

        /// <summary>Cell of the die that completed the match.</summary>
        public int X { get; }
        public int Y { get; }
        public IReadOnlyList<int> DieIds { get; }
        public int Chain { get; }

        /// <summary>In Territory, the cells that were won.</summary>
        public int Points { get; }

        /// <summary>Added to the clock in Countdown. Not sent over Wi-Fi, because that is a solo mode.</summary>
        public int Seconds { get; }
    }
}
