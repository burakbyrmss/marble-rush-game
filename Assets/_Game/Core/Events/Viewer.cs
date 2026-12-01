using System;

namespace MarbleRush.Core.Events
{
    /// <summary>
    /// A person watching the TikTok LIVE stream, as identified by the Event Source.
    /// <see cref="UserId"/> is the identity key (requirements §4); the other fields are for display.
    /// </summary>
    public sealed class Viewer
    {
        public string UserId { get; }
        public string Username { get; }
        public string Nickname { get; }

        public Viewer(string userId, string username, string nickname)
        {
            if (string.IsNullOrEmpty(userId))
                throw new ArgumentException("A viewer needs a userId.", nameof(userId));

            UserId = userId;
            Username = username ?? string.Empty;
            Nickname = nickname ?? string.Empty;
        }

        public override string ToString() => $"{Nickname} (@{Username})";
    }
}
