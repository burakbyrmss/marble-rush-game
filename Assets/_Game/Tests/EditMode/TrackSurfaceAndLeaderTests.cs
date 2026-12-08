using System.Collections.Generic;
using System.Linq;
using MarbleRush.Features.Racing;
using MarbleRush.Features.Tracks;
using NUnit.Framework;
using UnityEngine;

namespace MarbleRush.Tests.EditMode
{
    public class TrackSurfaceMeshTests
    {
        static PathProgress Straight(float length) =>
            new PathProgress(Enumerable.Range(0, 41).Select(i => new Vector3(0f, 0f, length * i / 40f)));

        [Test]
        public void SweepsTheProfileAlongThePath()
        {
            TrackSurfaceMesh.Data data = TrackSurfaceMesh.Build(Straight(10f), TrackSurfaceMesh.Channel, 1f, 0f, 10f, null);

            int rings = 11;
            int width = TrackSurfaceMesh.Channel.Length;
            Assert.That(data.Vertices.Count, Is.EqualTo(rings * width));
            Assert.That(data.Triangles.Count, Is.EqualTo((rings - 1) * (width - 1) * 6));
            Assert.That(data.Triangles.All(i => i >= 0 && i < data.Vertices.Count), Is.True);
        }

        [Test]
        public void FloorIsAtThePathAndRailsRiseAboveIt()
        {
            TrackSurfaceMesh.Data data = TrackSurfaceMesh.Build(Straight(10f), TrackSurfaceMesh.Channel, 1f, 0f, 10f, null);

            float lowest = data.Vertices.Min(v => v.y);
            float highest = data.Vertices.Max(v => v.y);
            Assert.That(lowest, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(highest, Is.GreaterThanOrEqualTo(0.6f), "Rails high enough to keep a 0.3-unit marble in.");
        }

        [Test]
        public void GapsHaveNoSurface()
        {
            var gap = new PathGap(4f, 6f);

            TrackSurfaceMesh.Data withGap = TrackSurfaceMesh.Build(Straight(10f), TrackSurfaceMesh.Channel, 1f, 0f, 10f, new[] { gap });
            TrackSurfaceMesh.Data without = TrackSurfaceMesh.Build(Straight(10f), TrackSurfaceMesh.Channel, 1f, 0f, 10f, null);

            int quadsPerRing = (TrackSurfaceMesh.Channel.Length - 1) * 6;
            Assert.That(without.Triangles.Count - withGap.Triangles.Count, Is.EqualTo(2 * quadsPerRing), "The two 1-unit sections inside 4–6 are skipped.");
        }

        [Test]
        public void FloorTrianglesFaceUp()
        {
            TrackSurfaceMesh.Data data = TrackSurfaceMesh.Build(Straight(10f), TrackSurfaceMesh.Channel, 1f, 0f, 10f, null);

            // Unity's front faces are clockwise; the cross product of a clockwise triangle points along its normal.
            int floorQuad = 2; // Profile points 2→3 are the flat floor.
            int t = floorQuad * 6;
            Vector3 a = data.Vertices[data.Triangles[t]], b = data.Vertices[data.Triangles[t + 1]], c = data.Vertices[data.Triangles[t + 2]];
            Vector3 normal = Vector3.Cross(b - a, c - a);
            Assert.That(normal.y, Is.GreaterThan(0f));
        }
    }

    /// <summary>Requirements §5: the Leaders are the top 3 by finish order, then Progress.</summary>
    public class LeaderPickerTests
    {
        static List<int> Top(params RaceStanding[] standings)
        {
            var result = new List<int>();
            LeaderPicker.PickTop(standings, LeaderPicker.LeaderCount, result);
            return result;
        }

        [Test]
        public void PicksTheThreeFurthestMarbles_BestFirst()
        {
            List<int> top = Top(
                new RaceStanding(0, 0.2f), new RaceStanding(0, 0.9f), new RaceStanding(0, 0.5f),
                new RaceStanding(0, 0.7f), new RaceStanding(0, 0.1f));

            Assert.That(top, Is.EqualTo(new[] { 1, 3, 2 }));
        }

        [Test]
        public void FinishersLeadInCrossingOrder()
        {
            List<int> top = Top(
                new RaceStanding(0, 0.99f), new RaceStanding(2, 1f), new RaceStanding(1, 1f), new RaceStanding(0, 0.5f));

            Assert.That(top, Is.EqualTo(new[] { 2, 1, 0 }));
        }

        [Test]
        public void FewerThanThreeMarbles_AllLead()
        {
            Assert.That(Top(new RaceStanding(0, 0.3f), new RaceStanding(0, 0.6f)), Is.EqualTo(new[] { 1, 0 }));
            Assert.That(Top(), Is.Empty);
        }

        [Test]
        public void IsAhead_FinishedBeatsUnfinished()
        {
            Assert.That(LeaderPicker.IsAhead(new RaceStanding(5, 1f), new RaceStanding(0, 0.99f)), Is.True);
            Assert.That(LeaderPicker.IsAhead(new RaceStanding(0, 0.99f), new RaceStanding(5, 1f)), Is.False);
        }
    }
}
