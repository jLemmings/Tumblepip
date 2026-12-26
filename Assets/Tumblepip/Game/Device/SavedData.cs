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

        /// <summary>Returns whether the score is a new record.</summary>
        public bool RecordSolo(int score, int chain)
        {
            var isRecord = score > BestScore;
            Set(() =>
            {
                PlayerPrefs.SetInt(_prefix + "best_score", Mathf.Max(score, BestScore));
                PlayerPrefs.SetInt(_prefix + "best_chain", Mathf.Max(chain, BestChain));
            });
            return isRecord;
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
