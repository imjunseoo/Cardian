using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Cardian.EditorTools
{
    /// <summary>
    /// 셋업·연결·빌드(배치 모드용).
    ///   Unity -batchmode -quit -projectPath . -executeMethod Cardian.EditorTools.ProjectSetup.RunBatch   (셋업: 플레이어 설정·Main 씬·폰트·에셋 연결)
    ///   Unity -batchmode -quit -projectPath . -executeMethod Cardian.EditorTools.ProjectSetup.WireBatch  (아트·사운드만 다시 연결)
    ///   Unity -batchmode -quit -projectPath . -executeMethod Cardian.EditorTools.ProjectSetup.BuildBatch (Wire + Builds/Win64/Cardian.exe)
    /// </summary>
    public static class ProjectSetup
    {
        const string MainScene = "Assets/Scenes/Main.unity";
        public const string Version = "0.1.0-proto";

        [MenuItem("Cardian/1. Setup Project (처음 한 번)")]
        public static void RunMenu()
        {
            Run();
            EditorSceneManager.OpenScene(MainScene);
        }

        public static void RunBatch() => Batch(Run);
        public static void WireBatch() => Batch(() => { AsepriteImportDefaults.EnsureLayerModes(); AsepriteImportDefaults.ReimportAllArt(); Debug.Log(AssetWiring.Wire()); });
        public static void BuildBatch() => Batch(() =>
        {
            ConfigurePlayer();
            AsepriteImportDefaults.EnsureLayerModes(); AsepriteImportDefaults.ReimportAllArt();
            Debug.Log(AssetWiring.Wire());
            if (!Build("Builds/Win64/Cardian.exe")) throw new System.Exception("빌드 실패");
        });

        static void Batch(System.Action a)
        {
            try { a(); EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogError(e); EditorApplication.Exit(1); }
        }

        public static void Run()
        {
            ConfigurePlayer();
            FontSetup.Create();
            CreateMainScene();
            Debug.Log(AssetWiring.Wire());
            AssetDatabase.SaveAssets();
            Debug.Log("[Setup] 완료");
        }

        static void ConfigurePlayer()
        {
            PlayerSettings.companyName = "Cardian";
            PlayerSettings.productName = "Cardian";
            PlayerSettings.bundleVersion = Version;
            // 게임플레이 해상도 1920×1080 고정(UI 960×540 ×2, 월드 ×6)
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1920;
            PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // 이 PC에서 D3D12는 장치 제거(887a0005) 크래시 → D3D11 고정, 플립 모델 끔(GameDevKit README 9절)
            PlayerSettings.useFlipModelSwapchain = false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 });
            Debug.Log("[Setup] 플레이어 설정: 1920×1080 창, 백그라운드 실행, D3D11 고정");
        }

        static void CreateMainScene()
        {
            if (!File.Exists(MainScene))
            {
                if (File.Exists("Assets/Scenes/SampleScene.unity")) AssetDatabase.CopyAsset("Assets/Scenes/SampleScene.unity", MainScene);
                else EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single), MainScene);
            }
            var scene = EditorSceneManager.OpenScene(MainScene, OpenSceneMode.Single);
            if (Object.FindAnyObjectByType<GameRoot>() == null) new GameObject("GameRoot").AddComponent<GameRoot>();
            var cam = Camera.main;
            if (cam != null)
            {
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
            }
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(MainScene, true) };
            Debug.Log("[Setup] Main 씬·빌드 목록");
        }

        [MenuItem("Cardian/Build Windows (dev)")]
        public static void BuildMenu() => Build("Builds/Win64/Cardian.exe");

        public static bool Build(string exe)
        {
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScene },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            var s = BuildPipeline.BuildPlayer(opts).summary;
            Debug.Log($"[Build] {s.result} · {s.totalSize / (1024f * 1024f):0.0}MB · {s.totalTime.TotalSeconds:0}s · {exe}");
            return s.result == BuildResult.Succeeded;
        }
    }
}
