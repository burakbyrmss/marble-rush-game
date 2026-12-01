using UnityEngine;

namespace MarbleRush.Bootstrap
{
    /// <summary>
    /// The Composition Root: the one place that creates the game's objects and wires them together.
    /// It is empty in M0. Later milestones construct the Race Cycle, Event Source and views here.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField] int targetFrameRate = 60;

        void Awake()
        {
            // The game must keep running while the streamer focuses OBS or TikTok LIVE Studio.
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
        }
    }
}
