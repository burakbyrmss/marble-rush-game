using System;
using System.IO;
using MarbleRush.Core.Configuration;
using MarbleRush.Core.Events;
using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Leaderboard;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using MarbleRush.Features.Tracks;
using MarbleRush.Integrations;
using MarbleRush.Presentation;
using TMPro;
using UnityEngine;

namespace MarbleRush.Bootstrap
{
    /// <summary>
    /// The Composition Root: the one place that creates the game's objects and wires them together.
    /// It also drives time: every frame it ticks the Event Source and the Race Cycle.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        /// <summary>100 physics steps per second keeps fast marbles stable on thin pegs.</summary>
        const float PhysicsStepSeconds = 0.01f;

        /// <summary>Movement smaller than this (world units, ~half a marble) counts as standing still.</summary>
        const float StuckDistance = 0.15f;

        /// <summary>Turkish string table under a Resources folder (requirements §12a).</summary>
        const string StringTablePath = "Strings/tr";

        [SerializeField] GameSettings settings;
        [SerializeField] Track track;
        [SerializeField] Marble marblePrefab;
        [SerializeField] CameraRig cameraRig;
        [SerializeField] int targetFrameRate = 60;

        Simulator _simulator;
        RaceCycle _cycle;
        JoinCommandHandler _joinCommands;
        GiftRouter _gifts;
        SettingsService _settings;

        void Awake()
        {
            // The game must keep running while the streamer focuses OBS or TikTok LIVE Studio.
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
            Time.fixedDeltaTime = PhysicsStepSeconds;

            if (settings == null)
            {
                Debug.LogWarning("[Bootstrap] No GameSettings asset assigned; using defaults.", this);
                settings = ScriptableObject.CreateInstance<GameSettings>();
            }

            // Local files live in the per-user app data folder (%USERPROFILE%/AppData/LocalLow/<company>/<product>).
            string settingsPath = Path.Combine(Application.persistentDataPath, "settings.json");
            StreamerSettings saved = JsonFile.TryLoad(settingsPath, out StreamerSettings loaded) ? loaded : StreamerSettings.FromDefaults(settings);

            var roster = new Roster(new FieldRules(settings.PlayerCap, settings.MinimumField));
            _cycle = new RaceCycle(SettingsService.TimingsOf(saved), roster);
            _settings = new SettingsService(saved, _cycle, edited => JsonFile.Save(settingsPath, edited));
            _settings.Edited += ApplyAudio;
            ApplyAudio(_settings.Draft);

            // The Simulator is the only Event Source until TikFinity arrives in M6.
            _simulator = new Simulator();
            _joinCommands = new JoinCommandHandler(_simulator, roster);
            _gifts = new GiftRouter(_simulator, roster, _cycle,
                new GiftTierRules(settings.GiftMediumFromCoins, settings.GiftLargeFromCoins), _settings.Current.GiftJoin);
            _settings.Applied += applied => _gifts.GiftJoinEnabled = applied.GiftJoin;

            var leaderboard = new Leaderboard(new JsonFileLeaderboardStore(Path.Combine(Application.persistentDataPath, "leaderboard.json")));

            RaceDirector director = CreateRaceDirector(roster);
            CreatePresentation(roster, director, leaderboard);

            gameObject.AddComponent<SimulatorHotkeys>().Bind(_simulator, () => PickRacer(roster));
            gameObject.AddComponent<RaceDebugPanel>().Bind(_cycle, roster, director, _gifts, SimulatorHotkeys.Legend);

            _cycle.PhaseChanged += phase => WindowTitle.Set($"Marble Rush · Simulator · Race {_cycle.RaceNumber} · {phase}");
            _cycle.Start();
        }

        /// <summary>Master volume and mute apply at once (requirements §12b); they never disturb a race.</summary>
        static void ApplyAudio(StreamerSettings settings) => AudioListener.volume = settings.EffectiveVolume;

        void CreatePresentation(Roster roster, RaceDirector director, Leaderboard leaderboard)
        {
            var stringSource = Resources.Load<TextAsset>(StringTablePath);
            if (stringSource == null)
                Debug.LogError($"[Bootstrap] String table Resources/{StringTablePath} is missing.", this);
            StringTable strings = StringTable.Parse(stringSource != null ? stringSource.text : string.Empty);

            Camera camera = Camera.main;
            Canvas canvas = Ui.CreateCanvas("Stream Overlay", camera);
            RectTransform root = (RectTransform)canvas.transform;
            RectTransform labelLayer = Ui.Panel(root, "Name Labels", Vector2.zero, Vector2.one);
            RectTransform screens = Ui.Panel(root, "Screens", Vector2.zero, Vector2.one);

            var identities = new MarbleIdentities(strings, TMP_Settings.defaultFontAsset);
            if (director != null)
            {
                gameObject.AddComponent<MarbleIdentityView>().Bind(_cycle, director, identities, camera, labelLayer);
                gameObject.AddComponent<RaceAudio>().Bind(_cycle, director);
                gameObject.AddComponent<MarbleGiftEffects>().Bind(director, _gifts, identities);
                // Recorded with each Player's current Name Label, as shown on screen (§11).
                director.RaceRanked += ranking => leaderboard.RecordRace(ranking, identities.LabelOf);
                if (cameraRig != null)
                    gameObject.AddComponent<CameraDirector>().Bind(_cycle, director, cameraRig);
                else
                    Debug.LogError("[Bootstrap] Camera rig not assigned. Run Marble Rush > Build Track.", this);
            }
            gameObject.AddComponent<StreamOverlay>().Bind(_cycle, roster, director, strings, identities, screens);
            gameObject.AddComponent<GiftOverlay>().Bind(_gifts, strings, identities, root, settings.MaxGiftBanners, settings.GiftBannerSeconds);
            gameObject.AddComponent<GiftAudio>().Bind(_gifts);
            gameObject.AddComponent<LeaderboardPanel>().Bind(_cycle, leaderboard, strings, screens);
            gameObject.AddComponent<SettingsPanel>().Bind(_settings, leaderboard, strings, root); // Last: drawn over everything.
        }

        RaceDirector CreateRaceDirector(Roster roster)
        {
            if (track == null || marblePrefab == null)
            {
                Debug.LogError("[Bootstrap] Track or Marble prefab not assigned. Run Marble Rush > Build Track.", this);
                return null;
            }

            int marbleCount = Math.Max(settings.PlayerCap, settings.MinimumField);
            if (marbleCount > track.SlotCount)
            {
                Debug.LogError($"[Bootstrap] The track has {track.SlotCount} Start Slots but the field can reach {marbleCount} marbles. Lower the Player Cap or the minimum field in GameSettings.", this);
                return null;
            }

            var marblesRoot = new GameObject("Marbles").transform;
            var pool = new MarblePool(marblePrefab, marblesRoot, marbleCount,
                new StuckRules(settings.StuckSeconds, StuckDistance, settings.MaxNudges));

            RaceDirector director = gameObject.AddComponent<RaceDirector>();
            director.Bind(_cycle, roster, track, pool, new System.Random());
            return director;
        }

        /// <summary>A random Player of the current race, for Simulator gifts; null when nobody is racing.</summary>
        Viewer PickRacer(Roster roster)
        {
            if (_cycle.Phase == RacePhase.Results || roster.Seated.Count == 0)
                return null;
            return roster.Seated[UnityEngine.Random.Range(0, roster.Seated.Count)];
        }

        void Update()
        {
            float deltaSeconds = Time.deltaTime;
            _simulator.Tick(deltaSeconds);
            _gifts.Tick(deltaSeconds);
            _cycle.Tick(deltaSeconds);
        }

        void OnDestroy()
        {
            _joinCommands?.Dispose();
            _gifts?.Dispose();
            _settings?.Dispose();
        }
    }
}
