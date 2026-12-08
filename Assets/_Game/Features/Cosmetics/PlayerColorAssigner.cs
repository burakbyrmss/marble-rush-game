using System;
using System.Collections.Generic;

namespace MarbleRush.Features.Cosmetics
{
    /// <summary>
    /// Picks each Player's Player Color as an index into the palette (requirements §5, marble appearance).
    /// A viewer's preferred color comes from a stable hash of their userId, so it stays the same across races
    /// and app restarts. If that color is already taken in this race, the next free one is used; once
    /// every color is taken, colors repeat.
    /// </summary>
    public sealed class PlayerColorAssigner
    {
        readonly int _paletteSize;
        readonly int[] _useCount;
        readonly Dictionary<string, int> _assigned = new Dictionary<string, int>();

        public PlayerColorAssigner(int paletteSize)
        {
            if (paletteSize < 1) throw new ArgumentOutOfRangeException(nameof(paletteSize));
            _paletteSize = paletteSize;
            _useCount = new int[paletteSize];
        }

        /// <summary>Starts a new race: no colors taken.</summary>
        public void Reset()
        {
            _assigned.Clear();
            Array.Clear(_useCount, 0, _useCount.Length);
        }

        /// <summary>The viewer's color in this race; the same answer every time it is asked during the race.</summary>
        public int ColorOf(string userId)
        {
            if (_assigned.TryGetValue(userId, out int existing))
                return existing;

            int preferred = PreferredColorOf(userId, _paletteSize);
            int chosen = preferred;
            for (int step = 0; step < _paletteSize; step++)
            {
                int candidate = (preferred + step) % _paletteSize;
                if (_useCount[candidate] < _useCount[chosen])
                    chosen = candidate;
                if (_useCount[chosen] == 0)
                    break;
            }

            _useCount[chosen]++;
            _assigned[userId] = chosen;
            return chosen;
        }

        /// <summary>The color a viewer gets when it is free. Stable across runs (unlike string.GetHashCode).</summary>
        public static int PreferredColorOf(string userId, int paletteSize) => (int)(StableHash(userId) % (uint)paletteSize);

        /// <summary>32-bit FNV-1a over the UTF-16 code units.</summary>
        static uint StableHash(string text)
        {
            uint hash = 2166136261;
            foreach (char c in text)
            {
                hash ^= c;
                hash *= 16777619;
            }
            return hash;
        }
    }
}
