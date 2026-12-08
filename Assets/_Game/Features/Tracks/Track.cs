using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

namespace MarbleRush.Features.Tracks
{
    /// <summary>
    /// The 3D course in the scene (requirements §5). Its centerline is a Unity Splines path; everything else
    /// (Start Slots, Progress, the Finish Line, respawn points, out-of-bounds) is measured along that path.
    /// Built by Marble Rush > Build Track; edit the spline in the Scene view and rebuild to reshape the course.
    /// </summary>
    public sealed class Track : MonoBehaviour
    {
        /// <summary>Samples per unit of path length when reading the spline. Dense enough for exact Progress.</summary>
        const float SamplesPerUnit = 10f;

        [Header("Path")]
        [SerializeField] SplineContainer path;
        [Tooltip("Distance along the path where the Finish Line is.")]
        [SerializeField] float finishDistance = 100f;

        [Header("Start Slots")]
        [SerializeField] float firstRowDistance = 0.6f;
        [SerializeField, Min(1)] int slotColumns = 6;
        [SerializeField, Min(1)] int slotRows = 5;
        [SerializeField] Vector2 slotSpacing = new Vector2(0.45f, 0.45f);

        [Header("Out of bounds")]
        [Tooltip("A marble this far from the centerline has left the Track.")]
        [SerializeField] float offTrackDistance = 3f;
        [Tooltip("Respawns put the marble this far behind its best Progress.")]
        [SerializeField] float respawnSetback = 2f;

        [Header("Parts")]
        [SerializeField] GameObject startGate;
        [SerializeField] Spinner[] spinners = new Spinner[0];

        PathProgress _progress;

        public SplineContainer Spline => path;
        public int SlotCount => slotColumns * slotRows;
        public float FinishDistance => finishDistance;
        public float OffTrackDistance => offTrackDistance;

        /// <summary>The centerline, read from the spline once and cached.</summary>
        public PathProgress Path => _progress ??= Sample(path);

        /// <summary>Reads a spline into a dense polyline in world space.</summary>
        public static PathProgress Sample(SplineContainer container)
        {
            int samples = Mathf.Max(2, Mathf.CeilToInt(container.CalculateLength() * SamplesPerUnit));
            var points = new List<Vector3>(samples + 1);
            for (int i = 0; i <= samples; i++)
                points.Add(container.EvaluatePosition(i / (float)samples));
            return new PathProgress(points);
        }

        /// <summary>Start Slots form a grid on the start platform: rows along the path, columns across it.</summary>
        public Pose GetSlotPose(int slot)
        {
            int column = slot % slotColumns;
            int row = slot / slotColumns;
            PathFrame frame = Path.FrameAt(firstRowDistance + row * slotSpacing.y);
            float across = (column - (slotColumns - 1) / 2f) * slotSpacing.x;
            Vector3 position = frame.Position + frame.Right * across + frame.Up * 0.2f;
            return new Pose(position, frame.Rotation);
        }

        /// <summary>0 at the start, 1 at the Finish Line.</summary>
        public float ProgressOf(float distance) => Mathf.Clamp01(distance / finishDistance);

        public bool IsOutOfBounds(float offPath) => offPath > offTrackDistance;

        /// <summary>A safe point on the centerline a little behind where the marble got to (requirements §7).</summary>
        public Vector3 GetRespawnPosition(float bestDistance)
        {
            PathFrame frame = Path.FrameAt(Mathf.Max(0f, bestDistance - respawnSetback));
            return frame.Position + frame.Up * 0.4f;
        }

        public void SetGateClosed(bool closed)
        {
            if (startGate != null)
                startGate.SetActive(closed);
        }

        public void RandomizeObstacles(System.Random random)
        {
            foreach (Spinner spinner in spinners)
                spinner.SetPhase((float)(random.NextDouble() * 360.0));
        }
    }
}
