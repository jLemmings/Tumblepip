using System.Collections.Generic;
using System.Linq;

namespace Tumblepip.Domain
{
    /// <summary>A small board where all dice have to go in a few moves.</summary>
    public sealed class Puzzle
    {
        /// <summary>A match keeps sinking for this many moves.</summary>
        private const int SinkMoves = 4;

        private readonly int _width;
        private readonly int _height;
        private readonly int _playerX;
        private readonly int _playerY;
        private readonly string _dice;

        /// <param name="dice">For each die: column, row, and its top, north and east side.</param>
        /// <param name="solution">The shortest one, as the first letters of the directions.</param>
        private Puzzle(int width, int height, int playerX, int playerY, string dice, string solution)
        {
            _width = width;
            _height = height;
            _playerX = playerX;
            _playerY = playerY;
            _dice = dice;
            Solution = solution;
        }

        /// <summary>
        /// Found by trying random boards and searching for the shortest
        /// solution with these rules. A change to the rules can break them.
        /// </summary>
        public static readonly IReadOnlyList<Puzzle> All = new[]
        {
            new Puzzle(3, 3, 2, 0, "20263 21456", "SWN"),
            new Puzzle(4, 4, 3, 3, "33246 32326", "NWS"),
            new Puzzle(5, 4, 0, 1, "01123 32214", "EES"),
            new Puzzle(4, 3, 3, 2, "32632 12415", "WWNE"),
            new Puzzle(4, 4, 3, 0, "30142 31351 21214", "WSEN"),
            new Puzzle(4, 3, 3, 0, "30456 32214", "WWSEE"),
            new Puzzle(4, 3, 1, 0, "10415 22351 02624", "SSWNE"),
            new Puzzle(3, 3, 2, 0, "20365 00312 10351 21632", "SSWNE"),
            new Puzzle(4, 3, 1, 0, "10564 12142 01263", "SSWNES"),
            new Puzzle(4, 3, 3, 1, "31123 01456 21263 11231", "NWWSWN"),
            new Puzzle(3, 4, 0, 0, "00246 02415 10154 11142", "SENWSES"),
            new Puzzle(4, 4, 2, 3, "23415 10421 30263 20231", "WNENNWS"),
            new Puzzle(5, 4, 0, 1, "01415 30462 21312", "EENESWNW"),
            new Puzzle(4, 3, 0, 1, "20415 01123 30456 32214", "SENESENW"),
            new Puzzle(3, 3, 0, 1, "01624 20312 02415 21312", "SENWNESSE"),
            new Puzzle(5, 3, 2, 2, "22415 10246 01415 32415 20123 21246 11421", "NNESWWNES"),
            new Puzzle(5, 4, 2, 2, "22231 11421 23365 02246 00231 10263", "SENNWWSENW"),
            new Puzzle(4, 3, 0, 0, "00326 11645 20142 31632 30214", "SENESWNEESW"),
            new Puzzle(5, 3, 3, 1, "31123 21564 42246 22645 10231 12312", "WNWSSENENSS"),
            new Puzzle(5, 4, 3, 1, "31365 13231 30214 12214 03135 41456", "WSENENWSEWWW"),
            new Puzzle(3, 4, 2, 1, "21214 03123 20231 12154 02214", "SSWNNESWSENN"),
            new Puzzle(5, 3, 0, 1, "42462 22231 12214 31312 01462 21462", "NEEESSENWWNSW"),
            new Puzzle(4, 4, 0, 2, "02421 13462 32564 00142 03214 33154", "EESENWWNESSWNW"),
            new Puzzle(4, 3, 3, 2, "21214 30365 11312 02541 32462", "NNWWSWSENNWSENE"),
        };

        public string Solution { get; }

        /// <summary>Long solutions are hard to find, so those leave room for detours.</summary>
        public int MaxMoves => Solution.Length + (Solution.Length / 4);

        public Game Start()
        {
            var config = new GameConfig
            {
                Mode = GameMode.Puzzle,
                Width = _width,
                Height = _height,
                SpawnTicks = 0,
                MaxMoves = MaxMoves,
            };
            config.SinkTicks = SinkMoves * config.MoveTicks;
            var dice = _dice.Split(' ').Select((d, i) =>
                new Die(i, d[0] - '0', d[1] - '0', new Orientation(d[2] - '0', d[3] - '0', d[4] - '0')));
            return Game.FromBoard(dice, new[] { new Player(0, _playerX, _playerY) }, config);
        }
    }
}
