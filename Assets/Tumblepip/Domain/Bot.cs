using System;
using System.Collections.Generic;

namespace Tumblepip.Domain
{
    public enum BotLevel : byte
    {
        Easy,
        Medium,
        Hard,
    }

    /// <summary>
    /// A player that the computer moves. It tries all ways to go for a few
    /// moves and follows the one that gives the most points or cells per move.
    /// </summary>
    /// <remarks>
    /// It looks at the board as it is now and ignores what others may do, which
    /// also makes it beatable. The same seed gives the same decisions.
    /// </remarks>
    public sealed class Bot
    {
        private readonly int _playerId;
        private readonly SeededRandom _random;
        private readonly int _depth;
        private readonly int _pause;
        private readonly int _mistakes;
        private readonly Queue<Direction> _plan = new Queue<Direction>();
        private int _wait;
        private int _expectedCell = -1;

        // The board while planning.
        private Game _game;
        private int _width;
        private int _height;
        private int _ticksPerMove;
        private Cell[] _cells;
        private bool[] _occupied;
        private int[] _group;
        private bool[] _inGroup;
        private Direction[] _path;
        private Direction[] _best;
        private int _bestLength;
        private double _bestValue;

        public Bot(int playerId, BotLevel level, uint seed)
        {
            _playerId = playerId;
            _random = new SeededRandom(seed);
            // How many moves it plans, how long it hesitates before each (in
            // ticks), and how many of 100 moves are random.
            (_depth, _pause, _mistakes) = level switch
            {
                BotLevel.Easy => (3, 18, 25),
                BotLevel.Medium => (5, 9, 8),
                _ => (6, 2, 0),
            };
            _wait = _pause;
        }

        /// <summary>Call before every tick. Null while it has nothing to press.</summary>
        public Direction? Think(Game game)
        {
            var me = game.PlayerById(_playerId);
            if (me == null) return null;
            if (me.BusyTicks > 1)
            {
                _wait = _pause;
                return null;
            }
            if (_wait > 0)
            {
                _wait--;
                return null;
            }
            // Try again soon if this move turns out to be blocked.
            _wait = _pause + 2;
            var cell = (me.Y * game.Config.Width) + me.X;
            if (_plan.Count == 0 || cell != _expectedCell) Plan(game, me);
            if (_plan.Count == 0 || _random.Next(100) < _mistakes)
            {
                _plan.Clear();
                return Directions.All[_random.Next(4)];
            }
            var direction = _plan.Dequeue();
            _expectedCell = cell + direction.Dx() + (direction.Dy() * game.Config.Width);
            return direction;
        }

        private void Plan(Game game, Player me)
        {
            _plan.Clear();
            _game = game;
            _width = game.Config.Width;
            _height = game.Config.Height;
            _ticksPerMove = game.Config.MoveTicks + _pause;
            var size = _width * _height;
            if (_cells == null || _cells.Length != size)
            {
                _cells = new Cell[size];
                _occupied = new bool[size];
                _group = new int[size];
                _inGroup = new bool[size];
                _path = new Direction[_depth];
                _best = new Direction[_depth];
            }
            Array.Clear(_cells, 0, size);
            Array.Clear(_occupied, 0, size);
            foreach (var d in game.Dice)
            {
                _cells[(d.Y * _width) + d.X] = new Cell
                {
                    Kind = d.Phase == DiePhase.Solid ? Kind.Solid
                        : d.Phase == DiePhase.Sinking ? Kind.Sinking
                        : d.Phase == DiePhase.Rising ? Kind.Rising : Kind.Moving,
                    Orientation = d.Orientation,
                    Height = game.HeightOf(d),
                    TicksLeft = d.TicksLeft,
                    Chain = d.Chain,
                };
            }
            foreach (var p in game.Players)
                if (p.Id != _playerId) _occupied[(p.Y * _width) + p.X] = true;
            _bestLength = 0;
            _bestValue = 0;
            Search(me.X, me.Y, 0);
            for (var i = 0; i < _bestLength; i++) _plan.Enqueue(_best[i]);
        }

        private void Search(int x, int y, int steps)
        {
            if (steps == _depth) return;
            var here = (y * _width) + x;
            // Otherwise equal plans would always go north first.
            var first = steps == 0 ? _random.Next(4) : 0;
            for (var i = 0; i < 4; i++)
            {
                var dir = Directions.All[(i + first) % 4];
                int nextX = x + dir.Dx(), nextY = y + dir.Dy();
                if (!InBounds(nextX, nextY)) continue;
                var next = (nextY * _width) + nextX;
                if (_occupied[next]) continue;
                _path[steps] = dir;
                var under = _cells[here];
                var target = _cells[next];
                var canCrush = target.Kind == Kind.Rising && under.Kind == Kind.Solid && target.Height <= Game.FullHeight / 2;
                if (target.Kind == Kind.Empty || canCrush)
                {
                    if (under.Kind != Kind.Solid)
                    {
                        Search(nextX, nextY, steps + 1);
                        continue;
                    }
                    _cells[here] = default;
                    _cells[next] = under.Rolled(dir);
                    if (!Rate(next, steps + 1)) Search(nextX, nextY, steps + 1);
                    _cells[next] = target;
                    _cells[here] = under;
                }
                else if (target.Kind == Kind.Moving)
                {
                    continue;
                }
                else if (target.Height - under.Height <= Game.FullHeight / 2)
                {
                    Search(nextX, nextY, steps + 1);
                }
                else if (under.Kind == Kind.Empty && target.Kind == Kind.Solid)
                {
                    int behindX = nextX + dir.Dx(), behindY = nextY + dir.Dy();
                    if (!InBounds(behindX, behindY)) continue;
                    var behind = (behindY * _width) + behindX;
                    if (_cells[behind].Kind != Kind.Empty || _occupied[behind]) continue;
                    _cells[next] = default;
                    _cells[behind] = target;
                    if (!Rate(behind, steps + 1)) Search(nextX, nextY, steps + 1);
                    _cells[behind] = default;
                    _cells[next] = target;
                }
            }
        }

        /// <summary>Compares the plan so far with the best one. Returns whether it ends in a match.</summary>
        private bool Rate(int landed, int steps)
        {
            var points = PointsFor(landed, steps, out var progress);
            if (_game.Order is Order order && order.Number == _cells[landed].Orientation.Top)
            {
                points *= 3;
                progress *= 3;
            }
            // Something that only gets closer to a match is better than nothing.
            var value = (points > 0 ? points : progress * 0.2) / steps;
            if (value > _bestValue)
            {
                _bestValue = value;
                _bestLength = steps;
                Array.Copy(_path, _best, steps);
            }
            return points > 0;
        }

        /// <summary>In Territory, cells that change hands. Those of others count twice.</summary>
        private double GainAt(int cell)
        {
            var owner = _game.OwnerOf(cell % _width, cell / _width);
            return owner == _playerId ? 0 : owner < 0 ? 1 : 2;
        }

        private double PointsFor(int landed, int steps, out double progress)
        {
            progress = 0;
            var isTerritory = _game.Config.Mode == GameMode.Territory;
            var top = _cells[landed].Orientation.Top;
            if (top == 1)
            {
                double others = 0;
                for (var i = 0; i < _cells.Length; i++)
                    if (i != landed && _cells[i].Kind == Kind.Solid && _cells[i].Orientation.Top == 1)
                        others += isTerritory ? 0.1 + GainAt(i) : 1;
                foreach (var d in Directions.All)
                {
                    var n = Neighbour(landed, d);
                    if (n >= 0 && StillSinking(n, steps) && _cells[n].Orientation.Top != 1) return others;
                }
                return 0;
            }
            Array.Clear(_inGroup, 0, _inGroup.Length);
            var count = 1;
            _group[0] = landed;
            _inGroup[landed] = true;
            int solid = 0, chain = 0;
            for (var i = 0; i < count; i++)
            {
                var cell = _group[i];
                if (_cells[cell].Kind == Kind.Solid) solid++;
                else chain = Math.Max(chain, _cells[cell].Chain);
                foreach (var d in Directions.All)
                {
                    var n = Neighbour(cell, d);
                    if (n < 0 || _inGroup[n] || _cells[n].Orientation.Top != top) continue;
                    if (_cells[n].Kind != Kind.Solid && !StillSinking(n, steps)) continue;
                    _inGroup[n] = true;
                    _group[count++] = n;
                }
            }
            if (chain > 0 || count >= top)
            {
                if (!isTerritory) return top * solid * (chain + 1);
                // A match without new cells is still better than none.
                var gain = 0.1;
                for (var i = 0; i < count; i++)
                    if (_cells[_group[i]].Kind == Kind.Solid) gain += GainAt(_group[i]) * (chain > 0 ? 2.5 : 1);
                return gain;
            }
            progress = (double)count / top;
            return 0;
        }

        private bool StillSinking(int cell, int steps) =>
            _cells[cell].Kind == Kind.Sinking && _cells[cell].TicksLeft > steps * _ticksPerMove;

        private int Neighbour(int cell, Direction d)
        {
            int x = (cell % _width) + d.Dx(), y = (cell / _width) + d.Dy();
            return InBounds(x, y) ? (y * _width) + x : -1;
        }

        private bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < _width && y < _height;

        private enum Kind : byte
        {
            Empty,
            Solid,
            Sinking,
            Rising,
            Moving,
        }

        private struct Cell
        {
            public Kind Kind;
            public Orientation Orientation;
            public int Height;
            public int TicksLeft;
            public int Chain;

            public Cell Rolled(Direction d)
            {
                var cell = this;
                cell.Orientation = Orientation.Roll(d);
                return cell;
            }
        }
    }
}
