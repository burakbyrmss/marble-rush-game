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
        public const string LeaderboardTitle = "leaderboard.title";
        public const string LeaderboardLine = "leaderboard.line";
        public const string SettingsTitle = "settings.title";
        public const string SettingsNote = "settings.note";
        public const string SettingsPending = "settings.pending";
        public const string SettingsLobby = "settings.lobby";
        public const string SettingsCountdown = "settings.countdown";
        public const string SettingsRaceLimit = "settings.raceLimit";
        public const string SettingsResults = "settings.results";
        public const string SettingsSeconds = "settings.seconds";
        public const string SettingsGiftJoin = "settings.giftJoin";
        public const string SettingsOn = "settings.on";
        public const string SettingsOff = "settings.off";
        public const string SettingsVolume = "settings.volume";
        public const string SettingsPercent = "settings.percent";
        public const string SettingsSound = "settings.sound";
        public const string SettingsLeaderboard = "settings.leaderboard";
        public const string SettingsReset = "settings.reset";
        public const string SettingsResetConfirm = "settings.resetConfirm";
        public const string SettingsResetDone = "settings.resetDone";
        public const string SettingsClose = "settings.close";
        public const string SettingsEventSource = "settings.eventSource";
        public const string SettingsSourceSimulator = "settings.sourceSimulator";
        public const string SettingsSourceTikFinity = "settings.sourceTikFinity";

        public static readonly string[] All =
        {
            LobbyPrompt, LobbyStartsIn, LobbyPlayers, LobbyWaiting, CountdownGo, ResultsTitle, ResultsSummary,
            ResultsDnf, ResultsHouseWins, HouseLabel, PendingJoin, PendingJoinMore,
            GiftThanks, GiftMore, GiftCelebrationTitle, GiftCelebrationLine, GiftCallout,
            LeaderboardTitle, LeaderboardLine, SettingsTitle, SettingsNote, SettingsPending, SettingsLobby,
            SettingsCountdown, SettingsRaceLimit, SettingsResults, SettingsSeconds, SettingsGiftJoin, SettingsOn,
            SettingsOff, SettingsVolume, SettingsPercent, SettingsSound, SettingsLeaderboard, SettingsReset,
            SettingsResetConfirm, SettingsResetDone, SettingsClose, SettingsEventSource, SettingsSourceSimulator, SettingsSourceTikFinity,
        };
    }
}
