using System.Collections;
using MarbleRush.Bootstrap;
using MarbleRush.Shared;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MarbleRush.Tests.PlayMode
{
    public class MainSceneSmokeTests
    {
        [UnitySetUp]
        public IEnumerator LoadMainScene()
        {
            SceneManager.LoadScene("Main");
            yield return null;
            yield return null;
        }

        [Test]
        public void CompositionRootIsPresent()
        {
            Assert.That(Object.FindAnyObjectByType<GameBootstrap>(), Is.Not.Null);
        }

        [Test]
        public void GameKeepsRunningInBackground()
        {
            Assert.That(Application.runInBackground, Is.True);
        }

        [Test]
        public void MainCameraShowsA9By16Frame()
        {
            UnityEngine.Camera camera = UnityEngine.Camera.main;
            Assert.That(camera, Is.Not.Null);

            float aspect = camera.pixelRect.width / camera.pixelRect.height;
            // Allow 1 px of rounding on the narrower side.
            float tolerance = 1f / Mathf.Min(camera.pixelRect.width, camera.pixelRect.height);
            Assert.That(aspect, Is.EqualTo(AspectFit.PortraitAspect).Within(tolerance));
        }
    }
}
