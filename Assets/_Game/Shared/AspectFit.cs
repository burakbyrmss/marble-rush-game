using UnityEngine;

namespace MarbleRush.Shared
{
    /// <summary>
    /// Viewport math for showing a fixed-aspect frame (the 9:16 stream layout) inside a window of any size.
    /// </summary>
    public static class AspectFit
    {
        /// <summary>The stream layout: 1080×1920 portrait.</summary>
        public const float PortraitAspect = 9f / 16f;

        /// <summary>
        /// Returns the largest normalized viewport rect with <paramref name="targetAspect"/> (width / height)
        /// that fits inside a screen of the given size, centered: pillarboxed when the screen is too wide,
        /// letterboxed when it is too tall. A degenerate screen size yields the full rect.
        /// </summary>
        public static Rect Fit(float screenWidth, float screenHeight, float targetAspect)
        {
            if (screenWidth <= 0f || screenHeight <= 0f || targetAspect <= 0f)
                return new Rect(0f, 0f, 1f, 1f);

            float screenAspect = screenWidth / screenHeight;

            if (screenAspect > targetAspect)
            {
                float width = targetAspect / screenAspect;
                return new Rect((1f - width) / 2f, 0f, width, 1f);
            }

            float height = screenAspect / targetAspect;
            return new Rect(0f, (1f - height) / 2f, 1f, height);
        }
    }
}
