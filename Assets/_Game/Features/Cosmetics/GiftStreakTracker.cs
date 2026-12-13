using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;

namespace MarbleRush.Features.Cosmetics
{
    /// <summary>A Gift Streak in progress or finished: one viewer sending one gift repeatedly, counted as a single gift.</summary>
    public sealed class GiftStreak
    {
        internal GiftStreak(Viewer viewer, string giftId, string giftName, int coinsEach)
        {
            Viewer = viewer;
            GiftId = giftId;
            GiftName = giftName;
            CoinsEach = coinsEach;
        }

        public Viewer Viewer { get; }
        public string GiftId { get; }
        public string GiftName { get; }
        public int CoinsEach { get; }
        public int Count { get; internal set; }
        public int TotalCoins => CoinsEach * Count;
        public bool IsEnded { get; internal set; }

        internal float LastHeardAt;
    }

    /// <summary>
    /// Merges the repeated Gift events of a streak into one <see cref="GiftStreak"/> (requirements §9).
    /// A streak ends when the Event Source marks it ended, or after <see cref="IdleSeconds"/> without news, in case the
    /// end message is lost. Time only moves through <see cref="Tick"/>.
    /// </summary>
    public sealed class GiftStreakTracker
    {
        public const float DefaultIdleSeconds = 3f;

        readonly Dictionary<(string userId, string giftId), GiftStreak> _open = new Dictionary<(string, string), GiftStreak>();
        readonly List<GiftStreak> _expired = new List<GiftStreak>();
        float _now;

        public GiftStreakTracker(float idleSeconds = DefaultIdleSeconds)
        {
            if (idleSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(idleSeconds));
            IdleSeconds = idleSeconds;
        }

        public float IdleSeconds { get; }

        /// <summary>A new streak began; raised before its first <see cref="Updated"/>.</summary>
        public event Action<GiftStreak> Started;

        /// <summary>The streak's count grew (also raised for its first gift).</summary>
        public event Action<GiftStreak> Updated;

        /// <summary>The streak is over; its count is final.</summary>
        public event Action<GiftStreak> Ended;

        public int OpenStreakCount => _open.Count;

        public void Receive(GiftReceived gift)
        {
            var key = (gift.Viewer.UserId, gift.GiftId);
            if (_open.TryGetValue(key, out GiftStreak streak) && gift.RepeatCount < streak.Count)
            {
                // The count went down: TikTok started a new streak of the same gift before ending the old one.
                End(key, streak);
                streak = null;
            }

            if (streak == null)
            {
                streak = new GiftStreak(gift.Viewer, gift.GiftId, gift.GiftName, gift.CoinsEach);
                _open[key] = streak;
                Started?.Invoke(streak);
            }

            streak.LastHeardAt = _now;
            if (gift.RepeatCount > streak.Count)
            {
                streak.Count = gift.RepeatCount;
                Updated?.Invoke(streak);
            }

            if (gift.StreakEnded)
                End(key, streak);
        }

        public void Tick(float deltaSeconds)
        {
            _now += Math.Max(0f, deltaSeconds);

            _expired.Clear();
            foreach (GiftStreak streak in _open.Values)
                if (_now - streak.LastHeardAt >= IdleSeconds)
                    _expired.Add(streak);

            foreach (GiftStreak streak in _expired)
                End((streak.Viewer.UserId, streak.GiftId), streak);
        }

        void End((string, string) key, GiftStreak streak)
        {
            _open.Remove(key);
            streak.IsEnded = true;
            Ended?.Invoke(streak);
        }
    }
}
