using System.Collections.Generic;
using System.Linq;
using Tumblepip.Domain;
using Tumblepip.Net;
using Tumblepip.Session;
using Tumblepip.UI;
using UnityEngine;

namespace Tumblepip.Device
{
    /// <summary>Settings, records and unfinished games, kept on this device.</summary>
    public sealed class SavedData
    {
        private readonly string _prefix;

        /// <param name="prefix">Tests use their own, so they never touch real records.</param>
        public SavedData(string prefix = "") => _prefix = prefix;

        public string Name
        {
            get
            {
                var name = PlayerName.Clean(PlayerPrefs.GetString(_prefix + "name", ""));
                return name == PlayerName.Default ? Words.Tr(name) : name;
            }
            set => Set(() => PlayerPrefs.SetString(_prefix + "name", PlayerName.Clean(value)));
        }

        public bool Sound
        {
            get => PlayerPrefs.GetInt(_prefix + "sound", 1) == 1;
            set => Set(() => PlayerPrefs.SetInt(_prefix + "sound", value ? 1 : 0));
        }

        public bool Vibration
        {
            get => PlayerPrefs.GetInt(_prefix + "vibration", 1) == 1;
            set => Set(() => PlayerPrefs.SetInt(_prefix + "vibration", value ? 1 : 0));
        }

        /// <summary>Arrow buttons in addition to swiping.</summary>
        public bool Buttons
        {
            get => PlayerPrefs.GetInt(_prefix + "buttons", 1) == 1;
            set => Set(() => PlayerPrefs.SetInt(_prefix + "buttons", value ? 1 : 0));
        }

        public int BestScore => PlayerPrefs.GetInt(_prefix + "best_score", 0);
        public int BestChain => PlayerPrefs.GetInt(_prefix + "best_chain", 0);

        public int BestScoreOf(GameMode mode) => PlayerPrefs.GetInt(BestKey(mode), 0);

        /// <summary>Returns whether the score is a new record for this mode.</summary>
        public bool RecordSolo(int score, int chain, GameMode mode = GameMode.Endless)
        {
            var isRecord = score > BestScoreOf(mode);
            Set(() =>
            {
                PlayerPrefs.SetInt(BestKey(mode), Mathf.Max(score, BestScoreOf(mode)));
                PlayerPrefs.SetInt(_prefix + "best_chain", Mathf.Max(chain, BestChain));
            });
            return isRecord;
        }

        private string BestKey(GameMode mode) => _prefix + mode switch
        {
            GameMode.Countdown => "best_countdown",
            GameMode.Orders => "best_orders",
            _ => "best_score",
        };

        /// <summary>The next blueprint to solve, from 1.</summary>
        public int BlueprintLevel
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt(_prefix + "blueprint_level", 1));
            set => Set(() => PlayerPrefs.SetInt(_prefix + "blueprint_level", value));
        }

        /// <summary>How many blueprints were solved in the shortest way.</summary>
        public int BlueprintStars
        {
            get => PlayerPrefs.GetInt(_prefix + "blueprint_stars", 0);
            set => Set(() => PlayerPrefs.SetInt(_prefix + "blueprint_stars", value));
        }

        /// <summary>New ones, not counting those that were skipped.</summary>
        public int BlueprintsSolved
        {
            get => PlayerPrefs.GetInt(_prefix + "blueprints_solved", BlueprintStars);
            set => Set(() => PlayerPrefs.SetInt(_prefix + "blueprints_solved", value));
        }

        /// <summary>One for every die that was ever sunk.</summary>
        public int Seeds => PlayerPrefs.GetInt(_prefix + "seeds", 0);

        public void AddSeeds(int seeds, int chain) => Set(() =>
        {
            PlayerPrefs.SetInt(_prefix + "seeds", Seeds + seeds);
            PlayerPrefs.SetInt(_prefix + "best_chain", Mathf.Max(chain, BestChain));
        });

        public Progress Progress => new Progress(Seeds, BestChain, SolvedPuzzles.Count, BlueprintsSolved);

        /// <summary>How much was unlocked when the player last looked at the garden.</summary>
        public int GardenSeen
        {
            get => PlayerPrefs.GetInt(_prefix + "garden_seen", Garden.CountUnlocked(default));
            set => Set(() => PlayerPrefs.SetInt(_prefix + "garden_seen", value));
        }

        public Look Look
        {
            get => Look.FromByte((byte)PlayerPrefs.GetInt(_prefix + "look", 0));
            set => Set(() => PlayerPrefs.SetInt(_prefix + "look", value.ToByte()));
        }

        /// <summary>The dice of the unfinished solo game, with the score to beat.</summary>
        public Challenge? SoloChallenge
        {
            get => Challenge.TryFind(PlayerPrefs.GetString(_prefix + "solo_challenge", ""), out var found) ? found : (Challenge?)null;
            set => Set(() => PlayerPrefs.SetString(_prefix + "solo_challenge", value?.Code ?? ""));
        }

        /// <summary>Whether the introduction was played or skipped, or isn't needed.</summary>
        public bool KnowsRules
        {
            get => BestScore > 0 || PlayerPrefs.GetInt(_prefix + "knows_rules", 0) == 1;
            set => Set(() => PlayerPrefs.SetInt(_prefix + "knows_rules", value ? 1 : 0));
        }

        /// <summary>The unfinished solo game, or null.</summary>
        public Game SoloGame
        {
            get => SavedGame.Read(PlayerPrefs.GetString(_prefix + "solo_game", ""));
            set => Set(() => PlayerPrefs.SetString(_prefix + "solo_game", value == null ? "" : SavedGame.Write(value)));
        }

        /// <summary>The unfinished daily game, or null if it isn't started or is over.</summary>
        public Game DailyGameOf(int day) =>
            IsDaily(day) ? SavedGame.Read(PlayerPrefs.GetString(_prefix + "daily_game", "")) : null;

        public void SaveDaily(int day, Game game) => Set(() =>
        {
            PlayerPrefs.SetInt(_prefix + "daily_day", day);
            PlayerPrefs.SetString(_prefix + "daily_game", SavedGame.Write(game));
            PlayerPrefs.DeleteKey(_prefix + "daily_score");
        });

        public void FinishDaily(int day, int score, int chain) => Set(() =>
        {
            PlayerPrefs.SetInt(_prefix + "daily_day", day);
            PlayerPrefs.DeleteKey(_prefix + "daily_game");
            PlayerPrefs.SetInt(_prefix + "daily_score", score);
            PlayerPrefs.SetInt(_prefix + "daily_chain", chain);
        });

        /// <summary>The finished daily game, or null.</summary>
        public (int Score, int Chain)? DailyResultOf(int day) =>
            IsDaily(day) && PlayerPrefs.HasKey(_prefix + "daily_score")
                ? (PlayerPrefs.GetInt(_prefix + "daily_score"), PlayerPrefs.GetInt(_prefix + "daily_chain"))
                : ((int, int)?)null;

        private bool IsDaily(int day) => PlayerPrefs.GetInt(_prefix + "daily_day", 0) == day;

        /// <summary>Numbers of the solved puzzles, from 0.</summary>
        public HashSet<int> SolvedPuzzles => new HashSet<int>(PlayerPrefs.GetString(_prefix + "puzzles", "")
            .Split(',').Where(p => int.TryParse(p, out _)).Select(int.Parse));

        public void MarkSolved(int puzzle)
        {
            var solved = SolvedPuzzles;
            if (solved.Add(puzzle)) Set(() => PlayerPrefs.SetString(_prefix + "puzzles", string.Join(",", solved)));
        }

        /// <summary>How many computer players to play against.</summary>
        public int Opponents
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(_prefix + "opponents", 1), 1, Game.MaxPlayers - 1);
            set => Set(() => PlayerPrefs.SetInt(_prefix + "opponents", value));
        }

        /// <summary>Versus or Territory.</summary>
        public GameMode OpponentMode
        {
            get => PlayerPrefs.GetInt(_prefix + "opponent_mode", 0) == 1 ? GameMode.Territory : GameMode.Versus;
            set => Set(() => PlayerPrefs.SetInt(_prefix + "opponent_mode", value == GameMode.Territory ? 1 : 0));
        }

        public BotLevel OpponentLevel
        {
            get => (BotLevel)Mathf.Clamp(PlayerPrefs.GetInt(_prefix + "opponent_level", 0), 0, (int)BotLevel.Hard);
            set => Set(() => PlayerPrefs.SetInt(_prefix + "opponent_level", (int)value));
        }

        public void Clear()
        {
            foreach (var key in new[]
            {
                "name", "sound", "vibration", "buttons", "best_score", "best_chain", "knows_rules", "solo_game",
                "daily_day", "daily_game", "daily_score", "daily_chain", "puzzles", "opponents", "opponent_level",
                "opponent_mode", "best_countdown", "best_orders", "blueprint_level", "blueprint_stars",
                "blueprints_solved", "seeds", "garden_seen", "look", "solo_challenge",
            })
                PlayerPrefs.DeleteKey(_prefix + key);
        }

        private static void Set(System.Action change)
        {
            change();
            PlayerPrefs.Save();
        }
    }
}
