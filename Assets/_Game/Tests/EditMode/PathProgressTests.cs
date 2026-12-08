using System.Collections.Generic;
using System.Linq;
using MarbleRush.Features.Tracks;
using NUnit.Framework;
using UnityEngine;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>Requirements §5, §7: Progress along the course, respawn points and banking.</summary>
    public class PathProgressTests
    {
        const float Tolerance = 1e-3f;

        static PathProgress Straight(float length = 10f, int samples = 11) =>
            new PathProgress(Enumerable.Range(0, samples).Select(i => new Vector3(0f, 0f, length * i / (samples - 1))));

        /// <summary>A descending helix: 3 turns of radius 6, dropping 4 units per turn, so loops sit stacked above each other.</summary>
        static PathProgress Helix(out float lengthPerTurn)
        {
            var points = new List<Vector3>();
            const int perTurn = 72;
            for (int i = 0; i <= perTurn * 3; i++)
            {
                float angle = i * 2f * Mathf.PI / perTurn;
                points.Add(new Vector3(6f * Mathf.Sin(angle), -4f * i / perTurn, -6f * Mathf.Cos(angle)));
            }
            var path = new PathProgress(points);
            lengthPerTurn = path.Length / 3f;
            return path;
        }

        [Test]
        public void Length_IsTheSumOfSegments()
        {
            Assert.That(Straight(10f).Length, Is.EqualTo(10f).Within(Tolerance));
        }

        [Test]
        public void DuplicatePoints_AreIgnored()
        {
            var path = new PathProgress(new[] { Vector3.zero, Vector3.zero, Vector3.forward, Vector3.forward });

            Assert.That(path.SegmentCount, Is.EqualTo(1));
        }

        [Test]
        public void PositionAt_InterpolatesAndClamps()
        {
            PathProgress path = Straight(10f);

            Assert.That(path.PositionAt(2.5f).z, Is.EqualTo(2.5f).Within(Tolerance));
            Assert.That(path.PositionAt(-5f).z, Is.EqualTo(0f).Within(Tolerance));
            Assert.That(path.PositionAt(50f).z, Is.EqualTo(10f).Within(Tolerance));
        }

        [Test]
        public void Track_ProjectsOntoThePathAndMeasuresTheOffset()
        {
            PathProgress path = Straight(10f);

            path.Track(new Vector3(1.5f, 0f, 4.2f), 0, 20f, out float distance, out float offPath);

            Assert.That(distance, Is.EqualTo(4.2f).Within(Tolerance));
            Assert.That(offPath, Is.EqualTo(1.5f).Within(Tolerance));
        }

        [Test]
        public void Track_StaysOnItsOwnLoopOfAStackedSpiral()
        {
            PathProgress path = Helix(out float lengthPerTurn);

            // A marble on the second loop, sitting closer to the first loop's floor than to its own (it bounced up).
            float trueDistance = lengthPerTurn * 1.25f;
            Vector3 marble = path.PositionAt(trueDistance) + Vector3.up * 2.2f;
            int segment = path.SegmentAt(trueDistance - 0.5f);

            path.Track(marble, segment, 3f, out float tracked, out _);
            path.Track(marble, path.FindNearestSegment(marble), 3f, out float global, out _);

            Assert.That(tracked, Is.EqualTo(trueDistance).Within(0.3f), "Local tracking keeps the right loop.");
            Assert.That(global, Is.LessThan(trueDistance - lengthPerTurn / 2f), "A global search would jump to the loop above.");
        }

        [Test]
        public void SegmentAt_FindsTheContainingSegment()
        {
            PathProgress path = Straight(10f);

            Assert.That(path.SegmentAt(3.5f), Is.EqualTo(3));
            Assert.That(path.SegmentAt(10f), Is.EqualTo(path.SegmentCount - 1));
        }

        [Test]
        public void Frame_OnAStraight_IsLevel()
        {
            PathFrame frame = Straight(10f).FrameAt(5f);

            Assert.That(Vector3.Angle(frame.Forward, Vector3.forward), Is.LessThan(0.1f));
            Assert.That(Vector3.Angle(frame.Up, Vector3.up), Is.LessThan(0.1f));
            Assert.That(Vector3.Angle(frame.Right, Vector3.right), Is.LessThan(0.1f));
        }

        [Test]
        public void Frame_BanksIntoATurn()
        {
            // A right turn: heading +Z, curving toward +X.
            var points = new List<Vector3>();
            for (int i = 0; i <= 90; i++)
            {
                float angle = i * Mathf.Deg2Rad;
                points.Add(new Vector3(5f - 5f * Mathf.Cos(angle), 0f, 5f * Mathf.Sin(angle)));
            }
            var path = new PathProgress(points);

            PathFrame frame = path.FrameAt(path.Length / 2f);

            Assert.That(path.TurnRateAt(path.Length / 2f), Is.GreaterThan(0f), "Right turns are positive.");
            Assert.That(Vector3.Dot(frame.Up, frame.Right), Is.EqualTo(0f).Within(1e-4f), "Axes stay perpendicular.");
            Vector3 center = new Vector3(5f, 0f, 0f);
            Vector3 towardCenter = (center - frame.Position).normalized;
            Assert.That(Vector3.Dot(frame.Up, towardCenter), Is.GreaterThan(0.1f), "Up leans toward the inside of the turn.");
        }

        [Test]
        public void Banking_IsCapped()
        {
            var points = new List<Vector3>();
            for (int i = 0; i <= 180; i++)
            {
                float angle = i * Mathf.Deg2Rad;
                points.Add(new Vector3(1f - Mathf.Cos(angle), 0f, Mathf.Sin(angle))); // Very tight: radius 1.
            }
            var path = new PathProgress(points);

            PathFrame frame = path.FrameAt(path.Length / 2f, bankPerTurnRate: 1.8f, maxBankDegrees: 25f);

            Assert.That(Vector3.Angle(frame.Up, Vector3.up), Is.EqualTo(25f).Within(0.5f));
        }
    }
}
