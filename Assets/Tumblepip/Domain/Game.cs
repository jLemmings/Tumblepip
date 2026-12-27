using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Tumblepip.Domain
{
    /// <summary>
    /// The rules and the whole state of a game. The same start and the same
    /// inputs per tick always give the same result.
    /// </summary>
    /// <remarks>
    /// Each cell holds at most one die and one player. A player whose cell has
    /// a die stands on it; otherwise they are on the floor.
    /// </remarks>
    public sealed partial class Game
    {
        public const int MaxPlayers = 4;

        /// <summary>Larger boards from the network or a saved game are refused.</summary>
        private const int MaxSize = 16;

        /// <summary><see cref="HeightOf"/> of a die that is fully out.</summary>
        public const int FullHeight = 1000;

        /// <summary>How long before a new die its cell is known. Shorter if dice come faster.</summary>
        public const int WarningTicks = 45;

        private readonly SeededRandom _random;
        private readonly List<Die> _dice = new List<Die>();
        private readonly List<Player> _players = new List<Player>();
        private int _nextDieId;
        private int _spawnIn;

        private Game(GameConfig config, uint seed)
        {
            Config = config;
            _random = new SeededRandom(seed);
        }

        public GameConfig Config { get; }
        public IReadOnlyList<Die> Dice => _dice;
        public IReadOnlyList<Player> Players => _players;
        public int Tick { get; private set; }

        /// <summary>
        /// Where the next die will rise, shortly before it does. Moving a die
        /// there cancels it, and the wait for another one starts again.
        /// </summary>
        public (int X, int Y)? NextDie { get; private set; }

        public int TicksToNextDie => _spawnIn;

        /// <summary>Dice arrive faster at higher levels of an endless game.</summary>
        public int Level => Config.IsVersus ? 1 : 1 + (Tick / Config.LevelTicks);

        public int TicksRemaining => Math.Max(0,
            Config.Mode == GameMode.Countdown ? _clock : Config.VersusTicks - Tick);

        /// <summary>No die can be rolled or pushed any more.</summary>
        public bool IsBoardFull =>
            _dice.Count == Config.Width * Config.Height && _dice.All(d => d.Phase == DiePhase.Solid);

        public bool IsOver => Config.Mode switch
        {
            GameMode.Puzzle => Config.MaxMoves > 0 && (_dice.Count == 0 || (IsWaiting && MovesLeft == 0)),
            GameMode.Blueprint => IsSolved,
            GameMode.Versus or GameMode.Territory or GameMode.Countdown => IsBoardFull || TicksRemaining == 0,
            _ => IsBoardFull,
        };

        /// <summary>A puzzle whose last dice are sinking or gone, or a blueprint with all goals reached.</summary>
        public bool IsSolved => Config.Mode == GameMode.Blueprint
            ? _goals.All(IsReached)
            : Config.Mode == GameMode.Puzzle && Config.MaxMoves > 0 && _dice.All(d => d.Phase == DiePhase.Sinking);

        public int MovesLeft => Math.Max(0, Config.MaxMoves - _players.Sum(p => p.Moves));

        /// <summary>In a puzzle, time stands still until someone moves.</summary>
        public bool IsWaiting => Config.IsCalm && !IsSolved
            && _players.All(p => p.BusyTicks == 0) && _dice.All(d => d.Phase != DiePhase.Moving);

        public int TotalScore => _players.Sum(p => p.Score);

        public static Game Create(uint seed, IReadOnlyList<int> playerIds, GameConfig config = null)
        {
            config ??= new GameConfig();
            var cells = config.Width * config.Height;
            if (config.Width < 2 || config.Height < 2)
                throw new ArgumentException("The board must be at least 2 x 2.", nameof(config));
            if (playerIds.Count < 1 || playerIds.Count > MaxPlayers)
                throw new ArgumentException("There must be 1 to 4 players.", nameof(playerIds));
            if (config.InitialDice < playerIds.Count || config.InitialDice > cells)
                throw new ArgumentException("The dice don't fit the board.", nameof(config));

            var game = new Game(config, seed);
            var right = config.Width - 1;
            var bottom = config.Height - 1;
            var corners = new[] { (0, bottom), (right, 0), (right, bottom), (0, 0) };
            for (var i = 0; i < playerIds.Count; i++)
            {
                var (x, y) = corners[i];
                game._players.Add(new Player(playerIds[i], x, y));
                game.AddDie(x, y, DiePhase.Solid, 0);
            }
            while (game._dice.Count < config.InitialDice)
            {
                game.TryPickEmptyCell(out var x, out var y);
                game.AddDie(x, y, DiePhase.Solid, 0);
            }
            game._spawnIn = game.SpawnInterval();
            game.StartMode();
            return game;
        }

        /// <summary>Starts from a hand-made board without new dice.</summary>
        public static Game FromBoard(IEnumerable<Die> dice, IEnumerable<Player> players, GameConfig config = null)
        {
            var game = new Game(config ?? new GameConfig { SpawnTicks = 0 }, 1);
            game._dice.AddRange(dice);
            game._players.AddRange(players);
            game._nextDieId = game._dice.Count == 0 ? 0 : game._dice.Max(d => d.Id) + 1;
            game._spawnIn = game.SpawnInterval();
            game.StartMode();
            return game;
        }

        public Die DieAt(int x, int y)
        {
            foreach (var d in _dice)
                if (d.X == x && d.Y == y) return d;
            return null;
        }

        public Player PlayerAt(int x, int y)
        {
            foreach (var p in _players)
                if (p.X == x && p.Y == y) return p;
            return null;
        }

        public Player PlayerById(int id)
        {
            foreach (var p in _players)
                if (p.Id == id) return p;
            return null;
        }

        /// <summary>How far a die sticks out of the floor, up to <see cref="FullHeight"/>.</summary>
        public int HeightOf(Die d) => d.Phase switch
        {
            DiePhase.Sinking => d.TicksLeft * FullHeight / Config.SinkTicks,
            DiePhase.Rising => FullHeight - (d.TicksLeft * FullHeight / Config.RiseTicks),
            _ => FullHeight,
        };

        /// <summary>For someone who left the game.</summary>
        public void RemovePlayer(int id)
        {
            _players.RemoveAll(p => p.Id == id);
            // Nobody could win with these cells any more, and the ID may be used again.
            for (var i = 0; i < _owners.Length; i++)
                if (_owners[i] == id + 1) _owners[i] = 0;
        }

        /// <summary>Advances one tick. <paramref name="inputs"/> has the players who want to move.</summary>
        public List<DiceMatched> Step(IReadOnlyDictionary<int, Direction> inputs)
        {
            var matches = new List<DiceMatched>();
            if (IsOver) return matches;
            if (IsWaiting)
            {
                // Without a tick, so that hesitating between moves changes nothing.
                foreach (var p in _players)
                    if (inputs.TryGetValue(p.Id, out var direction)) Move(p, direction);
                return matches;
            }
            Tick++;
            AdvanceMode();
            AdvanceDice(matches);
            foreach (var p in _players)
                if (p.BusyTicks > 0) p.BusyTicks--;
            // Rotate who goes first, so nobody always wins a race for a cell.
            var mayMove = Config.Mode != GameMode.Puzzle || Config.MaxMoves == 0 || (MovesLeft > 0 && !IsSolved);
            for (var i = 0; mayMove && i < _players.Count; i++)
            {
                var p = _players[(i + Tick) % _players.Count];
                if (p.BusyTicks == 0 && inputs.TryGetValue(p.Id, out var direction)) Move(p, direction);
            }
            Spawn();
            return matches;
        }

        private void AdvanceDice(List<DiceMatched> matches)
        {
            var landed = new List<Die>();
            foreach (var d in _dice)
            {
                if (d.Phase == DiePhase.Solid || --d.TicksLeft > 0 || d.Phase == DiePhase.Sinking) continue;
                if (d.Phase == DiePhase.Moving) landed.Add(d);
                d.Phase = DiePhase.Solid;
            }
            _dice.RemoveAll(d => d.Phase == DiePhase.Sinking && d.TicksLeft <= 0);
            foreach (var d in landed)
            {
                // An earlier landing in this tick may already have matched it.
                if (d.Phase == DiePhase.Solid) Resolve(d, matches);
            }
        }

        private void Move(Player p, Direction dir)
        {
            p.Heading = dir;
            var x = p.X + dir.Dx();
            var y = p.Y + dir.Dy();
            var under = DieAt(p.X, p.Y);
            var kind = KindOf(p, dir, under != null && under.Phase == DiePhase.Solid);
            if (kind == MoveKind.None) return;
            var target = DieAt(x, y);
            if (kind == MoveKind.Roll)
            {
                if (target != null) _dice.Remove(target);
                under.Orientation = under.Orientation.Roll(dir);
                StartMoving(under, x, y, p, rolled: true);
            }
            else if (kind == MoveKind.Push) StartMoving(target, x + dir.Dx(), y + dir.Dy(), p, rolled: false);
            MoveTo(p, x, y);
        }

        /// <summary>
        /// What a move would do once the current one is over, and the number
        /// that a roll brings up or that is on the die ahead. 0 is the floor.
        /// </summary>
        public (MoveKind Kind, int Number) Preview(Player p, Direction dir)
        {
            var under = DieAt(p.X, p.Y);
            var kind = KindOf(p, dir, under != null && (under.Phase == DiePhase.Solid || under.Phase == DiePhase.Moving));
            return (kind, kind == MoveKind.Roll ? under.Orientation.Roll(dir).Top : DieAt(p.X + dir.Dx(), p.Y + dir.Dy())?.Top ?? 0);
        }

        /// <param name="canRoll">Whether the player stands on a die that can roll.</param>
        private MoveKind KindOf(Player p, Direction dir, bool canRoll)
        {
            var x = p.X + dir.Dx();
            var y = p.Y + dir.Dy();
            if (!InBounds(x, y) || PlayerAt(x, y) != null) return MoveKind.None;
            var target = DieAt(x, y);
            if (target == null || (canRoll && CanCrush(target))) return canRoll ? MoveKind.Roll : MoveKind.Walk;
            if (target.Phase == DiePhase.Moving) return MoveKind.None;

            // Stepping down is always possible, climbing up to half a die.
            var under = DieAt(p.X, p.Y);
            var from = under == null ? 0 : HeightOf(under);
            if (HeightOf(target) - from <= FullHeight / 2) return MoveKind.Walk;

            // Too tall to climb: push it if there is room behind.
            var behindX = x + dir.Dx();
            var behindY = y + dir.Dy();
            return under == null && target.Phase == DiePhase.Solid && InBounds(behindX, behindY)
                && DieAt(behindX, behindY) == null && PlayerAt(behindX, behindY) == null ? MoveKind.Push : MoveKind.None;
        }

        /// <summary>A new die that is at most half out disappears under one that rolls over it.</summary>
        private bool CanCrush(Die d) => d.Phase == DiePhase.Rising && HeightOf(d) <= FullHeight / 2;

        private void StartMoving(Die d, int x, int y, Player by, bool rolled)
        {
            d.X = x;
            d.Y = y;
            d.Phase = DiePhase.Moving;
            d.TicksLeft = Config.MoveTicks;
            d.MovedBy = by.Id;
            d.Heading = by.Heading;
            d.Rolled = rolled;
        }

        private void MoveTo(Player p, int x, int y)
        {
            p.X = x;
            p.Y = y;
            p.BusyTicks = Config.MoveTicks;
            p.Moves++;
        }

        /// <summary>Looks for a match around a die that has just landed.</summary>
        private void Resolve(Die landed, List<DiceMatched> matches)
        {
            if (Config.Mode == GameMode.Blueprint) return;
            List<Die> matched;
            int chain;
            if (landed.Top == 1)
            {
                // A 1 beside other sinking dice clears every other 1.
                if (!Neighbours(landed).Any(d => d.Phase == DiePhase.Sinking && d.Top != 1)) return;
                matched = _dice.Where(d => d != landed && d.Top == 1 && d.Phase == DiePhase.Solid).ToList();
                chain = 1;
            }
            else
            {
                var group = GroupOf(landed);
                var previous = group.Where(d => d.Phase == DiePhase.Sinking)
                    .Select(d => d.Chain).DefaultIfEmpty(0).Max();
                if (previous == 0 && group.Count < landed.Top) return;
                matched = group.Where(d => d.Phase == DiePhase.Solid).ToList();
                chain = previous + 1;
            }
            if (matched.Count == 0) return;

            foreach (var d in matched)
            {
                d.Phase = DiePhase.Sinking;
                d.TicksLeft = Config.SinkTicks;
                d.Chain = chain;
            }
            var points = landed.Top * matched.Count * chain;
            var player = PlayerById(landed.MovedBy);
            if (player != null)
            {
                player.Score += points;
                player.BestChain = Math.Max(player.BestChain, chain);
            }
            var before = player == null ? 0 : ScoreOf(player);
            var seconds = ApplyMatch(player, landed.Top, matched, chain);
            if (Config.Mode == GameMode.Territory && player != null) points = ScoreOf(player) - before;
            matches.Add(new DiceMatched(landed.MovedBy, landed.X, landed.Y,
                matched.Select(d => d.Id).ToList(), chain, points, seconds));
        }

        /// <summary>Connected solid or sinking dice with the same number on top.</summary>
        private List<Die> GroupOf(Die start)
        {
            var group = new List<Die> { start };
            for (var i = 0; i < group.Count; i++)
            {
                foreach (var d in Neighbours(group[i]))
                {
                    if (d.Top == start.Top && (d.Phase == DiePhase.Solid || d.Phase == DiePhase.Sinking)
                        && !group.Contains(d))
                    {
                        group.Add(d);
                    }
                }
            }
            return group;
        }

        private IEnumerable<Die> Neighbours(Die d) =>
            Directions.All.Select(dir => DieAt(d.X + dir.Dx(), d.Y + dir.Dy())).Where(n => n != null);

        private bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Config.Width && y < Config.Height;

        private void Spawn()
        {
            if (Config.SpawnTicks == 0) return;
            _spawnIn--;
            var isCancelled = NextDie != null && DieAt(NextDie.Value.X, NextDie.Value.Y) != null;
            if (_spawnIn <= WarningTicks && NextDie == null)
                NextDie = TryPickEmptyCell(out var x, out var y) ? (x, y) : ((int, int)?)null;
            if (_spawnIn > 0 && !isCancelled) return;
            _spawnIn = SpawnInterval();
            if (NextDie != null && !isCancelled) AddDie(NextDie.Value.X, NextDie.Value.Y, DiePhase.Rising, Config.RiseTicks);
            NextDie = null;
            if (_extraDice > 0) _extraDice--;
        }

        private int SpawnInterval()
        {
            // The first one comes from the interval that is already running.
            if (_extraDice > 1) return PenaltyTicks;
            var ticks = Math.Max(Config.SpawnTicks - ((Level - 1) * 6), Config.SpawnTicks * 3 / 8);
            ticks = ticks * 2 / (Math.Max(1, _players.Count) + 1);
            // Refill quickly after a big clear.
            return _dice.Count < Config.Width * Config.Height / 4 ? ticks / 3 : ticks;
        }

        private bool TryPickEmptyCell(out int x, out int y)
        {
            var empty = new List<(int X, int Y)>();
            for (var row = 0; row < Config.Height; row++)
                for (var column = 0; column < Config.Width; column++)
                    if (DieAt(column, row) == null) empty.Add((column, row));
            (x, y) = empty.Count == 0 ? (0, 0) : empty[_random.Next(empty.Count)];
            return empty.Count > 0;
        }

        private void AddDie(int x, int y, DiePhase phase, int ticks) =>
            _dice.Add(new Die(_nextDieId++, x, y,
                Orientation.All[_random.Next(Orientation.All.Count)], phase, ticks));

        /// <summary>The complete state, which the host sends to the other players.</summary>
        public void Write(BinaryWriter w)
        {
            Config.Write(w);
            w.Write(_random.State);
            w.Write(Tick);
            w.Write(_nextDieId);
            w.Write(_spawnIn);
            w.Write(NextDie.HasValue);
            w.Write((byte)(NextDie?.X ?? 0));
            w.Write((byte)(NextDie?.Y ?? 0));
            w.Write((byte)_players.Count);
            foreach (var p in _players) p.Write(w);
            w.Write((byte)_dice.Count);
            foreach (var d in _dice) d.Write(w);
            WriteMode(w);
        }

        /// <summary>
        /// Throws an <see cref="IOException"/> or a <see cref="FormatException"/>
        /// if no real game can look like this.
        /// </summary>
        public static Game Read(BinaryReader r)
        {
            var game = new Game(GameConfig.Read(r), r.ReadUInt32())
            {
                Tick = r.ReadInt32(),
                _nextDieId = r.ReadInt32(),
                _spawnIn = r.ReadInt32(),
            };
            var hasNext = r.ReadBoolean();
            var next = (r.ReadByte(), r.ReadByte());
            if (hasNext) game.NextDie = next;
            for (var n = r.ReadByte(); n > 0; n--) game._players.Add(Player.Read(r));
            for (var n = r.ReadByte(); n > 0; n--) game._dice.Add(Die.Read(r));
            game.ReadMode(r);
            if (!game.IsPossible()) throw new FormatException("Not a possible game.");
            return game;
        }

        private bool IsPossible() =>
            Config.IsPossible(MaxSize) && Tick >= 0
            && (NextDie == null || InBounds(NextDie.Value.X, NextDie.Value.Y))
            && _players.Count <= MaxPlayers && _players.Select(p => p.Id).Distinct().Count() == _players.Count
            && _players.All(p => p.Id < MaxPlayers && InBounds(p.X, p.Y) && p.Heading <= Direction.West)
            && _dice.Count <= Config.Width * Config.Height
            && _dice.All(d => InBounds(d.X, d.Y) && d.Heading <= Direction.West && d.Phase <= DiePhase.Sinking
                && Orientation.All.Contains(d.Orientation))
            && _goals.All(g => InBounds(g.X, g.Y))
            && _owners.All(o => o <= MaxPlayers);
    }
}
