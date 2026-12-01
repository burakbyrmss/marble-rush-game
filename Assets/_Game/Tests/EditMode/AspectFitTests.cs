using MarbleRush.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MarbleRush.Tests.EditMode
{
    public class AspectFitTests
    {
        const float Tolerance = 1e-5f;

        static void AssertRect(Rect expected, Rect actual)
        {
            Assert.That(actual.x, Is.EqualTo(expected.x).Within(Tolerance), "x");
            Assert.That(actual.y, Is.EqualTo(expected.y).Within(Tolerance), "y");
            Assert.That(actual.width, Is.EqualTo(expected.width).Within(Tolerance), "width");
            Assert.That(actual.height, Is.EqualTo(expected.height).Within(Tolerance), "height");
        }

        [Test]
        public void ExactPortraitWindow_FillsWholeScreen()
        {
            AssertRect(new Rect(0f, 0f, 1f, 1f), AspectFit.Fit(1080, 1920, AspectFit.PortraitAspect));
        }

        [Test]
        public void LandscapeWindow_IsPillarboxedAndCentered()
        {
            // 1920×1080: a 9:16 frame is 607.5 px wide, i.e. 0.3164 of the width.
            Rect rect = AspectFit.Fit(1920, 1080, AspectFit.PortraitAspect);
            float expectedWidth = 607.5f / 1920f;
            AssertRect(new Rect((1f - expectedWidth) / 2f, 0f, expectedWidth, 1f), rect);
        }

        [Test]
        public void TooTallWindow_IsLetterboxedAndCentered()
        {
            // 1080×2400: a 9:16 frame is 1920 px tall, i.e. 0.8 of the height.
            AssertRect(new Rect(0f, 0.1f, 1f, 0.8f), AspectFit.Fit(1080, 2400, AspectFit.PortraitAspect));
        }

        [TestCase(0, 1080)]
        [TestCase(1080, 0)]
        [TestCase(-5, 100)]
        public void DegenerateScreen_ReturnsFullRect(int width, int height)
        {
            AssertRect(new Rect(0f, 0f, 1f, 1f), AspectFit.Fit(width, height, AspectFit.PortraitAspect));
        }
    }
}
