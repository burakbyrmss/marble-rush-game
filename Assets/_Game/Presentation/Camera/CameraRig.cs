using Unity.Cinemachine;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// The scene's cameras (requirements §5), built by Marble Rush > Build Track. Holds references only; the
    /// <see cref="CameraDirector"/> decides which one is live.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        [Tooltip("Shows the start area: Lobby and Countdown.")]
        [SerializeField] CinemachineCamera startCamera;
        [Tooltip("Smoothly keeps the Leaders in frame during the Race.")]
        [SerializeField] CinemachineCamera followCamera;
        [Tooltip("Shows the finish area: Results.")]
        [SerializeField] CinemachineCamera finishCamera;
        [Tooltip("Wide-angle Cinematic Shots on the course.")]
        [SerializeField] CinemachineCamera[] cinematicShots = new CinemachineCamera[0];
        [Tooltip("The Leaders, framed by the Follow Camera and the Cinematic Shots.")]
        [SerializeField] CinemachineTargetGroup leaderGroup;
        [Tooltip("Moves with the Leaders, facing along the course; the Follow Camera sits behind it.")]
        [SerializeField] Transform leaderAnchor;

        public CinemachineCamera StartCamera => startCamera;
        public CinemachineCamera FollowCamera => followCamera;
        public CinemachineCamera FinishCamera => finishCamera;
        public CinemachineCamera[] CinematicShots => cinematicShots;
        public CinemachineTargetGroup LeaderGroup => leaderGroup;
        public Transform LeaderAnchor => leaderAnchor;
    }
}
