using System;
using System.Collections.Generic;
using System.Linq;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;

namespace MarbleRush.Features.Leaderboard
{
    /// <summary>One viewer's record. Stores only what §11 allows: userId, latest Name Label, wins and podium finishes.</summary>
    [Serializable]
    public sealed class LeaderboardEntry
    {
        public string UserId;
        public string Name;
        public int Wins;
        public int Podiums;

        public LeaderboardEntry Clone() => (LeaderboardEntry)MemberwiseClone();
    }

    /// <summary>
    /// Where the Leaderboard is kept (requirements §11, §13): a local JSON file now, the backend API later.
    /// Game logic reaches storage only through this interface.
    /// </summary>
    public interface ILeaderboardStore
    {
        IReadOnlyList<LeaderboardEntry> Load();
        void Save(IReadOnlyList<LeaderboardEntry> entries);
    }

    /// <summary>
    /// Wins and podium finishes per viewer across races (requirements §11). Only finishers count: a marble placed
    /// first without crossing the Finish Line (everyone DNF) is not a win. House Marbles are never recorded.
    /// A win is also a podium finish.
    /// </summary>
    public sealed class Leaderboard
    {
        public const int PodiumPlaces = 3;

        readonly ILeaderboardStore _store;
        readonly Dictionary<string, LeaderboardEntry> _entries = new Dictionary<string, LeaderboardEntry>();

        public Leaderboard(ILeaderboardStore store)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            foreach (LeaderboardEntry entry in _store.Load() ?? Array.Empty<LeaderboardEntry>())
                if (entry != null && !string.IsNullOrEmpty(entry.UserId))
                    _entries[entry.UserId] = entry.Clone();
        }

        /// <summary>Raised after a race is recorded or the Leaderboard is reset.</summary>
        public event Action Changed;

        public int Count => _entries.Count;

        public LeaderboardEntry Find(string userId) => _entries.TryGetValue(userId, out LeaderboardEntry entry) ? entry : null;

        /// <param name="nameOf">The entrant's current Name Label; the entry keeps the latest one.</param>
        public void RecordRace(IReadOnlyList<RankedEntrant> ranking, Func<RaceEntrant, string> nameOf)
        {
            bool changed = false;
            foreach (RankedEntrant line in ranking)
            {
                if (line.Place > PodiumPlaces || line.IsDnf || line.Entrant.IsHouseMarble)
                    continue;

                string userId = line.Entrant.Viewer.UserId;
                if (!_entries.TryGetValue(userId, out LeaderboardEntry entry))
                    _entries[userId] = entry = new LeaderboardEntry { UserId = userId };

                entry.Name = nameOf(line.Entrant);
                entry.Podiums++;
                if (line.Place == 1)
                    entry.Wins++;
                changed = true;
            }

            if (changed)
                SaveAndNotify();
        }

        /// <summary>Best first: most wins, then most podium finishes, then by name for a stable order.</summary>
        public IReadOnlyList<LeaderboardEntry> Top(int count) =>
            _entries.Values
                .OrderByDescending(e => e.Wins)
                .ThenByDescending(e => e.Podiums)
                .ThenBy(e => e.Name, StringComparer.Ordinal)
                .Take(count)
                .ToList();

        public void Reset()
        {
            _entries.Clear();
            SaveAndNotify();
        }

        void SaveAndNotify()
        {
            _store.Save(_entries.Values.ToList());
            Changed?.Invoke();
        }
    }
}
