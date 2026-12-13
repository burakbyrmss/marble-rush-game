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
    /// A Viewer sent a gift. TikTok reports a Gift Streak as a series of these with a growing
    /// <see cref="RepeatCount"/> (the running total, not an increment) and marks the last one with <see cref="StreakEnded"/>.
    /// A gift that cannot streak arrives once, already ended.
    /// </summary>
    public readonly struct GiftReceived
    {
        public Viewer Viewer { get; }
        public string GiftId { get; }
        public string GiftName { get; }
        /// <summary>Coin value of one gift.</summary>
        public int CoinsEach { get; }
        /// <summary>How many of this gift the streak has sent so far, including this one.</summary>
        public int RepeatCount { get; }
        public bool StreakEnded { get; }

        public GiftReceived(Viewer viewer, string giftId, string giftName, int coinsEach, int repeatCount, bool streakEnded)
        {
            Viewer = viewer ?? throw new ArgumentNullException(nameof(viewer));
            GiftId = giftId ?? string.Empty;
            GiftName = giftName ?? string.Empty;
            CoinsEach = Math.Max(0, coinsEach);
            RepeatCount = Math.Max(1, repeatCount);
            StreakEnded = streakEnded;
        }
    }

    /// <summary>
    /// Where Live Events come from: the Simulator in development, TikFinity on a real stream (requirements §8).
    /// Game logic depends only on this interface, never on a source's own message format.
    /// </summary>
    public interface ILiveEventSource
    {
        event Action<ChatReceived> ChatReceived;
        event Action<GiftReceived> GiftReceived;
    }
}
