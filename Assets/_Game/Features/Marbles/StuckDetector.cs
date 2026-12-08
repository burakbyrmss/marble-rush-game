using System;
using UnityEngine;

namespace MarbleRush.Features.Marbles
{
    /// <summary>When a marble counts as stuck, and how many Nudges it may get (requirements §7).</summary>
    public readonly struct StuckRules
    {
        /// <summary>Seconds a marble must stay within <see cref="MinDistance"/> to count as stuck.</summary>
        public float WindowSeconds { get; }
        /// <summary>Distance a marble must move to count as moving.</summary>
        public float MinDistance { get; }
        /// <summary>Most Nudges one marble gets in one race.</summary>
        public int MaxNudges { get; }

        public StuckRules(float windowSeconds, float minDistance, int maxNudges)
        {
            if (windowSeconds <= 0f) throw new ArgumentOutOfRangeException(nameof(windowSeconds));
            if (minDistance <= 0f) throw new ArgumentOutOfRangeException(nameof(minDistance));
            if (maxNudges < 0) throw new ArgumentOutOfRangeException(nameof(maxNudges));
            WindowSeconds = windowSeconds;
            MinDistance = minDistance;
            MaxNudges = maxNudges;
        }
    }

    /// <summary>
    /// Watches one marble's position over race time and says when it has earned a Nudge.
    /// </summary>
    public sealed class StuckDetector
    {
        readonly StuckRules _rules;
        Vector3 _anchor;
        float _anchorTime;
        bool _watching;

        public StuckDetector(StuckRules rules)
        {
            _rules = rules;
        }

        public int NudgesGiven { get; private set; }

        /// <summary>Starts a new race: no Nudges given, not watching yet.</summary>
        public void Reset()
        {
            NudgesGiven = 0;
            _watching = false;
        }

        /// <summary>Starts (or restarts) watching from this position, e.g. at release or after a respawn.</summary>
        public void Watch(float time, Vector3 position)
        {
            _anchor = position;
            _anchorTime = time;
            _watching = true;
        }

        /// <summary>
        /// Feeds the marble's current position. Returns true exactly when a Nudge should be applied now;
        /// the Nudge is counted and watching restarts from here.
        /// </summary>
        public bool Update(float time, Vector3 position)
        {
            if (!_watching)
                return false;

            if ((position - _anchor).sqrMagnitude > _rules.MinDistance * _rules.MinDistance)
            {
                Watch(time, position);
                return false;
            }

            if (time - _anchorTime < _rules.WindowSeconds || NudgesGiven >= _rules.MaxNudges)
                return false;

            NudgesGiven++;
            Watch(time, position);
            return true;
        }
    }
}
