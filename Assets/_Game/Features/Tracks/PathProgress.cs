using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarbleRush.Features.Tracks
{
    /// <summary>A point on the Track's centerline with its local axes. <see cref="Up"/> is tilted into turns (banking).</summary>
    public readonly struct PathFrame
    {
        public Vector3 Position { get; }
        public Vector3 Forward { get; }
        public Vector3 Right { get; }
        public Vector3 Up { get; }
        public float Distance { get; }

        public PathFrame(Vector3 position, Vector3 forward, Vector3 right, Vector3 up, float distance)
        {
            Position = position;
            Forward = forward;
            Right = right;
            Up = up;
            Distance = distance;
        }

        public Quaternion Rotation => Quaternion.LookRotation(Forward, Up);
    }

    /// <summary>
    /// The Track's centerline as a polyline, measured by distance from the start. Answers "how far along the course is
    /// this point" (Progress, requirements §5, §7) and "where is the course at this distance" (slots, respawns, cameras,
    /// the generated track surface). Pure geometry, no Unity scene objects.
    /// </summary>
    public sealed class PathProgress
    {
        const float DirectionSpan = 0.5f;  // Direction is measured over ±this distance, smoothing polyline corners.
        const float TurnSpan = 1.5f;       // Turn rate (for banking) is measured over ±this distance.

        readonly Vector3[] _points;
        readonly float[] _distances;

        /// <param name="points">Centerline points in order from start to finish; consecutive duplicates are ignored.</param>
        public PathProgress(IEnumerable<Vector3> points)
        {
            var kept = new List<Vector3>();
            foreach (Vector3 point in points)
                if (kept.Count == 0 || (point - kept[kept.Count - 1]).sqrMagnitude > 1e-10f)
                    kept.Add(point);
            if (kept.Count < 2)
                throw new ArgumentException("A path needs at least two distinct points.", nameof(points));

            _points = kept.ToArray();
            _distances = new float[_points.Length];
            for (int i = 1; i < _points.Length; i++)
                _distances[i] = _distances[i - 1] + Vector3.Distance(_points[i - 1], _points[i]);
        }

        public float Length => _distances[_distances.Length - 1];
        public int SegmentCount => _points.Length - 1;

        /// <summary>Distance from the start at the beginning of a segment.</summary>
        public float DistanceAtSegment(int segment) => _distances[Mathf.Clamp(segment, 0, SegmentCount)];

        /// <summary>The segment that contains <paramref name="distance"/> (clamped to the path).</summary>
        public int SegmentAt(float distance)
        {
            if (distance <= 0f) return 0;
            if (distance >= Length) return SegmentCount - 1;
            int index = Array.BinarySearch(_distances, distance);
            if (index < 0) index = ~index - 1;
            return Mathf.Clamp(index, 0, SegmentCount - 1);
        }

        public Vector3 PositionAt(float distance)
        {
            int segment = SegmentAt(distance);
            float start = _distances[segment];
            float length = _distances[segment + 1] - start;
            float t = Mathf.Clamp01((distance - start) / length);
            return Vector3.Lerp(_points[segment], _points[segment + 1], t);
        }

        /// <summary>Unit direction of travel at <paramref name="distance"/>, smoothed across polyline corners.</summary>
        public Vector3 DirectionAt(float distance)
        {
            float from = Mathf.Clamp(distance - DirectionSpan, 0f, Length);
            float to = Mathf.Clamp(distance + DirectionSpan, 0f, Length);
            Vector3 direction = PositionAt(to) - PositionAt(from);
            return direction.sqrMagnitude > 1e-12f ? direction.normalized : (_points[1] - _points[0]).normalized;
        }

        /// <summary>
        /// Signed heading change in degrees per unit of distance, seen from above. Positive turns right.
        /// </summary>
        public float TurnRateAt(float distance)
        {
            float from = Mathf.Clamp(distance - TurnSpan, 0f, Length);
            float to = Mathf.Clamp(distance + TurnSpan, 0f, Length);
            if (to - from < 1e-4f)
                return 0f;
            Vector3 a = Flatten(DirectionAt(from));
            Vector3 b = Flatten(DirectionAt(to));
            if (a == Vector3.zero || b == Vector3.zero)
                return 0f;
            return Vector3.SignedAngle(a, b, Vector3.up) / (to - from);
        }

        /// <summary>
        /// The course's local axes at <paramref name="distance"/>. The floor tilts into turns by
        /// <paramref name="bankPerTurnRate"/> degrees per (degree per unit) of turn, at most <paramref name="maxBankDegrees"/>.
        /// </summary>
        public PathFrame FrameAt(float distance, float bankPerTurnRate = 1.8f, float maxBankDegrees = 25f)
        {
            distance = Mathf.Clamp(distance, 0f, Length);
            Vector3 forward = DirectionAt(distance);
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            right = right.sqrMagnitude > 1e-8f ? right.normalized : Vector3.right;
            Vector3 up = Vector3.Cross(forward, right).normalized;

            // Rotating about +forward by a positive angle tilts Up toward the left, so a right turn needs a negative angle.
            float bank = -Mathf.Clamp(TurnRateAt(distance) * bankPerTurnRate, -maxBankDegrees, maxBankDegrees);
            // Rolling about forward stays in the right/up plane, so plain sin/cos does it (and runs outside the engine in tests).
            float cos = Mathf.Cos(bank * Mathf.Deg2Rad), sin = Mathf.Sin(bank * Mathf.Deg2Rad);
            Vector3 bankedRight = cos * right + sin * up;
            Vector3 bankedUp = cos * up - sin * right;
            return new PathFrame(PositionAt(distance), forward, bankedRight, bankedUp, distance);
        }

        /// <summary>Nearest point on the whole path. Use to start tracking; it can jump between stacked loops.</summary>
        public int FindNearestSegment(Vector3 point)
        {
            int best = 0;
            float bestSquared = float.PositiveInfinity;
            for (int segment = 0; segment < SegmentCount; segment++)
            {
                float squared = (Project(point, segment, out _) - point).sqrMagnitude;
                if (squared < bestSquared)
                {
                    bestSquared = squared;
                    best = segment;
                }
            }
            return best;
        }

        /// <summary>
        /// Follows a moving point along the path. Only segments within <paramref name="window"/> of the previous position
        /// are considered, so a marble on the lower loop of a spiral is never mistaken for one on the loop above it.
        /// </summary>
        /// <returns>The segment now nearest, to pass back as <paramref name="previousSegment"/> next time.</returns>
        public int Track(Vector3 point, int previousSegment, float window, out float distance, out float offPath)
        {
            previousSegment = Mathf.Clamp(previousSegment, 0, SegmentCount - 1);
            float center = _distances[previousSegment];
            int first = SegmentAt(center - window);
            int last = SegmentAt(center + window);

            int best = previousSegment;
            float bestSquared = float.PositiveInfinity;
            float bestT = 0f;
            for (int segment = first; segment <= last; segment++)
            {
                float squared = (Project(point, segment, out float t) - point).sqrMagnitude;
                if (squared < bestSquared)
                {
                    bestSquared = squared;
                    best = segment;
                    bestT = t;
                }
            }

            distance = _distances[best] + bestT * (_distances[best + 1] - _distances[best]);
            offPath = Mathf.Sqrt(bestSquared);
            return best;
        }

        Vector3 Project(Vector3 point, int segment, out float t)
        {
            Vector3 a = _points[segment];
            Vector3 ab = _points[segment + 1] - a;
            t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / ab.sqrMagnitude);
            return a + ab * t;
        }

        static Vector3 Flatten(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 1e-8f ? direction.normalized : Vector3.zero;
        }
    }
}
