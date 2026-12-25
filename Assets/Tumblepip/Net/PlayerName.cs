using System.Linq;

namespace Tumblepip.Net
{
    public static class PlayerName
    {
        public const int MaxLength = 12;
        public const string Default = "Player";

        /// <summary>Makes a name from anywhere safe to show.</summary>
        public static string Clean(string name)
        {
            // No '<' or '>', which the UI would read as formatting.
            var text = new string((name ?? "").Where(c =>
                char.IsLetterOrDigit(c) || c == ' ' || c == '-' || c == '_' || c == '.' || c == '\'').ToArray()).Trim();
            if (text.Length > MaxLength) text = text.Substring(0, MaxLength).Trim();
            return text.Length == 0 ? Default : text;
        }
    }
}
