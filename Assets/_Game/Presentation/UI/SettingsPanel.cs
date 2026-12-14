using System;
using System.Collections.Generic;
using MarbleRush.Core.Configuration;
using MarbleRush.Features.Leaderboard;
using MarbleRush.Features.Racing;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// The streamer's F1 settings panel (requirements §12, §12b): cycle lengths, Gift Join, master volume, mute and the
    /// Leaderboard reset. It is drawn over the game, so it shows on stream while open. Every value is a button row
    /// ([−] value [+] or a toggle), which works with the mouse and with the arrow keys + Enter.
    /// Values waiting for the next Lobby are shown in yellow.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        const float ResetConfirmSeconds = 3f;
        const float ResetDoneSeconds = 2f;
        static readonly Color Backdrop = new Color(0.04f, 0.05f, 0.1f, 0.94f);
        static readonly Color ButtonColor = new Color(0.2f, 0.24f, 0.38f, 1f);
        static readonly Color DangerColor = new Color(0.55f, 0.16f, 0.2f, 1f);
        static readonly Color PendingColor = new Color(1f, 0.84f, 0.29f);

        sealed class ValueRow
        {
            public TextMeshProUGUI Text;
            public Func<StreamerSettings, string> Format;
            public Func<StreamerSettings, StreamerSettings, bool> IsPending; // (draft, current); null for settings that apply at once.
        }

        readonly List<ValueRow> _rows = new List<ValueRow>();
        SettingsService _settings;
        Leaderboard _leaderboard;
        StringTable _strings;
        RectTransform _panel;
        TextMeshProUGUI _status;
        TextMeshProUGUI _resetLabel;
        GameObject _firstButton;
        float _resetArmedUntil = float.NegativeInfinity;
        float _resetDoneUntil = float.NegativeInfinity;

        public bool IsOpen => _panel != null && _panel.gameObject.activeSelf;

        public void Bind(SettingsService settings, Leaderboard leaderboard, StringTable strings, RectTransform root)
        {
            _settings = settings;
            _leaderboard = leaderboard;
            _strings = strings;

            EnsureEventSystem();
            Canvas canvas = root.GetComponentInParent<Canvas>();
            if (!canvas.TryGetComponent(out GraphicRaycaster _))
                canvas.gameObject.AddComponent<GraphicRaycaster>();

            Build(root);
            _settings.Edited += OnSettingsChanged;
            _settings.Applied += OnSettingsChanged;
            _panel.gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            if (_settings == null) return;
            _settings.Edited -= OnSettingsChanged;
            _settings.Applied -= OnSettingsChanged;
        }

        void OnSettingsChanged(StreamerSettings _) => Refresh();

        static void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null)
                return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            DontDestroyOnLoad(go);
        }

        void Build(RectTransform root)
        {
            _panel = Ui.Panel(root, "Settings", new Vector2(0.06f, 0.13f), new Vector2(0.94f, 0.87f), Backdrop);
            Image backdrop = _panel.GetComponent<Image>();
            backdrop.raycastTarget = true; // Clicks on the panel never reach anything behind it.

            TextMeshProUGUI title = Ui.Text(_panel, "Title", 64f, TextAlignmentOptions.Center, new Vector2(0f, 0.91f), new Vector2(1f, 0.99f));
            title.text = _strings.Get(TextKeys.SettingsTitle);
            title.fontStyle = FontStyles.Bold;
            _status = Ui.Text(_panel, "Status", 30f, TextAlignmentOptions.Center, new Vector2(0f, 0.86f), new Vector2(1f, 0.91f));

            int row = 0;
            AddStepper(row++, TextKeys.SettingsLobby, StreamerSettings.LobbyRange, s => s.LobbySeconds, (s, v) => s.LobbySeconds = v,
                Seconds, (d, c) => d.LobbySeconds != c.LobbySeconds);
            AddStepper(row++, TextKeys.SettingsCountdown, StreamerSettings.CountdownRange, s => s.CountdownSeconds, (s, v) => s.CountdownSeconds = v,
                Seconds, (d, c) => d.CountdownSeconds != c.CountdownSeconds);
            AddStepper(row++, TextKeys.SettingsRaceLimit, StreamerSettings.RaceLimitRange, s => s.RaceTimeLimitSeconds, (s, v) => s.RaceTimeLimitSeconds = v,
                Seconds, (d, c) => d.RaceTimeLimitSeconds != c.RaceTimeLimitSeconds);
            AddStepper(row++, TextKeys.SettingsResults, StreamerSettings.ResultsRange, s => s.ResultsSeconds, (s, v) => s.ResultsSeconds = v,
                Seconds, (d, c) => d.ResultsSeconds != c.ResultsSeconds);
            AddEventSourceRow(row++);
            AddToggle(row++, TextKeys.SettingsGiftJoin, s => s.GiftJoin, (s, v) => s.GiftJoin = v, (d, c) => d.GiftJoin != c.GiftJoin);
            AddStepper(row++, TextKeys.SettingsVolume, StreamerSettings.VolumeRange, s => s.MasterVolume, (s, v) => s.MasterVolume = v,
                v => _strings.Format(TextKeys.SettingsPercent, Mathf.RoundToInt(v * 100f)), null);
            AddToggle(row++, TextKeys.SettingsSound, s => !s.Muted, (s, v) => s.Muted = !v, null);
            AddResetRow(row);

            TextMeshProUGUI close = Ui.Text(_panel, "Close", 30f, TextAlignmentOptions.Center, new Vector2(0f, 0.01f), new Vector2(1f, 0.06f));
            close.text = _strings.Get(TextKeys.SettingsClose);
            close.color = new Color(0.7f, 0.72f, 0.8f);
        }

        string Seconds(float value) => _strings.Format(TextKeys.SettingsSeconds, Mathf.RoundToInt(value));

        /// <summary>The vertical band of a row, in the panel's normalized coordinates.</summary>
        static (float bottom, float top) RowBand(int row)
        {
            const float firstTop = 0.84f, height = 0.078f, gap = 0.01f;
            float top = firstTop - row * (height + gap);
            return (top - height, top);
        }

        TextMeshProUGUI Label(int row, string key)
        {
            (float bottom, float top) = RowBand(row);
            TextMeshProUGUI label = Ui.Text(_panel, _strings.Get(key), 40f, TextAlignmentOptions.MidlineLeft, new Vector2(0.05f, bottom), new Vector2(0.5f, top));
            label.text = _strings.Get(key);
            return label;
        }

        void AddStepper(int row, string key, StreamerSettings.Range range, Func<StreamerSettings, float> get, Action<StreamerSettings, float> set,
            Func<float, string> format, Func<StreamerSettings, StreamerSettings, bool> isPending)
        {
            Label(row, key);
            (float bottom, float top) = RowBand(row);
            AddButton(new Vector2(0.52f, bottom), new Vector2(0.62f, top), "-", ButtonColor,
                () => _settings.Edit(s => set(s, range.Stepped(get(s), -1))));
            TextMeshProUGUI value = Ui.Text(_panel, "Value", 40f, TextAlignmentOptions.Center, new Vector2(0.62f, bottom), new Vector2(0.84f, top));
            AddButton(new Vector2(0.84f, bottom), new Vector2(0.94f, top), "+", ButtonColor,
                () => _settings.Edit(s => set(s, range.Stepped(get(s), +1))));
            _rows.Add(new ValueRow { Text = value, Format = s => format(get(s)), IsPending = isPending });
        }

        void AddToggle(int row, string key, Func<StreamerSettings, bool> get, Action<StreamerSettings, bool> set,
            Func<StreamerSettings, StreamerSettings, bool> isPending)
        {
            Label(row, key);
            (float bottom, float top) = RowBand(row);
            TextMeshProUGUI text = AddButton(new Vector2(0.52f, bottom), new Vector2(0.94f, top), string.Empty, ButtonColor,
                () => _settings.Edit(s => set(s, !get(s))));
            _rows.Add(new ValueRow
            {
                Text = text,
                Format = s => _strings.Get(get(s) ? TextKeys.SettingsOn : TextKeys.SettingsOff),
                IsPending = isPending,
            });
        }

        /// <summary>Simulator or TikFinity (§8). Takes effect at the next Lobby like the other cycle settings.</summary>
        void AddEventSourceRow(int row)
        {
            Label(row, TextKeys.SettingsEventSource);
            (float bottom, float top) = RowBand(row);
            TextMeshProUGUI text = AddButton(new Vector2(0.52f, bottom), new Vector2(0.94f, top), string.Empty, ButtonColor,
                () => _settings.Edit(s => s.EventSource = s.EventSource == EventSourceKind.TikFinity ? EventSourceKind.Simulator : EventSourceKind.TikFinity));
            _rows.Add(new ValueRow
            {
                Text = text,
                Format = s => _strings.Get(s.EventSource == EventSourceKind.TikFinity ? TextKeys.SettingsSourceTikFinity : TextKeys.SettingsSourceSimulator),
                IsPending = (d, c) => d.EventSource != c.EventSource,
            });
        }

        void AddResetRow(int row)
        {
            Label(row, TextKeys.SettingsLeaderboard);
            (float bottom, float top) = RowBand(row);
            _resetLabel = AddButton(new Vector2(0.52f, bottom), new Vector2(0.94f, top), _strings.Get(TextKeys.SettingsReset), DangerColor, OnResetClicked);
        }

        /// <summary>The first press arms the reset; a second press within 3 s clears the Leaderboard.</summary>
        void OnResetClicked()
        {
            if (Time.unscaledTime < _resetArmedUntil)
            {
                _leaderboard.Reset();
                _resetArmedUntil = float.NegativeInfinity;
                _resetDoneUntil = Time.unscaledTime + ResetDoneSeconds;
            }
            else
            {
                _resetArmedUntil = Time.unscaledTime + ResetConfirmSeconds;
            }
            RefreshResetLabel();
        }

        TextMeshProUGUI AddButton(Vector2 anchorMin, Vector2 anchorMax, string label, Color color, Action onClick)
        {
            RectTransform rect = Ui.Panel(_panel, "Button", anchorMin, anchorMax, Color.white);
            rect.offsetMin = new Vector2(4f, 4f);
            rect.offsetMax = new Vector2(-4f, -4f);
            Image image = rect.GetComponent<Image>();
            image.raycastTarget = true;

            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            Color lighter = Color.Lerp(color, Color.white, 0.3f);
            colors.normalColor = color;
            colors.highlightedColor = lighter;
            colors.selectedColor = lighter; // Keyboard focus must be visible on stream too.
            colors.pressedColor = Color.Lerp(color, Color.black, 0.3f);
            button.colors = colors;
            button.onClick.AddListener(() => onClick());

            if (_firstButton == null)
                _firstButton = rect.gameObject;

            TextMeshProUGUI text = Ui.Text(rect, "Label", 40f, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            text.text = label;
            return text;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f1Key.wasPressedThisFrame)
                SetOpen(!IsOpen);

            if (IsOpen)
                RefreshResetLabel();
        }

        void SetOpen(bool open)
        {
            _panel.gameObject.SetActive(open);
            _resetArmedUntil = float.NegativeInfinity;
            if (!open)
                return;

            Refresh();
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_firstButton);
        }

        void Refresh()
        {
            if (!IsOpen)
                return;

            StreamerSettings draft = _settings.Draft;
            StreamerSettings current = _settings.Current;
            foreach (ValueRow row in _rows)
            {
                row.Text.text = row.Format(draft);
                row.Text.color = row.IsPending != null && row.IsPending(draft, current) ? PendingColor : Color.white;
            }

            _status.text = _settings.HasPendingChanges
                ? $"<color=#FFD54A>{_strings.Get(TextKeys.SettingsPending)}</color> · {_strings.Get(TextKeys.SettingsNote)}"
                : _strings.Get(TextKeys.SettingsNote);
        }

        void RefreshResetLabel()
        {
            string key = Time.unscaledTime < _resetArmedUntil ? TextKeys.SettingsResetConfirm
                : Time.unscaledTime < _resetDoneUntil ? TextKeys.SettingsResetDone
                : TextKeys.SettingsReset;
            _resetLabel.text = _strings.Get(key);
        }
    }
}
