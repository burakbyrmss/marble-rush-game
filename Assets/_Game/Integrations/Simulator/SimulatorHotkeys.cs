using System;
using MarbleRush.Core.Events;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarbleRush.Integrations
{
    /// <summary>
    /// Development hotkeys that drive the Simulator. Created by the Composition Root. They do nothing while another
    /// Event Source is active, so a stray key press on a real stream can never fake joins or gifts.
    /// </summary>
    public sealed class SimulatorHotkeys : MonoBehaviour
    {
        public const string Legend =
            "1 / 2 / 3: +1 / +10 / +50 joins\n" +
            "4: burst of 200 joins in 1 s\n" +
            "R: repeat join from an existing viewer\n" +
            "N: non-join chat\n" +
            "G: small gift (1 rose)\n" +
            "H: rose streak x15 over 3 s (small, then medium)\n" +
            "J: large gift (crown, 100 coins)\n" +
            "  G / H / J come from a racing Player; hold Shift for a new spectator\n" +
            "K: 25 spectators gift at once (banner merge)\n" +
            "Shift+K: gift burst, 100 gifts in 5 s\n" +
            "S: soak on/off (steady joins, gifts, chat)";

        const int StreakLength = 15;
        const float StreakSeconds = 3f;
        const int SpamGifts = 25;

        Simulator _simulator;
        Func<Viewer> _pickRacer;
        Func<bool> _isActive;

        /// <param name="pickRacer">Returns a Player of the current race, or null when there is none.</param>
        /// <param name="isActive">True while the Simulator is the active Event Source.</param>
        public void Bind(Simulator simulator, Func<Viewer> pickRacer, Func<bool> isActive)
        {
            _simulator = simulator;
            _pickRacer = pickRacer;
            _isActive = isActive;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (_simulator == null || keyboard == null || (_isActive != null && !_isActive()))
                return;

            if (keyboard.digit1Key.wasPressedThisFrame) _simulator.JoinNewViewers(1);
            if (keyboard.digit2Key.wasPressedThisFrame) _simulator.JoinNewViewers(10);
            if (keyboard.digit3Key.wasPressedThisFrame) _simulator.JoinNewViewers(50);
            if (keyboard.digit4Key.wasPressedThisFrame) _simulator.StartJoinBurst(200, 1f);
            if (keyboard.rKey.wasPressedThisFrame) _simulator.RepeatJoinFromExistingViewer();
            if (keyboard.nKey.wasPressedThisFrame) _simulator.SendNoiseChat();

            if (keyboard.gKey.wasPressedThisFrame) _simulator.SendSingleGift(Sender(keyboard), SimulatedGift.Rose);
            if (keyboard.hKey.wasPressedThisFrame) _simulator.StartGiftStreak(Sender(keyboard), SimulatedGift.Rose, StreakLength, StreakSeconds);
            if (keyboard.jKey.wasPressedThisFrame) _simulator.SendSingleGift(Sender(keyboard), SimulatedGift.Crown);
            if (keyboard.kKey.wasPressedThisFrame)
            {
                if (keyboard.shiftKey.isPressed) _simulator.StartGiftBurst(100, 5f);
                else _simulator.GiftsFromNewViewers(SpamGifts, SimulatedGift.Heart);
            }
            if (keyboard.sKey.wasPressedThisFrame)
            {
                if (_simulator.IsSoaking) _simulator.StopSoak();
                else _simulator.StartSoak(SoakRates.Default);
                Debug.Log($"[Simulator] Soak {(_simulator.IsSoaking ? "started" : "stopped")}");
            }
        }

        /// <summary>A racing Player, or a brand-new viewer (a spectator) when Shift is held or nobody is racing.</summary>
        Viewer Sender(Keyboard keyboard)
        {
            if (keyboard.shiftKey.isPressed)
                return _simulator.CreateViewer();
            return _pickRacer?.Invoke() ?? _simulator.CreateViewer();
        }
    }
}
