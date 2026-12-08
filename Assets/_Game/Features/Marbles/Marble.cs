using System;
using MarbleRush.Features.Players;
using UnityEngine;

namespace MarbleRush.Features.Marbles
{
    /// <summary>
    /// One pooled marble. It holds its race state (entrant, finish, Progress) and exposes the few physical
    /// actions the race needs. Every marble is physically identical (see <see cref="MarblePhysics"/>).
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(SphereCollider))]
    public sealed class Marble : MonoBehaviour
    {
        Rigidbody _body;
        SphereCollider _collider;
        StuckDetector _stuck;

        /// <summary>Raised on every collision with the impact speed (for sound). Never changes physics.</summary>
        public event Action<Marble, float> Impacted;

        public RaceEntrant Entrant { get; private set; }
        public int FinishOrder { get; private set; }
        public bool IsFinished => FinishOrder > 0;
        /// <summary>Best Progress reached this race: 0 at the start, 1 at the Finish Line.</summary>
        public float Progress { get; private set; }
        public int NudgesGiven => _stuck.NudgesGiven;
        public Rigidbody Body => _body;
        public SphereCollider Collider => _collider;
        public Renderer Renderer { get; private set; }
        public Vector3 Position => _body.position;

        /// <summary>Called once by the pool, right after the marble is created.</summary>
        public void Initialize(StuckRules stuckRules)
        {
            _body = GetComponent<Rigidbody>();
            _collider = GetComponent<SphereCollider>();
            Renderer = GetComponent<Renderer>();
            MarblePhysics.Apply(_body, _collider);
            _stuck = new StuckDetector(stuckRules);
            Park();
        }

        /// <summary>Shows the marble at a Start Slot, held still until <see cref="Release"/>.</summary>
        public void PlaceAtStart(RaceEntrant entrant, Pose pose)
        {
            Entrant = entrant;
            FinishOrder = 0;
            Progress = 0f;
            _stuck.Reset();

            gameObject.SetActive(true);
            _body.isKinematic = true;
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            _body.position = pose.position;
            _body.rotation = pose.rotation;
        }

        /// <summary>Replaces the entrant without moving the marble (when the Lobby closes).</summary>
        public void AssignEntrant(RaceEntrant entrant) => Entrant = entrant;

        /// <summary>Lets physics take over, with a tiny random offset and spin (§6).</summary>
        public void Release(Vector3 offset, Vector3 spin, float raceTime)
        {
            Vector3 position = _body.position + offset;
            transform.position = position;
            _body.position = position;
            _body.isKinematic = false;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = spin;
            _stuck.Watch(raceTime, position);
        }

        public void RecordProgress(float progress) => Progress = Mathf.Max(Progress, progress);

        public void MarkFinished(int finishOrder) => FinishOrder = finishOrder;

        /// <summary>Moves the marble back to the top after it left the Track (§7). Nudges already given still count.</summary>
        public void Respawn(Vector3 position, float raceTime)
        {
            transform.position = position;
            _body.position = position;
            _body.linearVelocity = Vector3.zero;
            _body.angularVelocity = Vector3.zero;
            _stuck.Watch(raceTime, position);
        }

        /// <summary>True when the marble has been still long enough to earn a Nudge now.</summary>
        public bool NeedsNudge(float raceTime) => _stuck.Update(raceTime, Position);

        public void Nudge(Vector3 impulse) => _body.AddForce(impulse, ForceMode.Impulse);

        void OnCollisionEnter(Collision collision) => Impacted?.Invoke(this, collision.relativeVelocity.magnitude);

        /// <summary>Hides the marble and frees it for the next race.</summary>
        public void Park()
        {
            Entrant = null;
            FinishOrder = 0;
            _body.isKinematic = true;
            gameObject.SetActive(false);
        }
    }
}
