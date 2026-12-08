using UnityEngine;

namespace MarbleRush.Features.Marbles
{
    /// <summary>
    /// The single physics specification every marble gets (requirements §6). Applied in code at startup,
    /// so an accidental Inspector edit on one marble can never give it an advantage.
    /// </summary>
    public static class MarblePhysics
    {
        public const float Radius = 0.15f;
        public const float Mass = 1f;
        public const float LinearDamping = 0.05f;
        public const float AngularDamping = 0.05f;
        public const float Bounciness = 0.4f;
        public const float Friction = 0.2f;

        static PhysicsMaterial _material;

        /// <summary>One shared material instance for every marble.</summary>
        public static PhysicsMaterial Material
        {
            get
            {
                if (_material == null)
                {
                    _material = new PhysicsMaterial("Marble")
                    {
                        bounciness = Bounciness,
                        dynamicFriction = Friction,
                        staticFriction = Friction,
                        bounceCombine = PhysicsMaterialCombine.Average,
                        frictionCombine = PhysicsMaterialCombine.Average,
                    };
                }
                return _material;
            }
        }

        public static void Apply(Rigidbody body, SphereCollider collider)
        {
            body.transform.localScale = Vector3.one * (Radius * 2f);
            collider.radius = 0.5f; // Unit sphere, scaled by the transform.
            collider.center = Vector3.zero;
            collider.sharedMaterial = Material;

            body.mass = Mass;
            body.linearDamping = LinearDamping;
            body.angularDamping = AngularDamping;
            body.useGravity = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // Fast marbles must not pass through walls (§7).
            body.constraints = RigidbodyConstraints.FreezePositionZ; // 2.5D board: marbles stay on the track plane.
        }
    }
}
