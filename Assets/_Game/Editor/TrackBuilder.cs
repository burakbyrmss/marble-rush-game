using System.IO;
using MarbleRush.Bootstrap;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Tracks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarbleRush.Editor
{
    /// <summary>
    /// Builds the MVP Track into the open scene (menu: Marble Rush > Build Track): a 9 × 16 vertical board of
    /// pegs, zig-zag ramps, two spinners and a finish funnel (requirements §5). Also creates the marble prefab
    /// and materials, makes the camera orthographic, and wires the Bootstrap. Safe to run again: it replaces
    /// the previous Track.
    /// </summary>
    public static class TrackBuilder
    {
        const string MaterialsFolder = "Assets/_Game/Features/Tracks/Materials";
        const string MarblePrefabPath = "Assets/_Game/Features/Marbles/Marble.prefab";
        const string TrackName = "Track";

        const float HalfWidth = 4.5f;
        const float Depth = 1f;
        const float PegDiameter = 0.18f;
        const float PlankLength = 7.8f;
        const float PlankThickness = 0.15f;
        const float PlankTilt = 10f;

        [MenuItem("Marble Rush/Build Track")]
        public static void Build()
        {
            var bootstrap = Object.FindAnyObjectByType<GameBootstrap>();
            if (bootstrap == null)
            {
                EditorUtility.DisplayDialog("No Bootstrap in scene", "Open Assets/_Game/Scenes/Main.unity first.", "OK");
                return;
            }

            Materials materials = CreateMaterials();
            Marble marblePrefab = CreateMarblePrefab(materials.Marble);

            DestroyIfPresent(TrackName);
            DestroyIfPresent("Turkish Glyph Check"); // M0 check, no longer needed.

            var root = new GameObject(TrackName);
            Track track = root.AddComponent<Track>();

            BuildWalls(root.transform, materials.Track);
            BuildPegRows(root.transform, materials.Peg, new[] { 5.9f, 5.4f, 4.9f, 4.4f, 3.9f }, "Pegs (top)");
            BuildRamps(root.transform, materials.Track);
            BuildPegRows(root.transform, materials.Peg, new[] { -2.6f }, "Pegs (middle)");
            Spinner[] spinners = BuildSpinners(root.transform, materials.Spinner);
            BuildFunnelAndBin(root.transform, materials.Track);
            GameObject gate = Block("Start Gate", root.transform, new Vector2(0f, 6.45f), new Vector2(HalfWidth * 2f, 0.08f), 0f, materials.Gate, collider: false);
            Block("Finish Line", root.transform, new Vector2(0f, -6.6f), new Vector2(1.4f, 0.05f), 0f, materials.Finish, collider: false);

            var trackSettings = new SerializedObject(track);
            trackSettings.FindProperty("startGate").objectReferenceValue = gate;
            SerializedProperty spinnerList = trackSettings.FindProperty("spinners");
            spinnerList.arraySize = spinners.Length;
            for (int i = 0; i < spinners.Length; i++)
                spinnerList.GetArrayElementAtIndex(i).objectReferenceValue = spinners[i];
            trackSettings.ApplyModifiedPropertiesWithoutUndo();

            SetUpCamera();

            var bootstrapSettings = new SerializedObject(bootstrap);
            bootstrapSettings.FindProperty("track").objectReferenceValue = track;
            bootstrapSettings.FindProperty("marblePrefab").objectReferenceValue = marblePrefab;
            bootstrapSettings.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(bootstrap.gameObject.scene);
            EditorSceneManager.SaveScene(bootstrap.gameObject.scene);
            Debug.Log("[Marble Rush] Track built and wired to the Bootstrap.");
        }

        static void BuildWalls(Transform root, Material material)
        {
            var walls = new GameObject("Walls").transform;
            walls.SetParent(root, false);
            Block("Left Wall", walls, new Vector2(-HalfWidth - 0.15f, 0f), new Vector2(0.3f, 17f), 0f, material);
            Block("Right Wall", walls, new Vector2(HalfWidth + 0.15f, 0f), new Vector2(0.3f, 17f), 0f, material);
        }

        /// <summary>Staggered rows: even rows have a peg every 0.8 from -4.0 to 4.0, odd rows sit in between.</summary>
        static void BuildPegRows(Transform root, Material material, float[] rows, string name)
        {
            var group = new GameObject(name).transform;
            group.SetParent(root, false);
            for (int row = 0; row < rows.Length; row++)
            {
                float start = row % 2 == 0 ? -4.0f : -3.6f;
                for (float x = start; x <= 4.01f; x += 0.8f)
                {
                    GameObject peg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    peg.name = "Peg";
                    peg.transform.SetParent(group, false);
                    peg.transform.localPosition = new Vector3(x, rows[row], 0f);
                    peg.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // Axis toward the camera.
                    peg.transform.localScale = new Vector3(PegDiameter, Depth / 2f, PegDiameter);
                    peg.GetComponent<Renderer>().sharedMaterial = material;
                }
            }
        }

        /// <summary>Three planks, each running from one wall and leaving a gap at the other, sloping toward the gap.</summary>
        static void BuildRamps(Transform root, Material material)
        {
            var ramps = new GameObject("Ramps").transform;
            ramps.SetParent(root, false);
            Block("Ramp 1", ramps, new Vector2(-0.6f, 2.7f), new Vector2(PlankLength, PlankThickness), -PlankTilt, material);
            Block("Ramp 2", ramps, new Vector2(0.6f, 0.7f), new Vector2(PlankLength, PlankThickness), PlankTilt, material);
            Block("Ramp 3", ramps, new Vector2(-0.6f, -1.3f), new Vector2(PlankLength, PlankThickness), -PlankTilt, material);
        }

        static Spinner[] BuildSpinners(Transform root, Material material)
        {
            var group = new GameObject("Spinners").transform;
            group.SetParent(root, false);
            return new[]
            {
                Spinner("Spinner Left", group, new Vector2(-2f, -4.1f), 90f, material),
                Spinner("Spinner Right", group, new Vector2(2f, -4.1f), -90f, material),
            };
        }

        static Spinner Spinner(string name, Transform parent, Vector2 position, float degreesPerSecond, Material material)
        {
            GameObject bar = Block(name, parent, position, new Vector2(2f, 0.15f), 0f, material);
            var body = bar.AddComponent<Rigidbody>();
            body.isKinematic = true;
            Spinner spinner = bar.AddComponent<Spinner>();
            var settings = new SerializedObject(spinner);
            settings.FindProperty("degreesPerSecond").floatValue = degreesPerSecond;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return spinner;
        }

        /// <summary>Two walls narrowing to a 1-unit opening above the Finish Line, then a floor that catches finishers.</summary>
        static void BuildFunnelAndBin(Transform root, Material material)
        {
            var group = new GameObject("Funnel and Bin").transform;
            group.SetParent(root, false);

            Vector2 outer = new Vector2(HalfWidth, -5.3f);
            Vector2 inner = new Vector2(0.5f, -6.4f);
            float length = Vector2.Distance(outer, inner);
            float angle = Mathf.Atan2(outer.y - inner.y, outer.x - inner.x) * Mathf.Rad2Deg;

            Block("Funnel Left", group, new Vector2(-(outer.x + inner.x) / 2f, (outer.y + inner.y) / 2f), new Vector2(length, PlankThickness), -angle, material);
            Block("Funnel Right", group, new Vector2((outer.x + inner.x) / 2f, (outer.y + inner.y) / 2f), new Vector2(length, PlankThickness), angle, material);
            Block("Bin Floor", group, new Vector2(0f, -7.9f), new Vector2(HalfWidth * 2f + 0.6f, 0.2f), 0f, material);
        }

        static GameObject Block(string name, Transform parent, Vector2 position, Vector2 size, float rotationZ, Material material, bool collider = true)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            block.transform.localScale = new Vector3(size.x, size.y, Depth);
            block.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
                Object.DestroyImmediate(block.GetComponent<Collider>());
            return block;
        }

        static void SetUpCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
                return;
            camera.orthographic = true;
            camera.orthographicSize = 8f; // 16 world units tall = the full board.
            camera.transform.SetPositionAndRotation(new Vector3(0f, 0f, -10f), Quaternion.identity);
            EditorUtility.SetDirty(camera);
        }

        static Marble CreateMarblePrefab(Material material)
        {
            GameObject marble = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            marble.name = "Marble";
            marble.GetComponent<Renderer>().sharedMaterial = material;
            marble.AddComponent<Rigidbody>();
            marble.AddComponent<Marble>();
            marble.transform.localScale = Vector3.one * (MarblePhysics.Radius * 2f);

            EnsureFolder(Path.GetDirectoryName(MarblePrefabPath).Replace('\\', '/'));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(marble, MarblePrefabPath);
            Object.DestroyImmediate(marble);
            return prefab.GetComponent<Marble>();
        }

        struct Materials
        {
            public Material Track, Peg, Spinner, Gate, Finish, Marble;
        }

        static Materials CreateMaterials() => new Materials
        {
            Track = LitMaterial("Track", new Color(0.18f, 0.22f, 0.38f)),
            Peg = LitMaterial("Peg", new Color(0.85f, 0.87f, 0.95f)),
            Spinner = LitMaterial("Spinner", new Color(1f, 0.55f, 0.1f)),
            Gate = LitMaterial("Start Gate", new Color(0.9f, 0.2f, 0.3f)),
            Finish = LitMaterial("Finish Line", Color.white),
            Marble = LitMaterial("Marble", new Color(0.95f, 0.95f, 0.95f)),
        };

        static Material LitMaterial(string name, Color color)
        {
            EnsureFolder(MaterialsFolder);
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_BaseColor", color);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Creates an Assets/... folder (and its parents) through the AssetDatabase.</summary>
        static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder))
                return;
            string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(folder));
        }

        static void DestroyIfPresent(string name)
        {
            GameObject existing = GameObject.Find(name);
            if (existing != null)
                Object.DestroyImmediate(existing);
        }
    }
}
