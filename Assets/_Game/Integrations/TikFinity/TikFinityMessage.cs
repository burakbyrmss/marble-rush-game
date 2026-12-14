using System;
using System.Collections.Generic;
using System.Globalization;
using MarbleRush.Core.Events;

namespace MarbleRush.Integrations
{
    /// <summary>
    /// Translates one TikFinity WebSocket message into the game's own Live Events (requirements §8). This is the only
    /// place that knows TikFinity's format.
    /// <para>
    /// The format is not published. TikFinity forwards TikTok-Live-Connector events as <c>{"event": ..., "data": {...}}</c>,
    /// with <c>userId</c>, <c>uniqueId</c> (the @username), <c>nickname</c>, <c>comment</c> for chat, and
    /// <c>giftId</c>, <c>giftName</c>, <c>diamondCount</c> (coins per gift), <c>repeatCount</c>, <c>repeatEnd</c> and
    /// <c>giftType</c> (1 = can streak) for gifts. Numbers and strings are accepted interchangeably, and unknown
    /// events are ignored, so small format changes do not break the game. Confirm against a capture (see
    /// <see cref="TikFinitySource"/>) before relying on new fields.
    /// </para>
    /// </summary>
    public static class TikFinityMessage
    {
        public enum Kind
        {
            Ignored,
            Chat,
            Gift,
            Invalid,
        }

        public static Kind Parse(string raw, out ChatReceived chat, out GiftReceived gift)
        {
            chat = default;
            gift = default;

            if (!MiniJson.TryParse(raw, out object root) || !(root is Dictionary<string, object> message))
                return Kind.Invalid;

            string eventName = Text(message, "event");
            if (!(Field(message, "data") is Dictionary<string, object> data))
                return Kind.Ignored;

            switch (eventName)
            {
                case "chat":
                    Viewer chatter = ViewerOf(data);
                    if (chatter == null)
                        return Kind.Invalid;
                    chat = new ChatReceived(chatter, Text(data, "comment"));
                    return Kind.Chat;

                case "gift":
                    Viewer sender = ViewerOf(data);
                    if (sender == null)
                        return Kind.Invalid;
                    // Only giftType 1 gifts can streak; any other gift is complete in one message.
                    bool canStreak = Number(data, "giftType", 0) == 1;
                    bool ended = !canStreak || Flag(data, "repeatEnd");
                    gift = new GiftReceived(
                        sender,
                        Text(data, "giftId"),
                        Text(data, "giftName"),
                        (int)Number(data, "diamondCount", 0),
                        (int)Number(data, "repeatCount", 1),
                        ended);
                    return Kind.Gift;

                default:
                    return Kind.Ignored;
            }
        }

        /// <summary>The sender. TikTok's numeric userId is the identity key (§4); the @username stands in if it is missing.</summary>
        static Viewer ViewerOf(Dictionary<string, object> data)
        {
            string username = Text(data, "uniqueId");
            string userId = Text(data, "userId");
            if (string.IsNullOrEmpty(userId))
                userId = string.IsNullOrEmpty(username) ? null : "u:" + username;
            if (userId == null)
                return null;

            string nickname = Text(data, "nickname");
            return new Viewer(userId, username, string.IsNullOrEmpty(nickname) ? username : nickname);
        }

        static object Field(Dictionary<string, object> data, string key) =>
            data.TryGetValue(key, out object value) ? value : null;

        static string Text(Dictionary<string, object> data, string key)
        {
            switch (Field(data, key))
            {
                case string text: return text;
                case MiniJson.JsonNumber number: return number.Text;
                case bool flag: return flag ? "true" : "false";
                default: return string.Empty;
            }
        }

        static double Number(Dictionary<string, object> data, string key, double fallback)
        {
            switch (Field(data, key))
            {
                case MiniJson.JsonNumber number: return number.Value;
                case string text when double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double parsed): return parsed;
                case bool flag: return flag ? 1 : 0;
                default: return fallback;
            }
        }

        static bool Flag(Dictionary<string, object> data, string key)
        {
            switch (Field(data, key))
            {
                case bool flag: return flag;
                case MiniJson.JsonNumber number: return number.Value != 0;
                case string text: return string.Equals(text, "true", StringComparison.OrdinalIgnoreCase) || text == "1";
                default: return false;
            }
        }
    }
}
