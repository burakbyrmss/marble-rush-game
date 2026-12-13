using System;
using System.Collections.Generic;
using MarbleRush.Core.Configuration;

namespace MarbleRush.Features.Leaderboard
{
    /// <summary>The MVP's <see cref="ILeaderboardStore"/>: one local JSON file that survives app restarts (requirements §11).</summary>
    public sealed class JsonFileLeaderboardStore : ILeaderboardStore
    {
        /// <summary>JsonUtility cannot save a bare list, so the entries are wrapped.</summary>
        [Serializable]
        sealed class FileContents
        {
            public int Version = 1;
            public List<LeaderboardEntry> Entries = new List<LeaderboardEntry>();
        }

        readonly string _path;

        public JsonFileLeaderboardStore(string path) => _path = path ?? throw new ArgumentNullException(nameof(path));

        public string Path => _path;

        public IReadOnlyList<LeaderboardEntry> Load() =>
            JsonFile.TryLoad(_path, out FileContents contents) && contents.Entries != null
                ? contents.Entries
                : (IReadOnlyList<LeaderboardEntry>)Array.Empty<LeaderboardEntry>();

        public void Save(IReadOnlyList<LeaderboardEntry> entries) =>
            JsonFile.Save(_path, new FileContents { Entries = new List<LeaderboardEntry>(entries) });
    }
}
