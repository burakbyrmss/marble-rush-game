using UnityEngine;

namespace MarbleRush.Core.Configuration
{
    /// <summary>
    /// Tunable game settings, edited in the Inspector (Assets > Create > Marble Rush > Game Settings).
    /// Defaults match docs/requirements.md §1, §3, §7, §9 and §10.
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

        [Header("Stuck marbles")]
        [Tooltip("Seconds a marble must stay still before it gets a Nudge.")]
        [SerializeField, Min(0.5f)] float stuckSeconds = 3f;
        [Tooltip("Most Nudges one marble gets in one race.")]
        [SerializeField, Min(0)] int maxNudges = 3;

        [Header("Gifts (cosmetic only)")]
        [Tooltip("\"Gifts also count as joins\" (requirements §10). Off by default.")]
        [SerializeField] bool giftJoin;
        [Tooltip("A Gift Streak worth at least this many coins is Medium (trail, confetti).")]
        [SerializeField, Min(1)] int giftMediumFromCoins = 10;
        [Tooltip("A Gift Streak worth at least this many coins is Large (aura, celebration).")]
        [SerializeField, Min(2)] int giftLargeFromCoins = 100;
        [Tooltip("Most gift banners on screen at once; extra gifts merge into \"+N more\".")]
        [SerializeField, Min(1)] int maxGiftBanners = 3;
        [Tooltip("Seconds each gift banner stays up.")]
        [SerializeField, Min(0.5f)] float giftBannerSeconds = 4f;

        public float LobbySeconds => lobbySeconds;
        public float CountdownSeconds => countdownSeconds;
        public float RaceTimeLimitSeconds => raceTimeLimitSeconds;
        public float ResultsSeconds => resultsSeconds;
        public int PlayerCap => playerCap;
        public int MinimumField => minimumField;
        public float StuckSeconds => stuckSeconds;
        public int MaxNudges => maxNudges;
        public bool GiftJoin => giftJoin;
        public int GiftMediumFromCoins => giftMediumFromCoins;
        public int GiftLargeFromCoins => Mathf.Max(giftLargeFromCoins, giftMediumFromCoins + 1);
        public int MaxGiftBanners => maxGiftBanners;
        public float GiftBannerSeconds => giftBannerSeconds;
    }
}
