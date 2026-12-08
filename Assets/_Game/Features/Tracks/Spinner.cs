using UnityEngine;

namespace MarbleRush.Features.Tracks
{
    /// <summary>
    /// A rotating bar obstacle. It turns around its own local up axis, so it can sweep across a tilted section of
    /// the Track. Its starting angle is randomized every race (requirements §6).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] float degreesPerSecond = 90f;

        Rigidbody _body;
        Quaternion _baseRotation;
        float _angle;

        void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _body.isKinematic = true;
            _body.interpolation = RigidbodyInterpolation.Interpolate;
            _baseRotation = transform.rotation;
        }

        Quaternion RotationAt(float degrees) => _baseRotation * Quaternion.AngleAxis(degrees, Vector3.up);

        public void SetPhase(float degrees)
        {
            _angle = degrees;
            transform.rotation = RotationAt(degrees);
            if (_body != null)
                _body.rotation = transform.rotation;
        }

        void FixedUpdate()
        {
            _angle = Mathf.Repeat(_angle + degreesPerSecond * Time.fixedDeltaTime, 360f);
            _body.MoveRotation(RotationAt(_angle));
        }
    }
}
