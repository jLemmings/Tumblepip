using System;
using System.Collections.Generic;
using System.Linq;
using Tumblepip.Domain;

namespace Tumblepip.Session
{
    /// <summary>Teaches the rules one by one, on small boards where time waits for the player.</summary>
    public sealed class TutorialSession : LocalSession
    {
        public const int Lessons = 5;

        /// <summary>How often to roll in the first lesson.</summary>
        public const int Rolls = 3;

        /// <summary>Time to see what happened before the next lesson.</summary>
        private const float PauseSeconds = 2.4f;

        private const Direction East = Direction.East;

        private readonly List<DiceMatched> _matches = new List<DiceMatched>();
        private float _sinceReached;

        public TutorialSession(string name) : base(name) => Begin(0);

        /// <summary>Counts from 0.</summary>
        public int Lesson { get; private set; }

        /// <summary>Whether the goal of this lesson is reached.</summary>
        public bool IsReached => Lesson switch
        {
            0 => Game.Players[0].Moves >= Rolls,
            2 => _matches.Any(m => m.Chain > 1),
            _ => _matches.Count > 0,
        };

        /// <summary>The dice that the lesson needs are gone.</summary>
        private bool IsStuck => (Lesson == 2 || Lesson == 3) && Game.Dice.All(d => d.Phase != DiePhase.Sinking);

        /// <summary>How often a lesson started again because its dice were gone.</summary>
        public int Missed { get; private set; }

        public void Restart() => Begin(Lesson);

        public override void Update(float seconds)
        {
            base.Update(seconds);
            if (Phase != SessionPhase.Playing || IsPaused) return;
            if (!IsReached)
            {
                if (!IsStuck) return;
                Missed++;
                Restart();
                return;
            }
            _sinceReached += seconds;
            if (_sinceReached < PauseSeconds) return;
            if (Lesson + 1 < Lessons) Begin(Lesson + 1);
            else Phase = SessionPhase.Over;
        }

        protected override void Stepped(List<DiceMatched> matches) => _matches.AddRange(matches);

        private void Begin(int lesson)
        {
            Lesson = lesson;
            _matches.Clear();
            _sinceReached = 0;
            var config = new GameConfig { Mode = GameMode.Puzzle, Width = 5, Height = 5, SpawnTicks = 0, SinkTicks = 120 };
            var (x, dice) = Board(lesson, config.SinkTicks);
            StartGame(Game.FromBoard(dice, new[] { new Player(0, x, 2) }, config));
        }

        /// <summary>Pip starts in the middle row and always has to go east.</summary>
        private static (int PlayerX, Die[] Dice) Board(int lesson, int sinkTicks)
        {
            Die Showing(int id, int x, int y, int top) =>
                new Die(id, x, y, Orientation.All.First(o => o.Top == top));
            Die RollsTo(int id, int x, int top) =>
                new Die(id, x, 2, Orientation.All.First(o => o.Roll(East).Top == top));
            Die Sinking(int id, int x, int y, int top) =>
                new Die(id, x, y, Orientation.All.First(o => o.Top == top), DiePhase.Sinking, sinkTicks, 1);

            return lesson switch
            {
                0 => (2, new[] { new Die(0, 2, 2, Orientation.Initial) }),
                1 => (1, new[] { RollsTo(0, 1, 2), Showing(1, 3, 2, 2) }),
                2 => (1, new[] { RollsTo(0, 1, 3), Sinking(1, 3, 1, 3), Sinking(2, 3, 2, 3), Sinking(3, 3, 3, 3) }),
                3 => (1, new[]
                {
                    RollsTo(0, 1, 1), Sinking(1, 3, 1, 4), Sinking(2, 3, 2, 4), Sinking(3, 4, 1, 4), Sinking(4, 4, 2, 4),
                    Showing(5, 0, 0, 1), Showing(6, 0, 4, 1), Showing(7, 4, 4, 1),
                }),
                4 => (0, new[] { Showing(0, 1, 2, 2), Showing(1, 3, 2, 2) }),
                _ => throw new ArgumentOutOfRangeException(nameof(lesson)),
            };
        }
    }
}
