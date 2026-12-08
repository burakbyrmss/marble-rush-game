using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarbleRush.Features.Tracks
{
    /// <summary>A stretch of the path with no track surface, such as the gap of a jump.</summary>
    public readonly struct PathGap
    {
        public float From { get; }
        public float To { get; }

        public PathGap(float from, float to)
        {
            if (to <= from) throw new ArgumentException("A gap must end after it starts.");
            From = from;
            To = to;
        }

        public bool Contains(float distance) => distance > From && distance < To;
    }

    /// <summary>
    /// Generates the track surface: a cross-section profile (the U-shaped channel with rails) swept along the path,
    /// tilted with the path's banking. Pure mesh data, turned into a Unity Mesh by the track builder.
    /// </summary>
    public static class TrackSurfaceMesh
    {
        /// <summary>
        /// The default channel for a 3-unit-wide floor: 0.6-unit rails that flare slightly outward.
        /// X is across the track (right positive), Y is up from the floor.
        /// </summary>
        public static readonly Vector2[] Channel =
        {
            new Vector2(-1.7f, 0.65f), new Vector2(-1.5f, 0.1f), new Vector2(-1.38f, 0f),
            new Vector2(1.38f, 0f), new Vector2(1.5f, 0.1f), new Vector2(1.7f, 0.65f),
        };

        public sealed class Data
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <param name="spacing">Distance between cross-sections. Smaller is smoother but heavier.</param>
        public static Data Build(PathProgress path, Vector2[] profile, float spacing, float fromDistance, float toDistance,
            IReadOnlyList<PathGap> gaps)
        {
            if (profile == null || profile.Length < 2) throw new ArgumentException("A profile needs at least two points.", nameof(profile));
            if (spacing <= 0f) throw new ArgumentOutOfRangeException(nameof(spacing));

            fromDistance = Mathf.Clamp(fromDistance, 0f, path.Length);
            toDistance = Mathf.Clamp(toDistance, fromDistance, path.Length);
            int rings = Mathf.Max(2, Mathf.CeilToInt((toDistance - fromDistance) / spacing) + 1);

            var data = new Data();
            var ringDistances = new float[rings];
            for (int ring = 0; ring < rings; ring++)
            {
                float distance = Mathf.Lerp(fromDistance, toDistance, ring / (float)(rings - 1));
                ringDistances[ring] = distance;
                PathFrame frame = path.FrameAt(distance);
                foreach (Vector2 point in profile)
                    data.Vertices.Add(frame.Position + frame.Right * point.x + frame.Up * point.y);
            }

            int width = profile.Length;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                float middle = (ringDistances[ring] + ringDistances[ring + 1]) / 2f;
                if (InGap(middle, gaps))
                    continue;

                int a = ring * width;
                int b = (ring + 1) * width;
                for (int i = 0; i < width - 1; i++)
                {
                    // Two triangles per quad, wound so the inside of the channel faces up.
                    data.Triangles.Add(a + i); data.Triangles.Add(b + i); data.Triangles.Add(a + i + 1);
                    data.Triangles.Add(a + i + 1); data.Triangles.Add(b + i); data.Triangles.Add(b + i + 1);
                }
            }

            return data;
        }

        static bool InGap(float distance, IReadOnlyList<PathGap> gaps)
        {
            if (gaps == null) return false;
            foreach (PathGap gap in gaps)
                if (gap.Contains(distance))
                    return true;
            return false;
        }
    }
}
