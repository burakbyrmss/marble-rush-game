using System.Collections.Generic;
using MarbleRush.Features.Cosmetics;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Racing;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Gift effects on a Player's marble (requirements §9): a sparkle burst for any gift, a colored trail from Medium,
    /// and a glowing aura from Large. Trail and aura last until the next Lobby.
    /// The effects follow the marble but are not part of it: they have no colliders and never touch its physics.
    /// </summary>
    public sealed class MarbleGiftEffects : MonoBehaviour
    {
        const float SparkleSeconds = 2f;
        const float TrailSeconds = 0.9f;
        const float TeleportDistance = 2f; // Moving further in one frame is a respawn: cut the trail instead of drawing a line.
        static readonly Color AuraGold = new Color(1f, 0.85f, 0.35f);

        sealed class Rig
        {
            public string UserId;
            public Marble Marble;
            public Transform Root;
            public ParticleSystem Sparkle;
            public ParticleSystem Aura;
            public TrailRenderer Trail;
            public Vector3 LastPosition;
        }

        readonly Dictionary<string, Rig> _active = new Dictionary<string, Rig>();
        readonly Stack<Rig> _spare = new Stack<Rig>();
        RaceDirector _director;
        GiftRouter _router;
        MarbleIdentities _identities;

        public void Bind(RaceDirector director, GiftRouter router, MarbleIdentities identities)
        {
            _director = director;
            _router = router;
            _identities = identities;
            _router.RacerGift += OnRacerGift;
            _router.RaceEffectsCleared += ClearAll;
        }

        void OnDestroy()
        {
            if (_router == null) return;
            _router.RacerGift -= OnRacerGift;
            _router.RaceEffectsCleared -= ClearAll;
        }

        void OnRacerGift(SupporterGift gift)
        {
            string userId = gift.Viewer.UserId;
            Marble marble = FindMarble(userId);
            if (marble == null)
                return;

            if (!_active.TryGetValue(userId, out Rig rig))
            {
                rig = _spare.Count > 0 ? _spare.Pop() : CreateRig();
                rig.UserId = userId;
                _active[userId] = rig;
            }
            if (rig.Marble != marble)
                Attach(rig, marble);

            GiftTier best = _router.RacerTierOf(userId) ?? gift.Tier;
            rig.Sparkle.Stop(true, ParticleSystemStopBehavior.StopEmitting); // Restart the 2 s burst; live sparks keep flying.
            rig.Sparkle.Play();
            rig.Trail.emitting = best >= GiftTier.Medium;
            if (best >= GiftTier.Large && !rig.Aura.isPlaying)
                rig.Aura.Play();
        }

        void Attach(Rig rig, Marble marble)
        {
            Color color = _identities.ColorOf(marble.Entrant);
            rig.Marble = marble;
            rig.Root.gameObject.SetActive(true);
            rig.Root.position = rig.LastPosition = marble.transform.position;
            rig.Trail.Clear();

            ParticleSystem.MainModule sparkle = rig.Sparkle.main;
            sparkle.startColor = new ParticleSystem.MinMaxGradient(Color.white, color);
            ParticleSystem.MainModule aura = rig.Aura.main;
            aura.startColor = new ParticleSystem.MinMaxGradient(AuraGold, Color.Lerp(color, Color.white, 0.4f));
            rig.Trail.colorGradient = Fade(color, 0.9f);
        }

        void LateUpdate()
        {
            foreach (Rig rig in _active.Values)
            {
                if (!Belongs(rig.Marble, rig.UserId))
                {
                    Marble marble = FindMarble(rig.UserId);
                    if (marble == null)
                    {
                        rig.Root.gameObject.SetActive(false);
                        continue;
                    }
                    Attach(rig, marble);
                }

                Vector3 position = rig.Marble.transform.position;
                rig.Root.position = position;
                if ((position - rig.LastPosition).sqrMagnitude > TeleportDistance * TeleportDistance)
                    rig.Trail.Clear();
                rig.LastPosition = position;
            }
        }

        void ClearAll()
        {
            foreach (Rig rig in _active.Values)
            {
                rig.Sparkle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                rig.Aura.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                rig.Trail.emitting = false;
                rig.Trail.Clear();
                rig.Marble = null;
                rig.Root.gameObject.SetActive(false);
                _spare.Push(rig);
            }
            _active.Clear();
        }

        Marble FindMarble(string userId)
        {
            if (_director == null)
                return null;
            foreach (Marble marble in _director.AllMarbles)
                if (Belongs(marble, userId))
                    return marble;
            return null;
        }

        static bool Belongs(Marble marble, string userId) =>
            marble != null && marble.gameObject.activeInHierarchy && marble.Entrant != null
            && !marble.Entrant.IsHouseMarble && marble.Entrant.Viewer.UserId == userId;

        Rig CreateRig()
        {
            var root = new GameObject("Gift Effects");
            root.transform.SetParent(transform, false);

            var rig = new Rig { Root = root.transform };
            rig.Sparkle = CreateSparkle(root.transform);
            rig.Aura = CreateAura(root.transform);

            rig.Trail = root.AddComponent<TrailRenderer>();
            rig.Trail.time = TrailSeconds;
            rig.Trail.minVertexDistance = 0.05f;
            rig.Trail.widthCurve = AnimationCurve.Linear(0f, MarblePhysics.Radius * 1.8f, 1f, 0f);
            rig.Trail.numCapVertices = 4;
            rig.Trail.material = EffectMaterials.Plain;
            rig.Trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rig.Trail.receiveShadows = false;
            rig.Trail.emitting = false;
            return rig;
        }

        static ParticleSystem CreateSparkle(Transform parent)
        {
            ParticleSystem system = NewSystem(parent, "Sparkle");
            ParticleSystem.MainModule main = system.main;
            main.duration = SparkleSeconds;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.6f, 1.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.gravityModifier = 0.15f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 200;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 45f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = MarblePhysics.Radius;
            return system;
        }

        static ParticleSystem CreateAura(Transform parent)
        {
            ParticleSystem system = NewSystem(parent, "Aura");
            ParticleSystem.MainModule main = system.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.36f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local; // Stays wrapped around the marble as it moves.
            main.maxParticles = 100;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = 30f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = MarblePhysics.Radius * 1.2f;
            return system;
        }

        static ParticleSystem NewSystem(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // Settings can only change while stopped.

            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;

            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            fade.enabled = true;
            fade.color = Fade(Color.white, 1f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = EffectMaterials.SoftDot;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        static Gradient Fade(Color color, float startAlpha)
        {
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(startAlpha, 0f), new GradientAlphaKey(0f, 1f) });
            return gradient;
        }
    }
}
