using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;

namespace MarbleRush.Integrations
{
    /// <summary>A gift the Simulator can send. Coin values mirror TikTok's spread of cheap and expensive gifts.</summary>
    public readonly struct SimulatedGift
    {
        public SimulatedGift(string id, string name, int coins)
        {
            Id = id;
            Name = name;
            Coins = coins;
        }

        public string Id { get; }
        public string Name { get; }
        public int Coins { get; }

        public static readonly SimulatedGift Rose = new SimulatedGift("sim-rose", "Gül", 1);
        public static readonly SimulatedGift Heart = new SimulatedGift("sim-heart", "Kalp", 5);
        public static readonly SimulatedGift Crown = new SimulatedGift("sim-crown", "Taç", 100);
    }

    /// <summary>
    /// Steady background traffic for the 3-hour soak test (MVP acceptance criteria). Rates are per second.
    /// Viewers come from a fixed pool, so a long run does not create viewers (and memory) without end.
    /// </summary>
    public readonly struct SoakRates
    {
        public SoakRates(float joinsPerSecond, float giftsPerSecond, float noisePerSecond, int viewerPool)
        {
            JoinsPerSecond = Math.Max(0f, joinsPerSecond);
            GiftsPerSecond = Math.Max(0f, giftsPerSecond);
            NoisePerSecond = Math.Max(0f, noisePerSecond);
            ViewerPool = Math.Max(1, viewerPool);
        }

        public float JoinsPerSecond { get; }
        public float GiftsPerSecond { get; }
        public float NoisePerSecond { get; }
        public int ViewerPool { get; }

        /// <summary>About 50 joins and 20 gifts per two-minute Race Cycle from 400 regular viewers.</summary>
        public static SoakRates Default => new SoakRates(0.4f, 0.15f, 0.2f, 400);
    }

    /// <summary>
    /// The development Event Source (requirements §8): produces fake Viewers, their chat and their gifts, including
    /// timed bursts for load testing and Gift Streaks spread over time. Time only moves through <see cref="Tick"/>.
    /// </summary>
    public sealed class Simulator : ILiveEventSource
    {
        static readonly string[] Names =
        {
            "Ayşe", "Mehmet", "Zeynep", "Emre", "Elif", "Burak", "Selin", "Can", "Deniz", "Gökhan",
            "Şule", "İlker", "Öykü", "Çağla", "Ümit", "Irmak", "Barış", "Gül", "Oğuz", "Ilgın",
        };

        static readonly string[] Decorations = { "", "", "", " 🔥", "✨", "_TR", " ⚽", "🌙" };

        /// <summary>Ways real viewers type the Join Command; all of them must match (§2).</summary>
        static readonly string[] JoinVariants = { "katıl", "Katıl", "KATIL", "katil", "!katıl", "  katıl " };

        /// <summary>Chat that must never join (§2).</summary>
        static readonly string[] NoiseMessages = { "katil kim?", "katıl hadi", "merhaba", "katıll", "selam herkese 👋", "! katıl" };

        readonly Random _random;
        readonly List<Viewer> _viewers = new List<Viewer>();
        readonly Spread _joinBurst = new Spread();
        readonly Spread _giftBurst = new Spread();
        readonly List<Viewer> _soakViewers = new List<Viewer>();
        SoakRates? _soak;
        double _soakJoins, _soakGifts, _soakNoise;

        /// <summary>A number of events spread evenly over a time span.</summary>
        sealed class Spread
        {
            int _left;
            float _secondsLeft;
            double _carry;

            public int Left => _left;

            public void Start(int count, float seconds)
            {
                _left = count;
                _secondsLeft = seconds;
                _carry = 0d;
            }

            /// <summary>How many events are due after <paramref name="deltaSeconds"/> more seconds.</summary>
            public int Take(float deltaSeconds)
            {
                if (_left == 0)
                    return 0;
                float step = Math.Min(deltaSeconds, _secondsLeft);
                _carry += _left * (double)step / _secondsLeft;
                _secondsLeft -= step;

                int due = _secondsLeft <= 0f ? _left : Math.Min(_left, (int)_carry);
                _carry -= due;
                _left -= due;
                return due;
            }
        }
        readonly List<StreakRun> _streaks = new List<StreakRun>();

        /// <summary>A streak being sent one gift at a time.</summary>
        sealed class StreakRun
        {
            public Viewer Viewer;
            public SimulatedGift Gift;
            public int Total;
            public int Sent;
            public float Interval;
            public float UntilNext;
        }

        public Simulator(int seed = 0)
        {
            _random = seed == 0 ? new Random() : new Random(seed);
        }

        public event Action<ChatReceived> ChatReceived;
        public event Action<GiftReceived> GiftReceived;

        /// <summary>Gift Streaks still being sent.</summary>
        public int StreaksRunning => _streaks.Count;

        /// <summary>Viewers created so far.</summary>
        public IReadOnlyList<Viewer> Viewers => _viewers;

        /// <summary>Join Commands still to be sent by the running burst.</summary>
        public int BurstJoinsRemaining => _joinBurst.Left;

        /// <summary>Gifts still to be sent by the running gift burst.</summary>
        public int BurstGiftsRemaining => _giftBurst.Left;

        public bool IsSoaking => _soak.HasValue;

        /// <summary>Starts steady joins, gifts and chat from a fixed pool of regular viewers, until <see cref="StopSoak"/>.</summary>
        public void StartSoak(SoakRates rates)
        {
            _soak = rates;
            _soakJoins = _soakGifts = _soakNoise = 0d;
        }

        public void StopSoak() => _soak = null;

        /// <summary>
        /// Spreads <paramref name="gifts"/> single gifts from new viewers (spectators) evenly over <paramref name="seconds"/>,
        /// mostly cheap with the odd Large one. Replaces any gift burst still running.
        /// </summary>
        public void StartGiftBurst(int gifts, float seconds)
        {
            if (gifts < 0) throw new ArgumentOutOfRangeException(nameof(gifts));
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds));
            _giftBurst.Start(gifts, seconds);
        }

        public Viewer CreateViewer()
        {
            int n = _viewers.Count + 1;
            string name = Names[_random.Next(Names.Length)];
            string decoration = Decorations[_random.Next(Decorations.Length)];
            var viewer = new Viewer($"sim-{n}", $"sim_{name.ToLowerInvariant()}{n}", name + decoration);
            _viewers.Add(viewer);
            return viewer;
        }

        public void SendChat(Viewer viewer, string text) => ChatReceived?.Invoke(new ChatReceived(viewer, text));

        public void SendGift(Viewer viewer, SimulatedGift gift, int repeatCount, bool streakEnded) =>
            GiftReceived?.Invoke(new GiftReceived(viewer, gift.Id, gift.Name, gift.Coins, repeatCount, streakEnded));

        /// <summary>One gift that cannot streak: a single event, already ended.</summary>
        public void SendSingleGift(Viewer viewer, SimulatedGift gift) => SendGift(viewer, gift, 1, streakEnded: true);

        /// <summary>
        /// Sends a Gift Streak the way TikTok reports one: the first gift now, then one every
        /// <paramref name="seconds"/>/<paramref name="count"/> with a growing count, the last one marked ended.
        /// </summary>
        public void StartGiftStreak(Viewer viewer, SimulatedGift gift, int count, float seconds)
        {
            if (viewer == null) throw new ArgumentNullException(nameof(viewer));
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (seconds < 0f) throw new ArgumentOutOfRangeException(nameof(seconds));

            var run = new StreakRun { Viewer = viewer, Gift = gift, Total = count, Interval = count > 1 ? seconds / (count - 1) : 0f };
            SendNextInStreak(run);
            if (run.Sent < run.Total)
                _streaks.Add(run);
        }

        /// <summary>Each of <paramref name="viewers"/> new Viewers sends one single gift, all at once (banner spam test).</summary>
        public void GiftsFromNewViewers(int viewers, SimulatedGift gift)
        {
            for (int i = 0; i < viewers; i++)
                SendSingleGift(CreateViewer(), gift);
        }

        void SendNextInStreak(StreakRun run)
        {
            run.Sent++;
            run.UntilNext = run.Interval;
            SendGift(run.Viewer, run.Gift, run.Sent, streakEnded: run.Sent == run.Total);
        }

        /// <summary>Creates <paramref name="count"/> new Viewers who each send a Join Command right away.</summary>
        public void JoinNewViewers(int count)
        {
            for (int i = 0; i < count; i++)
                SendJoin(CreateViewer());
        }

        /// <summary>A Viewer who already exists sends the Join Command again. Does nothing if there are none.</summary>
        public void RepeatJoinFromExistingViewer()
        {
            if (_viewers.Count > 0)
                SendJoin(_viewers[_random.Next(_viewers.Count)]);
        }

        /// <summary>A new Viewer sends chat that is not the Join Command.</summary>
        public void SendNoiseChat() => SendChat(CreateViewer(), NoiseMessages[_random.Next(NoiseMessages.Length)]);

        /// <summary>
        /// Spreads <paramref name="joins"/> new Viewers' Join Commands evenly over <paramref name="seconds"/>.
        /// Replaces any burst still running.
        /// </summary>
        public void StartJoinBurst(int joins, float seconds)
        {
            if (joins < 0) throw new ArgumentOutOfRangeException(nameof(joins));
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds));
            _joinBurst.Start(joins, seconds);
        }

        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
                return;

            TickStreaks(deltaSeconds);
            JoinNewViewers(_joinBurst.Take(deltaSeconds));

            int gifts = _giftBurst.Take(deltaSeconds);
            for (int i = 0; i < gifts; i++)
                SendSingleGift(CreateViewer(), RandomSingleGift());

            if (_soak.HasValue)
                TickSoak(_soak.Value, deltaSeconds);
        }

        void TickSoak(SoakRates rates, float deltaSeconds)
        {
            for (int i = Due(ref _soakJoins, rates.JoinsPerSecond, deltaSeconds); i > 0; i--)
                SendJoin(SoakViewer(rates));

            for (int i = Due(ref _soakNoise, rates.NoisePerSecond, deltaSeconds); i > 0; i--)
                SendChat(SoakViewer(rates), NoiseMessages[_random.Next(NoiseMessages.Length)]);

            for (int i = Due(ref _soakGifts, rates.GiftsPerSecond, deltaSeconds); i > 0; i--)
            {
                Viewer viewer = SoakViewer(rates);
                if (_random.NextDouble() < 0.3)
                    StartGiftStreak(viewer, SimulatedGift.Rose, _random.Next(3, 16), 2f);
                else
                    SendSingleGift(viewer, RandomSingleGift());
            }
        }

        static int Due(ref double carry, float perSecond, float deltaSeconds)
        {
            carry += perSecond * deltaSeconds;
            int due = (int)carry;
            carry -= due;
            return due;
        }

        /// <summary>A regular viewer: new ones until the pool is full, then the same people again.</summary>
        Viewer SoakViewer(SoakRates rates)
        {
            if (_soakViewers.Count < rates.ViewerPool)
            {
                Viewer viewer = CreateViewer();
                _soakViewers.Add(viewer);
                return viewer;
            }
            return _soakViewers[_random.Next(_soakViewers.Count)];
        }

        /// <summary>Mostly roses, some hearts, rarely a Large crown.</summary>
        SimulatedGift RandomSingleGift()
        {
            double roll = _random.NextDouble();
            return roll < 0.03 ? SimulatedGift.Crown : roll < 0.3 ? SimulatedGift.Heart : SimulatedGift.Rose;
        }

        void TickStreaks(float deltaSeconds)
        {
            for (int i = _streaks.Count - 1; i >= 0; i--)
            {
                StreakRun run = _streaks[i];
                run.UntilNext -= deltaSeconds;
                while (run.UntilNext <= 0f && run.Sent < run.Total)
                {
                    float carry = run.UntilNext;
                    SendNextInStreak(run);
                    run.UntilNext += carry;
                }
                if (run.Sent == run.Total)
                    _streaks.RemoveAt(i);
            }
        }

        void SendJoin(Viewer viewer) => SendChat(viewer, JoinVariants[_random.Next(JoinVariants.Length)]);
    }
}
