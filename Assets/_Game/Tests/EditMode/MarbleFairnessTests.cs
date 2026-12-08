using System.Linq;
using MarbleRush.Features.Marbles;
using NUnit.Framework;
using UnityEngine;

namespace MarbleRush.Tests.EditMode
{
    /// <summary>MVP acceptance criterion "Fairness": every marble has identical physics properties.</summary>
    public class MarbleFairnessTests
    {
        GameObject _prefab;
        GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _prefab = new GameObject("Test Marble Prefab", typeof(Rigidbody), typeof(SphereCollider));
            _prefab.AddComponent<Marble>();
            _root = new GameObject("Test Marbles");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_root);
            Object.DestroyImmediate(_prefab);
        }

        MarblePool CreatePool(int size) =>
            new MarblePool(_prefab.GetComponent<Marble>(), _root.transform, size, new StuckRules(3f, 0.15f, 3));

        [Test]
        public void EveryPooledMarbleHasIdenticalPhysics()
        {
            // A tampered prefab must not leak into the game: the spec is applied in code.
            Rigidbody prefabBody = _prefab.GetComponent<Rigidbody>();
            prefabBody.mass = 5f;
            prefabBody.linearDamping = 2f;

            MarblePool pool = CreatePool(30);

            foreach (Marble marble in pool.All)
            {
                Assert.That(marble.Body.mass, Is.EqualTo(MarblePhysics.Mass));
                Assert.That(marble.Body.linearDamping, Is.EqualTo(MarblePhysics.LinearDamping));
                Assert.That(marble.Body.angularDamping, Is.EqualTo(MarblePhysics.AngularDamping));
                Assert.That(marble.Body.collisionDetectionMode, Is.EqualTo(CollisionDetectionMode.ContinuousDynamic));
                Assert.That(marble.Body.constraints, Is.EqualTo(RigidbodyConstraints.None), "True 3D: no axis locked (§5).");
                Assert.That(marble.transform.localScale, Is.EqualTo(Vector3.one * MarblePhysics.Radius * 2f));
                Assert.That(marble.Collider.radius, Is.EqualTo(0.5f));
            }

            Assert.That(pool.All.Select(m => m.Collider.sharedMaterial).Distinct().Count(), Is.EqualTo(1),
                "All marbles share one physics material.");
        }

        [Test]
        public void PoolReusesTheSameMarblesEveryRace()
        {
            MarblePool pool = CreatePool(3);
            Marble[] firstRace = { pool.Take(), pool.Take() };

            pool.ReturnAll();
            Marble[] secondRace = { pool.Take(), pool.Take(), pool.Take() };

            Assert.That(secondRace, Is.SupersetOf(firstRace));
            Assert.That(_root.transform.childCount, Is.EqualTo(3), "No marbles created after startup.");
        }

        [Test]
        public void ReturnAll_HidesEveryMarble()
        {
            MarblePool pool = CreatePool(2);
            pool.Take().gameObject.SetActive(true);

            pool.ReturnAll();

            Assert.That(pool.All.All(m => !m.gameObject.activeSelf), Is.True);
            Assert.That(pool.InUse, Is.Empty);
        }
    }
}
