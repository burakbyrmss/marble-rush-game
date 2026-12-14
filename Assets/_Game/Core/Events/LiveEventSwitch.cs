using System;
using System.Collections.Generic;

namespace MarbleRush.Core.Events
{
    /// <summary>
    /// One Event Source that forwards only the active source's Live Events (requirements §8). Game logic subscribes
    /// here once; changing the active source never needs it to resubscribe.
    /// </summary>
    public sealed class LiveEventSwitch : ILiveEventSource, IDisposable
    {
        readonly List<ILiveEventSource> _sources = new List<ILiveEventSource>();
        readonly List<(ILiveEventSource source, Action<ChatReceived> chat, Action<GiftReceived> gift)> _handlers =
            new List<(ILiveEventSource, Action<ChatReceived>, Action<GiftReceived>)>();

        public LiveEventSwitch(params ILiveEventSource[] sources)
        {
            foreach (ILiveEventSource source in sources)
            {
                if (source == null) throw new ArgumentNullException(nameof(sources));
                ILiveEventSource captured = source;
                Action<ChatReceived> chat = e => { if (Active == captured) ChatReceived?.Invoke(e); };
                Action<GiftReceived> gift = e => { if (Active == captured) GiftReceived?.Invoke(e); };
                source.ChatReceived += chat;
                source.GiftReceived += gift;
                _sources.Add(source);
                _handlers.Add((source, chat, gift));
            }
        }

        public event Action<ChatReceived> ChatReceived;
        public event Action<GiftReceived> GiftReceived;

        /// <summary>The source whose events are forwarded; null forwards nothing.</summary>
        public ILiveEventSource Active { get; private set; }

        public event Action<ILiveEventSource> ActiveChanged;

        public void Activate(ILiveEventSource source)
        {
            if (source != null && !_sources.Contains(source))
                throw new ArgumentException("Not one of this switch's sources.", nameof(source));
            if (Active == source)
                return;
            Active = source;
            ActiveChanged?.Invoke(source);
        }

        public void Dispose()
        {
            foreach ((ILiveEventSource source, Action<ChatReceived> chat, Action<GiftReceived> gift) in _handlers)
            {
                source.ChatReceived -= chat;
                source.GiftReceived -= gift;
            }
            _handlers.Clear();
        }
    }
}
