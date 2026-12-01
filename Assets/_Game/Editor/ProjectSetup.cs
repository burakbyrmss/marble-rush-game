using System.IO;
using MarbleRush.Bootstrap;
using MarbleRush.Presentation;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MarbleRush.Editor
{
    /// <summary>
    /// One-click, repeatable project setup (menu: Marble Rush). Keeping it in code means the
    /// settings are reviewable in git instead of being hidden clicks in the Inspector.
    /// </summary>
    public static class ProjectSetup
    {
        const string MainScenePath = "Assets/_Game/Scenes/Main.unity";
        const string TurkishGlyphCheck = "Katıl ğüşİöç\nĞÜŞIÖÇ";

        [MenuItem("Marble Rush/Apply Player Settings")]
        public static void ApplyPlayerSettings()
        {
            PlayerSettings.productName = "Marble Rush";

            // Requirements §12: windowed, resizable, 9:16 default that fits a 1080p monitor.
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 608;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = false; // Alt+Enter must not break the stream capture.

            // Keep racing while OBS / TikTok LIVE Studio has focus; one game instance at a time.
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.forceSingleInstance = true;

            AssetDatabase.SaveAssets();
            Debug.Log("[Marble Rush] Player settings applied.");
        }

        [MenuItem("Marble Rush/Create Main Scene")]
        public static void CreateMainScene()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                EditorUtility.DisplayDialog("TextMeshPro resources missing",
                    "Import them first: Window > TextMeshPro > Import TMP Essential Resources.\n\nThen run Marble Rush > Create Main Scene again.",
                    "OK");
                return;
            }

            if (File.Exists(MainScenePath) &&
                !EditorUtility.DisplayDialog("Main scene exists", $"Overwrite {MainScenePath}?", "Overwrite", "Cancel"))
                return;

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            new GameObject("Bootstrap").AddComponent<GameBootstrap>();

            Camera mainCamera = CreateMainCamera();
            CreateBackgroundCamera();
            CreateLight();
            CreateGlyphCheckCanvas(mainCamera);

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScenePath, true) };
            Debug.Log($"[Marble Rush] Created {MainScenePath} and set it as the only build scene.");
        }

        static Camera CreateMainCamera()
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            go.transform.position = new Vector3(0f, 0f, -10f);
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.09f, 0.14f);
            camera.depth = 0f;
            go.AddComponent<PortraitCameraFit>();
            return camera;
        }

        /// <summary>Paints the pillarbox/letterbox bars black outside the 9:16 frame.</summary>
        static void CreateBackgroundCamera()
        {
            var go = new GameObject("Background Camera");
            var camera = go.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 0;
            camera.depth = -100f;
        }

        static void CreateLight()
        {
            var go = new GameObject("Directional Light");
            go.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            go.AddComponent<Light>().type = LightType.Directional;
        }

        static void CreateGlyphCheckCanvas(Camera mainCamera)
        {
            var canvasGo = new GameObject("UI");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera; // UI follows the camera's 9:16 viewport.
            canvas.worldCamera = mainCamera;
            canvas.planeDistance = 1f;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;

            var textGo = new GameObject("Turkish Glyph Check", typeof(RectTransform));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;

            var text = textGo.AddComponent<TextMeshProUGUI>();
            text.text = TurkishGlyphCheck;
            text.fontSize = 120f;
            text.alignment = TextAlignmentOptions.Center;
            text.color = Color.white;
        }
    }
}
