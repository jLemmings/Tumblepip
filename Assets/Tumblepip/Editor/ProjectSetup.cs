using System.IO;
using Tumblepip.Device;
using Tumblepip.Domain;
using Tumblepip.View;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tumblepip.Editor
{
    /// <summary>
    /// Creates the scene, materials and settings from code, so that changes to
    /// them can be reviewed here. Run it from the Tumblepip menu after editing.
    /// </summary>
    public static class ProjectSetup
    {
        public const string AppId = "ch.joshuahemmings.tumblepip";
        public const string ScenePath = "Assets/Tumblepip/Main.unity";
        private const string Resources = "Assets/Tumblepip/Resources/";
        private const string Settings = "Assets/Tumblepip/Settings/";
        private const string IconPath = "Assets/Tumblepip/Icon.png";

        [MenuItem("Tumblepip/Set up project")]
        public static void Run()
        {
            Directory.CreateDirectory(Settings);
            AssetDatabase.Refresh();
            SetUpRendering();
            SetUpMaterial();
            SetUpScene(SetUpPanel());
            DrawIcon();
            SetUpPlayer();
            AssetDatabase.SaveAssets();
            Debug.Log("Tumblepip is set up.");
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static void SetUpRendering()
        {
            const string path = Settings + "Rendering.asset";
            var renderer = LoadOrCreate<UniversalRendererData>(Settings + "Renderer.asset");
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, path);
            }
            pipeline.msaaSampleCount = 4;
            pipeline.shadowDistance = 40;
            pipeline.supportsHDR = false;
            EditorUtility.SetDirty(pipeline);
            GraphicsSettings.defaultRenderPipeline = pipeline;
            var level = QualitySettings.GetQualityLevel();
            for (var i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(level, false);
        }

        private static void SetUpMaterial()
        {
            const string path = Resources + "Surface.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Smoothness", 0.05f);
            // Glowing dice need a shader variant that builds only include if a
            // material uses it.
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            material.SetColor("_EmissionColor", Color.black);
            EditorUtility.SetDirty(material);

            const string flat = Resources + "Flat.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(flat) == null)
                AssetDatabase.CreateAsset(new Material(Shader.Find("Universal Render Pipeline/Unlit")), flat);
        }

        private static PanelSettings SetUpPanel()
        {
            var panel = LoadOrCreate<PanelSettings>(Settings + "Panel.asset");
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Resources + "Theme.tss");
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        private static void SetUpScene(PanelSettings panel)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.66f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.44f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.32f, 0.24f, 0.3f);
            RenderSettings.skybox = null;

            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color(1, 0.95f, 0.86f);
            light.shadows = LightShadows.Soft;
            light.shadowStrength = 0.6f;
            light.transform.rotation = Quaternion.Euler(58, -32, 0);

            var camera = new GameObject("Camera", typeof(Camera), typeof(AudioListener), typeof(CameraRig));
            camera.tag = "MainCamera";
            var lens = camera.GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = Palette.Background;
            lens.fieldOfView = 30;

            var document = new GameObject("UI").AddComponent<UIDocument>();
            document.panelSettings = panel;
            var board = new GameObject("Board").AddComponent<BoardView>();
            var sounds = new GameObject("Sounds", typeof(AudioSource)).AddComponent<Sounds>();

            var app = new SerializedObject(new GameObject("App").AddComponent<App>());
            app.FindProperty("_document").objectReferenceValue = document;
            app.FindProperty("_camera").objectReferenceValue = camera.GetComponent<CameraRig>();
            app.FindProperty("_board").objectReferenceValue = board;
            app.FindProperty("_sounds").objectReferenceValue = sounds;
            app.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }

        /// <summary>Photographs Pip on a die.</summary>
        private static void DrawIcon()
        {
            var game = Game.FromBoard(
                new[] { new Die(0, 0, 0, new Orientation(5, 1, 3)) },
                new[] { new Player(0, 0, 0) },
                new GameConfig { Width = 1, Height = 1, SpawnTicks = 0 });
            var app = Object.FindAnyObjectByType<App>();
            app.gameObject.SetActive(false);
            var board = Object.FindAnyObjectByType<BoardView>();
            board.Show(game, 0, 0);
            foreach (Transform child in board.transform)
                if (child.name == "Platform") child.gameObject.SetActive(false);

            var camera = Camera.main;
            Scenery.Create(camera, Scenery.Place.Icon);
            camera.transform.rotation = Quaternion.Euler(28, 24, 0);
            camera.transform.position = new Vector3(0, 0.8f, 0) - (camera.transform.forward * 4.1f);
            const int size = 512;
            var target = new RenderTexture(size, size, 24) { antiAliasing = 8 };
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var picture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            picture.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = null;
            camera.targetTexture = null;
            File.WriteAllBytes(IconPath, picture.EncodeToPNG());
            Directory.CreateDirectory("docs/store/listing/en-US");
            File.Copy(IconPath, "docs/store/listing/en-US/icon.png", true);
            AssetDatabase.ImportAsset(IconPath);
            // Nothing done for the picture may end up in the scene.
            EditorSceneManager.OpenScene(ScenePath);
        }

        private static void SetUpPlayer()
        {
            PlayerSettings.companyName = "Joshua Hemmings";
            PlayerSettings.productName = "Tumblepip";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, AppId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, AppId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // From 37 on, Android only lets apps talk to other phones on the
            // Wi-Fi after asking the player. Add that request before raising it.
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            PlayerSettings.Android.forceInternetPermission = true;
            // Otherwise the back button closes the app instead of reaching it.
            PlayerSettings.Android.predictiveBackSupport = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SplashScreen.show = false;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);

            // The setting for the new Input System has no API.
            var player = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            player.FindProperty("activeInputHandler").intValue = 1;
            player.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
