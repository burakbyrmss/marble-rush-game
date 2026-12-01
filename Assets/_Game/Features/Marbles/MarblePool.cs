using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MarbleRush.Features.Marbles
{
    /// <summary>
    /// Creates every marble once at startup and reuses them each race, so hours of racing allocate
    /// nothing new (MVP soak criterion).
    /// </summary>
    public sealed class MarblePool
    {
        readonly List<Marble> _all = new List<Marble>();
        readonly List<Marble> _inUse = new List<Marble>();
        readonly Stack<Marble> _free = new Stack<Marble>();

        public MarblePool(Marble prefab, Transform parent, int size, StuckRules stuckRules)
        {
            if (prefab == null) throw new ArgumentNullException(nameof(prefab));
            if (size < 1) throw new ArgumentOutOfRangeException(nameof(size));

            for (int i = 0; i < size; i++)
            {
                Marble marble = Object.Instantiate(prefab, parent);
                marble.name = $"Marble {i + 1:00}";
                marble.Initialize(stuckRules);
                _all.Add(marble);
            }
            ReturnAll();
        }

        public IReadOnlyList<Marble> All => _all;

        /// <summary>Marbles taken since the last <see cref="ReturnAll"/>, in the order they were taken.</summary>
        public IReadOnlyList<Marble> InUse => _inUse;

        public Marble Take()
        {
            if (_free.Count == 0)
                throw new InvalidOperationException($"All {_all.Count} marbles are in use.");
            Marble marble = _free.Pop();
            _inUse.Add(marble);
            return marble;
        }

        public void ReturnAll()
        {
            _inUse.Clear();
            _free.Clear();
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                _all[i].Park();
                _free.Push(_all[i]);
            }
        }
    }
}
