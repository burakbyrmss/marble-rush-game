using System.Collections.Generic;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Players;
using MarbleRush.Features.Racing;
using TMPro;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Shows who each marble is: tints it with its Player Color and keeps its Name Label floating above it.
    /// A marble that appears during the Lobby gets the join pulse so the viewer can spot it (requirements §4, §5).
    /// Labels do not follow the marble's rotation, so they stay upright while it rolls.
    /// </summary>
    public sealed class MarbleIdentityView : MonoBehaviour
    {
        const float LabelOffset = 0.3f;    // World units above the marble's center.
        const float LabelFontSize = 26f;
        const float PulseSeconds = 0.8f;
        const float PulseScale = 0.8f;     // Extra scale at the start of the pulse.
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        readonly List<Slot> _slots = new List<Slot>();
        RaceCycle _cycle;
        MarbleIdentities _identities;
        Camera _camera;
        RectTransform _layer;
        MaterialPropertyBlock _properties;

        sealed class Slot
        {
            public Marble Marble;
            public TextMeshProUGUI Label;
            public RaceEntrant Entrant;
            public float PulseStart = float.NegativeInfinity;
        }

        public void Bind(RaceCycle cycle, RaceDirector director, MarbleIdentities identities, Camera camera, RectTransform layer)
        {
            _cycle = cycle;
            _identities = identities;
            _camera = camera;
            _layer = layer;
            _properties = new MaterialPropertyBlock();

            foreach (Marble marble in director.AllMarbles)
            {
                TextMeshProUGUI label = Ui.Text(layer, $"Label {marble.name}", LabelFontSize, TextAlignmentOptions.Center,
                    new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
                label.rectTransform.sizeDelta = new Vector2(400f, 40f);
                label.fontStyle = FontStyles.Bold;
                label.richText = false; // A nickname must never be read as formatting tags.
                label.gameObject.SetActive(false);
                _slots.Add(new Slot { Marble = marble, Label = label });
            }

            _cycle.PhaseChanged += OnPhaseChanged;
        }

        void OnDestroy()
        {
            if (_cycle != null) _cycle.PhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(RacePhase phase)
        {
            if (phase == RacePhase.Lobby)
                _identities.StartNewRace();
        }

        void LateUpdate()
        {
            if (_camera == null)
                return;

            foreach (Slot slot in _slots)
            {
                Marble marble = slot.Marble;
                bool shown = marble.gameObject.activeInHierarchy && marble.Entrant != null;
                if (slot.Label.gameObject.activeSelf != shown)
                    slot.Label.gameObject.SetActive(shown);

                if (!shown)
                {
                    slot.Entrant = null;
                    continue;
                }

                if (marble.Entrant != slot.Entrant)
                    ShowIdentity(slot);

                Follow(slot);
            }
        }

        void ShowIdentity(Slot slot)
        {
            bool justAppeared = slot.Entrant == null;
            slot.Entrant = slot.Marble.Entrant;

            Color color = _identities.ColorOf(slot.Entrant);
            slot.Label.text = _identities.LabelOf(slot.Entrant);
            slot.Label.color = color;

            slot.Marble.Renderer.GetPropertyBlock(_properties);
            _properties.SetColor(BaseColor, color);
            slot.Marble.Renderer.SetPropertyBlock(_properties);

            if (justAppeared && _cycle.Phase == RacePhase.Lobby)
                slot.PulseStart = Time.time;
        }

        void Follow(Slot slot)
        {
            Vector3 world = slot.Marble.transform.position + Vector3.up * LabelOffset;
            Vector2 screen = _camera.WorldToScreenPoint(world);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_layer, screen, _camera, out Vector2 local))
                slot.Label.rectTransform.anchoredPosition = local;

            float t = (Time.time - slot.PulseStart) / PulseSeconds;
            float scale = t < 1f ? 1f + PulseScale * (1f - t) * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) : 1f;
            slot.Label.rectTransform.localScale = Vector3.one * scale;
        }
    }
}
