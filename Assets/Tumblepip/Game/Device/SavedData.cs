using Tumblepip.Net;
using UnityEngine;

namespace Tumblepip.Device
{
    /// <summary>Settings and records, kept on this device.</summary>
    public sealed class SavedData
    {
        private readonly string _prefix;

        /// <param name="prefix">Tests use their own, so they never touch real records.</param>
        public SavedData(string prefix = "") => _prefix = prefix;

        public string Name
        {
            get => PlayerName.Clean(PlayerPrefs.GetString(_prefix + "name", ""));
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

        public void Clear()
        {
            foreach (var key in new[] { "name", "sound", "vibration", "buttons", "best_score", "best_chain" })
                PlayerPrefs.DeleteKey(_prefix + key);
        }

        private static void Set(System.Action change)
        {
            change();
            PlayerPrefs.Save();
        }
    }
}
