using System.Text;

namespace MarbleRush.Features.Players
{
    /// <summary>
    /// Recognizes the Join Command <c>katıl</c> in chat (requirements §2).
    /// </summary>
    public static class JoinCommand
    {
        /// <summary>The command as shown to viewers.</summary>
        public const string Word = "katıl";

        const string NormalizedWord = "katil";
        const char CombiningDotAbove = '̇';

        /// <summary>
        /// True when the whole message is the Join Command: surrounding whitespace trimmed, one optional
        /// leading <c>!</c> stripped, case ignored, and ı / i / I / İ treated as the same letter.
        /// </summary>
        public static bool Matches(string message)
        {
            if (string.IsNullOrEmpty(message))
                return false;

            string text = message.Trim();
            if (text.StartsWith("!"))
                text = text.Substring(1);

            return Normalize(text) == NormalizedWord;
        }

        static string Normalize(string text)
        {
            var builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                switch (c)
                {
                    case 'ı':
                    case 'I':
                    case 'İ':
                        builder.Append('i');
                        break;
                    case CombiningDotAbove: // "İ" typed as "I" + U+0307.
                        break;
                    default:
                        builder.Append(char.ToLowerInvariant(c));
                        break;
                }
            }
            return builder.ToString();
        }
    }
}
