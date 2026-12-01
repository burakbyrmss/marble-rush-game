using System;
using System.Collections.Generic;
using MarbleRush.Core.Events;

namespace MarbleRush.Integrations
{
    /// <summary>
    /// The development Event Source (requirements §8): produces fake Viewers and their chat, including
    /// timed bursts for load testing. Time only moves through <see cref="Tick"/>.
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
        float _burstSecondsLeft;
        int _burstJoinsLeft;
        double _burstCarry;

        public Simulator(int seed = 0)
        {
            _random = seed == 0 ? new Random() : new Random(seed);
        }

        public event Action<ChatReceived> ChatReceived;

        /// <summary>Viewers created so far.</summary>
        public IReadOnlyList<Viewer> Viewers => _viewers;

        /// <summary>Join Commands still to be sent by the running burst.</summary>
        public int BurstJoinsRemaining => _burstJoinsLeft;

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
            _burstJoinsLeft = joins;
            _burstSecondsLeft = seconds;
            _burstCarry = 0d;
        }

        public void Tick(float deltaSeconds)
        {
            if (_burstJoinsLeft == 0 || deltaSeconds <= 0f)
                return;

            float step = Math.Min(deltaSeconds, _burstSecondsLeft);
            _burstCarry += _burstJoinsLeft * (double)step / _burstSecondsLeft;
            _burstSecondsLeft -= step;

            int due = _burstSecondsLeft <= 0f ? _burstJoinsLeft : Math.Min(_burstJoinsLeft, (int)_burstCarry);
            _burstCarry -= due;
            _burstJoinsLeft -= due;
            JoinNewViewers(due);
        }

        void SendJoin(Viewer viewer) => SendChat(viewer, JoinVariants[_random.Next(JoinVariants.Length)]);
    }
}
