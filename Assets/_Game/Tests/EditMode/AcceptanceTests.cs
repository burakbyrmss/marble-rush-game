using System.Collections.Generic;
using System.Linq;
using MarbleRush.Core.Events;
using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using MarbleRush.Integrations;
using MarbleRush.Shared;
using NUnit.Framework;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>
    /// The logic half of the MVP acceptance criteria (docs/milestones.md). Frame rate and the 3-hour soak still need
    /// a Play-mode run; these check that nothing is lost or exceeded on the way.
    /// </summary>
    public class AcceptanceTests
    {
        const float Frame = 1f / 60f;

        [Test]
        public void JoinBurst_200In1s_Seats30_RestPending_NoneLost()
        {
            var simulator = new Simulator(seed: 7);
            var roster = new Roster(new FieldRules(30, 8));
            roster.OpenLobby();
            using var joins = new JoinCommandHandler(simulator, roster);

            simulator.StartJoinBurst(200, 1f);
            for (int i = 0; i < 60; i++)
                simulator.Tick(Frame);

            Assert.That(simulator.BurstJoinsRemaining, Is.Zero);
            Assert.That(roster.Seated.Count, Is.EqualTo(30));
            Assert.That(roster.Pending.Count, Is.EqualTo(170));
            Assert.That(roster.Seated.Concat(roster.Pending).Select(v => v.UserId).Distinct().Count(), Is.EqualTo(200));
        }

        [Test]
        public void GiftBurst_100In5s_NeverExceedsTheBannerMaximum()
        {
            var simulator = new Simulator(seed: 7);
            var roster = new Roster(new FieldRules(30, 8));
            var cycle = new RaceCycle(new RaceCycleTimings(60f, 5f, 90f, 12f), roster);
            using var router = new GiftRouter(simulator, roster, cycle, GiftTierRules.Default, giftJoinEnabled: false);
            var banners = new BannerQueue<SupporterGift>(maxVisible: 3, showSeconds: 4f);
            int spectatorGifts = 0;
            router.SpectatorGift += gift =>
            {
                spectatorGifts++;
                banners.Add(gift); // Worst case: even Large gifts become banners (when a celebration is already showing).
            };
            cycle.Start();

            int mostVisible = 0;
            simulator.StartGiftBurst(100, 5f);
            for (int i = 0; i < 60 * 6; i++)
            {
                simulator.Tick(Frame);
                router.Tick(Frame);
                banners.Tick(Frame);
                mostVisible = System.Math.Max(mostVisible, banners.Visible.Count);
            }

            Assert.That(spectatorGifts, Is.EqualTo(100), "Every gift reached the router.");
            Assert.That(mostVisible, Is.LessThanOrEqualTo(3));
        }

        [Test]
        public void GiftBurst_IsSpreadOverItsDuration()
        {
            var simulator = new Simulator(seed: 7);
            var sent = new List<GiftReceived>();
            simulator.GiftReceived += sent.Add;

            simulator.StartGiftBurst(100, 5f);
            for (int i = 0; i < 60; i++)
                simulator.Tick(Frame);

            Assert.That(sent.Count, Is.InRange(18, 22), "About a fifth after one second.");
            Assert.That(sent.All(g => g.StreakEnded), Is.True);
        }

        [Test]
        public void Soak_SendsSteadyTraffic_FromABoundedViewerPool()
        {
            var simulator = new Simulator(seed: 7);
            int chats = 0, gifts = 0;
            simulator.ChatReceived += _ => chats++;
            simulator.GiftReceived += _ => gifts++;

            simulator.StartSoak(new SoakRates(joinsPerSecond: 1f, giftsPerSecond: 0.5f, noisePerSecond: 0f, viewerPool: 50));
            for (int i = 0; i < 60 * 600; i++) // Ten simulated minutes.
                simulator.Tick(Frame);

            Assert.That(chats, Is.InRange(590, 610));
            Assert.That(gifts, Is.GreaterThanOrEqualTo(290), "At least one event per gift; streaks send several.");
            Assert.That(simulator.Viewers.Count, Is.EqualTo(50), "A long soak does not create viewers without end.");
        }

        [Test]
        public void Soak_StopsWhenAsked()
        {
            var simulator = new Simulator(seed: 7);
            int events = 0;
            simulator.ChatReceived += _ => events++;
            simulator.StartSoak(new SoakRates(5f, 0f, 0f, 10));
            simulator.Tick(1f);
            simulator.StopSoak();
            int before = events;

            simulator.Tick(10f);

            Assert.That(simulator.IsSoaking, Is.False);
            Assert.That(events, Is.EqualTo(before));
        }
    }

    public class FrameStatsTests
    {
        [Test]
        public void ReportsTheAverageAndTheWorstFrame()
        {
            var stats = new FrameStats(warmupSeconds: 0f);

            for (int i = 0; i < 59; i++)
                stats.AddFrame(1f / 60f);
            stats.AddFrame(0.1f); // One 100 ms hitch completes the second.

            Assert.That(stats.Fps, Is.EqualTo(60f / (59f / 60f + 0.1f)).Within(0.01f));
            Assert.That(stats.WorstFrameFps, Is.EqualTo(10f).Within(0.01f));
        }

        [Test]
        public void LowestFps_IgnoresTheWarmup_AndResets()
        {
            var stats = new FrameStats(warmupSeconds: 1f);
            for (int i = 0; i < 10; i++) stats.AddFrame(0.1f);  // A slow loading second: ignored.
            for (int i = 0; i < 60; i++) stats.AddFrame(1f / 60f);
            for (int i = 0; i < 80; i++) stats.AddFrame(1f / 40f); // Two seconds, so at least one whole window is slow.

            Assert.That(stats.LowestFps, Is.EqualTo(40f).Within(0.5f));

            stats.ResetLowest();
            Assert.That(float.IsPositiveInfinity(stats.LowestFps), Is.True);
        }
    }
}
