using System;
using System.Collections.Generic;

namespace Tumblepip.Session
{
    public enum DiceSkin : byte
    {
        Paper,
        Pastel,
        Stripes,
        Confetti,
        Midnight,
        Royal,
    }

    public enum World : byte
    {
        Sunset,
        Meadow,
        Winter,
        Island,
        Night,
    }

    /// <summary>
    /// Coins are earned by playing and by coming back. They can't be bought:
    /// the shop only changes how the game looks on this phone.
    /// </summary>
    public static class Shop
    {
        /// <summary>For a puzzle that wasn't solved before.</summary>
        public const int PuzzleCoins = 10;

        /// <summary>For a new blueprint.</summary>
        public const int BlueprintCoins = 5;
        public const int DailyGameCoins = 20;

        /// <summary>For winning against friends or the computer.</summary>
        public const int WinCoins = 10;

        private const int SeedsPerCoin = 2;

        /// <summary>
        /// One for each visit of a week. Then it starts again. A day off
        /// doesn't lose anything, the next visit goes on where the last ended.
        /// </summary>
        public static readonly IReadOnlyList<int> Gifts = new[] { 10, 15, 20, 25, 30, 40, 60 };

        private static readonly int[] DicePrices = { 0, 80, 140, 200, 280, 400 };
        private static readonly int[] WorldPrices = { 0, 120, 200, 300, 400 };

        public static int PriceOf(DiceSkin skin) => DicePrices[(int)skin];
        public static int PriceOf(World world) => WorldPrices[(int)world];

        /// <summary>For the dice that were sunk. Odd ones count together with those of the next game.</summary>
        public static int CoinsFor(int seedsBefore, int seedsAfter) =>
            Math.Max(0, (seedsAfter / SeedsPerCoin) - (seedsBefore / SeedsPerCoin));

        /// <param name="visits">How many gifts there were so far.</param>
        public static int GiftFor(int visits) => Gifts[visits % Gifts.Count];

        /// <summary>One gift a day. Turning the clock back doesn't bring another.</summary>
        /// <param name="day">Such as 20261224.</param>
        public static bool HasGift(int day, int lastGiftDay) => day > lastGiftDay;
    }
}
