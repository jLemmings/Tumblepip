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

        /// <summary>From this one on, the puzzles start short again.</summary>
        public const int SecondPart = 24;

        /// <summary>
        /// Found by trying random boards and searching for the shortest
        /// solution with these rules. A change to the rules can break them.
        /// Phones remember the solved ones by their place, so add new ones at the end.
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

            new Puzzle(4, 3, 1, 0, "10312 01263 12231 20142 02263", "ESWNW"),
            new Puzzle(5, 3, 2, 1, "21462 31632 10263", "ENWSW"),
            new Puzzle(4, 3, 1, 0, "10326 12456 22231", "ESSWN"),
            new Puzzle(3, 3, 0, 0, "00462 11456 22312 10415 01123", "SSEENN"),
            new Puzzle(4, 4, 3, 3, "33123 10231 11246 21421", "NWWNES"),
            new Puzzle(5, 3, 3, 0, "30135 02365 12541 01326", "WWSSEN"),
            new Puzzle(4, 3, 2, 0, "20142 22351 12214 00214 01415", "WWSESEN"),
            new Puzzle(3, 4, 0, 1, "01536 13541 03365 10351 22513", "SSENENW"),
            new Puzzle(4, 4, 0, 2, "02653 01154 10365 22326 00351", "SENNWSE"),
            new Puzzle(5, 4, 0, 1, "01123 31263 11246 20624", "NEESWNE"),
            new Puzzle(4, 4, 0, 1, "01653 13415 02231 21415 31536", "EEESWWWN"),
            new Puzzle(5, 3, 1, 0, "10564 21541 32326 30326 40263", "EEESWWWN"),
            new Puzzle(5, 4, 4, 2, "42142 21653 11246 20462", "NNWWWSEN"),
            new Puzzle(3, 3, 0, 2, "02415 00214 12564 21351", "NENWSESE"),
            new Puzzle(3, 4, 2, 0, "20246 12231 10624 03624 01123", "WSWSSENNN"),
            new Puzzle(5, 3, 1, 2, "12421 32142 41214 31231 21263", "NWNEEESSW"),
            new Puzzle(4, 3, 3, 0, "30135 21214 02351 00421 31231", "WWWSSENNW"),
            new Puzzle(3, 3, 2, 0, "20326 01214 10154 12645 22312", "WSESWNWNE"),
            new Puzzle(4, 4, 3, 0, "30421 32246 11513 33263 02263 20632", "WSSWNEENWS"),
            new Puzzle(3, 4, 0, 0, "00415 10536 21142 02456 20246", "ESSWNNEESW"),
            new Puzzle(3, 3, 1, 2, "12456 01624 00231 10231 22142", "WNESENWSWN"),
            new Puzzle(4, 3, 3, 0, "30564 32624 22421 12462 01415", "SWSENNWWWS"),
            new Puzzle(4, 4, 3, 3, "33135 12365 31653 02231 00214 20263 23263", "WNNWWSENEEN"),
            new Puzzle(3, 4, 2, 1, "21142 11263 12214 22456 01263", "WNESWSENNWS"),
            new Puzzle(4, 4, 0, 1, "01214 23231 02123 12154 30135 21365", "SEENWSSENWN"),
            new Puzzle(5, 4, 3, 2, "32536 21246 31154 13536 01231 12263", "SENWWWSEWNN"),
            new Puzzle(3, 3, 2, 0, "20231 01415 22632 11645 10624", "WSENWSWSEENW"),
            new Puzzle(4, 4, 1, 1, "11263 12462 22312 33231 01421 23214", "SSWNESENWNWS"),
            new Puzzle(5, 4, 1, 0, "10415 00214 20263 30312 01365 13142", "SENESSWNWWNE"),
            new Puzzle(5, 3, 2, 2, "22645 10246 00415 20421 12421 30351 40154", "NNWSEENWSENWW"),
            new Puzzle(5, 4, 3, 1, "42231 10142 31456 30142 40246 23456 11653", "NWWSSSEENNEWN"),
            new Puzzle(5, 4, 3, 3, "33365 12653 20263 43135 11456 31154 00246", "WWWNEENWSEWNN"),
            new Puzzle(5, 3, 0, 0, "00541 02326 21421 32135 31541 01154 12326", "ESESWNEENWWSES"),
            new Puzzle(5, 3, 2, 2, "20231 31645 00326 01326 10536 22231 12513", "EENWNESWNWWSSW"),
            new Puzzle(5, 3, 1, 0, "10462 30231 12123 02154 42421 20536", "WSEEENWSENESSWW"),
            new Puzzle(3, 3, 1, 2, "12135 21632 20142 22142 02231", "ENWWSENESWWNEENW"),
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
