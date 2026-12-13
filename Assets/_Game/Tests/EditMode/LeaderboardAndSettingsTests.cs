using System.Collections.Generic;
using System.IO;
using System.Linq;
using MarbleRush.Core.Configuration;
using MarbleRush.Core.Events;
using MarbleRush.Features.Leaderboard;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §11: wins and podium finishes per viewer, saved through the store.</summary>
    public class LeaderboardTests
    {
        sealed class MemoryStore : ILeaderboardStore
        {
            public List<LeaderboardEntry> Saved = new List<LeaderboardEntry>();
            public int Saves;
            public IReadOnlyList<LeaderboardEntry> Load() => Saved.Select(e => e.Clone()).ToList();
            public void Save(IReadOnlyList<LeaderboardEntry> entries)
            {
                Saved = entries.Select(e => e.Clone()).ToList();
                Saves++;
            }
        }

        static RaceEntrant Player(string id) => RaceEntrant.ForPlayer(new Viewer(id, id, "Name " + id));

        static IReadOnlyList<RankedEntrant> Race(params (RaceEntrant entrant, bool dnf)[] order) =>
            order.Select((o, i) => new RankedEntrant(i + 1, o.entrant, o.dnf, o.dnf ? 0.5f : 1f)).ToList();

        static string NameOf(RaceEntrant entrant) => "Label " + entrant.Viewer.UserId;

        [Test]
        public void CountsWinsAndPodiums_WinIsAlsoAPodium()
        {
            var board = new Leaderboard(new MemoryStore());
            RaceEntrant a = Player("a"), b = Player("b"), c = Player("c"), d = Player("d");

            board.RecordRace(Race((a, false), (b, false), (c, false), (d, false)), NameOf);
            board.RecordRace(Race((b, false), (a, false), (d, false), (c, false)), NameOf);

            Assert.That(board.Find("a").Wins, Is.EqualTo(1));
            Assert.That(board.Find("a").Podiums, Is.EqualTo(2));
            Assert.That(board.Find("c").Podiums, Is.EqualTo(1));
            Assert.That(board.Find("d").Podiums, Is.EqualTo(1));
        }

        [Test]
        public void HouseMarblesAreNeverRecorded_AndStillTakeTheirPlace()
        {
            var board = new Leaderboard(new MemoryStore());
            RaceEntrant a = Player("a"), b = Player("b"), c = Player("c");

            board.RecordRace(Race((RaceEntrant.ForHouseMarble(1), false), (a, false), (b, false), (c, false)), NameOf);

            Assert.That(board.Count, Is.EqualTo(2));
            Assert.That(board.Find("a").Wins, Is.Zero);
            Assert.That(board.Find("c"), Is.Null, "4th place is not a podium.");
        }

        [Test]
        public void DnfIsNeitherAWinNorAPodium()
        {
            var board = new Leaderboard(new MemoryStore());

            board.RecordRace(Race((Player("a"), true), (Player("b"), true)), NameOf);

            Assert.That(board.Count, Is.Zero);
        }

        [Test]
        public void KeepsOnlyTheLatestNameLabel()
        {
            var board = new Leaderboard(new MemoryStore());
            RaceEntrant a = Player("a");
            board.RecordRace(Race((a, false)), _ => "Old");
            board.RecordRace(Race((a, false)), _ => "New");

            Assert.That(board.Find("a").Name, Is.EqualTo("New"));
        }

        [Test]
        public void Top_OrdersByWinsThenPodiums()
        {
            var store = new MemoryStore
            {
                Saved =
                {
                    new LeaderboardEntry { UserId = "a", Name = "A", Wins = 1, Podiums = 5 },
                    new LeaderboardEntry { UserId = "b", Name = "B", Wins = 3, Podiums = 3 },
                    new LeaderboardEntry { UserId = "c", Name = "C", Wins = 1, Podiums = 7 },
                },
            };
            var board = new Leaderboard(store);

            Assert.That(board.Top(2).Select(e => e.UserId), Is.EqualTo(new[] { "b", "c" }));
        }

        [Test]
        public void SurvivesARestart_ThroughTheStore()
        {
            var store = new MemoryStore();
            new Leaderboard(store).RecordRace(Race((Player("a"), false)), NameOf);

            var reopened = new Leaderboard(store);

            Assert.That(reopened.Find("a").Wins, Is.EqualTo(1));
        }

        [Test]
        public void Reset_ClearsAndSaves()
        {
            var store = new MemoryStore();
            var board = new Leaderboard(store);
            board.RecordRace(Race((Player("a"), false)), NameOf);
            int changes = 0;
            board.Changed += () => changes++;

            board.Reset();

            Assert.That(board.Count, Is.Zero);
            Assert.That(store.Saved, Is.Empty);
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void ARaceWithNoPodiumPlayers_DoesNotSave()
        {
            var store = new MemoryStore();
            var board = new Leaderboard(store);

            board.RecordRace(Race((RaceEntrant.ForHouseMarble(1), false)), NameOf);

            Assert.That(store.Saves, Is.Zero);
        }
    }

    /// <summary>Requirements §11: the local JSON store. Needs the Unity Test Runner (JsonUtility is engine code).</summary>
    public class JsonFileLeaderboardStoreTests
    {
        string _path;

        [SetUp]
        public void SetUp() => _path = Path.Combine(Path.GetTempPath(), $"marble-rush-test-{System.Guid.NewGuid():N}.json");

        [TearDown]
        public void TearDown()
        {
            foreach (string file in new[] { _path, _path + ".bad", _path + ".tmp" })
                if (File.Exists(file)) File.Delete(file);
        }

        [Test]
        public void RoundTripsEntries_IncludingTurkishNames()
        {
            var store = new JsonFileLeaderboardStore(_path);
            store.Save(new[] { new LeaderboardEntry { UserId = "u1", Name = "Şule İğneci", Wins = 2, Podiums = 4 } });

            LeaderboardEntry loaded = new JsonFileLeaderboardStore(_path).Load().Single();

            Assert.That(loaded.Name, Is.EqualTo("Şule İğneci"));
            Assert.That(loaded.Wins, Is.EqualTo(2));
            Assert.That(loaded.Podiums, Is.EqualTo(4));
        }

        [Test]
        public void MissingFile_IsAnEmptyLeaderboard()
        {
            Assert.That(new JsonFileLeaderboardStore(_path).Load(), Is.Empty);
        }

        [Test]
        public void CorruptFile_IsKeptAsBad_AndLoadsEmpty()
        {
            File.WriteAllText(_path, "{ this is not json");

            Assert.That(new JsonFileLeaderboardStore(_path).Load(), Is.Empty);
            Assert.That(File.Exists(_path + ".bad"), Is.True);
        }
    }

    /// <summary>Requirements §12: settings ranges and next-Lobby application.</summary>
    public class SettingsTests
    {
        const float Lobby = 60f, Countdown = 5f, RaceLimit = 90f, Results = 12f;

        Roster _roster;
        RaceCycle _cycle;
        SettingsService _service;
        List<StreamerSettings> _saved;

        [SetUp]
        public void SetUp()
        {
            _roster = new Roster(new FieldRules(30, 0));
            var initial = new StreamerSettings { LobbySeconds = Lobby, CountdownSeconds = Countdown, RaceTimeLimitSeconds = RaceLimit, ResultsSeconds = Results };
            _cycle = new RaceCycle(SettingsService.TimingsOf(initial), _roster);
            _saved = new List<StreamerSettings>();
            _service = new SettingsService(initial, _cycle, s => _saved.Add(s.Clone()));
            _cycle.Start();
        }

        [TearDown]
        public void TearDown() => _service.Dispose();

        void PlayOneRace()
        {
            _roster.RequestJoin(new Viewer("u1", "u1", "U1"));
            _cycle.Tick(_cycle.Timings.Lobby);
            _cycle.Tick(_cycle.Timings.Countdown);
            _cycle.FinishRace();
            _cycle.Tick(_cycle.Timings.Results);
        }

        [Test]
        public void Range_StepsOnTheGridAndClamps()
        {
            StreamerSettings.Range range = StreamerSettings.LobbyRange;

            Assert.That(range.Stepped(60f, +1), Is.EqualTo(65f));
            Assert.That(range.Stepped(62f, +1), Is.EqualTo(65f), "An off-grid value snaps to the grid.");
            Assert.That(range.Stepped(180f, +1), Is.EqualTo(180f));
            Assert.That(range.Stepped(15f, -1), Is.EqualTo(15f));
            Assert.That(StreamerSettings.VolumeRange.Stepped(0.7f, +1), Is.EqualTo(0.8f).Within(1e-4f));
        }

        [Test]
        public void Clamp_FixesAHandEditedFile()
        {
            var settings = new StreamerSettings { LobbySeconds = 1f, RaceTimeLimitSeconds = 9999f, MasterVolume = 3f };

            settings.Clamp();

            Assert.That(settings.LobbySeconds, Is.EqualTo(StreamerSettings.LobbyRange.Min));
            Assert.That(settings.RaceTimeLimitSeconds, Is.EqualTo(StreamerSettings.RaceLimitRange.Max));
            Assert.That(settings.MasterVolume, Is.EqualTo(1f));
        }

        [Test]
        public void Edit_IsSavedAtOnce_ButTheCurrentCycleKeepsItsTimings()
        {
            _service.Edit(s => s.LobbySeconds = 30f);

            Assert.That(_saved.Last().LobbySeconds, Is.EqualTo(30f));
            Assert.That(_service.Current.LobbySeconds, Is.EqualTo(Lobby));
            Assert.That(_cycle.Timings.Lobby, Is.EqualTo(Lobby));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(Lobby), "The Lobby already running is not shortened.");
            Assert.That(_service.HasPendingChanges, Is.True);
        }

        [Test]
        public void Edits_TakeEffectAtTheNextLobby()
        {
            StreamerSettings applied = null;
            _service.Applied += s => applied = s;
            _service.Edit(s => { s.LobbySeconds = 30f; s.ResultsSeconds = 8f; s.GiftJoin = true; });

            PlayOneRace();

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(30f));
            Assert.That(_cycle.Timings.Results, Is.EqualTo(8f));
            Assert.That(applied.GiftJoin, Is.True);
            Assert.That(_service.HasPendingChanges, Is.False);
        }

        [Test]
        public void EditDuringARace_DoesNotChangeThatRacesResults()
        {
            _roster.RequestJoin(new Viewer("u1", "u1", "U1"));
            _cycle.Tick(Lobby);
            _cycle.Tick(Countdown);

            _service.Edit(s => s.ResultsSeconds = 5f);
            _cycle.FinishRace();

            Assert.That(_cycle.TimeRemaining, Is.EqualTo(Results));
        }

        [Test]
        public void AnEmptyLobbyStartingOver_AlsoAppliesEdits()
        {
            _service.Edit(s => s.LobbySeconds = 20f);

            _cycle.Tick(Lobby); // Nobody joined: the Lobby starts over.

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_cycle.TimeRemaining, Is.EqualTo(20f));
            Assert.That(_service.Current.LobbySeconds, Is.EqualTo(20f));
        }

        [Test]
        public void Audio_IsLive_AndNotAPendingChange()
        {
            StreamerSettings edited = null;
            _service.Edited += s => edited = s;

            _service.Edit(s => s.Muted = true);

            Assert.That(edited.EffectiveVolume, Is.Zero);
            Assert.That(_service.HasPendingChanges, Is.False);
        }
    }
}
