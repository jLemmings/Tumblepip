using System.Collections.Generic;

namespace Tumblepip.Domain
{
    /// <summary>Dice that just started sinking, for sounds and score popups.</summary>
    public sealed class DiceMatched
    {
        public DiceMatched(int playerId, int x, int y, IReadOnlyList<int> dieIds, int chain, int points)
        {
            PlayerId = playerId;
            X = x;
            Y = y;
            DieIds = dieIds;
            Chain = chain;
            Points = points;
        }

        public int PlayerId { get; }

        /// <summary>Cell of the die that completed the match.</summary>
        public int X { get; }
        public int Y { get; }
        public IReadOnlyList<int> DieIds { get; }
        public int Chain { get; }
        public int Points { get; }
    }
}
