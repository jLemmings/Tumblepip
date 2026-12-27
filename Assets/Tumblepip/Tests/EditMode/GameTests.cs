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
        public void ThePreviewIsWhatHappens()
        {
            var seen = new HashSet<MoveKind>();
            for (uint seed = 1; seed <= 30; seed++)
            {
                var g = Game.Create(seed, new[] { 0 }, GameConfig.For(GameMode.Endless));
                var random = new System.Random((int)seed);
                var pip = g.Players[0];
                for (var i = 0; i < 1500 && !g.IsOver; i++)
                {
                    if (pip.BusyTicks > 0)
                    {
                        g.Step(Nothing);
                        continue;
                    }
                    var direction = (Direction)random.Next(4);
                    // Only what stays the same during the coming tick can be compared.
                    var before = g.Preview(pip, direction);
                    var copy = Game.Read(new BinaryReader(new MemoryStream(Snapshot(g))));
                    copy.Step(Nothing);
                    var after = copy.Preview(copy.Players[0], direction);
                    var moves = pip.Moves;
                    var from = (pip.X, pip.Y);
                    g.Step(new Dictionary<int, Direction> { [0] = direction });
                    if (before != after) continue;
                    seen.Add(before.Kind);
                    Assert.That(pip.Moves > moves, Is.EqualTo(before.Kind != MoveKind.None));
                    if (before.Kind == MoveKind.Roll) Assert.That(g.DieAt(pip.X, pip.Y).Top, Is.EqualTo(before.Number));
                    if (before.Kind == MoveKind.Push)
                        Assert.That(g.DieAt(pip.X + direction.Dx(), pip.Y + direction.Dy()).Top, Is.EqualTo(before.Number));
                    if (before.Kind == MoveKind.None) Assert.That((pip.X, pip.Y), Is.EqualTo(from));
                }
            }
            Assert.That(seen, Is.EquivalentTo(Enum.GetValues(typeof(MoveKind))));
        }

        [Test]
        public void ADieOnTheMoveAlreadyShowsWhatComesNext()
        {
            var g = Board(At(1, 1), new Die(1, 1, 1, Orientation.Initial));
            g.Step(new Dictionary<int, Direction> { [0] = East });
            Assert.That(g.DieAt(2, 1).Phase, Is.EqualTo(DiePhase.Moving));
            Assert.That(g.Preview(g.Players[0], East), Is.EqualTo((MoveKind.Roll, Orientation.Initial.Roll(East).Roll(East).Top)));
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
        public void NewDiceRiseWhereTheyWereAnnounced()
        {
            var g = Game.Create(5, new[] { 0 });
            var announced = 0;
            for (var rounds = 0; rounds < 10; announced = 0, rounds++)
            {
                var count = g.Dice.Count;
                var next = g.NextDie;
                while (g.Dice.Count == count)
                {
                    next = g.NextDie;
                    if (next != null) announced++;
                    g.Step(Nothing);
                }
                Assert.That((g.Dice.Last().X, g.Dice.Last().Y), Is.EqualTo(next));
                Assert.That(announced, Is.EqualTo(Game.WarningTicks));
                Assert.That(g.NextDie, Is.Null);
            }
        }

        [Test]
        public void ADieOnTheAnnouncedCellCancelsTheNewOne()
        {
            var g = Game.FromBoard(new[] { Solid(0, 0, 0, 2), Solid(1, 0, 1, 3), Solid(2, 1, 1, 4) }, At(0, 0),
                new GameConfig { Width = 3, Height = 2, SpawnTicks = 200 });
            // Until it is announced to the east of the player.
            while (g.NextDie != (1, 0)) g.Step(Nothing);
            var count = g.Dice.Count;
            g.Step(new Dictionary<int, Direction> { [0] = East });
            Assert.That(g.NextDie, Is.Null);
            for (var i = 0; i < 100; i++) g.Step(Nothing);
            Assert.That((g.Dice.Count, g.NextDie), Is.EqualTo((count, ((int, int)?)null)));
        }

        private static Die Rising(int id, int x, int y, int ticks) =>
            new Die(id, x, y, Showing(5), DiePhase.Rising, ticks);

        [Test]
        public void RollingOverARisingDieRemovesIt()
        {
            var g = Board(At(0, 0), Solid(0, 0, 0, 2), Rising(1, 1, 0, 40));
            MoveEast(g);
            Assert.That(g.Dice.Select(d => (d.Id, d.X)), Is.EqualTo(new[] { (0, 1) }));
        }

        [Test]
        public void PipWalksOntoADieThatIsMoreThanHalfOut()
        {
            var g = Board(At(0, 0), Solid(0, 0, 0, 2), Rising(1, 1, 0, 20));
            MoveEast(g);
            Assert.That(g.Dice.Select(d => (d.Id, d.X)), Is.EqualTo(new[] { (0, 0), (1, 1) }));
            Assert.That(g.Players[0].X, Is.EqualTo(1));
        }

        [Test]
        public void FromTheFloorPipStepsOntoARisingDie()
        {
            var g = Board(At(0, 0), Rising(1, 1, 0, 40));
            MoveEast(g);
            Assert.That((g.Dice.Count, g.Players[0].X), Is.EqualTo((1, 1)));
        }

        [TestCase(GameMode.Endless)]
        [TestCase(GameMode.Versus)]
        [TestCase(GameMode.Territory)]
        [TestCase(GameMode.Countdown)]
        [TestCase(GameMode.Orders)]
        public void ARestoredGameContinuesIdentically(GameMode mode)
        {
            var a = Game.Create(42, new[] { 0, 1, 2, 3 }, GameConfig.For(mode));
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

        private static Game Board(GameMode mode, params Die[] dice) =>
            Game.Read(new BinaryReader(new MemoryStream(Snapshot(
                Game.FromBoard(dice, At(0, 0), new GameConfig { Mode = mode, SpawnTicks = 0 })))));

        [Test]
        public void SinkingDiceColourTheirCells()
        {
            var g = Board(GameMode.Territory, new Die(0, 0, 0, RollsTo(2)), Solid(1, 2, 0, 2));
            Assert.That(g.OwnerOf(1, 0), Is.EqualTo(-1));
            MoveEast(g);
            Assert.That((g.OwnerOf(1, 0), g.OwnerOf(2, 0), g.OwnerOf(1, 1)), Is.EqualTo((0, 0, -1)));
            Assert.That(g.ScoreOf(g.Players[0]), Is.EqualTo(2));
            g.RemovePlayer(0);
            Assert.That(g.OwnerOf(1, 0), Is.EqualTo(-1));
        }

        [Test]
        public void AChainAlsoColoursTheCellsAround()
        {
            var g = Board(GameMode.Territory, new Die(0, 0, 0, RollsTo(3)), Sinking(1, 2, 0, 3));
            Assert.That(MoveEast(g).Single().Points, Is.EqualTo(4));
            Assert.That((g.OwnerOf(0, 0), g.OwnerOf(1, 0), g.OwnerOf(2, 0), g.OwnerOf(1, 1)), Is.EqualTo((0, 0, 0, 0)));
            Assert.That(g.ScoreOf(g.Players[0]), Is.EqualTo(4));
        }

        [Test]
        public void InCountdownMatchesAddTimeUpToTheLimit()
        {
            var g = Game.Create(3, new[] { 0 }, GameConfig.For(GameMode.Countdown));
            var bot = new Bot(0, BotLevel.Hard, 1);
            var runner = new MatchRunner(g);
            var gained = 0;
            while (!g.IsOver)
            {
                var before = g.TicksRemaining;
                if (bot.Think(g) is Direction d)
                {
                    runner.Press(0, d);
                    runner.Release(0);
                }
                var seconds = runner.Step().Sum(m => m.Seconds);
                Assert.That(g.TicksRemaining,
                    Is.EqualTo(Math.Min(GameConfig.CountdownTicks, before - 1 + (seconds * GameConfig.TicksPerSecond))));
                gained += seconds;
            }
            Assert.That(gained, Is.GreaterThan(0));
        }

        [Test]
        public void ALateOrderBringsExtraDice()
        {
            var g = Game.Create(1, new[] { 0 }, new GameConfig { Mode = GameMode.Orders, SpawnTicks = 60000 });
            var dice = g.Dice.Count;
            var order = g.Order.Value;
            for (var i = 0; i < order.Ticks; i++) g.Step(Nothing);
            Assert.That((g.OrdersMissed, g.OrdersDone, g.Order.Value.Sunk), Is.EqualTo((1, 0, 0)));
            for (var i = 0; i < 300; i++) g.Step(Nothing);
            Assert.That(g.Dice.Count, Is.EqualTo(dice + Game.Penalty));
        }

        [Test]
        public void AnOrderIsDoneWithTheRightDice()
        {
            var g = Game.Create(2, new[] { 0 }, GameConfig.For(GameMode.Orders));
            var bot = new Bot(0, BotLevel.Hard, 1);
            var runner = new MatchRunner(g);
            while (g.OrdersDone == 0 && !g.IsOver)
            {
                var order = g.Order.Value;
                var score = g.TotalScore;
                if (bot.Think(g) is Direction d)
                {
                    runner.Press(0, d);
                    runner.Release(0);
                }
                var tops = g.Dice.ToDictionary(x => x.Id, x => x);
                var sunk = runner.Step().Where(m => tops[m.DieIds[0]].Top == order.Number).Sum(m => m.DieIds.Count);
                if (g.OrdersDone > 0) Assert.That(g.TotalScore, Is.GreaterThanOrEqualTo(score + order.Bonus));
                else if (g.OrdersMissed == 0) Assert.That(g.Order.Value.Sunk, Is.EqualTo(order.Sunk + sunk));
            }
            Assert.That(g.OrdersDone, Is.EqualTo(1));
        }

        [Test]
        public void DamagedModeDataIsRefused()
        {
            var orders = Snapshot(Game.Create(2, new[] { 0 }, GameConfig.For(GameMode.Orders)));
            // The number is the first of the 7 + 12 bytes at the end.
            orders[orders.Length - 19] = 9;
            Assert.Throws<FormatException>(() => Game.Read(new BinaryReader(new MemoryStream(orders))));
            var cells = Snapshot(Game.Create(2, new[] { 0 }, GameConfig.For(GameMode.Territory)));
            Assert.Throws<EndOfStreamException>(() =>
                Game.Read(new BinaryReader(new MemoryStream(cells, 0, cells.Length - 5))));
            var goals = Snapshot(Blueprint.Create(1).Start());
            goals[goals.Length - 1] = 0;
            Assert.Throws<FormatException>(() => Game.Read(new BinaryReader(new MemoryStream(goals))));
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
