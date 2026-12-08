using System;
using System.Collections.Generic;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Limits how many times a sound may start within a sliding time window, so 30 colliding marbles make a
    /// rattle instead of white noise (requirements §12b).
    /// </summary>
    public sealed class SoundThrottle
    {
        readonly int _maxPlays;
        readonly float _windowSeconds;
        readonly Queue<float> _recent = new Queue<float>();

        public SoundThrottle(int maxPlays, float windowSeconds)
        {
            if (maxPlays < 1) throw new ArgumentOutOfRangeException(nameof(maxPlays));
            if (windowSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
            _maxPlays = maxPlays;
            _windowSeconds = windowSeconds;
        }

        /// <summary>True if the sound may play at <paramref name="time"/>; the play is then counted.</summary>
        public bool TryPlay(float time)
        {
            while (_recent.Count > 0 && time - _recent.Peek() >= _windowSeconds)
                _recent.Dequeue();

            if (_recent.Count >= _maxPlays)
                return false;

            _recent.Enqueue(time);
            return true;
        }
    }
}
