using System;
using MarbleRush.Features.Racing;
using MarbleRush.Shared;
using UnityEngine;
using UnityEngine.Profiling;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Measures what the MVP acceptance criteria ask for: frame rate, and memory over a long run. The figures show in
    /// the debug panel, and a summary line goes to the log every few minutes, so a 3-hour soak can be judged from
    /// Player.log afterwards ("no steady growth in memory").
    /// </summary>
    public sealed class PerformanceReport : MonoBehaviour
    {
        const float LogIntervalSeconds = 300f;

        readonly FrameStats _frames = new FrameStats();
        RaceCycle _cycle;
        float _startedAt;
        float _nextLogAt;
        long _firstManagedBytes = -1;

        public FrameStats Frames => _frames;

        /// <summary>Managed (C#) heap in use. Steady growth over hours would mean a leak in game code.</summary>
        public long ManagedBytes { get; private set; }

        /// <summary>Everything Unity has allocated, including textures and meshes.</summary>
        public long TotalBytes { get; private set; }

        public TimeSpan Uptime => TimeSpan.FromSeconds(Time.realtimeSinceStartup - _startedAt);

        public void Bind(RaceCycle cycle)
        {
            _cycle = cycle;
            _startedAt = Time.realtimeSinceStartup;
            _nextLogAt = _startedAt + LogIntervalSeconds;
        }

        void Update()
        {
            _frames.AddFrame(Time.unscaledDeltaTime);

            if (Time.frameCount % 30 != 0)
                return; // Memory queries are cheap but not free.
            ManagedBytes = Profiler.GetMonoUsedSizeLong();
            TotalBytes = Profiler.GetTotalAllocatedMemoryLong();
            if (_firstManagedBytes < 0 && Uptime.TotalSeconds > 30)
                _firstManagedBytes = ManagedBytes;

            if (Time.realtimeSinceStartup >= _nextLogAt)
            {
                _nextLogAt += LogIntervalSeconds;
                Debug.Log("[Performance] " + Summary());
                _frames.ResetLowest(); // Each log line reports the lowest FPS of its own interval.
            }
        }

        public string Summary()
        {
            string growth = _firstManagedBytes < 0 ? "" : $" (since start {Megabytes(ManagedBytes - _firstManagedBytes):+0.0;-0.0} MB)";
            string lowest = float.IsPositiveInfinity(_frames.LowestFps) ? "-" : _frames.LowestFps.ToString("0");
            return $"up {Uptime:hh\\:mm\\:ss}  race {_cycle?.RaceNumber}  fps {_frames.Fps:0} (lowest {lowest})  " +
                   $"managed {Megabytes(ManagedBytes):0.0} MB{growth}  total {Megabytes(TotalBytes):0} MB";
        }

        static double Megabytes(long bytes) => bytes / (1024.0 * 1024.0);
    }
}
