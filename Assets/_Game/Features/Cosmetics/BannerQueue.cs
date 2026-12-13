using System;
using System.Collections.Generic;

namespace MarbleRush.Features.Cosmetics
{
    /// <summary>
    /// Keeps the on-screen gift banners few (requirements §9): at most <see cref="MaxVisible"/> show at once, each for
    /// <see cref="ShowSeconds"/>. Anything that arrives while they are full is merged into one "+N more gifts" count,
    /// which stays up for <see cref="ShowSeconds"/> after the latest addition. Time only moves through <see cref="Tick"/>.
    /// </summary>
    public sealed class BannerQueue<T>
    {
        readonly List<T> _visible = new List<T>();
        readonly List<float> _remaining = new List<float>();
        float _moreRemaining;

        public BannerQueue(int maxVisible, float showSeconds)
        {
            if (maxVisible < 1) throw new ArgumentOutOfRangeException(nameof(maxVisible));
            if (showSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(showSeconds));
            MaxVisible = maxVisible;
            ShowSeconds = showSeconds;
        }

        public int MaxVisible { get; }
        public float ShowSeconds { get; }

        /// <summary>Banners on screen, oldest first.</summary>
        public IReadOnlyList<T> Visible => _visible;

        /// <summary>Gifts merged into the "+N more" banner; 0 hides it.</summary>
        public int MoreCount { get; private set; }

        /// <summary>Raised whenever <see cref="Visible"/> or <see cref="MoreCount"/> changes.</summary>
        public event Action Changed;

        public void Add(T banner)
        {
            if (_visible.Count < MaxVisible)
            {
                _visible.Add(banner);
                _remaining.Add(ShowSeconds);
            }
            else
            {
                MoreCount++;
                _moreRemaining = ShowSeconds;
            }
            Changed?.Invoke();
        }

        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
                return;

            bool changed = false;
            for (int i = _visible.Count - 1; i >= 0; i--)
            {
                _remaining[i] -= deltaSeconds;
                if (_remaining[i] <= 0f)
                {
                    _visible.RemoveAt(i);
                    _remaining.RemoveAt(i);
                    changed = true;
                }
            }

            if (MoreCount > 0)
            {
                _moreRemaining -= deltaSeconds;
                if (_moreRemaining <= 0f)
                {
                    MoreCount = 0;
                    changed = true;
                }
            }

            if (changed)
                Changed?.Invoke();
        }

        public void Clear()
        {
            if (_visible.Count == 0 && MoreCount == 0)
                return;
            _visible.Clear();
            _remaining.Clear();
            MoreCount = 0;
            Changed?.Invoke();
        }
    }
}
