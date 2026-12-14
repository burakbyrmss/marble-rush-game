using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MarbleRush.Integrations
{
    /// <summary>
    /// A small, forgiving JSON reader for TikFinity's messages. It returns plain objects instead of binding to fixed
    /// classes, because TikFinity's format is not published and fields may be numbers in one version and strings in
    /// the next. Results: Dictionary&lt;string, object&gt;, List&lt;object&gt;, string, <see cref="JsonNumber"/>, bool or null.
    /// </summary>
    public static class MiniJson
    {
        /// <summary>
        /// A number that keeps its original text: TikTok user ids have 19 digits, more than a double holds exactly,
        /// and two viewers must never collapse into one id.
        /// </summary>
        public sealed class JsonNumber
        {
            public JsonNumber(string text, double value)
            {
                Text = text;
                Value = value;
            }

            public string Text { get; }
            public double Value { get; }
            public override string ToString() => Text;
        }

        /// <summary>Parses <paramref name="json"/>. Throws <see cref="FormatException"/> when it is not valid JSON.</summary>
        public static object Parse(string json)
        {
            if (json == null) throw new FormatException("No JSON.");
            var reader = new Reader(json);
            object value = reader.ReadValue();
            reader.SkipWhitespace();
            if (!reader.AtEnd)
                throw new FormatException($"Unexpected text after the JSON value at {reader.Position}.");
            return value;
        }

        public static bool TryParse(string json, out object value)
        {
            try
            {
                value = Parse(json);
                return true;
            }
            catch (FormatException)
            {
                value = null;
                return false;
            }
        }

        sealed class Reader
        {
            const int MaxDepth = 64;
            readonly string _text;
            int _depth;

            public Reader(string text) => _text = text;

            public int Position { get; private set; }
            public bool AtEnd => Position >= _text.Length;

            public object ReadValue()
            {
                SkipWhitespace();
                if (AtEnd) throw Error("Unexpected end of JSON.");

                char c = _text[Position];
                switch (c)
                {
                    case '{': return ReadObject();
                    case '[': return ReadArray();
                    case '"': return ReadString();
                    case 't': Expect("true"); return true;
                    case 'f': Expect("false"); return false;
                    case 'n': Expect("null"); return null;
                    default:
                        if (c == '-' || (c >= '0' && c <= '9'))
                            return ReadNumber();
                        throw Error($"Unexpected '{c}'.");
                }
            }

            Dictionary<string, object> ReadObject()
            {
                Enter();
                var result = new Dictionary<string, object>(StringComparer.Ordinal);
                Position++; // {
                SkipWhitespace();
                if (TryConsume('}')) { _depth--; return result; }

                while (true)
                {
                    SkipWhitespace();
                    if (AtEnd || _text[Position] != '"') throw Error("Expected a property name.");
                    string key = ReadString();
                    SkipWhitespace();
                    if (!TryConsume(':')) throw Error("Expected ':'.");
                    result[key] = ReadValue();
                    SkipWhitespace();
                    if (TryConsume(',')) continue;
                    if (TryConsume('}')) { _depth--; return result; }
                    throw Error("Expected ',' or '}'.");
                }
            }

            List<object> ReadArray()
            {
                Enter();
                var result = new List<object>();
                Position++; // [
                SkipWhitespace();
                if (TryConsume(']')) { _depth--; return result; }

                while (true)
                {
                    result.Add(ReadValue());
                    SkipWhitespace();
                    if (TryConsume(',')) continue;
                    if (TryConsume(']')) { _depth--; return result; }
                    throw Error("Expected ',' or ']'.");
                }
            }

            string ReadString()
            {
                Position++; // opening quote
                var builder = new StringBuilder();
                while (true)
                {
                    if (AtEnd) throw Error("Unterminated string.");
                    char c = _text[Position++];
                    if (c == '"') return builder.ToString();
                    if (c != '\\') { builder.Append(c); continue; }

                    if (AtEnd) throw Error("Unterminated escape.");
                    char escape = _text[Position++];
                    switch (escape)
                    {
                        case '"': builder.Append('"'); break;
                        case '\\': builder.Append('\\'); break;
                        case '/': builder.Append('/'); break;
                        case 'b': builder.Append('\b'); break;
                        case 'f': builder.Append('\f'); break;
                        case 'n': builder.Append('\n'); break;
                        case 'r': builder.Append('\r'); break;
                        case 't': builder.Append('\t'); break;
                        case 'u':
                            if (Position + 4 > _text.Length) throw Error("Bad \\u escape.");
                            if (!int.TryParse(_text.Substring(Position, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int code))
                                throw Error("Bad \\u escape.");
                            builder.Append((char)code); // Surrogate pairs arrive as two escapes and join up naturally.
                            Position += 4;
                            break;
                        default: throw Error($"Unknown escape '\\{escape}'.");
                    }
                }
            }

            JsonNumber ReadNumber()
            {
                int start = Position;
                while (!AtEnd && "+-0123456789.eE".IndexOf(_text[Position]) >= 0)
                    Position++;
                string number = _text.Substring(start, Position - start);
                if (!double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                    throw Error($"Bad number '{number}'.");
                return new JsonNumber(number, value);
            }

            void Expect(string word)
            {
                if (string.CompareOrdinal(_text, Position, word, 0, word.Length) != 0)
                    throw Error($"Expected '{word}'.");
                Position += word.Length;
            }

            bool TryConsume(char c)
            {
                if (AtEnd || _text[Position] != c) return false;
                Position++;
                return true;
            }

            void Enter()
            {
                if (++_depth > MaxDepth) throw Error("JSON nested too deeply.");
            }

            public void SkipWhitespace()
            {
                while (!AtEnd && char.IsWhiteSpace(_text[Position]))
                    Position++;
            }

            FormatException Error(string message) => new FormatException($"{message} (at {Position})");
        }
    }
}
