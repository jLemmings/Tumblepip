using System;
using System.Text;
using System.Text.RegularExpressions;
using Tumblepip.Domain;

namespace Tumblepip.Session
{
    /// <summary>
    /// The same dice as someone else and a score to beat, as a short code such
    /// as PIP-7K2-M9Q-X4T. Everything is in the code, so it needs no server.
    /// </summary>
    public readonly struct Challenge
    {
        /// <summary>Raise it when rule changes give the same start another game.</summary>
        private const uint Rules = 1;

        private const int NumberBits = 16;
        private const int ScoreBits = 17;
        private const int CheckBits = 10;
        private const int Letters = 9;

        /// <summary>Makes similar games have different codes.</summary>
        private const ulong Mix = 0x5A3C96E17;

        /// <summary>Without I, L, O and U, which are easy to mistake.</summary>
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";

        public const int MaxScore = (1 << ScoreBits) - 1;

        private static readonly GameMode[] Modes = { GameMode.Endless, GameMode.Countdown, GameMode.Orders };
        private static readonly Regex Marked = new Regex(@"(?<![A-Z])PIP(?:[^0-9A-Z]{0,3}[0-9A-Z]){9}(?![0-9A-Z])");

        /// <param name="number">Which dice.</param>
        /// <param name="score">To beat. 0 if there is nothing to beat.</param>
        public Challenge(GameMode mode, ushort number, int score)
        {
            if (Array.IndexOf(Modes, mode) < 0) throw new ArgumentException("Only for the solo modes.", nameof(mode));
            Mode = mode;
            Number = number;
            Score = Math.Max(0, Math.Min(MaxScore, score));
        }

        public GameMode Mode { get; }
        public ushort Number { get; }
        public int Score { get; }

        public Game Start() =>
            // Spread out, because similar seeds would give similar boards.
            Game.Create(unchecked((Number + 1u) * 2654435761u), new[] { 0 }, GameConfig.For(Mode));

        public string Code
        {
            get
            {
                var value = ((ulong)Array.IndexOf(Modes, Mode) << (NumberBits + ScoreBits)) | ((ulong)Number << ScoreBits) | (uint)Score;
                var bits = ((value ^ Mix) << CheckBits) | CheckOf(value);
                var code = new StringBuilder("PIP");
                for (var i = Letters - 1; i >= 0; i--)
                {
                    if (i % 3 == 2) code.Append('-');
                    code.Append(Alphabet[(int)(bits >> (i * 5)) & 31]);
                }
                return code.ToString();
            }
        }

        /// <summary>Finds a code in a whole message, or one that was typed in with or without PIP and dashes.</summary>
        public static bool TryFind(string text, out Challenge challenge)
        {
            var upper = (text ?? "").ToUpperInvariant();
            foreach (Match match in Marked.Matches(upper))
                if (TryRead(match.Value.Substring(3), out challenge)) return true;
            return TryRead(upper, out challenge);
        }

        private static bool TryRead(string text, out Challenge challenge)
        {
            challenge = default;
            ulong bits = 0;
            var letters = 0;
            foreach (var c in text)
            {
                if (!((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z')))
                {
                    if (char.IsLetter(c)) return false;
                    continue;
                }
                var value = Alphabet.IndexOf(c == 'O' ? '0' : c == 'I' || c == 'L' ? '1' : c);
                if (value < 0 || ++letters > Letters) return false;
                bits = (bits << 5) | (uint)value;
            }
            if (letters != Letters) return false;
            var content = (bits >> CheckBits) ^ Mix;
            var mode = (int)(content >> (NumberBits + ScoreBits));
            if (mode >= Modes.Length || CheckOf(content) != (bits & ((1 << CheckBits) - 1))) return false;
            challenge = new Challenge(Modes[mode], (ushort)(content >> ScoreBits), (int)(content & MaxScore));
            return true;
        }

        /// <summary>Notices typing mistakes and codes from other rules.</summary>
        private static ulong CheckOf(ulong value)
        {
            var mixed = unchecked((value + (Rules * 0x9E3779B97F4A7C15UL)) * 0xBF58476D1CE4E5B9UL);
            return mixed >> (64 - CheckBits);
        }
    }
}
