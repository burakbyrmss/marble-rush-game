using System.Collections.Generic;
using System.Linq;
using MarbleRush.Core.Events;
using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using MarbleRush.Integrations;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §9: Gift Tiers.</summary>
    public class GiftTierTests
    {
        [TestCase(1, GiftTier.Small)]
        [TestCase(9, GiftTier.Small)]
        [TestCase(10, GiftTier.Medium)]
        [TestCase(99, GiftTier.Medium)]
        [TestCase(100, GiftTier.Large)]
        [TestCase(5000, GiftTier.Large)]
        public void DefaultLimits(int coins, GiftTier expected)
        {
            Assert.That(GiftTierRules.Default.Classify(coins), Is.EqualTo(expected));
        }

        [Test]
        public void LimitsMustIncrease()
        {
            Assert.Throws<System.ArgumentException>(() => new GiftTierRules(50, 50));
        }
    }

    /// <summary>Requirements §9: a Gift Streak counts as one gift worth its total coins.</summary>
    public class GiftStreakTrackerTests
    {
        static readonly Viewer Ayse = new Viewer("u1", "ayse", "Ayşe");
        static readonly Viewer Can = new Viewer("u2", "can", "Can");

        GiftStreakTracker _tracker;
        List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _tracker = new GiftStreakTracker(idleSeconds: 3f);
            _log = new List<string>();
            _tracker.Started += s => _log.Add($"start {s.Viewer.UserId} {s.GiftId}");
            _tracker.Updated += s => _log.Add($"update {s.Viewer.UserId} {s.Count}");
            _tracker.Ended += s => _log.Add($"end {s.Viewer.UserId} {s.Count} {s.TotalCoins}");
        }

        static GiftReceived Gift(Viewer viewer, int count, bool ended, string id = "rose", int coins = 1) =>
            new GiftReceived(viewer, id, id, coins, count, ended);

        [Test]
        public void StreakOfRepeatedEvents_IsOneGiftWithTheTotal()
        {
            _tracker.Receive(Gift(Ayse, 1, false, coins: 5));
            _tracker.Receive(Gift(Ayse, 2, false, coins: 5));
            _tracker.Receive(Gift(Ayse, 3, true, coins: 5));

            Assert.That(_log, Is.EqualTo(new[] { "start u1 rose", "update u1 1", "update u1 2", "update u1 3", "end u1 3 15" }));
            Assert.That(_tracker.OpenStreakCount, Is.Zero);
        }

        [Test]
        public void SingleGift_StartsUpdatesAndEndsAtOnce()
        {
            _tracker.Receive(Gift(Ayse, 1, true, "crown", 100));

            Assert.That(_log, Is.EqualTo(new[] { "start u1 crown", "update u1 1", "end u1 1 100" }));
        }

        [Test]
        public void RepeatedCount_IsNotCountedTwice()
        {
            _tracker.Receive(Gift(Ayse, 4, false));
            _tracker.Receive(Gift(Ayse, 4, true));

            Assert.That(_log.Last(), Is.EqualTo("end u1 4 4"));
            Assert.That(_log.Count(l => l.StartsWith("update")), Is.EqualTo(1));
        }

        [Test]
        public void SilentStreak_EndsAfterTheIdleTime()
        {
            _tracker.Receive(Gift(Ayse, 2, false));

            _tracker.Tick(2.9f);
            Assert.That(_tracker.OpenStreakCount, Is.EqualTo(1));

            _tracker.Tick(0.2f);
            Assert.That(_log.Last(), Is.EqualTo("end u1 2 2"));
            Assert.That(_tracker.OpenStreakCount, Is.Zero);
        }

        [Test]
        public void NewsKeepsAStreakOpen()
        {
            _tracker.Receive(Gift(Ayse, 1, false));
            _tracker.Tick(2.5f);
            _tracker.Receive(Gift(Ayse, 2, false));
            _tracker.Tick(2.5f);

            Assert.That(_tracker.OpenStreakCount, Is.EqualTo(1));
        }

        [Test]
        public void CountGoingDown_EndsTheOldStreakAndStartsANewOne()
        {
            _tracker.Receive(Gift(Ayse, 6, false));
            _tracker.Receive(Gift(Ayse, 1, false));

            Assert.That(_log, Is.EqualTo(new[] { "start u1 rose", "update u1 6", "end u1 6 6", "start u1 rose", "update u1 1" }));
        }

        [Test]
        public void StreaksAreKeptApartByViewerAndGift()
        {
            _tracker.Receive(Gift(Ayse, 1, false));
            _tracker.Receive(Gift(Can, 1, false));
            _tracker.Receive(Gift(Ayse, 1, false, "heart", 5));

            Assert.That(_tracker.OpenStreakCount, Is.EqualTo(3));
        }
    }

    /// <summary>Requirements §9: at most a few banners at once; the rest merge into "+N more".</summary>
    public class BannerQueueTests
    {
        [Test]
        public void ShowsUpToTheLimit_ThenMergesTheRest()
        {
            var queue = new BannerQueue<int>(maxVisible: 3, showSeconds: 4f);

            for (int i = 1; i <= 10; i++)
                queue.Add(i);

            Assert.That(queue.Visible, Is.EqualTo(new[] { 1, 2, 3 }));
            Assert.That(queue.MoreCount, Is.EqualTo(7));
        }

        [Test]
        public void BannersExpire_AndFreeTheirPlace()
        {
            var queue = new BannerQueue<int>(maxVisible: 2, showSeconds: 4f);
            queue.Add(1);
            queue.Tick(2f);
            queue.Add(2);

            queue.Tick(2.1f);
            Assert.That(queue.Visible, Is.EqualTo(new[] { 2 }));

            queue.Add(3);
            Assert.That(queue.Visible, Is.EqualTo(new[] { 2, 3 }));
            Assert.That(queue.MoreCount, Is.Zero);
        }

        [Test]
        public void MoreBanner_StaysWhileGiftsKeepComing()
        {
            var queue = new BannerQueue<int>(maxVisible: 1, showSeconds: 4f);
            queue.Add(1);
            queue.Add(2);
            queue.Tick(3f);
            queue.Add(3);
            queue.Tick(3f);

            Assert.That(queue.MoreCount, Is.EqualTo(2), "The latest addition restarted its timer.");

            queue.Tick(1.1f);
            Assert.That(queue.MoreCount, Is.Zero);
        }

        [Test]
        public void Changed_IsRaisedOnAddAndExpiry()
        {
            var queue = new BannerQueue<int>(maxVisible: 1, showSeconds: 1f);
            int changes = 0;
            queue.Changed += () => changes++;

            queue.Add(1);
            queue.Tick(0.5f);
            queue.Tick(0.6f);

            Assert.That(changes, Is.EqualTo(2));
        }
    }

    /// <summary>Requirements §9, §10: who gets a marble effect, who gets a banner, and Gift Join.</summary>
    public class GiftRouterTests
    {
        const float Lobby = 60f, Countdown = 5f, RaceLimit = 90f, Results = 12f;

        Simulator _source;
        Roster _roster;
        RaceCycle _cycle;
        GiftRouter _router;
        List<SupporterGift> _racer;
        List<SupporterGift> _spectator;
        int _cleared;

        [SetUp]
        public void SetUp()
        {
            _source = new Simulator(seed: 1);
            _roster = new Roster(new FieldRules(30, 0));
            _cycle = new RaceCycle(new RaceCycleTimings(Lobby, Countdown, RaceLimit, Results), _roster);
            _router = new GiftRouter(_source, _roster, _cycle, GiftTierRules.Default, giftJoinEnabled: false);
            _racer = new List<SupporterGift>();
            _spectator = new List<SupporterGift>();
            _router.RacerGift += _racer.Add;
            _router.SpectatorGift += _spectator.Add;
            _router.RaceEffectsCleared += () => _cleared++;
            _cycle.Start();
        }

        [TearDown]
        public void TearDown() => _router.Dispose();

        Viewer Seated()
        {
            Viewer viewer = _source.CreateViewer();
            _roster.RequestJoin(viewer);
            return viewer;
        }

        void ToRace()
        {
            _cycle.Tick(Lobby);
            _cycle.Tick(Countdown);
            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Race));
        }

        void Streak(Viewer viewer, SimulatedGift gift, int count)
        {
            for (int i = 1; i <= count; i++)
                _source.SendGift(viewer, gift, i, streakEnded: i == count);
        }

        [Test]
        public void RacerStreak_UpgradesItsMarbleEffectLive()
        {
            Viewer player = Seated();
            ToRace();

            for (int i = 1; i <= 12; i++)
                _source.SendGift(player, SimulatedGift.Rose, i, streakEnded: false);

            Assert.That(_racer.Select(g => g.Tier), Is.EqualTo(new[] { GiftTier.Small, GiftTier.Medium }),
                "Shown at the first gift, upgraded once the total reaches 10, not repeated per gift.");
            Assert.That(_router.RacerTierOf(player.UserId), Is.EqualTo(GiftTier.Medium));
            Assert.That(_spectator, Is.Empty);
        }

        [Test]
        public void RacerTier_NeverDropsWithinARace()
        {
            Viewer player = Seated();
            ToRace();

            _source.SendSingleGift(player, SimulatedGift.Crown);
            _source.SendSingleGift(player, SimulatedGift.Rose);

            Assert.That(_router.RacerTierOf(player.UserId), Is.EqualTo(GiftTier.Large));
        }

        [Test]
        public void LobbyGiftFromASeatedPlayer_IsAMarbleEffect()
        {
            Viewer player = Seated();

            _source.SendSingleGift(player, SimulatedGift.Heart);

            Assert.That(_racer.Single().Viewer, Is.SameAs(player));
        }

        [Test]
        public void SpectatorGift_IsAnnouncedOnceWhenItsStreakEnds_WithTheFinalTier()
        {
            Seated();
            ToRace();
            Viewer spectator = _source.CreateViewer();

            for (int i = 1; i <= 15; i++)
                _source.SendGift(spectator, SimulatedGift.Rose, i, streakEnded: false);
            Assert.That(_spectator, Is.Empty, "Nothing until the streak ends.");

            _source.SendGift(spectator, SimulatedGift.Rose, 15, streakEnded: true);

            SupporterGift gift = _spectator.Single();
            Assert.That(gift.Tier, Is.EqualTo(GiftTier.Medium));
            Assert.That(gift.Count, Is.EqualTo(15));
            Assert.That(gift.TotalCoins, Is.EqualTo(15));
            Assert.That(_racer, Is.Empty);
        }

        [Test]
        public void SpectatorStreakWithoutAnEndMessage_IsAnnouncedAfterTheIdleTime()
        {
            Viewer spectator = _source.CreateViewer();
            _source.SendGift(spectator, SimulatedGift.Rose, 3, streakEnded: false);

            _router.Tick(GiftStreakTracker.DefaultIdleSeconds + 0.1f);

            Assert.That(_spectator.Single().Count, Is.EqualTo(3));
        }

        [Test]
        public void DuringResults_LastRacesPlayersAreSpectators()
        {
            Viewer player = Seated();
            ToRace();
            _cycle.FinishRace();

            _source.SendSingleGift(player, SimulatedGift.Rose);

            Assert.That(_racer, Is.Empty);
            Assert.That(_spectator.Single().Viewer, Is.SameAs(player));
        }

        [Test]
        public void RacerStillTappingAfterTheRace_GetsNoMoreEffects()
        {
            Viewer player = Seated();
            ToRace();
            _source.SendGift(player, SimulatedGift.Rose, 1, streakEnded: false);
            _cycle.FinishRace();

            _source.SendGift(player, SimulatedGift.Rose, 50, streakEnded: true);

            Assert.That(_racer.Count, Is.EqualTo(1));
            Assert.That(_spectator, Is.Empty);
        }

        [Test]
        public void NewLobby_ClearsEveryMarbleEffect()
        {
            Viewer player = Seated();
            ToRace();
            _source.SendSingleGift(player, SimulatedGift.Crown);
            _cycle.FinishRace();

            _cycle.Tick(Results);

            Assert.That(_cycle.Phase, Is.EqualTo(RacePhase.Lobby));
            Assert.That(_cleared, Is.GreaterThanOrEqualTo(1));
            Assert.That(_router.RacerTierOf(player.UserId), Is.Null);
        }

        [Test]
        public void GiftJoinOff_AGiftDoesNotJoin()
        {
            Viewer viewer = _source.CreateViewer();

            _source.SendSingleGift(viewer, SimulatedGift.Rose);

            Assert.That(_roster.Seated, Is.Empty);
            Assert.That(_spectator.Single().Viewer, Is.SameAs(viewer));
        }

        [Test]
        public void GiftJoinOn_InTheLobby_SeatsTheViewer_WhoThenGetsAMarbleEffect()
        {
            _router.GiftJoinEnabled = true;
            Viewer viewer = _source.CreateViewer();

            _source.SendSingleGift(viewer, SimulatedGift.Rose);

            Assert.That(_roster.Seated, Is.EqualTo(new[] { viewer }));
            Assert.That(_racer.Single().Viewer, Is.SameAs(viewer));
            Assert.That(_spectator, Is.Empty);
        }

        [Test]
        public void GiftJoinOn_DuringARace_MakesAPendingJoin()
        {
            Seated();
            ToRace();
            _router.GiftJoinEnabled = true;
            Viewer viewer = _source.CreateViewer();

            _source.SendSingleGift(viewer, SimulatedGift.Rose);

            Assert.That(_roster.Pending, Is.EqualTo(new[] { viewer }));
            Assert.That(_spectator.Single().Viewer, Is.SameAs(viewer));
        }

        [Test]
        public void GiftJoinOn_ARacerGifting_IsNotQueuedForTheNextRace()
        {
            _router.GiftJoinEnabled = true;
            Viewer player = Seated();
            ToRace();

            Streak(player, SimulatedGift.Rose, 5);

            Assert.That(_roster.Pending, Is.Empty, "They have already joined (§10: only viewers who have not joined).");
        }

        [Test]
        public void GiftJoinOn_GivesNoPriority_TheSeatGoesInArrivalOrder()
        {
            var roster = new Roster(new FieldRules(1, 0));
            var cycle = new RaceCycle(new RaceCycleTimings(Lobby, Countdown, RaceLimit, Results), roster);
            using var router = new GiftRouter(_source, roster, cycle, GiftTierRules.Default, giftJoinEnabled: true);
            cycle.Start();
            Viewer free = _source.CreateViewer();
            Viewer gifter = _source.CreateViewer();

            roster.RequestJoin(free);
            _source.SendSingleGift(gifter, SimulatedGift.Crown);

            Assert.That(roster.Seated, Is.EqualTo(new[] { free }));
            Assert.That(roster.Pending, Is.EqualTo(new[] { gifter }), "A Large gift waits like any other join.");
        }
    }

    /// <summary>Requirements §8: the Simulator reports gifts the way TikTok does.</summary>
    public class SimulatorGiftTests
    {
        [Test]
        public void Streak_SendsAGrowingCountOverTime_AndEndsOnce()
        {
            var simulator = new Simulator(seed: 3);
            var received = new List<GiftReceived>();
            simulator.GiftReceived += received.Add;
            Viewer viewer = simulator.CreateViewer();

            simulator.StartGiftStreak(viewer, SimulatedGift.Rose, count: 5, seconds: 2f);
            Assert.That(received.Count, Is.EqualTo(1));

            for (int i = 0; i < 40; i++)
                simulator.Tick(0.1f);

            Assert.That(received.Select(g => g.RepeatCount), Is.EqualTo(new[] { 1, 2, 3, 4, 5 }));
            Assert.That(received.Count(g => g.StreakEnded), Is.EqualTo(1));
            Assert.That(received.Last().StreakEnded, Is.True);
            Assert.That(simulator.StreaksRunning, Is.Zero);
        }

        [Test]
        public void SingleGift_ArrivesEnded()
        {
            var simulator = new Simulator(seed: 3);
            GiftReceived? last = null;
            simulator.GiftReceived += g => last = g;

            simulator.SendSingleGift(simulator.CreateViewer(), SimulatedGift.Crown);

            Assert.That(last.Value.StreakEnded, Is.True);
            Assert.That(last.Value.CoinsEach * last.Value.RepeatCount, Is.EqualTo(100));
        }
    }
}
