using System;

namespace MarbleRush.Shared
{
    /// <summary>
    /// Frame-rate figures for the acceptance checks (60 FPS normally, never below 30 in a join burst): the average over
    /// the last second, the worst single frame in the last second, and the worst one-second average since
    /// <see cref="ResetLowest"/>. Fed with frame durations; no engine calls, so it is testable anywhere.
    /// </summary>
    public sealed class FrameStats
    {
        const float WindowSeconds = 1f;

        float _windowTime;
        int _windowFrames;
        float _windowLongestFrame;
        float _warmup;

        public FrameStats(float warmupSeconds = 5f)
        {
            _warmup = Math.Max(0f, warmupSeconds);
            ResetLowest();
        }

        /// <summary>Average frames per second over the last completed second.</summary>
        public float Fps { get; private set; }

        /// <summary>The longest frame of the last completed second, as a rate (1 / duration).</summary>
        public float WorstFrameFps { get; private set; }

        /// <summary>The lowest one-second average since the last reset. Loading hitches in the first seconds are ignored.</summary>
        public float LowestFps { get; private set; }

        public void AddFrame(float seconds)
        {
            if (seconds <= 0f)
                return;

            _windowTime += seconds;
            _windowFrames++;
            _windowLongestFrame = Math.Max(_windowLongestFrame, seconds);
            if (_windowTime < WindowSeconds)
                return;

            Fps = _windowFrames / _windowTime;
            WorstFrameFps = 1f / _windowLongestFrame;
            if (_warmup > 0f)
                _warmup -= _windowTime;
            else
                LowestFps = Math.Min(LowestFps, Fps);

            _windowTime = 0f;
            _windowFrames = 0;
            _windowLongestFrame = 0f;
        }

        public void ResetLowest() => LowestFps = float.PositiveInfinity;
    }
}
