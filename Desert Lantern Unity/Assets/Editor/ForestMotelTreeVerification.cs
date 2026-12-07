using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern.Editor
{
    public static class ForestMotelTreeVerification
    {
        private const string Root = "Assets/ForestMotel";
        private const string Trees = Root + "/Source/Conifers";
        private const string ScenePath = "Assets/Scenes/ForestTreeVerification.unity";
        private static readonly string[] Species = { "spruce", "scots-pine", "fir" };

        [MenuItem("Forest Motel/Build Tree Verification Scene")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Prefabs");
            ConfigureTextures();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Neutral forest ground";
            ground.transform.localScale = new Vector3(3, 1, 2.2f);
            var groundMat = MaterialAsset("Ground", Root + "/Textures/Ground/forest_ground_04/forest_ground_04_diff_1k.jpg",
                Root + "/Textures/Ground/forest_ground_04/forest_ground_04_nor_gl_1k.jpg", false);
            groundMat.mainTextureScale = new Vector2(9, 7);
            ground.GetComponent<Renderer>().sharedMaterial = groundMat;

            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 9.0f, -32);
            camera.transform.LookAt(new Vector3(0, 9.0f, 3.2f));
            camera.fieldOfView = 50;
            camera.farClipPlane = 140;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.53f, .64f, .68f);
            camera.gameObject.AddComponent<AudioListener>();

            var sun = new GameObject("Daylight").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.35f;
            sun.transform.rotation = Quaternion.Euler(48, -35, 0);
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.72f, .77f, .73f);
            RenderSettings.ambientEquatorColor = new Color(.62f, .68f, .62f);
            RenderSettings.ambientGroundColor = new Color(.42f, .48f, .40f);

            float[] x = { -5.2f, 0f, 5.2f };
            for (int i = 0; i < Species.Length; i++)
            {
                string species = Species[i];
                string modelPath = Trees + "/nature-tree-conifer-kit_tree-" + species + ".fbx";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
                if (model == null) throw new InvalidOperationException("Missing conifer model: " + modelPath);
                var tree = (GameObject)PrefabUtility.InstantiatePrefab(model);
                tree.name = "Verified " + species;
                var bark = MaterialAsset(species + " Bark", Trees + "/Textures/T_nature-tree-conifer-kit_tree-" + species + BarkSuffix(species) + "_BaseColor.png",
                    Trees + "/Textures/T_nature-tree-conifer-kit_tree-" + species + BarkSuffix(species) + "_Normal.png", false);
                var leaf = MaterialAsset(species + " Foliage", Trees + "/Textures/T_nature-tree-conifer-kit_tree-spruce-LeafAtlas_BaseColor.png",
                    Trees + "/Textures/T_nature-tree-conifer-kit_tree-spruce-LeafAtlas_Normal.png", true);
                int renderers = 0;
                foreach (var renderer in tree.GetComponentsInChildren<Renderer>(true))
                {
                    var source = renderer.sharedMaterials;
                    var assigned = new Material[source.Length];
                    for (int slot = 0; slot < source.Length; slot++)
                        assigned[slot] = (source[slot] != null && source[slot].name.Contains("LeafAtlas")) ||
                            renderer.name.Contains("Foliage") ? leaf : bark;
                    renderer.sharedMaterials = assigned;
                    renderer.shadowCastingMode = ShadowCastingMode.On;
                    renderer.receiveShadows = true;
                    renderers++;
                }
                if (renderers < 2) throw new InvalidOperationException(species + " did not import separate bark and foliage renderers.");
                tree.transform.position = new Vector3(x[i], 0, 3.2f);
                Bounds bounds = BoundsOf(tree);
                tree.transform.position += Vector3.down * bounds.min.y;
                string prefabPath = Root + "/Prefabs/Conifer-" + species + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(tree, prefabPath);
                Debug.Log($"TREE_VERIFY {species}: renderers={renderers}, size={bounds.size}, originToGround={-bounds.min.y:F2}m, prefab={prefabPath}");
            }

            var caretaker = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Characters/Caretaker/Caretaker.fbx");
            if (caretaker == null) throw new InvalidOperationException("Existing Caretaker FBX is missing.");
            var character = (GameObject)PrefabUtility.InstantiatePrefab(caretaker);
            character.name = "Existing player character - Caretaker";
            character.transform.position = new Vector3(-.9f, 0, -3.8f);
            character.transform.rotation = Quaternion.Euler(0, 180, 0);
            character.transform.position += Vector3.down * BoundsOf(character).min.y;
            Debug.Log($"TREE_VERIFY caretaker: size={BoundsOf(character).size}");

            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("TREE_VERIFY scene saved: " + ScenePath);
        }

        public static void BuildWebGL()
        {
            Prepare();
            var compression = PlayerSettings.WebGL.compressionFormat;
            var fallback = PlayerSettings.WebGL.decompressionFallback;
            var threads = PlayerSettings.WebGL.threadsSupport;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.threadsSupport = false;
                string output = BuildOutput();
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = output,
                    target = BuildTarget.WebGL
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Tree verification WebGL build failed: " + report.summary.result);
                Debug.Log($"TREE_VERIFY WebGL built: {output}, {report.summary.totalSize} bytes");
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = compression;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                PlayerSettings.WebGL.threadsSupport = threads;
            }
        }

        private static void ConfigureTextures()
        {
            foreach (string asset in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(asset);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool normal = path.Contains("_Normal.") || path.Contains("_nor_gl_");
                bool linear = normal || path.Contains("_ORM.") || path.Contains("_rough_") || path.Contains("_ao_");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !linear;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                if (path.Contains("LeafAtlas_BaseColor"))
                {
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = true;
                }
                importer.SaveAndReimport();
            }
        }

        private static Material MaterialAsset(string name, string colorPath, string normalPath, bool cutout)
        {
            string path = Root + "/Materials/" + name.Replace(' ', '-') + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard")) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            var color = AssetDatabase.LoadAssetAtPath<Texture2D>(colorPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            if (color == null || normal == null) throw new InvalidOperationException("Missing material textures for " + name);
            material.SetTexture("_MainTex", color);
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Glossiness", cutout ? .22f : .28f);
            material.enableInstancing = true;
            if (cutout)
            {
                material.SetFloat("_Mode", 1);
                material.SetFloat("_Cutoff", .42f);
                material.SetInt("_Cull", 0);
                material.SetOverrideTag("RenderType", "TransparentCutout");
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = (int)RenderQueue.AlphaTest;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        private static string BarkSuffix(string species) => species switch
        {
            "spruce" => "-Bark-CSP",
            "scots-pine" => "-Bark-CPS",
            _ => "-Bark-CFI"
        };

        private static Bounds BoundsOf(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) throw new InvalidOperationException(root.name + " has no renderers.");
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        private static string BuildOutput()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "-buildOutput") return Path.GetFullPath(args[i + 1]);
            return Path.GetFullPath("Builds/Forest Tree Verification/WebGL");
        }
    }
}
