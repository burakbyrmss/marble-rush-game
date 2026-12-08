using UnityEngine;

namespace MarbleRush.Features.Tracks
{
    /// <summary>A rotating bar obstacle. Its starting angle is randomized every race (requirements §6).</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 90f;

        Rigidbody _body;
        float _angle;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _angle = transform.eulerAngles.z;
        }

        public void SetPhase(float degrees)
        {
            _angle = degrees;
            Quaternion rotation = Quaternion.Euler(0f, 0f, degrees);
            transform.rotation = rotation;
            if (_body != null)
                _body.rotation = rotation;
        }

        void FixedUpdate()
        {
            _angle = Mathf.Repeat(_angle + degreesPerSecond * Time.fixedDeltaTime, 360f);
            _body.MoveRotation(Quaternion.Euler(0f, 0f, _angle));
        }
    }
}
