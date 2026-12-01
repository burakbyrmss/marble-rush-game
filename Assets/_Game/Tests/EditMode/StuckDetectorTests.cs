using MarbleRush.Features.Marbles;
using NUnit.Framework;
using UnityEngine;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §7: stuck marbles get at most 3 Nudges, each after 3 s without moving.</summary>
    public class StuckDetectorTests
    {
        const float Step = 0.01f;
        static readonly StuckRules Rules = new StuckRules(windowSeconds: 3f, minDistance: 0.15f, maxNudges: 3);

        StuckDetector _detector;

        [SetUp]
        public void SetUp()
        {
            _detector = new StuckDetector(Rules);
            _detector.Watch(0f, Vector2.zero);
        }

        /// <summary>Feeds a still marble from <paramref name="from"/> to <paramref name="to"/>; returns the Nudge count.</summary>
        int HoldStill(float from, float to, Vector2 position)
        {
            int nudges = 0;
            for (float t = from; t <= to + 1e-4f; t += Step)
                if (_detector.Update(t, position))
                    nudges++;
            return nudges;
        }

        [Test]
        public void StillForLessThanTheWindow_NoNudge()
        {
            Assert.That(HoldStill(0f, 2.9f, Vector2.zero), Is.EqualTo(0));
        }

        [Test]
        public void StillForTheWindow_OneNudge()
        {
            Assert.That(HoldStill(0f, 3.05f, Vector2.zero), Is.EqualTo(1));
            Assert.That(_detector.NudgesGiven, Is.EqualTo(1));
        }

        [Test]
        public void SmallWobbles_StillCountAsStuck()
        {
            int nudges = 0;
            for (float t = 0f; t <= 3.05f; t += Step)
                if (_detector.Update(t, new Vector2(Mathf.Sin(t * 20f) * 0.05f, 0f)))
                    nudges++;

            Assert.That(nudges, Is.EqualTo(1));
        }

        [Test]
        public void MovingMarble_IsNeverNudged()
        {
            int nudges = 0;
            for (float t = 0f; t <= 20f; t += Step)
                if (_detector.Update(t, new Vector2(0f, -t)))
                    nudges++;

            Assert.That(nudges, Is.EqualTo(0));
        }

        [Test]
        public void NudgesStopAtTheMaximum()
        {
            Assert.That(HoldStill(0f, 30f, Vector2.zero), Is.EqualTo(3));
        }

        [Test]
        public void MovingRestartsTheWindow()
        {
            HoldStill(0f, 2.5f, Vector2.zero);
            _detector.Update(2.6f, new Vector2(1f, 0f));

            Assert.That(HoldStill(2.7f, 5.5f, new Vector2(1f, 0f)), Is.EqualTo(0));
        }

        [Test]
        public void Reset_ClearsTheNudgeCountAndStopsWatching()
        {
            HoldStill(0f, 30f, Vector2.zero);

            _detector.Reset();

            Assert.That(_detector.NudgesGiven, Is.EqualTo(0));
            Assert.That(HoldStill(30f, 40f, Vector2.zero), Is.EqualTo(0), "Not watching until Watch is called.");
        }
    }
}
