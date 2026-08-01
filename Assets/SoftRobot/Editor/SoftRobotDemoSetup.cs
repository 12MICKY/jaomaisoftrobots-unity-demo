#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SoftRobotUnity.Editor
{
    /// <summary>Creates a ready-to-run demonstration scene on first import.</summary>
    public static class SoftRobotDemoSetup
    {
        private const string ScenesFolder = "Assets/Scenes";
        private const string DemoScenePath = ScenesFolder + "/SoftRobotDemo.unity";
        private const string SettingsFolder = "Assets/Settings";

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            QueueSetup();
        }

        [MenuItem("Soft Robot/Create or Open Demo Scene")]
        public static void CreateOrOpenDemoScene()
        {
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                QueueSetup();
                return;
            }

            EnsureDemoScene();
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                QueueSetup();
        }

        private static void QueueSetup()
        {
            EditorApplication.delayCall -= EnsureDemoScene;
            EditorApplication.delayCall += EnsureDemoScene;
        }

        private static void EnsureDemoScene()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                QueueSetup();
                return;
            }

            // Never mutate the scene while the game is running, and never force-exit Play mode
            // here: this method also runs from the automatic InitializeOnLoadMethod/delayCall
            // path on every domain reload, including the one Unity performs when entering Play
            // mode itself — flipping isPlaying back off from that path would silently cancel the
            // user's own Play button press. OnPlayModeStateChanged re-queues this once we're
            // actually back in edit mode.
            if (EditorApplication.isPlaying)
                return;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(DemoScenePath) != null)
            {
                if (SceneManager.GetActiveScene().path == string.Empty)
                    EditorSceneManager.OpenScene(DemoScenePath, OpenSceneMode.Single);

                if (SceneManager.GetActiveScene().path == DemoScenePath)
                    FinalizeExistingDemoScene(SceneManager.GetActiveScene());
                return;
            }

            EnsureFolder(ScenesFolder);
            EnsureFolder(SettingsFolder);

            Scene previousScene = SceneManager.GetActiveScene();
            Scene demoScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(demoScene);

            Material bodyMaterial = GetOrCreateMaterial(
                SettingsFolder + "/SoftRobotBody.mat", new Color(0.08f, 0.45f, 0.95f));
            Material spacerMaterial = GetOrCreateMaterial(
                SettingsFolder + "/SoftRobotSpacer.mat", new Color(0.08f, 0.10f, 0.14f));
            Material sensorMaterial = GetOrCreateMaterial(
                SettingsFolder + "/SoftRobotSensor.mat", new Color(1.0f, 0.25f, 0.08f));
            Material groundMaterial = GetOrCreateMaterial(
                SettingsFolder + "/DemoGround.mat", new Color(0.20f, 0.23f, 0.28f));

            GameObject robotObject = new GameObject("Soft Robot");
            robotObject.transform.SetPositionAndRotation(
                new Vector3(0f, 0.006f, 0f), Quaternion.Euler(-90f, 0f, 0f));

            SoftRobotConstantCurvature robot = robotObject.AddComponent<SoftRobotConstantCurvature>();
            robot.section1Material = bodyMaterial;
            robot.section2Material = bodyMaterial;
            robot.section3Material = bodyMaterial;
            robot.spacerMaterial = spacerMaterial;
            robot.sensorMaterial = sensorMaterial;
            robot.RebuildRobot();

            SoftRobotPointToPointMover mover =
                robotObject.AddComponent<SoftRobotPointToPointMover>();
            ConfigureMover(mover);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(0.06f, 1f, 0.06f);
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            GameObject lightObject = new GameObject("Directional Light");
            Light directionalLight = lightObject.AddComponent<Light>();
            directionalLight.type = LightType.Directional;
            directionalLight.intensity = 1.2f;
            directionalLight.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 100f;
            cameraObject.AddComponent<AudioListener>();
            cameraObject.transform.position = new Vector3(0.28f, 0.18f, -0.38f);
            cameraObject.transform.LookAt(new Vector3(0f, 0.08f, 0.025f));

            EditorSceneManager.SaveScene(demoScene, DemoScenePath);
            AddSceneToBuildSettings();

            if (previousScene.IsValid() && previousScene.path == string.Empty)
                EditorSceneManager.CloseScene(previousScene, true);

            SceneManager.SetActiveScene(demoScene);
            Selection.activeGameObject = robotObject;
            SceneView.lastActiveSceneView?.FrameSelected();
            EditorGUIUtility.PingObject(robotObject);

            Debug.Log("Soft Robot demo scene is ready. Press Play to run it.");
        }

        private static void FinalizeExistingDemoScene(Scene demoScene)
        {
            EnsureFolder(SettingsFolder);

            Material bodyMaterial = GetOrCreateMaterial(
                SettingsFolder + "/SoftRobotBody.mat", new Color(0.08f, 0.45f, 0.95f));
            Material spacerMaterial = GetOrCreateMaterial(
                SettingsFolder + "/SoftRobotSpacer.mat", new Color(0.08f, 0.10f, 0.14f));
            Material sensorMaterial = GetOrCreateMaterial(
                SettingsFolder + "/SoftRobotSensor.mat", new Color(1.0f, 0.25f, 0.08f));
            Material groundMaterial = GetOrCreateMaterial(
                SettingsFolder + "/DemoGround.mat", new Color(0.20f, 0.23f, 0.28f));

            GameObject robotObject = demoScene.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "Soft Robot");
            SoftRobotConstantCurvature robot =
                robotObject != null ? robotObject.GetComponent<SoftRobotConstantCurvature>() : null;

            if (robot != null)
            {
                robot.section1Material = bodyMaterial;
                robot.section2Material = bodyMaterial;
                robot.section3Material = bodyMaterial;
                robot.spacerMaterial = spacerMaterial;
                robot.sensorMaterial = sensorMaterial;
                robot.RebuildRobot();

                SoftRobotPointToPointMover mover =
                    robotObject.GetComponent<SoftRobotPointToPointMover>();
                if (mover == null)
                    mover = robotObject.AddComponent<SoftRobotPointToPointMover>();
                ConfigureMover(mover);
            }

            GameObject ground = demoScene.GetRootGameObjects()
                .FirstOrDefault(root => root.name == "Ground");
            if (ground == null)
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = "Ground";
                ground.transform.localScale = new Vector3(0.06f, 1f, 0.06f);
            }
            ground.GetComponent<MeshRenderer>().sharedMaterial = groundMaterial;

            AddSceneToBuildSettings();
            EditorSceneManager.MarkSceneDirty(demoScene);
            EditorSceneManager.SaveScene(demoScene);

            if (robotObject != null)
            {
                Selection.activeGameObject = robotObject;
                SceneView.lastActiveSceneView?.FrameSelected();
                EditorGUIUtility.PingObject(robotObject);
            }

            Debug.Log("Soft Robot demo scene is ready. Press Play to run it.");
        }

        private static void ConfigureMover(SoftRobotPointToPointMover mover)
        {
            mover.pointA = new Vector3(0f, 0.006f, 0f);
            mover.pointB = new Vector3(0.25f, 0.006f, 0.1f);
            mover.speedMetresPerSecond = 0.0008f;
            mover.pingPong = true;
            mover.smoothMotion = true;
            mover.faceTravelDirection = true;
            EditorUtility.SetDirty(mover);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
                return;

            string parent = System.IO.Path.GetDirectoryName(path)?.Replace('\\', '/');
            string name = System.IO.Path.GetFileName(path);
            if (!string.IsNullOrEmpty(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static Material GetOrCreateMaterial(string path, Color color)
        {
            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void AddSceneToBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Any(scene => scene.path == DemoScenePath))
                return;

            EditorBuildSettings.scenes = scenes
                .Concat(new[] { new EditorBuildSettingsScene(DemoScenePath, true) })
                .ToArray();
        }
    }
}
#endif
