using UnityEngine;
using UnityEngine.InputSystem;

namespace MarbleRush.Integrations
{
    /// <summary>Development hotkeys that drive the Simulator. Created by the Composition Root.</summary>
    public sealed class SimulatorHotkeys : MonoBehaviour
    {
        public const string Legend =
            "1 / 2 / 3: +1 / +10 / +50 joins\n" +
            "4: burst of 200 joins in 1 s\n" +
            "R: repeat join from an existing viewer\n" +
            "N: non-join chat";

        Simulator _simulator;

        public void Bind(Simulator simulator) => _simulator = simulator;

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (_simulator == null || keyboard == null)
                return;

            if (keyboard.digit1Key.wasPressedThisFrame) _simulator.JoinNewViewers(1);
            if (keyboard.digit2Key.wasPressedThisFrame) _simulator.JoinNewViewers(10);
            if (keyboard.digit3Key.wasPressedThisFrame) _simulator.JoinNewViewers(50);
            if (keyboard.digit4Key.wasPressedThisFrame) _simulator.StartJoinBurst(200, 1f);
            if (keyboard.rKey.wasPressedThisFrame) _simulator.RepeatJoinFromExistingViewer();
            if (keyboard.nKey.wasPressedThisFrame) _simulator.SendNoiseChat();
        }
    }
}
