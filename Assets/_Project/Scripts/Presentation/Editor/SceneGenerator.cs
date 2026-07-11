#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using System.IO;
using Tetriblox.Presentation.Game;
using Tetriblox.Presentation.Input;

namespace Tetriblox.Editor
{
    /// <summary>
    /// Editor utility to automatically generate and link all GameObjects in all scenes.
    /// Executes automatically on compilation or new editor session, and provides a menu command.
    /// </summary>
    [InitializeOnLoad]
    public static class SceneGenerator
    {
        static SceneGenerator()
        {
            EditorApplication.delayCall += AutoGenerateIfMissing;
        }

        private static void AutoGenerateIfMissing()
        {
            if (EditorApplication.isPlaying || EditorApplication.isPaused || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }

            ConfigureBuildSettings();

            string bootstrapPath = "Assets/_Project/Scenes/Bootstrap.unity";
            string splashPath = "Assets/_Project/Scenes/Splash.unity";
            string mainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";
            string worldMapPath = "Assets/_Project/Scenes/WorldMap.unity";
            string gameplayPath = "Assets/_Project/Scenes/Gameplay.unity";

            bool scenesExist = File.Exists(bootstrapPath) && File.Exists(splashPath) &&
                               File.Exists(mainMenuPath) && File.Exists(worldMapPath) &&
                               File.Exists(gameplayPath);

            string flagFile = Path.Combine(Application.temporaryCachePath, "tetriblox_sprint2_scenes_generated.flag");
            if (!File.Exists(flagFile) || !scenesExist)
            {
                Debug.Log("[SCENE_GENERATOR] Missing Sprint 2 scenes detected. Auto-generating scenes...");
                GenerateScenes(silent: true);
                File.WriteAllText(flagFile, "generated");
            }
        }

        [MenuItem("Tetriblox/Generate Sprint 2 Scenes")]
        public static void GenerateScenesMenu()
        {
            GenerateScenes(silent: false);
        }

        public static void GenerateScenes(bool silent = false)
        {
            System.IO.Directory.CreateDirectory(Application.dataPath + "/_Project/Scenes");

            // 1. Create Bootstrap Scene
            var bootstrapScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            bootstrapScene.name = "Bootstrap";
            GameObject bootObj = new GameObject("Bootstrapper");
            bootObj.AddComponent<Bootstrapper>();
            var cam = GameObject.Find("Main Camera");
            if (cam != null)
            {
                var camera = cam.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                }
            }
            EditorSceneManager.SaveScene(bootstrapScene, "Assets/_Project/Scenes/Bootstrap.unity");

            // 2. Create Splash Scene
            var splashScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            splashScene.name = "Splash";
            GameObject splashObj = new GameObject("SplashPresenter");
            splashObj.AddComponent<SplashPresenter>();
            var splashCam = GameObject.Find("Main Camera");
            if (splashCam != null)
            {
                var camera = splashCam.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                }
            }
            EditorSceneManager.SaveScene(splashScene, "Assets/_Project/Scenes/Splash.unity");

            // 3. Create MainMenu Scene
            var mainMenuScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            mainMenuScene.name = "MainMenu";
            GameObject menuObj = new GameObject("MainMenuPresenter");
            menuObj.AddComponent<MainMenuPresenter>();
            var menuCam = GameObject.Find("Main Camera");
            if (menuCam != null)
            {
                var camera = menuCam.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                }
            }
            EditorSceneManager.SaveScene(mainMenuScene, "Assets/_Project/Scenes/MainMenu.unity");

            // 4. Create WorldMap Scene
            var worldMapScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            worldMapScene.name = "WorldMap";
            GameObject mapObj = new GameObject("WorldMapPresenter");
            mapObj.AddComponent<WorldMapPresenter>();
            var mapCam = GameObject.Find("Main Camera");
            if (mapCam != null)
            {
                var camera = mapCam.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                }
            }
            EditorSceneManager.SaveScene(worldMapScene, "Assets/_Project/Scenes/WorldMap.unity");

            // 5. Create Gameplay Scene
            var gameplayScene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            gameplayScene.name = "Gameplay";
            var gameplayCam = GameObject.Find("Main Camera");
            if (gameplayCam != null)
            {
                var camera = gameplayCam.GetComponent<Camera>();
                if (camera != null)
                {
                    camera.orthographic = true;
                    camera.orthographicSize = 12.0f;
                    camera.backgroundColor = new Color(0.08f, 0.08f, 0.1f);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    gameplayCam.transform.position = new Vector3(0, 0, -10);
                }
            }
            GameObject controllerObj = new GameObject("GameController");
            controllerObj.AddComponent<GameController>();
            GameObject inputObj = new GameObject("InputHandler");
            inputObj.AddComponent<InputHandler>();
            GameObject gridObj = new GameObject("GridPresenter");
            gridObj.transform.position = Vector3.zero;
            gridObj.AddComponent<GridPresenter>();
            GameObject queueObj = new GameObject("QueuePresenter");
            queueObj.transform.position = new Vector3(7.0f, 4.0f, 0);
            queueObj.AddComponent<QueuePresenter>();
            GameObject holdObj = new GameObject("HoldPresenter");
            holdObj.transform.position = new Vector3(-7.0f, 4.0f, 0);
            holdObj.AddComponent<HoldPresenter>();
            EditorSceneManager.SaveScene(gameplayScene, "Assets/_Project/Scenes/Gameplay.unity");

            ConfigureBuildSettings();

            AssetDatabase.Refresh();

            if (!silent)
            {
                EditorUtility.DisplayDialog("Tetriblox", "Sprint 2 scenes successfully generated and configured in Build Settings!", "OK");
            }
        }

        private static void ConfigureBuildSettings()
        {
            var scenes = new EditorBuildSettingsScene[]
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/Bootstrap.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/Splash.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/WorldMap.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/Gameplay.unity", true)
            };
            EditorBuildSettings.scenes = scenes;
            AssetDatabase.SaveAssets();
        }
    }
}
#endif
