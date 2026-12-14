using System;
using UnityEngine;

namespace MarbleRush.Core.Configuration
{
    /// <summary>Where Live Events come from (requirements §8).</summary>
    public enum EventSourceKind
    {
        Simulator = 0,
        TikFinity = 1,
    }

    /// <summary>
    /// The settings the streamer changes in the F1 panel (requirements §12, §12b), saved to a local file.
    /// <see cref="GameSettings"/> only supplies their first-run defaults. Public fields so JsonUtility can save them.
    /// </summary>
    [Serializable]
    public sealed class StreamerSettings
    {
        public static readonly Range LobbyRange = new Range(15f, 180f, 5f);
        public static readonly Range CountdownRange = new Range(3f, 10f, 1f);
        public static readonly Range RaceLimitRange = new Range(60f, 180f, 10f);
        public static readonly Range ResultsRange = new Range(5f, 30f, 1f);
        public static readonly Range VolumeRange = new Range(0f, 1f, 0.1f);

        public float LobbySeconds = 60f;
        public float CountdownSeconds = 5f;
        public float RaceTimeLimitSeconds = 90f;
        public float ResultsSeconds = 12f;
        public bool GiftJoin;
        public float MasterVolume = 1f;
        public bool Muted;
        public EventSourceKind EventSource = EventSourceKind.Simulator;

        /// <summary>An allowed range of a numeric setting and the step the panel's −/+ buttons move by.</summary>
        public readonly struct Range
        {
            public Range(float min, float max, float step)
            {
                Min = min;
                Max = max;
                Step = step;
            }

            public float Min { get; }
            public float Max { get; }
            public float Step { get; }

            public float Clamp(float value) => Mathf.Clamp(value, Min, Max);

            /// <summary>Moves by whole steps, snapping to the step grid, within the range.</summary>
            public float Stepped(float value, int steps) =>
                Clamp(Mathf.Round((value + steps * Step - Min) / Step) * Step + Min);
        }

        public static StreamerSettings FromDefaults(GameSettings defaults)
        {
            var settings = new StreamerSettings
            {
                LobbySeconds = defaults.LobbySeconds,
                CountdownSeconds = defaults.CountdownSeconds,
                RaceTimeLimitSeconds = defaults.RaceTimeLimitSeconds,
                ResultsSeconds = defaults.ResultsSeconds,
                GiftJoin = defaults.GiftJoin,
                EventSource = defaults.EventSource,
            };
            settings.Clamp();
            return settings;
        }

        /// <summary>Brings every value into its allowed range, e.g. after loading a hand-edited file.</summary>
        public void Clamp()
        {
            LobbySeconds = LobbyRange.Clamp(LobbySeconds);
            CountdownSeconds = CountdownRange.Clamp(CountdownSeconds);
            RaceTimeLimitSeconds = RaceLimitRange.Clamp(RaceTimeLimitSeconds);
            ResultsSeconds = ResultsRange.Clamp(ResultsSeconds);
            MasterVolume = VolumeRange.Clamp(MasterVolume);
            if (!Enum.IsDefined(typeof(EventSourceKind), EventSource))
                EventSource = EventSourceKind.Simulator;
        }

        public StreamerSettings Clone() => (StreamerSettings)MemberwiseClone();

        /// <summary>Volume the game's audio should play at, after mute.</summary>
        public float EffectiveVolume => Muted ? 0f : MasterVolume;

        /// <summary>True when the settings that wait for the next Lobby differ.</summary>
        public bool CycleSettingsDifferFrom(StreamerSettings other) =>
            LobbySeconds != other.LobbySeconds || CountdownSeconds != other.CountdownSeconds
            || RaceTimeLimitSeconds != other.RaceTimeLimitSeconds || ResultsSeconds != other.ResultsSeconds
            || GiftJoin != other.GiftJoin || EventSource != other.EventSource;
    }
}
