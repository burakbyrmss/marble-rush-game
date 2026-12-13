using System;
using MarbleRush.Core.Configuration;

namespace MarbleRush.Features.Racing
{
    /// <summary>
    /// Holds the streamer's settings in two copies (requirements §12):
    /// <see cref="Draft"/>, what the F1 panel shows and the file stores, and <see cref="Current"/>, what the running
    /// Race Cycle uses. Edits are saved at once and reach the cycle at the next Lobby. Audio is the exception:
    /// volume and mute take effect immediately, since they never disturb a race.
    /// </summary>
    public sealed class SettingsService : IDisposable
    {
        readonly RaceCycle _cycle;
        readonly Action<StreamerSettings> _save;

        public SettingsService(StreamerSettings initial, RaceCycle cycle, Action<StreamerSettings> save)
        {
            if (initial == null) throw new ArgumentNullException(nameof(initial));
            _cycle = cycle ?? throw new ArgumentNullException(nameof(cycle));
            _save = save ?? (_ => { });

            Draft = initial.Clone();
            Draft.Clamp();
            Current = Draft.Clone();

            _cycle.PhaseChanged += OnPhaseChanged;
            _cycle.LobbyRestarted += ApplyDraft;
        }

        /// <summary>In effect for the current Race Cycle.</summary>
        public StreamerSettings Current { get; private set; }

        /// <summary>The latest edits, saved to disk, applied from the next Lobby.</summary>
        public StreamerSettings Draft { get; }

        public bool HasPendingChanges => Draft.CycleSettingsDifferFrom(Current);

        /// <summary>Raised after every edit, with the draft. Audio follows it immediately.</summary>
        public event Action<StreamerSettings> Edited;

        /// <summary>Raised when a new Lobby takes the draft into effect.</summary>
        public event Action<StreamerSettings> Applied;

        public static RaceCycleTimings TimingsOf(StreamerSettings settings) =>
            new RaceCycleTimings(settings.LobbySeconds, settings.CountdownSeconds, settings.RaceTimeLimitSeconds, settings.ResultsSeconds);

        public void Edit(Action<StreamerSettings> change)
        {
            change(Draft);
            Draft.Clamp();
            _save(Draft);
            _cycle.SetTimingsFromNextLobby(TimingsOf(Draft));
            Edited?.Invoke(Draft);
        }

        void OnPhaseChanged(RacePhase phase)
        {
            if (phase == RacePhase.Lobby)
                ApplyDraft();
        }

        void ApplyDraft()
        {
            if (!HasPendingChanges)
                return;
            Current = Draft.Clone();
            Applied?.Invoke(Current);
        }

        public void Dispose()
        {
            _cycle.PhaseChanged -= OnPhaseChanged;
            _cycle.LobbyRestarted -= ApplyDraft;
        }
    }
}
