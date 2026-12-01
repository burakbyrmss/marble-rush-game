using System;

namespace MarbleRush.Core.Events
{
    /// <summary>A Viewer sent a chat message.</summary>
    public readonly struct ChatReceived
    {
        public Viewer Viewer { get; }
        public string Text { get; }

        public ChatReceived(Viewer viewer, string text)
        {
            Viewer = viewer ?? throw new ArgumentNullException(nameof(viewer));
            Text = text ?? string.Empty;
        }
    }

    /// <summary>
    /// Where Live Events come from: the Simulator in development, TikFinity on a real stream (requirements §8).
    /// Game logic depends only on this interface, never on a source's own message format.
    /// </summary>
    public interface ILiveEventSource
    {
        event Action<ChatReceived> ChatReceived;
    }
}
