using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;

namespace MarbleRush.Features.Cosmetics
{
    /// <summary>A Supporter's gift as the effects see it: who, what, how many, and its Gift Tier.</summary>
    public readonly struct SupporterGift
    {
        public SupporterGift(Viewer viewer, string giftName, int count, int totalCoins, GiftTier tier)
        {
            Viewer = viewer;
            GiftName = giftName;
            Count = count;
            TotalCoins = totalCoins;
            Tier = tier;
        }

        public Viewer Viewer { get; }
        public string GiftName { get; }
        public int Count { get; }
        public int TotalCoins { get; }
        public GiftTier Tier { get; }
    }

    /// <summary>
    /// Decides what each gift does (requirements §9, §10). Gifts are cosmetic only: this class never touches physics,
    /// Start Slots or results.
    /// <list type="bullet">
    /// <item>With Gift Join on, a gift from a viewer who has not joined counts as their Join Command.</item>
    /// <item>A Player in the current race gets a marble effect as soon as their streak reaches a tier, upgraded live as
    /// the streak grows. Effects last until the race ends.</item>
    /// <item>Anyone else gets a banner or a celebration once their streak ends, sized by its final total.</item>
    /// </list>
    /// Whether a sender is racing is decided when their streak starts, after Gift Join has had its chance to seat them.
    /// </summary>
    public sealed class GiftRouter : IDisposable
    {
        sealed class StreakState
        {
            public bool IsRacer;
            public bool Expired;
            public GiftTier? Shown;
        }

        readonly ILiveEventSource _source;
        readonly Roster _roster;
        readonly RaceCycle _cycle;
        readonly GiftTierRules _tiers;
        readonly GiftStreakTracker _streaks;
        readonly Dictionary<GiftStreak, StreakState> _states = new Dictionary<GiftStreak, StreakState>();
        readonly Dictionary<string, GiftTier> _racerTiers = new Dictionary<string, GiftTier>();

        public GiftRouter(ILiveEventSource source, Roster roster, RaceCycle cycle, GiftTierRules tiers, bool giftJoinEnabled,
            float streakIdleSeconds = GiftStreakTracker.DefaultIdleSeconds)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _cycle = cycle ?? throw new ArgumentNullException(nameof(cycle));
            _tiers = tiers;
            GiftJoinEnabled = giftJoinEnabled;
            _streaks = new GiftStreakTracker(streakIdleSeconds);

            _streaks.Started += OnStreakStarted;
            _streaks.Updated += OnStreakUpdated;
            _streaks.Ended += OnStreakEnded;
            _source.GiftReceived += _streaks.Receive;
            _cycle.PhaseChanged += OnPhaseChanged;
        }

        /// <summary>"Gifts also count as joins" (§10). Off by default; the change applies to the next gift.</summary>
        public bool GiftJoinEnabled { get; set; }

        /// <summary>A Player's streak reached a tier (its first gift, or a higher tier than shown so far).</summary>
        public event Action<SupporterGift> RacerGift;

        /// <summary>A streak from a viewer who is not racing ended.</summary>
        public event Action<SupporterGift> SpectatorGift;

        /// <summary>A new Lobby opened: every marble effect from the last race ends.</summary>
        public event Action RaceEffectsCleared;

        /// <summary>The highest tier a Player has reached this race, or null if they have not gifted.</summary>
        public GiftTier? RacerTierOf(string userId) => _racerTiers.TryGetValue(userId, out GiftTier tier) ? tier : (GiftTier?)null;

        public void Tick(float deltaSeconds) => _streaks.Tick(deltaSeconds);

        bool IsRacing(Viewer viewer) =>
            _cycle.Phase != RacePhase.Results && _roster.IsSeated(viewer.UserId);

        bool HasJoined(Viewer viewer) => _roster.IsPending(viewer.UserId) || IsRacing(viewer);

        void OnStreakStarted(GiftStreak streak)
        {
            if (GiftJoinEnabled && !HasJoined(streak.Viewer))
                _roster.RequestJoin(streak.Viewer);

            _states[streak] = new StreakState { IsRacer = IsRacing(streak.Viewer) };
        }

        void OnStreakUpdated(GiftStreak streak)
        {
            StreakState state = _states[streak];
            if (!state.IsRacer || state.Expired)
                return;

            GiftTier tier = _tiers.Classify(streak.TotalCoins);
            if (state.Shown.HasValue && tier <= state.Shown.Value)
                return;

            state.Shown = tier;
            string userId = streak.Viewer.UserId;
            if (!_racerTiers.TryGetValue(userId, out GiftTier best) || tier > best)
                _racerTiers[userId] = tier;
            RacerGift?.Invoke(ToGift(streak, tier));
        }

        void OnStreakEnded(GiftStreak streak)
        {
            if (!_states.Remove(streak, out StreakState state) || state.IsRacer)
                return;
            SpectatorGift?.Invoke(ToGift(streak, _tiers.Classify(streak.TotalCoins)));
        }

        void OnPhaseChanged(RacePhase phase)
        {
            if (phase == RacePhase.Results)
            {
                // The race is over: a Player still tapping gets no more marble effects from this streak.
                foreach (StreakState state in _states.Values)
                    if (state.IsRacer)
                        state.Expired = true;
            }
            else if (phase == RacePhase.Lobby)
            {
                _racerTiers.Clear();
                RaceEffectsCleared?.Invoke();
            }
        }

        static SupporterGift ToGift(GiftStreak streak, GiftTier tier) =>
            new SupporterGift(streak.Viewer, streak.GiftName, streak.Count, streak.TotalCoins, tier);

        public void Dispose()
        {
            _source.GiftReceived -= _streaks.Receive;
            _cycle.PhaseChanged -= OnPhaseChanged;
        }
    }
}
