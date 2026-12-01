using UnityEngine;

namespace MarbleRush.Core.Configuration
{
    /// <summary>
    /// Tunable game settings, edited in the Inspector (Assets > Create > Marble Rush > Game Settings).
    /// Defaults match docs/requirements.md §1 and §3.
    /// </summary>
    [CreateAssetMenu(menuName = "Marble Rush/Game Settings", fileName = "GameSettings")]
    public sealed class GameSettings : ScriptableObject
    {
        [Header("Race Cycle (seconds)")]
        [SerializeField, Min(1f)] float lobbySeconds = 60f;
        [SerializeField, Min(1f)] float countdownSeconds = 5f;
        [SerializeField, Min(1f)] float raceTimeLimitSeconds = 90f;
        [SerializeField, Min(1f)] float resultsSeconds = 12f;

        [Header("Field")]
        [Tooltip("Maximum number of Players in one race.")]
        [SerializeField, Min(1)] int playerCap = 30;
        [Tooltip("House Marbles fill the field up to this many marbles.")]
        [SerializeField, Min(0)] int minimumField = 8;

        public float LobbySeconds => lobbySeconds;
        public float CountdownSeconds => countdownSeconds;
        public float RaceTimeLimitSeconds => raceTimeLimitSeconds;
        public float ResultsSeconds => resultsSeconds;
        public int PlayerCap => playerCap;
        public int MinimumField => minimumField;
    }
}
