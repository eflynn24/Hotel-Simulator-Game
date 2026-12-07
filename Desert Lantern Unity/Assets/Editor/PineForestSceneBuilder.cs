using System.IO;
using DesertLantern;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesertLantern.Editor
{
    public static class PineForestSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/PineForestEnvironment.unity";

        [MenuItem("Desert Lantern/Create Pine Forest Environment Scene")]
        public static void CreateScene()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject root = new("Pine Forest Environment");
            SceneManager.MoveGameObjectToScene(root, scene);
            root.AddComponent<PineForestEnvironment>().ConfigureStandalone(true);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.Refresh();
            Debug.Log($"Created the standalone Poly Haven forest scene at {ScenePath}.");
        }

        public static void BuildWebGLPreview()
        {
            WebGLCompressionFormat originalCompression = PlayerSettings.WebGL.compressionFormat;
            bool originalFallback = PlayerSettings.WebGL.decompressionFallback;
            bool originalThreads = PlayerSettings.WebGL.threadsSupport;
            const string output = "Builds/Pine Forest Review/WebGL";
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.threadsSupport = false;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    target = BuildTarget.WebGL,
                    locationPathName = output
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Pine Forest WebGL preview ended with {report.summary.result}.");
                Debug.Log($"Pine Forest WebGL preview built to {output}. Data size {report.summary.totalSize:N0} bytes.");
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = originalCompression;
                PlayerSettings.WebGL.decompressionFallback = originalFallback;
                PlayerSettings.WebGL.threadsSupport = originalThreads;
            }
        }

        public static void BuildMotelWebGL()
        {
            WebGLCompressionFormat originalCompression = PlayerSettings.WebGL.compressionFormat;
            bool originalFallback = PlayerSettings.WebGL.decompressionFallback;
            bool originalThreads = PlayerSettings.WebGL.threadsSupport;
            string output = GetBuildOutput("Builds/Motel WebGL");
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.threadsSupport = false;
                BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { "Assets/Scenes/CountyMap.unity", "Assets/Scenes/MotelExterior.unity" },
                    target = BuildTarget.WebGL,
                    locationPathName = output
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException($"Motel WebGL build ended with {report.summary.result}.");
                Debug.Log($"Motel WebGL build completed at {output}. Data size {report.summary.totalSize:N0} bytes.");
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = originalCompression;
                PlayerSettings.WebGL.decompressionFallback = originalFallback;
                PlayerSettings.WebGL.threadsSupport = originalThreads;
            }
        }

        private static string GetBuildOutput(string fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
            {
                if (args[i] == "-buildOutput")
                    return Path.GetFullPath(args[i + 1]);
            }
            return Path.GetFullPath(fallback);
        }
    }
}
