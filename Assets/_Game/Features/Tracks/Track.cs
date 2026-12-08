using UnityEngine;

namespace MarbleRush.Features.Tracks
{
    /// <summary>
    /// The course in the scene: where the Start Slots are, where the Finish Line is, what counts as out of
    /// bounds, and the obstacles to randomize. Geometry is built by Marble Rush > Build Track.
    /// The board is 9 × 16 world units, centered on the origin, matching the 9:16 frame.
    /// </summary>
    public sealed class Track : MonoBehaviour
    {
        [Header("Start Slots")]
        [SerializeField] Vector2 firstSlot = new Vector2(-3.6f, 7.5f);
        [SerializeField, Min(1)] int slotColumns = 10;
        [SerializeField, Min(1)] int slotRows = 3;
        [SerializeField] Vector2 slotSpacing = new Vector2(0.8f, 0.4f);

        [Header("Course")]
        [SerializeField] float finishLineY = -6.6f;
        [SerializeField] float respawnY = 6.2f;
        [SerializeField] float respawnHalfWidth = 3.5f;

        [Header("Out of bounds")]
        [SerializeField] float boundsHalfWidth = 4.9f;
        [SerializeField] float boundsBottomY = -8.5f;
        [SerializeField] float boundsTopY = 9f;

        [Header("Parts")]
        [SerializeField] GameObject startGate;
        [SerializeField] Spinner[] spinners = new Spinner[0];

        public int SlotCount => slotColumns * slotRows;
        public float StartY => firstSlot.y;
        public float FinishLineY => finishLineY;

        public Vector3 GetSlotPosition(int slot)
        {
            int column = slot % slotColumns;
            int row = slot / slotColumns;
            return new Vector3(firstSlot.x + column * slotSpacing.x, firstSlot.y - row * slotSpacing.y, 0f);
        }

        public bool IsOutOfBounds(Vector2 position) =>
            Mathf.Abs(position.x) > boundsHalfWidth || position.y < boundsBottomY || position.y > boundsTopY;

        public Vector3 GetRespawnPosition(System.Random random)
        {
            float x = Mathf.Lerp(-respawnHalfWidth, respawnHalfWidth, (float)random.NextDouble());
            return new Vector3(x, respawnY, 0f);
        }

        /// <summary>0 at the start, 1 at the Finish Line, from the lowest point a marble has reached (§7).</summary>
        public float ProgressOf(float lowestY) => Mathf.Clamp01((StartY - lowestY) / (StartY - finishLineY));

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
