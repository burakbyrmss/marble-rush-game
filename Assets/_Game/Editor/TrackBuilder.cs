using System.Collections.Generic;
using System.IO;
using MarbleRush.Bootstrap;
using MarbleRush.Features.Marbles;
using MarbleRush.Features.Tracks;
using MarbleRush.Presentation;
using Unity.Cinemachine;
using Unity.Cinemachine.TargetTracking;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Splines;

namespace MarbleRush.Editor
{
    /// <summary>
    /// Builds the MVP 3D course into the open scene (menu: Marble Rush > Build Track), requirements §5:
    /// start platform, banked switchbacks, a spiral around a tower, an obstacle section, a drop onto a lower deck,
    /// and the finish. The centerline is a Unity Splines path; the track surface and rails are generated along it.
    /// Also creates the marble prefab, materials and the Cinemachine cameras, and wires the Bootstrap.
    /// Safe to run again: it replaces the previous Track and cameras. After editing the spline by hand, run
    /// Marble Rush > Rebuild Track Surface to regenerate the surface without resetting the course.
    /// </summary>
    public static class TrackBuilder
    {
        const string MaterialsFolder = "Assets/_Game/Features/Tracks/Materials";
        const string GeneratedFolder = "Assets/_Game/Features/Tracks/Generated";
        const string SurfaceMeshPath = GeneratedFolder + "/TrackSurface.asset";
        const string MarblePrefabPath = "Assets/_Game/Features/Marbles/Marble.prefab";
        const string TrackName = "Track";
        const string CamerasName = "Cameras";

        const float SurfaceSpacing = 0.25f;
        const float FinishLineOffset = 0.01f;
        static readonly Vector3 SpiralCenter = new Vector3(16f, 0f, 30f);
        const float SpiralRadius = 6f;

        enum Marker { None, ObstaclesStart, ObstaclesEnd, DropLip, DropLanding, Finish }

        /// <summary>The course centerline, start to end. Coordinates are world units; one marble is 0.3 across.</summary>
        static List<(Vector3 point, Marker marker)> CourseKnots()
        {
            var knots = new List<(Vector3, Marker)>
            {
                // Start platform, then three banked switchback legs down the hill.
                (new Vector3(0f, 30f, 0f), Marker.None),
                (new Vector3(0f, 29.5f, 5f), Marker.None),
                (new Vector3(3f, 28.8f, 9f), Marker.None),
                (new Vector3(14f, 27.2f, 10f), Marker.None),
                (new Vector3(18f, 26.6f, 13f), Marker.None),
                (new Vector3(14f, 26f, 16f), Marker.None),
                (new Vector3(-14f, 22.4f, 17f), Marker.None),
                (new Vector3(-18f, 21.8f, 20f), Marker.None),
                (new Vector3(-14f, 21.2f, 23f), Marker.None),
                (new Vector3(0f, 19f, 23.6f), Marker.None),
            };

            // One and a half turns around the tower, descending.
            for (int step = 0; step <= 12; step++)
            {
                float angle = step * 45f * Mathf.Deg2Rad;
                knots.Add((new Vector3(
                    SpiralCenter.x + SpiralRadius * Mathf.Sin(angle),
                    16.8f - 0.6f * step,
                    SpiralCenter.z - SpiralRadius * Mathf.Cos(angle)), Marker.None));
            }

            knots.AddRange(new[]
            {
                (new Vector3(10f, 9f, 36f), Marker.ObstaclesStart),
                (new Vector3(-8f, 6.8f, 36f), Marker.ObstaclesEnd),
                (new Vector3(-12f, 6.4f, 36f), Marker.DropLip),
                (new Vector3(-13.6f, 5.2f, 36f), Marker.DropLanding),
                (new Vector3(-18f, 4.6f, 36f), Marker.None),
                (new Vector3(-23f, 4f, 39f), Marker.None),
                (new Vector3(-24f, 3.6f, 44f), Marker.Finish),
                (new Vector3(-24f, 3.5f, 48f), Marker.None),
            });
            return knots;
        }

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
            DestroyIfPresent(CamerasName);
            DestroyIfPresent("Turkish Glyph Check");

            var root = new GameObject(TrackName);
            var container = root.AddComponent<SplineContainer>();
            Track track = root.AddComponent<Track>();

            List<(Vector3 point, Marker marker)> knots = CourseKnots();
            container.Spline.Clear();
            foreach ((Vector3 point, Marker _) in knots)
                container.Spline.Add(new BezierKnot((float3)point), TangentMode.AutoSmooth);

            PathProgress path = Track.Sample(container);
            var markers = new Dictionary<Marker, float>();
            foreach ((Vector3 point, Marker marker) in knots)
                if (marker != Marker.None)
                    markers[marker] = DistanceOf(path, point);

            var dropGap = new PathGap(markers[Marker.DropLip] + 0.05f, markers[Marker.DropLanding] - 0.05f);
            BuildSurface(root.transform, path, new[] { dropGap }, materials.Track);
            BuildDropCatchTray(root.transform, path, dropGap, materials.Track);
            BuildEndWalls(root.transform, path, materials.Track);
            GameObject gate = BuildStartGate(root.transform, path, materials.Gate);
            BuildFinishLine(root.transform, path, markers[Marker.Finish], materials.Finish);
            Spinner[] spinners = BuildObstacles(root.transform, path, markers[Marker.ObstaclesStart], markers[Marker.ObstaclesEnd], materials);
            BuildScenery(root.transform, path, materials);

            var trackSettings = new SerializedObject(track);
            trackSettings.FindProperty("path").objectReferenceValue = container;
            trackSettings.FindProperty("finishDistance").floatValue = markers[Marker.Finish];
            trackSettings.FindProperty("startGate").objectReferenceValue = gate;
            SerializedProperty spinnerList = trackSettings.FindProperty("spinners");
            spinnerList.arraySize = spinners.Length;
            for (int i = 0; i < spinners.Length; i++)
                spinnerList.GetArrayElementAtIndex(i).objectReferenceValue = spinners[i];
            trackSettings.ApplyModifiedPropertiesWithoutUndo();

            CameraRig rig = BuildCameras(path, markers);
            SetUpMainCamera();

            var bootstrapSettings = new SerializedObject(bootstrap);
            bootstrapSettings.FindProperty("track").objectReferenceValue = track;
            bootstrapSettings.FindProperty("marblePrefab").objectReferenceValue = marblePrefab;
            bootstrapSettings.FindProperty("cameraRig").objectReferenceValue = rig;
            bootstrapSettings.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(bootstrap.gameObject.scene);
            EditorSceneManager.SaveScene(bootstrap.gameObject.scene);
            Debug.Log($"[Marble Rush] 3D course built: {path.Length:0} units long, Finish Line at {markers[Marker.Finish]:0}.");
        }

        /// <summary>Regenerates only the track surface from the current spline, keeping hand edits to the course.</summary>
        [MenuItem("Marble Rush/Rebuild Track Surface")]
        public static void RebuildSurface()
        {
            var track = Object.FindAnyObjectByType<Track>();
            if (track == null || track.Spline == null)
            {
                EditorUtility.DisplayDialog("No Track", "Run Marble Rush > Build Track first.", "OK");
                return;
            }

            PathProgress path = Track.Sample(track.Spline);
            Transform old = track.transform.Find("Surface");
            Material material = old != null ? old.GetComponent<MeshRenderer>().sharedMaterial : null;
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            BuildSurface(track.transform, path, new PathGap[0], material);
            EditorSceneManager.MarkSceneDirty(track.gameObject.scene);
            Debug.Log("[Marble Rush] Track surface rebuilt. Note: the drop gap is only cut by Build Track.");
        }

        static float DistanceOf(PathProgress path, Vector3 point)
        {
            int segment = path.FindNearestSegment(point);
            path.Track(point, segment, 1f, out float distance, out _);
            return distance;
        }

        static void BuildSurface(Transform root, PathProgress path, IReadOnlyList<PathGap> gaps, Material material)
        {
            TrackSurfaceMesh.Data data = TrackSurfaceMesh.Build(path, TrackSurfaceMesh.Channel, SurfaceSpacing, 0f, path.Length, gaps);

            EnsureFolder(GeneratedFolder);
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(SurfaceMeshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Track Surface" };
                AssetDatabase.CreateAsset(mesh, SurfaceMeshPath);
            }
            mesh.Clear();
            mesh.indexFormat = data.Vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(data.Vertices);
            mesh.SetTriangles(data.Triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();

            var surface = new GameObject("Surface");
            surface.transform.SetParent(root, false);
            surface.AddComponent<MeshFilter>().sharedMesh = mesh;
            surface.AddComponent<MeshRenderer>().sharedMaterial = material;
            surface.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        /// <summary>
        /// A floor under the drop at the landing deck's height, with side walls, so a marble too slow to clear the gap
        /// lands on it and rolls on instead of falling off the course forever.
        /// </summary>
        static void BuildDropCatchTray(Transform root, PathProgress path, PathGap gap, Material material)
        {
            PathFrame landing = path.FrameAt(gap.To);
            Vector3 forward = landing.Forward;
            float length = gap.To - gap.From + 1.2f;
            Vector3 center = landing.Position - forward * (length / 2f - 0.2f) - landing.Up * 0.05f;
            var rotation = Quaternion.LookRotation(forward, landing.Up);

            var tray = new GameObject("Drop Catch Tray").transform;
            tray.SetParent(root, false);
            Box("Floor", tray, center, rotation, new Vector3(2.8f, 0.1f, length), material);
            Box("Left Rail", tray, center - landing.Right * 1.5f + landing.Up * 0.3f, rotation, new Vector3(0.1f, 0.7f, length), material);
            Box("Right Rail", tray, center + landing.Right * 1.5f + landing.Up * 0.3f, rotation, new Vector3(0.1f, 0.7f, length), material);
        }

        static void BuildEndWalls(Transform root, PathProgress path, Material material)
        {
            PathFrame start = path.FrameAt(0f);
            Box("Start Wall", root, start.Position + start.Up * 0.35f - start.Forward * 0.1f, start.Rotation, new Vector3(3.4f, 0.8f, 0.2f), material);
            PathFrame end = path.FrameAt(path.Length);
            Box("End Wall", root, end.Position + end.Up * 0.35f + end.Forward * 0.1f, end.Rotation, new Vector3(3.4f, 0.8f, 0.2f), material);
        }

        static GameObject BuildStartGate(Transform root, PathProgress path, Material material)
        {
            PathFrame frame = path.FrameAt(3.0f);
            return Box("Start Gate", root, frame.Position + frame.Up * 0.3f, frame.Rotation, new Vector3(3f, 0.5f, 0.08f), material, collider: false);
        }

        static void BuildFinishLine(Transform root, PathProgress path, float distance, Material material)
        {
            PathFrame frame = path.FrameAt(distance);
            Box("Finish Line", root, frame.Position + frame.Up * FinishLineOffset, frame.Rotation, new Vector3(2.76f, 0.02f, 0.25f), material, collider: false);
        }

        /// <summary>Two spinners sweeping across the floor and two bumpers to bounce around.</summary>
        static Spinner[] BuildObstacles(Transform root, PathProgress path, float from, float to, Materials materials)
        {
            var group = new GameObject("Obstacles").transform;
            group.SetParent(root, false);

            Spinner Spin(string name, float at, float degreesPerSecond)
            {
                PathFrame frame = path.FrameAt(Mathf.Lerp(from, to, at));
                GameObject bar = Box(name, group, frame.Position + frame.Up * 0.2f, frame.Rotation, new Vector3(2.5f, 0.18f, 0.18f), materials.Spinner);
                bar.AddComponent<Rigidbody>().isKinematic = true;
                Spinner spinner = bar.AddComponent<Spinner>();
                var settings = new SerializedObject(spinner);
                settings.FindProperty("degreesPerSecond").floatValue = degreesPerSecond;
                settings.ApplyModifiedPropertiesWithoutUndo();
                return spinner;
            }

            void Bumper(string name, float at, float across)
            {
                PathFrame frame = path.FrameAt(Mathf.Lerp(from, to, at));
                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                post.name = name;
                post.transform.SetParent(group, false);
                post.transform.SetPositionAndRotation(frame.Position + frame.Right * across + frame.Up * 0.35f, frame.Rotation);
                post.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
                post.GetComponent<Renderer>().sharedMaterial = materials.Peg;
            }

            Spinner first = Spin("Spinner 1", 0.25f, 120f);
            Bumper("Bumper 1", 0.45f, -0.7f);
            Spinner second = Spin("Spinner 2", 0.65f, -120f);
            Bumper("Bumper 2", 0.85f, 0.7f);
            return new[] { first, second };
        }

        static void BuildScenery(Transform root, PathProgress path, Materials materials)
        {
            var scenery = new GameObject("Scenery").transform;
            scenery.SetParent(root, false);

            GameObject tower = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            tower.name = "Tower";
            tower.transform.SetParent(scenery, false);
            tower.transform.position = new Vector3(SpiralCenter.x, 12f, SpiralCenter.z);
            tower.transform.localScale = new Vector3(7.5f, 7f, 7.5f);
            tower.GetComponent<Renderer>().sharedMaterial = materials.Scenery;
            Object.DestroyImmediate(tower.GetComponent<Collider>());

            float lowest = float.PositiveInfinity;
            for (float d = 0f; d <= path.Length; d += 1f)
                lowest = Mathf.Min(lowest, path.PositionAt(d).y);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.SetParent(scenery, false);
            ground.transform.position = new Vector3(0f, lowest - 2f, 24f);
            ground.transform.localScale = new Vector3(12f, 1f, 12f);
            ground.GetComponent<Renderer>().sharedMaterial = materials.Ground;
        }

        static CameraRig BuildCameras(PathProgress path, Dictionary<Marker, float> markers)
        {
            var root = new GameObject(CamerasName);
            CameraRig rig = root.AddComponent<CameraRig>();

            var anchor = new GameObject("Leader Anchor").transform;
            anchor.SetParent(root.transform, false);
            var groupObject = new GameObject("Leaders");
            groupObject.transform.SetParent(root.transform, false);
            var group = groupObject.AddComponent<CinemachineTargetGroup>();

            // Start area, seen from just ahead of the gate looking back at the waiting marbles.
            PathFrame startView = path.FrameAt(7f);
            Vector3 startFocus = path.FrameAt(1.5f).Position;
            CinemachineCamera start = FixedCamera("Start Camera", root.transform, startView.Position + startView.Up * 2.5f, startFocus, 55f);

            // Follow Camera: behind and above the anchor, aiming at the Leaders.
            CinemachineCamera follow = NewCamera("Follow Camera", root.transform, 55f);
            follow.Target.TrackingTarget = anchor;
            follow.Target.CustomLookAtTarget = true;
            follow.Target.LookAtTarget = group.transform;
            var followBody = follow.gameObject.AddComponent<CinemachineFollow>();
            followBody.FollowOffset = new Vector3(0f, 3.5f, -6f);
            TrackerSettings tracker = followBody.TrackerSettings;
            tracker.BindingMode = BindingMode.LockToTargetWithWorldUp;
            tracker.PositionDamping = new Vector3(1f, 1f, 1f);
            followBody.TrackerSettings = tracker;
            follow.gameObject.AddComponent<CinemachineRotationComposer>().Damping = new Vector2(0.4f, 0.4f);

            // Cinematic Shots: wide angles that watch the Leaders from fixed points of interest.
            CinemachineCamera spiralShot = WatchingCamera("Cinematic: Spiral", root.transform,
                SpiralCenter + new Vector3(0f, 22f, -16f), group.transform, 75f);
            PathFrame drop = path.FrameAt(markers[Marker.DropLip]);
            CinemachineCamera dropShot = WatchingCamera("Cinematic: Drop", root.transform,
                drop.Position + drop.Right * 6f + Vector3.up * 1.5f, group.transform, 70f);

            // Finish area, seen from beyond the end wall.
            PathFrame end = path.FrameAt(path.Length);
            Vector3 finishFocus = path.FrameAt(markers[Marker.Finish]).Position;
            CinemachineCamera finish = FixedCamera("Finish Camera", root.transform, end.Position + end.Forward * 2.5f + Vector3.up * 3.5f, finishFocus, 60f);

            var settings = new SerializedObject(rig);
            settings.FindProperty("startCamera").objectReferenceValue = start;
            settings.FindProperty("followCamera").objectReferenceValue = follow;
            settings.FindProperty("finishCamera").objectReferenceValue = finish;
            SerializedProperty shots = settings.FindProperty("cinematicShots");
            shots.arraySize = 2;
            shots.GetArrayElementAtIndex(0).objectReferenceValue = spiralShot;
            shots.GetArrayElementAtIndex(1).objectReferenceValue = dropShot;
            settings.FindProperty("leaderGroup").objectReferenceValue = group;
            settings.FindProperty("leaderAnchor").objectReferenceValue = anchor;
            settings.ApplyModifiedPropertiesWithoutUndo();
            return rig;
        }

        static CinemachineCamera NewCamera(string name, Transform parent, float fieldOfView)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var camera = go.AddComponent<CinemachineCamera>();
            LensSettings lens = camera.Lens;
            lens.FieldOfView = fieldOfView;
            lens.NearClipPlane = 0.1f;
            lens.FarClipPlane = 400f;
            camera.Lens = lens;
            return camera;
        }

        static CinemachineCamera FixedCamera(string name, Transform parent, Vector3 position, Vector3 focus, float fieldOfView)
        {
            CinemachineCamera camera = NewCamera(name, parent, fieldOfView);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(focus - position, Vector3.up));
            return camera;
        }

        static CinemachineCamera WatchingCamera(string name, Transform parent, Vector3 position, Transform target, float fieldOfView)
        {
            CinemachineCamera camera = NewCamera(name, parent, fieldOfView);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target.position - position + Vector3.forward, Vector3.up));
            camera.Target.CustomLookAtTarget = true;
            camera.Target.LookAtTarget = target;
            camera.gameObject.AddComponent<CinemachineRotationComposer>().Damping = new Vector2(1.2f, 1.2f);
            return camera;
        }

        static void SetUpMainCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
                return;
            camera.orthographic = false;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 400f;
            if (camera.GetComponent<CinemachineBrain>() == null)
                camera.gameObject.AddComponent<CinemachineBrain>();
            camera.GetComponent<CinemachineBrain>().DefaultBlend =
                new CinemachineBlendDefinition(CinemachineBlendDefinition.Styles.EaseInOut, 1f);
            EditorUtility.SetDirty(camera.gameObject);
        }

        static GameObject Box(string name, Transform parent, Vector3 position, Quaternion rotation, Vector3 size, Material material, bool collider = true)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.SetPositionAndRotation(position, rotation);
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            if (!collider)
                Object.DestroyImmediate(box.GetComponent<Collider>());
            return box;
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
            public Material Track, Peg, Spinner, Gate, Finish, Marble, Scenery, Ground;
        }

        static Materials CreateMaterials() => new Materials
        {
            Track = LitMaterial("Track", new Color(0.22f, 0.28f, 0.48f), doubleSided: true),
            Peg = LitMaterial("Peg", new Color(0.85f, 0.87f, 0.95f)),
            Spinner = LitMaterial("Spinner", new Color(1f, 0.55f, 0.1f)),
            Gate = LitMaterial("Start Gate", new Color(0.9f, 0.2f, 0.3f)),
            Finish = LitMaterial("Finish Line", Color.white),
            Marble = LitMaterial("Marble", new Color(0.95f, 0.95f, 0.95f)),
            Scenery = LitMaterial("Scenery", new Color(0.55f, 0.5f, 0.62f)),
            Ground = LitMaterial("Ground", new Color(0.25f, 0.42f, 0.3f)),
        };

        static Material LitMaterial(string name, Color color, bool doubleSided = false)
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
            material.SetFloat("_Cull", doubleSided ? 0f : 2f); // 0 = both sides: the channel is a single-sided mesh.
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
