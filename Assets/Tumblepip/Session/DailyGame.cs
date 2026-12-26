using Tumblepip.Domain;

namespace Tumblepip.Session
{
    /// <summary>A three minute game that starts with the same dice for everyone on the same day.</summary>
    public static class DailyGame
    {
        /// <param name="day">Such as 20261224.</param>
        public static Game Start(int day)
        {
            // Spread out, because similar seeds would give similar boards.
            var seed = unchecked((uint)day * 2654435761u);
            return Game.Create(seed, new[] { 0 }, new GameConfig { Mode = GameMode.Versus });
        }
    }
}
