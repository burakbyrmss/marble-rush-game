using System;
using System.Collections.Generic;
using System.Text;

namespace MarbleRush.Features.Players
{
    /// <summary>
    /// Builds a Name Label from a viewer's TikTok names (requirements §4): the nickname with characters the font
    /// cannot draw removed, whitespace collapsed, cut to 14 characters with a trailing "…"; or "@username"
    /// when nothing of the nickname is left.
    /// </summary>
    public static class NameLabelFormatter
    {
        public const int MaxLength = 14;
        const string Ellipsis = "…";

        /// <param name="canRender">Whether the label font can draw a Unicode code point.</param>
        public static string Format(string nickname, string username, Func<int, bool> canRender)
        {
            if (canRender == null) throw new ArgumentNullException(nameof(canRender));

            List<int> kept = Clean(nickname ?? string.Empty, canRender);
            if (kept.Count == 0)
                return string.IsNullOrEmpty(username) ? "?" : "@" + username;

            if (kept.Count > MaxLength)
            {
                kept.RemoveRange(MaxLength - 1, kept.Count - (MaxLength - 1));
                while (kept.Count > 0 && kept[kept.Count - 1] == ' ')
                    kept.RemoveAt(kept.Count - 1);
                return ToText(kept) + Ellipsis;
            }

            return ToText(kept);
        }

        static List<int> Clean(string text, Func<int, bool> canRender)
        {
            var kept = new List<int>(text.Length);
            bool spacePending = false;

            for (int i = 0; i < text.Length; i++)
            {
                int codePoint = char.IsSurrogatePair(text, i) ? char.ConvertToUtf32(text, i++) : text[i];

                if (codePoint <= 0xFFFF && char.IsWhiteSpace((char)codePoint))
                {
                    spacePending = kept.Count > 0;
                    continue;
                }

                if (IsInvisible(codePoint) || !canRender(codePoint))
                    continue;

                if (spacePending)
                {
                    kept.Add(' ');
                    spacePending = false;
                }
                kept.Add(codePoint);
            }

            return kept;
        }

        /// <summary>
        /// Joiners, variation selectors, skin-tone modifiers and control characters: never drawn on their own.
        /// Also lone surrogates (malformed UTF-16), which are not valid code points at all.
        /// </summary>
        static bool IsInvisible(int codePoint) =>
            codePoint < 0x20 ||
            (codePoint >= 0xD800 && codePoint <= 0xDFFF) ||
            (codePoint >= 0x7F && codePoint < 0xA0) ||
            codePoint == 0x200B || codePoint == 0x200C || codePoint == 0x200D ||
            (codePoint >= 0xFE00 && codePoint <= 0xFE0F) ||
            codePoint == 0x20E3 ||
            (codePoint >= 0x1F3FB && codePoint <= 0x1F3FF) ||
            (codePoint >= 0xE0000 && codePoint <= 0xE007F);

        static string ToText(List<int> codePoints)
        {
            var builder = new StringBuilder(codePoints.Count);
            foreach (int codePoint in codePoints)
                builder.Append(char.ConvertFromUtf32(codePoint));
            return builder.ToString();
        }
    }
}
