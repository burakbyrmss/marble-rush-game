using System;
using System.Collections.Generic;
using System.Globalization;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// All on-screen text (requirements §12a). Read from a <c>key = value</c> text file, one entry per line,
    /// <c>#</c> starting a comment. Values may use TextMeshPro rich text and <c>{0}</c> placeholders.
    /// A missing key shows as <c>[key]</c> so it is easy to spot on screen.
    /// </summary>
    public sealed class StringTable
    {
        static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

        readonly Dictionary<string, string> _entries;

        StringTable(Dictionary<string, string> entries)
        {
            _entries = entries;
        }

        public IReadOnlyCollection<string> Keys => _entries.Keys;

        public static StringTable Parse(string source)
        {
            var entries = new Dictionary<string, string>(StringComparer.Ordinal);
            string[] lines = (source ?? string.Empty).Split('\n');

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith("#"))
                    continue;

                int separator = line.IndexOf('=');
                if (separator <= 0)
                    throw new FormatException($"String table line {i + 1} is not 'key = value': {line}");

                string key = line.Substring(0, separator).Trim();
                if (entries.ContainsKey(key))
                    throw new FormatException($"String table line {i + 1} repeats the key '{key}'.");
                entries[key] = line.Substring(separator + 1).Trim();
            }

            return new StringTable(entries);
        }

        public bool Contains(string key) => _entries.ContainsKey(key);

        public string Get(string key) => _entries.TryGetValue(key, out string value) ? value : $"[{key}]";

        public string Format(string key, params object[] args) => string.Format(Turkish, Get(key), args);
    }

    /// <summary>Every string table key the game uses. A test checks each one exists in the Turkish table.</summary>
    public static class TextKeys
    {
        public const string LobbyPrompt = "lobby.prompt";
        public const string LobbyStartsIn = "lobby.startsIn";
        public const string LobbyPlayers = "lobby.players";
        public const string LobbyWaiting = "lobby.waiting";
        public const string CountdownGo = "countdown.go";
        public const string ResultsTitle = "results.title";
        public const string ResultsSummary = "results.summary";
        public const string ResultsDnf = "results.dnf";
        public const string ResultsHouseWins = "results.houseWins";
        public const string HouseLabel = "house.label";
        public const string PendingJoin = "join.pending";
        public const string PendingJoinMore = "join.pendingMore";
        public const string GiftThanks = "gift.thanks";
        public const string GiftMore = "gift.more";
        public const string GiftCelebrationTitle = "gift.celebrationTitle";
        public const string GiftCelebrationLine = "gift.celebrationLine";
        public const string GiftCallout = "gift.callout";

        public static readonly string[] All =
        {
            LobbyPrompt, LobbyStartsIn, LobbyPlayers, LobbyWaiting, CountdownGo, ResultsTitle, ResultsSummary,
            ResultsDnf, ResultsHouseWins, HouseLabel, PendingJoin, PendingJoinMore,
            GiftThanks, GiftMore, GiftCelebrationTitle, GiftCelebrationLine, GiftCallout,
        };
    }
}
