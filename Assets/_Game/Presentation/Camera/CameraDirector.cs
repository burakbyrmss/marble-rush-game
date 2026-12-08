using System.Collections.Generic;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Racing;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Chooses the live camera and keeps the Leaders framed (requirements §5).
    /// The shot switching rules are still open, so this uses the placeholder rule from milestone M2b:
    /// start area in the Lobby and Countdown, Follow Camera in the Race, finish area in Results.
    /// Developer key C cycles through every camera until the next phase, to evaluate shots.
    /// </summary>
    public sealed class CameraDirector : MonoBehaviour
    {
        const int LivePriority = 20;
        const int IdlePriority = 0;
        const float AnchorTurnSpeed = 2.5f;   // How quickly the anchor turns to face along the course (per second).
        const float LeaderFramingRadius = 0.6f;

        readonly List<CinemachineCamera> _cameras = new List<CinemachineCamera>();
        readonly List<Transform> _framed = new List<Transform>();

        RaceCycle _cycle;
        RaceDirector _director;
        CameraRig _rig;
        int _override = -1;

        public CinemachineCamera LiveCamera { get; private set; }

        public void Bind(RaceCycle cycle, RaceDirector director, CameraRig rig)
        {
            _cycle = cycle;
            _director = director;
            _rig = rig;

            _cameras.Add(rig.StartCamera);
            _cameras.Add(rig.FollowCamera);
            _cameras.AddRange(rig.CinematicShots);
            _cameras.Add(rig.FinishCamera);
            _cameras.RemoveAll(c => c == null);

            PlaceAnchorAtStart();
            _cycle.PhaseChanged += OnPhaseChanged;
            GoLive(PlaceholderShot(_cycle.Phase));
        }

        void OnDestroy()
        {
            if (_cycle != null) _cycle.PhaseChanged -= OnPhaseChanged;
        }

        void OnPhaseChanged(RacePhase phase)
        {
            _override = -1;
            if (phase == RacePhase.Lobby)
                PlaceAnchorAtStart();
            GoLive(PlaceholderShot(phase));
        }

        CinemachineCamera PlaceholderShot(RacePhase phase) => phase switch
        {
            RacePhase.Race => _rig.FollowCamera,
            RacePhase.Results => _rig.FinishCamera,
            _ => _rig.StartCamera,
        };

        void GoLive(CinemachineCamera live)
        {
            LiveCamera = live;
            foreach (CinemachineCamera camera in _cameras)
                camera.Priority = camera == live ? LivePriority : IdlePriority;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.cKey.wasPressedThisFrame && _cameras.Count > 0)
            {
                _override = (_override + 1) % _cameras.Count;
                GoLive(_cameras[_override]);
            }
        }

        void LateUpdate()
        {
            if (_director == null)
                return;
            FrameLeaders();
            MoveAnchor();
        }

        /// <summary>Keeps the target group's members equal to the current Leaders.</summary>
        void FrameLeaders()
        {
            IReadOnlyList<Marble> leaders = _director.Leaders;
            bool same = leaders.Count == _framed.Count;
            for (int i = 0; same && i < leaders.Count; i++)
                same = leaders[i].transform == _framed[i];
            if (same)
                return;

            _framed.Clear();
            CinemachineTargetGroup group = _rig.LeaderGroup;
            group.Targets.Clear();
            foreach (Marble leader in leaders)
            {
                _framed.Add(leader.transform);
                group.Targets.Add(new CinemachineTargetGroup.Target { Object = leader.transform, Weight = 1f, Radius = LeaderFramingRadius });
            }
        }

        /// <summary>The anchor sits at the Leaders' center and turns smoothly to face along the course.</summary>
        void MoveAnchor()
        {
            IReadOnlyList<Marble> leaders = _director.Leaders;
            if (leaders.Count == 0)
                return;

            Vector3 center = Vector3.zero;
            foreach (Marble leader in leaders)
                center += leader.transform.position;
            center /= leaders.Count;

            float distance = leaders[0].Progress * _director.Track.FinishDistance;
            Vector3 along = _director.Track.Path.DirectionAt(distance);
            along.y = 0f;

            Transform anchor = _rig.LeaderAnchor;
            anchor.position = center;
            if (along.sqrMagnitude > 1e-6f)
            {
                Quaternion target = Quaternion.LookRotation(along.normalized, Vector3.up);
                anchor.rotation = Quaternion.Slerp(anchor.rotation, target, 1f - Mathf.Exp(-AnchorTurnSpeed * Time.deltaTime));
            }
        }

        void PlaceAnchorAtStart()
        {
            if (_director == null || _rig.LeaderAnchor == null)
                return;
            var start = _director.Track.Path.FrameAt(0f);
            Vector3 along = start.Forward;
            along.y = 0f;
            _rig.LeaderAnchor.SetPositionAndRotation(start.Position, Quaternion.LookRotation(along.normalized, Vector3.up));
        }
    }
}
