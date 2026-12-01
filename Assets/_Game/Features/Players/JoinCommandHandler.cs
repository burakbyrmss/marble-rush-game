using System;
using MarbleRush.Core.Events;

namespace MarbleRush.Features.Players
{
    /// <summary>Turns Join Commands from an Event Source into join requests on the Roster.</summary>
    public sealed class JoinCommandHandler : IDisposable
    {
        readonly ILiveEventSource _source;
        readonly Roster _roster;

        public JoinCommandHandler(ILiveEventSource source, Roster roster)
        {
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _source.ChatReceived += OnChatReceived;
        }

        void OnChatReceived(ChatReceived chat)
        {
            if (JoinCommand.Matches(chat.Text))
                _roster.RequestJoin(chat.Viewer);
        }

        public void Dispose() => _source.ChatReceived -= OnChatReceived;
    }
}
