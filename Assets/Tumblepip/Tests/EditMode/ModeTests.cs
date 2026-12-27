using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Tumblepip.Domain;
using Tumblepip.Session;

namespace Tumblepip.Tests
{
    /// <summary>Puzzles, computer players, the introduction, the daily game and saved games.</summary>
    public class ModeTests
    {
        private static readonly Dictionary<int, Direction> Nothing = new Dictionary<int, Direction>();

        private static Direction Parse(char letter) => Directions.All["NESW".IndexOf(letter)];

        /// <summary>Presses once and waits until nothing moves any more.</summary>
        private static void Move(LocalSession session, Direction direction, int hesitate = 0)
        {
            for (var i = 0; i < hesitate; i++) session.Update(0.034f);
            session.Press(direction);
            session.Release();
            for (var i = 0; i < 12; i++) session.Update(0.034f);
        }

        [TestCase(0)]
        [TestCase(50)]
        public void EveryPuzzleHasTheSolutionItSays(int hesitate)
        {
            for (var i = 0; i < Puzzle.All.Count; i++)
            {
                var session = new LocalSession("");
                session.StartGame(Puzzle.All[i].Start());
                foreach (var letter in Puzzle.All[i].Solution)
                {
                    Assert.That(session.Game.IsSolved, Is.False, $"puzzle {i + 1} is solved early");
                    Move(session, Parse(letter), hesitate);
                }
                Assert.That(session.Game.IsSolved, Is.True, $"puzzle {i + 1}");
                for (var t = 0; t < 40; t++) session.Update(0.034f);
                Assert.That(session.Phase, Is.EqualTo(SessionPhase.Over), $"puzzle {i + 1}");
            }
        }

        [Test]
        public void PuzzlesGetLonger()
        {
            Assert.That(Puzzle.All.Take(Puzzle.SecondPart).Select(p => p.Solution.Length), Is.Ordered);
            Assert.That(Puzzle.All.Skip(Puzzle.SecondPart).Select(p => p.Solution.Length), Is.Ordered);
        }

        [Test]
        public void QuickMovesGiveTheSamePuzzleAsSlowOnes()
        {
            var solution = Puzzle.All.Last().Solution;
            var game = Puzzle.All.Last().Start();
            var next = 0;
            // Always wants to move, so there is never a pause between two moves.
            for (var i = 0; i < 1000 && !game.IsOver; i++)
            {
                var moves = game.Players[0].Moves;
                var inputs = next < solution.Length
                    ? new Dictionary<int, Direction> { [0] = Parse(solution[next]) } : Nothing;
                game.Step(inputs);
                if (game.Players[0].Moves > moves) next++;
            }
            Assert.That(game.Dice, Is.Empty);
        }

        [Test]
        public void APuzzleIsLostWithoutMoves()
        {
            var session = new LocalSession("");
            session.StartGame(Puzzle.All[1].Start());
            for (var i = 0; i < 100 && session.Phase == SessionPhase.Playing; i++)
                Move(session, i % 2 == 0 ? Direction.West : Direction.East);
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Over));
            Assert.That(session.Game.IsSolved, Is.False);
            Assert.That(session.Game.Players[0].Moves, Is.EqualTo(Puzzle.All[1].MaxMoves));
        }

        [Test]
        public void TimeStandsStillInAPuzzleUntilSomeoneMoves()
        {
            var game = Puzzle.All[0].Start();
            for (var i = 0; i < 100; i++) game.Step(Nothing);
            Assert.That(game.Tick, Is.EqualTo(0));
        }

        [Test]
        public void EveryBlueprintIsSolvedByItsSolutionAndNotBefore()
        {
            for (var level = 1; level <= 60; level++)
            {
                var blueprint = Blueprint.Create(level);
                Assert.That(Blueprint.Create(level).Solution, Is.EqualTo(blueprint.Solution));
                var session = new LocalSession("");
                session.StartGame(blueprint.Start());
                foreach (var letter in blueprint.Solution)
                {
                    Assert.That(session.Phase, Is.EqualTo(SessionPhase.Playing), $"level {level} is solved early");
                    Move(session, Parse(letter), level % 3);
                }
                Assert.That(session.Phase, Is.EqualTo(SessionPhase.Over), $"level {level}");
                Assert.That(session.Game.Players[0].Moves, Is.EqualTo(blueprint.Solution.Length));
            }
        }

        [Test]
        public void NothingSinksInABlueprint()
        {
            var game = Blueprint.Create(30).Start();
            var random = new SeededRandom(3);
            for (var i = 0; i < 3000 && !game.IsOver; i++)
                game.Step(new Dictionary<int, Direction> { [0] = Directions.All[random.Next(4)] });
            Assert.That(game.Dice.Count, Is.EqualTo(3));
        }

        private static int[] Duel(uint seed, params BotLevel[] levels) => Duel(GameMode.Versus, seed, levels);

        private static int[] Duel(GameMode mode, uint seed, params BotLevel[] levels)
        {
            var game = Game.Create(seed, Enumerable.Range(0, levels.Length).ToArray(),
                GameConfig.For(mode));
            var runner = new MatchRunner(game);
            var bots = levels.Select((l, i) => new Bot(i, l, seed + (uint)i)).ToArray();
            while (!game.IsOver)
            {
                for (var i = 0; i < bots.Length; i++)
                {
                    var direction = bots[i].Think(game);
                    if (direction == null) continue;
                    runner.Press(i, direction.Value);
                    runner.Release(i);
                }
                runner.Step();
            }
            return game.Players.Select(game.ScoreOf).ToArray();
        }

        [TestCase(GameMode.Versus)]
        [TestCase(GameMode.Territory)]
        public void HarderComputerPlayersScoreMore(GameMode mode)
        {
            var totals = new int[3];
            for (uint seed = 1; seed <= 12; seed++)
            {
                var scores = Duel(mode, seed, BotLevel.Easy, BotLevel.Medium, BotLevel.Hard);
                for (var i = 0; i < 3; i++) totals[i] += scores[i];
            }
            Assert.That(totals, Is.Ordered);
            Assert.That(totals[0], Is.GreaterThan(0));
        }

        [Test]
        public void ComputerPlayersAreDeterministic() =>
            Assert.That(Duel(5, BotLevel.Easy, BotLevel.Hard), Is.EqualTo(Duel(5, BotLevel.Easy, BotLevel.Hard)));

        [Test]
        public void AGameAgainstTheComputer()
        {
            var session = new LocalSession("Anna", BotLevel.Easy, BotLevel.Hard);
            Assert.That(session.Seats.Select(s => s.Name), Is.EqualTo(new[] { "Anna", "Bot 1", "Bot 2" }));
            session.StartGame(3);
            Assert.That(session.Mode, Is.EqualTo(GameMode.Versus));
            for (var i = 0; i < 300; i++) session.Update(0.034f);
            Assert.That(session.Game.PlayerById(0).Moves, Is.EqualTo(0));
            Assert.That(session.Game.PlayerById(1).Moves, Is.GreaterThan(0));
            Assert.That(session.Game.PlayerById(2).Moves, Is.GreaterThan(session.Game.PlayerById(1).Moves));
        }

        [Test]
        public void TheIntroductionCanBeFinished()
        {
            var session = new TutorialSession("");
            for (var lesson = 0; lesson < TutorialSession.Lessons; lesson++)
            {
                Assert.That(session.Lesson, Is.EqualTo(lesson));
                Assert.That(session.IsReached, Is.False);
                Move(session, Direction.East);
                if (lesson == 0)
                {
                    Move(session, Direction.North);
                    Move(session, Direction.West);
                }
                Assert.That(session.IsReached, Is.True, $"lesson {lesson + 1}");
                for (var i = 0; i < 80; i++) session.Update(0.034f);
            }
            Assert.That(session.Phase, Is.EqualTo(SessionPhase.Over));
        }

        [Test]
        public void ALessonStartsAgainWhenItsDiceAreGone()
        {
            var session = new TutorialSession("");
            while (session.Lesson < 2)
            {
                Move(session, Direction.East);
                Move(session, Direction.North);
                Move(session, Direction.West);
                for (var i = 0; i < 60 && session.IsReached; i++) session.Update(0.034f);
                if (!session.IsReached && session.Lesson == 1) session.Restart();
            }
            var restarted = false;
            for (var i = 0; i < 60 && !restarted; i++)
            {
                var game = session.Game;
                // Up and down the left side, away from the sinking dice.
                Move(session, i == 0 ? Direction.West : i % 2 == 0 ? Direction.North : Direction.South);
                restarted = session.Game != game;
            }
            Assert.That(restarted, Is.True);
            Assert.That(session.Lesson, Is.EqualTo(2));
        }

        [Test]
        public void TheDailyGameIsTheSameForEveryoneAndChangesDaily()
        {
            static string Board(int day) => SavedGame.Write(DailyGame.Start(day));
            Assert.That(Board(20261224), Is.EqualTo(Board(20261224)));
            Assert.That(Enumerable.Range(20261201, 31).Select(Board).Distinct().Count(), Is.EqualTo(31));
        }

        [Test]
        public void ASavedGameContinuesIdentically()
        {
            var first = new LocalSession("");
            first.StartGame(7);
            for (var i = 0; i < 100; i++) first.Update(0.034f);
            var second = new LocalSession("");
            second.StartGame(SavedGame.Read(SavedGame.Write(first.Game)));
            for (var i = 0; i < 500; i++)
            {
                if (i % 9 == 0)
                {
                    foreach (var session in new[] { first, second })
                    {
                        session.Press(Directions.All[i / 9 % 4]);
                        session.Release();
                    }
                }
                first.Game.Step(Nothing);
                second.Game.Step(Nothing);
            }
            Assert.That(SavedGame.Write(second.Game), Is.EqualTo(SavedGame.Write(first.Game)));
        }

        [Test]
        public void ImpossibleGamesAreRefused([Values] GameMode mode)
        {
            var random = new Random(1);
            var die = new Die(0, 1, 1, Orientation.Initial);
            var game = mode == GameMode.Blueprint
                ? Game.FromBlueprint(4, 4, new[] { die }, new Player(0, 1, 1), new[] { new Goal(2, 2, 3) })
                : Game.Create(1, new[] { 0, 1 }, GameConfig.For(mode));
            var stream = new MemoryStream();
            game.Write(new BinaryWriter(stream));
            var good = stream.ToArray();
            Assert.That(Game.Read(new BinaryReader(new MemoryStream(good))).Dice, Has.Count.EqualTo(game.Dice.Count));
            var refused = 0;
            for (var i = 0; i < 4000; i++)
            {
                var bad = (byte[])good.Clone();
                for (var n = random.Next(1, 4); n > 0; n--) bad[random.Next(bad.Length)] = (byte)random.Next(256);
                Game read;
                try
                {
                    read = Game.Read(new BinaryReader(new MemoryStream(bad)));
                }
                catch (Exception e) when (e is IOException || e is FormatException)
                {
                    refused++;
                    continue;
                }
                // Whatever is accepted must be safe to show.
                Assert.That(read.Config.Width * read.Config.Height, Is.InRange(1, 256));
                Assert.That(read.Level, Is.GreaterThan(0));
                Assert.That(read.IsOver || read.TicksRemaining >= 0, Is.True);
                foreach (var d in read.Dice)
                {
                    Assert.That(d.X < read.Config.Width && d.Y < read.Config.Height, Is.True);
                    Assert.That(d.Top, Is.InRange(1, 6));
                }
                foreach (var p in read.Players) Assert.That(p.X < read.Config.Width && p.Y < read.Config.Height, Is.True);
            }
            Assert.That(refused, Is.GreaterThan(500));
        }

        [Test]
        public void DamagedOrFinishedSavesAreIgnored()
        {
            var good = Convert.FromBase64String(SavedGame.Write(Game.Create(1, new[] { 0 })));
            Assert.That(SavedGame.Read(Convert.ToBase64String(good)), Is.Not.Null);
            Assert.That(SavedGame.Read(""), Is.Null);
            Assert.That(SavedGame.Read("no base64!"), Is.Null);
            Assert.That(SavedGame.Read(Convert.ToBase64String(good.Take(good.Length / 2).ToArray())), Is.Null);
            good[0]++;
            Assert.That(SavedGame.Read(Convert.ToBase64String(good)), Is.Null, "another version");
            var over = Game.Create(1, new[] { 0 });
            while (!over.IsOver) over.Step(Nothing);
            Assert.That(SavedGame.Read(SavedGame.Write(over)), Is.Null, "over");
        }
    }
}
