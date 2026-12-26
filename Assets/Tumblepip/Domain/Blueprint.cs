using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Tumblepip.Domain
{
    /// <summary>
    /// A generated puzzle: roll the dice until the right numbers are on the
    /// marked cells. The same level is the same on every phone.
    /// </summary>
    /// <remarks>
    /// It tries all moves from a random board, nearest first, and picks goals
    /// that can't be reached sooner. So every level can be solved, and
    /// <see cref="Solution"/> is as short as possible.
    /// </remarks>
    public sealed class Blueprint
    {
        /// <summary>Keeps the search short on slow phones.</summary>
        private const int MaxStates = 40000;

        private static readonly int[,] Rolls = BuildRolls();

        private readonly int _size;
        private readonly int[] _dice;
        private readonly List<Goal> _goals;

        private Blueprint(int level, int size, int[] dice, List<Goal> goals, string solution)
        {
            Level = level;
            _size = size;
            _dice = dice;
            _goals = goals;
            Solution = solution;
        }

        /// <summary>Counts from 1, without an end.</summary>
        public int Level { get; }

        /// <summary>The first letters of the directions.</summary>
        public string Solution { get; }

        public Game Start() => Game.FromBlueprint(_size, _size,
            _dice.Select((d, i) => new Die(i, d / 24 % _size, d / 24 / _size, Orientation.All[d % 24])),
            new Player(0, _dice[0] / 24 % _size, _dice[0] / 24 / _size), _goals);

        public static Blueprint Create(int level)
        {
            var count = level < 5 ? 1 : level < 20 ? 2 : 3;
            var size = level < 3 ? 3 : level < 40 ? 4 : 5;
            var depth = level < 5 ? level + 2 : level < 20 ? 5 + ((level - 5) / 2) : 8 + ((level - 20) / 4);
            // Spread out, because similar seeds would give similar boards.
            var random = new SeededRandom(unchecked((uint)level * 2654435761u));

            // A die is its cell * 24 + its orientation. Pip stands on the first one.
            var dice = new int[count];
            for (var i = 0; i < count; i++)
            {
                int cell;
                do cell = random.Next(size * size);
                while (dice.Take(i).Any(d => d / 24 == cell));
                dice[i] = (cell * 24) + random.Next(24);
            }

            var states = new List<int[]> { dice };
            var cameFrom = new List<(int State, int Direction)> { (-1, 0) };
            var known = new HashSet<ulong> { KeyOf(dice) };
            var goalsKnown = new HashSet<ulong> { GoalsOf(dice) };
            var farthest = new List<int>();
            int layerStart = 0, layerEnd = 1;
            for (var d = 0; d < depth && layerStart < layerEnd && states.Count < MaxStates; d++)
            {
                var found = new List<int>();
                for (var s = layerStart; s < layerEnd && states.Count < MaxStates; s++)
                {
                    for (var direction = 0; direction < 4; direction++)
                    {
                        var next = Move(states[s], direction, size);
                        if (next == null || !known.Add(KeyOf(next))) continue;
                        states.Add(next);
                        cameFrom.Add((s, direction));
                        if (goalsKnown.Add(GoalsOf(next))) found.Add(states.Count - 1);
                    }
                }
                if (found.Count > 0) farthest = found;
                layerStart = layerEnd;
                layerEnd = states.Count;
            }

            // Better if no die is in its place from the start.
            var start = new HashSet<int>(dice.Select(GoalOf));
            var better = farthest.Where(s => !states[s].Any(d => start.Contains(GoalOf(d)))).ToList();
            var choices = better.Count > 0 ? better : farthest;
            var chosen = choices[random.Next(choices.Count)];
            var goals = states[chosen].Select(d =>
                new Goal(d / 24 % size, d / 24 / size, Orientation.All[d % 24].Top)).ToList();
            var solution = new StringBuilder();
            for (var s = chosen; cameFrom[s].State >= 0; s = cameFrom[s].State)
                solution.Insert(0, "NESW"[cameFrom[s].Direction]);
            return new Blueprint(level, size, dice, goals, solution.ToString());
        }

        /// <summary>Pip rolls the die underfoot or walks onto the next one. Null at the edge.</summary>
        private static int[] Move(int[] dice, int direction, int size)
        {
            var cell = dice[0] / 24;
            var dir = Directions.All[direction];
            int x = (cell % size) + dir.Dx(), y = (cell / size) + dir.Dy();
            if (x < 0 || y < 0 || x >= size || y >= size) return null;
            var target = (y * size) + x;
            var next = (int[])dice.Clone();
            for (var i = 1; i < dice.Length; i++)
            {
                if (dice[i] / 24 != target) continue;
                (next[0], next[i]) = (next[i], next[0]);
                return next;
            }
            next[0] = (target * 24) + Rolls[dice[0] % 24, direction];
            return next;
        }

        /// <summary>The same for boards that only differ in the order of the other dice.</summary>
        private static ulong KeyOf(int[] dice) =>
            Pack(dice.Skip(1), 1024) * 1024 + (ulong)dice[0];

        private static ulong GoalsOf(int[] dice) => Pack(dice.Select(GoalOf), 1024);

        private static int GoalOf(int die) => (die / 24 * 7) + Orientation.All[die % 24].Top;

        private static ulong Pack(IEnumerable<int> numbers, ulong radix) =>
            numbers.OrderBy(n => n).Aggregate(0ul, (all, n) => (all * radix) + (ulong)n);

        private static int[,] BuildRolls()
        {
            var all = Orientation.All.ToList();
            var rolls = new int[24, 4];
            for (var o = 0; o < 24; o++)
                for (var d = 0; d < 4; d++) rolls[o, d] = all.IndexOf(all[o].Roll(Directions.All[d]));
            return rolls;
        }
    }
}
