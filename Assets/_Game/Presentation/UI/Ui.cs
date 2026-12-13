using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Small helpers that build the stream overlay in code. All sizes are in canvas units of the 1080 × 1920 layout.
    /// </summary>
    public static class Ui
    {
        public static readonly Vector2 ReferenceResolution = new Vector2(1080f, 1920f);

        /// <summary>A canvas drawn by the main camera, so it stays inside the 9:16 frame.</summary>
        public static Canvas CreateCanvas(string name, Camera camera)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 1f;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = ReferenceResolution;
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        /// <summary>A rect stretched between normalized anchors of its parent, optionally with a background.</summary>
        public static RectTransform Panel(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Color? background = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            if (background.HasValue)
            {
                var image = go.AddComponent<Image>();
                image.color = background.Value;
                image.raycastTarget = false;
            }
            return rect;
        }

        /// <summary>Wraps viewer-supplied text so it can never inject TextMeshPro rich-text tags.</summary>
        public static string NoParse(string text) => "<noparse>" + (text ?? string.Empty).Replace("</noparse>", "") + "</noparse>";

        public static TextMeshProUGUI Text(Transform parent, string name, float fontSize, TextAlignmentOptions alignment,
            Vector2 anchorMin, Vector2 anchorMax, bool outline = true)
        {
            RectTransform rect = Panel(parent, name, anchorMin, anchorMax);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            if (outline)
            {
                text.outlineWidth = 0.22f;
                text.outlineColor = new Color32(0, 0, 0, 230);
            }
            return text;
        }
    }
}
