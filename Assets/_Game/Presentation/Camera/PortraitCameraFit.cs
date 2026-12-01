using MarbleRush.Shared;
using UnityEngine;

namespace MarbleRush.Presentation
{
    /// <summary>
    /// Keeps the attached camera's viewport at 9:16 whatever the window size, so the stream layout
    /// never stretches. The uncovered area is painted by a separate background camera.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public sealed class PortraitCameraFit : MonoBehaviour
    {
        Camera _camera;
        int _lastWidth;
        int _lastHeight;

        void OnEnable()
        {
            _camera = GetComponent<Camera>();
            _lastWidth = _lastHeight = 0;
            Apply();
        }

        void Update() => Apply();

        void Apply()
        {
            if (Screen.width == _lastWidth && Screen.height == _lastHeight)
                return;

            _lastWidth = Screen.width;
            _lastHeight = Screen.height;
            _camera.rect = AspectFit.Fit(_lastWidth, _lastHeight, AspectFit.PortraitAspect);
        }
    }
}
