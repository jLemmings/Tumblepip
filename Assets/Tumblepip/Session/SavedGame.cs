using System;
using System.IO;
using System.Linq;
using Tumblepip.Domain;
using Tumblepip.Net;

namespace Tumblepip.Session
{
    /// <summary>Turns a game into text and back, to continue it another time.</summary>
    public static class SavedGame
    {
        public static string Write(Game game)
        {
            var stream = new MemoryStream();
            var w = new BinaryWriter(stream);
            // It changes together with the rules and the snapshots.
            w.Write(Lan.Version);
            game.Write(w);
            return Convert.ToBase64String(stream.ToArray());
        }

        /// <summary>Returns null if the text is damaged or from a version with other rules.</summary>
        public static Game Read(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            try
            {
                var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(text)));
                if (r.ReadByte() != Lan.Version) return null;
                var game = Game.Read(r);
                bool IsInside(int x, int y) => x < game.Config.Width && y < game.Config.Height;
                return game.Players.Count == 1 && game.Players.All(p => IsInside(p.X, p.Y))
                    && game.Dice.All(d => IsInside(d.X, d.Y))
                    && (game.NextDie == null || IsInside(game.NextDie.Value.X, game.NextDie.Value.Y)) && !game.IsOver ? game : null;
            }
            catch (Exception e) when (e is IOException || e is FormatException || e is ArithmeticException)
            {
                return null;
            }
        }
    }
}
