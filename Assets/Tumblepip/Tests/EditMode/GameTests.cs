using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Tumblepip.Domain;

namespace Tumblepip.Tests
{
    public class GameTests
    {
        private const Direction East = Direction.East;
        private static readonly Dictionary<int, Direction> Nothing = new Dictionary<int, Direction>();

        private static Orientation Showing(int top) => Orientation.All.First(o => o.Top == top);

        private static Orientation RollsTo(int top) => Orientation.All.First(o => o.Roll(East).Top == top);

        private static Die Solid(int id, int x, int y, int top) => new Die(id, x, y, Showing(top));

        private static Die Sinking(int id, int x, int y, int top, int ticks = 200) =>
            new Die(id, x, y, Showing(top), DiePhase.Sinking, ticks, 1);

        private static Game Board(Player[] players, params Die[] dice) => Game.FromBoard(dice, players);

        private static Player[] At(int x, int y) => new[] { new Player(0, x, y) };

        /// <summary>Moves player 0 east and waits until that is done.</summary>
        private static List<DiceMatched> MoveEast(Game g)
        {
            var matches = g.Step(new Dictionary<int, Direction> { [0] = East });
            for (var i = 0; i < g.Config.MoveTicks; i++) matches.AddRange(g.Step(Nothing));
            return matches;
        }

        private static byte[] Snapshot(Game g)
        {
            var stream = new MemoryStream();
            g.Write(new BinaryWriter(stream));
            return stream.ToArray();
        }

        [Test]
        public void ADieHas24Orientations() => Assert.That(Orientation.All, Has.Count.EqualTo(24));

        [Test]
        public void RollingMovesTheRightFaces()
        {
            var o = Orientation.Initial; // top 1, north 2, east 3
            Assert.That(o.Roll(Direction.North), Is.EqualTo(new Orientation(5, 1, 3)));
            Assert.That(o.Roll(Direction.South), Is.EqualTo(new Orientation(2, 6, 3)));
            Assert.That(o.Roll(Direction.East), Is.EqualTo(new Orientation(4, 2, 1)));
            Assert.That(o.Roll(Direction.West), Is.EqualTo(new Orientation(3, 2, 6)));
        }

        [Test]
        public void RollingThereAndBackChangesNothing()
        {
            foreach (var o in Orientation.All)
            {
                Assert.That(o.Roll(Direction.North).Roll(Direction.South), Is.EqualTo(o));
                Assert.That(o.Roll(Direction.East).Roll(Direction.West), Is.EqualTo(o));
                foreach (var d in Directions.All)
                    Assert.That(o.Roll(d).Roll(d).Roll(d).Roll(d), Is.EqualTo(o));
            }
        }

        [Test]
        public void ImpossibleGamesAreRefused()
        {
            var one = new[] { 0 };
            Assert.Throws<ArgumentException>(() => Game.Create(1, one, new GameConfig { Width = 1 }));
            Assert.Throws<ArgumentException>(() => Game.Create(1, new int[0]));
            Assert.Throws<ArgumentException>(() => Game.Create(1, new[] { 0, 1, 2, 3, 4 }));
            Assert.Throws<ArgumentException>(() => Game.Create(1, one, new GameConfig { InitialDice = 50 }));
        }

        [Test]
        public void MovingToAnEmptyCellRollsTheDie()
        {
            var g = Board(At(0, 0), new Die(0, 0, 0, Orientation.Initial));
            MoveEast(g);
            Assert.That(g.DieAt(1, 0).Orientation, Is.EqualTo(Orientation.Initial.Roll(East)));
            Assert.That(g.DieAt(0, 0), Is.Null);
            Assert.That(g.PlayerAt(1, 0), Is.Not.Null);
        }

        [Test]
        public void MovingToAnotherDieWalks()
        {
            var g = Board(At(0, 0), Solid(0, 0, 0, 5), Solid(1, 1, 0, 6));
            MoveEast(g);
            Assert.That(g.DieAt(0, 0).Top, Is.EqualTo(5));
            Assert.That(g.DieAt(1, 0).Top, Is.EqualTo(6));
            Assert.That(g.PlayerAt(1, 0), Is.Not.Null);
        }

        [Test]
        public void FromTheFloorADieIsPushed()
        {
            var g = Board(At(0, 0), Solid(0, 1, 0, 5));
            MoveEast(g);
            Assert.That(g.DieAt(2, 0).Top, Is.EqualTo(5));
            Assert.That(g.PlayerAt(1, 0), Is.Not.Null);
        }

        [Test]
        public void WallsDiceAndPlayersBlockAPush()
        {
            var wall = Board(At(5, 0), Solid(0, 6, 0, 5));
            MoveEast(wall);
            Assert.That(wall.PlayerAt(5, 0), Is.Not.Null);

            var die = Board(At(0, 0), Solid(0, 1, 0, 5), Solid(1, 2, 0, 6));
            MoveEast(die);
            Assert.That(die.PlayerAt(0, 0), Is.Not.Null);

            var player = Board(new[] { new Player(0, 0, 0), new Player(1, 2, 0) }, Solid(0, 1, 0, 5));
            MoveEast(player);
            Assert.That(player.PlayerAt(0, 0), Is.Not.Null);
        }

        [TestCase(200, 0)]
        [TestCase(100, 1)]
        public void ASinkingDieCanBeClimbedOnceHalfSunk(int ticksLeft, int expectedX)
        {
            var g = Board(At(0, 0), Sinking(0, 1, 0, 5, ticksLeft));
            MoveEast(g);
            Assert.That(g.Players[0].X, Is.EqualTo(expectedX));
        }

        [Test]
        public void PlayersRacingForACellNeverShareIt()
        {
            var g = Board(new[] { new Player(0, 0, 0), new Player(1, 2, 0) });
            g.Step(new Dictionary<int, Direction> { [0] = East, [1] = Direction.West });
            Assert.That(g.Players.Count(p => p.X == 1), Is.EqualTo(1));
        }

        [Test]
        public void ThreeTouchingThreesSinkScoreAndDisappear()
        {
            var g = Board(At(0, 0), new Die(0, 0, 0, RollsTo(3)), Solid(1, 2, 0, 3), Solid(2, 2, 1, 3));
            var match = MoveEast(g).Single();
            Assert.That(match.DieIds, Is.EquivalentTo(new[] { 0, 1, 2 }));
            Assert.That(match.Chain, Is.EqualTo(1));
            Assert.That(g.Players[0].Score, Is.EqualTo(9));
            for (var i = 0; i < g.Config.SinkTicks; i++) g.Step(Nothing);
            Assert.That(g.Dice, Is.Empty);
            Assert.That(g.PlayerAt(1, 0), Is.Not.Null);
        }

        [Test]
        public void TwoTouchingThreesAreNotEnough()
        {
            var g = Board(At(0, 0), new Die(0, 0, 0, RollsTo(3)), Solid(1, 2, 0, 3));
            Assert.That(MoveEast(g), Is.Empty);
        }

        [Test]
        public void PushingCanMakeAMatch()
        {
            var g = Board(At(0, 0), Solid(0, 1, 0, 2), Solid(1, 3, 0, 2));
            Assert.That(MoveEast(g), Has.Count.EqualTo(1));
        }

        [Test]
        public void JoiningASinkingDieExtendsTheChain()
        {
            var g = Board(At(0, 0), new Die(0, 0, 0, RollsTo(4)), Sinking(1, 2, 0, 4));
            var match = MoveEast(g).Single();
            Assert.That(match.DieIds, Is.EqualTo(new[] { 0 }));
            Assert.That(match.Chain, Is.EqualTo(2));
            Assert.That(match.Points, Is.EqualTo(8));
            Assert.That(g.Players[0].BestChain, Is.EqualTo(2));
        }

        [Test]
        public void AOneBesideASinkingDieClearsTheOtherOnes()
        {
            var g = Board(At(0, 0), new Die(0, 0, 0, RollsTo(1)), Sinking(1, 2, 0, 4),
                Solid(2, 5, 5, 1), Solid(3, 6, 2, 1));
            Assert.That(MoveEast(g).Single().DieIds, Is.EquivalentTo(new[] { 2, 3 }));
            Assert.That(g.DieAt(1, 0).Phase, Is.EqualTo(DiePhase.Solid));
        }

        [Test]
        public void AOneWithNothingSinkingNearbyDoesNothing()
        {
            var g = Board(At(0, 0), new Die(0, 0, 0, RollsTo(1)), Solid(1, 2, 0, 1));
            Assert.That(MoveEast(g), Is.Empty);
        }

        [Test]
        public void AnEndlessGameEndsWhenTheBoardIsFull()
        {
            var g = Game.Create(3, new[] { 0 });
            // Without a player's moves the board can only fill up.
            for (var i = 0; i < 100000 && !g.IsOver; i++) g.Step(Nothing);
            Assert.That(g.IsBoardFull, Is.True);
            var tick = g.Tick;
            g.Step(Nothing);
            Assert.That(g.Tick, Is.EqualTo(tick));
        }

        [Test]
        public void AVersusGameEndsWhenTheTimeIsUp()
        {
            var g = Game.Create(3, new[] { 0, 1 },
                new GameConfig { Mode = GameMode.Versus, VersusTicks = 50, SpawnTicks = 0 });
            for (var i = 0; i < 49; i++) g.Step(Nothing);
            Assert.That(g.IsOver, Is.False);
            g.Step(Nothing);
            Assert.That(g.IsOver, Is.True);
        }

        [Test]
        public void SomeoneWhoLeavesNoLongerBlocksTheirCell()
        {
            var g = Board(new[] { new Player(0, 0, 0), new Player(1, 1, 0) });
            g.RemovePlayer(1);
            MoveEast(g);
            Assert.That(g.PlayerAt(1, 0).Id, Is.EqualTo(0));
        }

        private static Dictionary<int, Direction> RandomInputs(SeededRandom random)
        {
            var inputs = new Dictionary<int, Direction>();
            for (var p = 0; p < 4; p++)
                if (random.Next(3) > 0) inputs[p] = Directions.All[random.Next(4)];
            return inputs;
        }

        [Test]
        public void LongRandomGamesKeepTheBoardValid()
        {
            var matches = 0;
            for (uint seed = 1; seed <= 20; seed++)
            {
                var g = Game.Create(seed, new[] { 0, 1, 2, 3 });
                var random = new SeededRandom(seed * 7919);
                for (var t = 0; t < 3000; t++)
                {
                    matches += g.Step(RandomInputs(random)).Count;
                    if (g.Dice.Select(d => (d.X, d.Y)).Distinct().Count() != g.Dice.Count
                        || g.Players.Select(p => (p.X, p.Y)).Distinct().Count() != 4
                        || g.Dice.Any(d => d.X < 0 || d.Y < 0 || d.X > 6 || d.Y > 6))
                    {
                        Assert.Fail($"Invalid board with seed {seed} at tick {t}");
                    }
                }
            }
            Assert.That(matches, Is.GreaterThan(0));
        }

        [Test]
        public void ARestoredGameContinuesIdentically()
        {
            var a = Game.Create(42, new[] { 0, 1, 2, 3 });
            var random = new SeededRandom(99);
            for (var t = 0; t < 500; t++) a.Step(RandomInputs(random));
            var b = Game.Read(new BinaryReader(new MemoryStream(Snapshot(a))));
            for (var t = 0; t < 1000; t++)
            {
                var inputs = RandomInputs(random);
                a.Step(inputs);
                b.Step(inputs);
                Assert.That(Snapshot(b).AsSpan().SequenceEqual(Snapshot(a)), Is.True, $"tick {t}");
            }
        }

        [Test]
        public void AShortPressMovesExactlyOnce()
        {
            var runner = new MatchRunner(Board(At(0, 0)));
            runner.Press(0, East);
            runner.Release(0);
            for (var i = 0; i < 40; i++) runner.Step();
            Assert.That(runner.Game.Players[0].X, Is.EqualTo(1));
        }

        [Test]
        public void APressDuringAMoveIsKept()
        {
            var runner = new MatchRunner(Board(At(0, 0)));
            runner.Press(0, East);
            runner.Step();
            runner.Press(0, Direction.South);
            runner.Release(0);
            for (var i = 0; i < 40; i++) runner.Step();
            Assert.That((runner.Game.Players[0].X, runner.Game.Players[0].Y), Is.EqualTo((1, 1)));
        }

        [Test]
        public void HoldingRepeatsUntilReleased()
        {
            var runner = new MatchRunner(Board(At(0, 0)));
            runner.Press(0, East);
            for (var i = 0; i < 100; i++) runner.Step();
            Assert.That(runner.Game.Players[0].X, Is.EqualTo(6));
        }
    }
}
