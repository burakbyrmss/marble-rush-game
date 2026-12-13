using MarbleRush.Features.Marbles;
using MarbleRush.Features.Racing;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Plays the race sound effects (requirements §12b): countdown ticks, the gate opening, a chime per finisher,
    /// the Podium fanfare, and marble clicks capped per frame and scaled by impact speed.
    /// </summary>
    public sealed class RaceAudio : MonoBehaviour
    {
        const int ClickVoices = 6;
        const float MinImpactSpeed = 0.6f;
        const float LoudImpactSpeed = 6f;
        const float ClickVolume = 0.5f;

        readonly SoundThrottle _clicks = new SoundThrottle(maxPlays: 3, windowSeconds: 0.05f);
        readonly SoundThrottle _chimes = new SoundThrottle(maxPlays: 1, windowSeconds: 0.12f);

        RaceCycle _cycle;
        RaceDirector _director;
        AudioSource _effects;
        AudioSource[] _clickVoices;
        int _nextClickVoice;
        AudioClip _beep, _go, _chime, _click, _fanfare;
        int _lastCountdownSecond = -1;
        int _lastFinishedCount;

        public void Bind(RaceCycle cycle, RaceDirector director)
        {
            _cycle = cycle;
            _director = director;

            _beep = Clip("Beep", SfxSynth.Beep());
            _go = Clip("Go", SfxSynth.Go());
            _chime = Clip("Chime", SfxSynth.Chime());
            _click = Clip("Click", SfxSynth.Click());
            _fanfare = Clip("Fanfare", SfxSynth.Fanfare());

            _effects = Voice("Effects");
            _clickVoices = new AudioSource[ClickVoices];
            for (int i = 0; i < ClickVoices; i++)
                _clickVoices[i] = Voice($"Clicks {i + 1}");

            if (FindAnyObjectByType<AudioListener>() == null && Camera.main != null)
                Camera.main.gameObject.AddComponent<AudioListener>();

            _cycle.PhaseChanged += OnPhaseChanged;
            if (_director != null)
                foreach (Marble marble in _director.AllMarbles)
                    marble.Impacted += OnImpact;
        }

        void OnDestroy()
        {
            if (_cycle != null) _cycle.PhaseChanged -= OnPhaseChanged;
            if (_director != null)
                foreach (Marble marble in _director.AllMarbles)
                    if (marble != null) marble.Impacted -= OnImpact;
        }

        void OnPhaseChanged(RacePhase phase)
        {
            _lastCountdownSecond = -1;
            _lastFinishedCount = 0;
            if (phase == RacePhase.Race) _effects.PlayOneShot(_go);
            if (phase == RacePhase.Results) _effects.PlayOneShot(_fanfare);
        }

        void Update()
        {
            if (_cycle == null)
                return;

            if (_cycle.Phase == RacePhase.Countdown)
            {
                int second = Mathf.CeilToInt(_cycle.TimeRemaining);
                if (second != _lastCountdownSecond && second > 0)
                {
                    _lastCountdownSecond = second;
                    _effects.PlayOneShot(_beep);
                }
            }

            if (_director != null && _cycle.Phase == RacePhase.Race && _director.FinishedCount > _lastFinishedCount)
            {
                _lastFinishedCount = _director.FinishedCount;
                if (_chimes.TryPlay(Time.time))
                    _effects.PlayOneShot(_chime, 0.8f);
            }
        }

        void OnImpact(Marble marble, float speed)
        {
            if (speed < MinImpactSpeed || !_clicks.TryPlay(Time.time))
                return;

            AudioSource voice = _clickVoices[_nextClickVoice];
            _nextClickVoice = (_nextClickVoice + 1) % _clickVoices.Length;
            voice.pitch = Random.Range(0.9f, 1.15f);
            voice.PlayOneShot(_click, ClickVolume * Mathf.Clamp01(speed / LoudImpactSpeed));
        }

        AudioSource Voice(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f; // 2D: the stream hears every marble equally.
            return source;
        }

        internal static AudioClip Clip(string name, float[] samples)
        {
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, SfxSynth.SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
