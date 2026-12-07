using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern.Editor
{
    // Generates ordinary scene objects and TerrainData. No forest is generated at play time.
    public static class ForestMotelSceneBuilder
    {
        private const string Root = "Assets/ForestMotel";
        private const string Scene = "Assets/Scenes/ForestMotel.unity";
        private const int WorldSize = 320;
        private const int Seed = 47119;

        [MenuItem("Forest Motel/Build Native Forest Scene")]
        public static void Build()
        {
            ConfigureTextures();
            BuildProp("Fern Lady", "Ferns", "nature-fern-kit_lady", true);
            BuildProp("Fern Bracken", "Ferns", "nature-fern-kit_bracken", true);
            BuildProp("Boulder Oval", "Boulders", "nature-boulder-rounded-kit_river-oval", false);
            BuildProp("Boulder Block", "Boulders", "nature-boulder-rounded-kit_mountain-block", false);
            BuildProp("Log Rotten", "Logs", "nature-log-kit_rotten", false);
            BuildProp("Log Felled", "Logs", "nature-log-kit_felled", false);

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MotelExterior.unity", OpenSceneMode.Single);
            var environment = new GameObject("Native forest environment - 80m regions").transform;
            var terrainData = MakeTerrainData();
            string terrainPath = Root + "/Terrain/ForestMotelTerrain.asset";
            Directory.CreateDirectory(Root + "/Terrain");
            var oldData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
            if (oldData != null) AssetDatabase.DeleteAsset(terrainPath);
            AssetDatabase.CreateAsset(terrainData, terrainPath);
            var terrainObject = Terrain.CreateTerrainGameObject(terrainData);
            terrainObject.name = "Native forest terrain - layered Poly Haven forest ground";
            terrainObject.layer = 9;
            terrainObject.transform.SetParent(environment, false);
            terrainObject.transform.position = new Vector3(-WorldSize / 2f, -3, -WorldSize / 2f);
            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 12;
            terrain.basemapDistance = 80;
            terrain.detailObjectDistance = 45;
            terrain.treeDistance = 160;

            GameObject[] treePrefabs = {
                Load("Prefabs/Conifer-spruce.prefab"),
                Load("Prefabs/Conifer-scots-pine.prefab"),
                Load("Prefabs/Conifer-fir.prefab")
            };
            GameObject[] fernPrefabs = { Load("Prefabs/Fern-Lady.prefab"), Load("Prefabs/Fern-Bracken.prefab") };
            GameObject[] rockPrefabs = { Load("Prefabs/Boulder-Oval.prefab"), Load("Prefabs/Boulder-Block.prefab") };
            GameObject[] logPrefabs = { Load("Prefabs/Log-Rotten.prefab"), Load("Prefabs/Log-Felled.prefab") };
            var regions = new Transform[4, 4];
            for (int ix = 0; ix < 4; ix++)
                for (int iz = 0; iz < 4; iz++)
                {
                    var region = new GameObject($"Region {ix},{iz} · 80m").transform;
                    region.SetParent(environment, false);
                    regions[ix, iz] = region;
                }

            var random = new System.Random(Seed);
            int trees = 0, ferns = 0, boulders = 0, logs = 0;
            // An irregular grid provides dense woodland without overlapping every canopy.
            for (float x = -154; x <= 154; x += 9f)
                for (float z = -154; z <= 154; z += 9f)
                {
                    float px = x + Range(random, -3.8f, 3.8f);
                    float pz = z + Range(random, -3.8f, 3.8f);
                    if (Reserved(px, pz) || random.NextDouble() > .76) continue;
                    int species = random.Next(100) < 52 ? 0 : random.Next(100) < 55 ? 2 : 1;
                    float scale = Range(random, .70f, 1.12f);
                    Place(treePrefabs[species], "Tree", px, pz, scale, random, regions, terrainData);
                    trees++;
                }
            for (int i = 0; i < 760; i++)
            {
                float x = Range(random, -151, 151), z = Range(random, -151, 151);
                if (Reserved(x, z)) continue;
                Place(fernPrefabs[random.Next(fernPrefabs.Length)], "Fern", x, z,
                    Range(random, .75f, 1.45f), random, regions, terrainData);
                ferns++;
            }
            for (int i = 0; i < 105; i++)
            {
                float x = Range(random, -150, 150), z = Range(random, -150, 150);
                if (Reserved(x, z)) continue;
                Place(rockPrefabs[random.Next(rockPrefabs.Length)], "Boulder", x, z,
                    Range(random, .65f, 1.65f), random, regions, terrainData);
                boulders++;
            }
            for (int i = 0; i < 55; i++)
            {
                float x = Range(random, -150, 150), z = Range(random, -150, 150);
                if (Reserved(x, z)) continue;
                Place(logPrefabs[random.Next(logPrefabs.Length)], "Fallen log", x, z,
                    Range(random, .75f, 1.3f), random, regions, terrainData);
                logs++;
            }

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.68f, .72f, .72f);
            RenderSettings.ambientEquatorColor = new Color(.51f, .57f, .52f);
            RenderSettings.ambientGroundColor = new Color(.27f, .31f, .25f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(.56f, .65f, .63f);
            RenderSettings.fogStartDistance = 68;
            RenderSettings.fogEndDistance = 210;
            EditorSceneManager.SaveScene(scene, Scene);
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(Scene, true),
                new EditorBuildSettingsScene("Assets/Scenes/CountyMap.unity", true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log($"NATIVE_FOREST scene={Scene} trees={trees} ferns={ferns} boulders={boulders} logs={logs} regions=16");
        }

        public static void BuildWebGL()
        {
            Build();
            var previousCompression = PlayerSettings.WebGL.compressionFormat;
            var previousFallback = PlayerSettings.WebGL.decompressionFallback;
            var previousThreads = PlayerSettings.WebGL.threadsSupport;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.threadsSupport = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = new[] { Scene, "Assets/Scenes/CountyMap.unity" },
                    locationPathName = Path.GetFullPath("Builds/ForestMotel/WebGL"),
                    target = BuildTarget.WebGL
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Native forest WebGL build failed: " + report.summary.result);
                Debug.Log("NATIVE_FOREST WebGL built successfully: " + report.summary.totalSize + " bytes");
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = previousCompression;
                PlayerSettings.WebGL.decompressionFallback = previousFallback;
                PlayerSettings.WebGL.threadsSupport = previousThreads;
            }
        }

        private static GameObject Load(string suffix) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + suffix)
            ?? throw new InvalidOperationException("Missing forest prefab: " + suffix);

        private static TerrainData MakeTerrainData()
        {
            var data = new TerrainData { heightmapResolution = 257, alphamapResolution = 256,
                baseMapResolution = 512, size = new Vector3(WorldSize, 22, WorldSize) };
            var heights = new float[257, 257];
            for (int z = 0; z < 257; z++)
                for (int x = 0; x < 257; x++)
                {
                    float wx = x * (WorldSize / 256f) - WorldSize / 2f;
                    float wz = z * (WorldSize / 256f) - WorldSize / 2f;
                    heights[z, x] = (GroundHeight(wx, wz) + 3f) / 22f;
                }
            data.SetHeights(0, 0, heights);
            string[] names = { "forest_ground_04", "forest_floor", "forrest_ground_01" };
            var layers = new TerrainLayer[names.Length];
            Directory.CreateDirectory(Root + "/Terrain");
            for (int i = 0; i < names.Length; i++)
            {
                string path = Root + "/Terrain/Layer-" + names[i] + ".terrainlayer";
                if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(path) != null) AssetDatabase.DeleteAsset(path);
                var layer = new TerrainLayer {
                    diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Ground/" + names[i] + "/" + names[i] + "_diff_1k.jpg"),
                    normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Ground/" + names[i] + "/" + names[i] + "_nor_gl_1k.jpg"),
                    tileSize = new Vector2(7, 7), metallic = 0, smoothness = .12f
                };
                if (layer.diffuseTexture == null || layer.normalMapTexture == null)
                    throw new InvalidOperationException("Missing 1K forest terrain maps: " + names[i]);
                AssetDatabase.CreateAsset(layer, path);
                layers[i] = layer;
            }
            data.terrainLayers = layers;
            var splats = new float[256, 256, 3];
            for (int z = 0; z < 256; z++)
                for (int x = 0; x < 256; x++)
                {
                    float wx = x * (WorldSize / 255f) - WorldSize / 2f;
                    float wz = z * (WorldSize / 255f) - WorldSize / 2f;
                    float n = Mathf.PerlinNoise((wx + 500) * .025f, (wz + 300) * .025f);
                    float moss = Mathf.Clamp01((n - .32f) * 2f);
                    float duff = Mathf.Clamp01((.67f - n) * 1.6f);
                    float sum = .23f + moss + duff;
                    splats[z, x, 0] = .23f / sum;
                    splats[z, x, 1] = duff / sum;
                    splats[z, x, 2] = moss / sum;
                }
            data.SetAlphamaps(0, 0, splats);
            return data;
        }

        private static float GroundHeight(float x, float z)
        {
            float hills = 3.0f * (Mathf.PerlinNoise((x + 320) * .011f, (z + 170) * .011f) - .42f)
                + 1.4f * (Mathf.PerlinNoise((x + 900) * .034f, (z + 770) * .034f) - .5f);
            float motel = Mathf.Max(Mathf.Abs(x - 3f) / 50f, Mathf.Abs(z + 1f) / 37f);
            float road = Mathf.Abs(z + 39f) / 18f;
            float feather = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Mathf.Min(motel, road) - .63f) / .55f));
            return Mathf.Max(-2f, hills * feather);
        }

        private static bool Reserved(float x, float z)
        {
            // Motel, parking, building access, driveway, and the two lane road.
            if (x > -43 && x < 48 && z > -29 && z < 34) return true;
            if (z > -52 && z < -27 && x > -116 && x < 116) return true;
            return x > -3 && x < 25 && z > -40 && z < -12;
        }

        private static void Place(GameObject prefab, string name, float x, float z, float scale,
            System.Random random, Transform[,] regions, TerrainData terrain)
        {
            int ix = Mathf.Clamp(Mathf.FloorToInt((x + 160) / 80), 0, 3);
            int iz = Mathf.Clamp(Mathf.FloorToInt((z + 160) / 80), 0, 3);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = name + " · " + prefab.name;
            instance.transform.SetParent(regions[ix, iz], false);
            instance.transform.position = new Vector3(x, terrain.GetInterpolatedHeight((x + 160) / 320f,
                (z + 160) / 320f) - 3f, z);
            instance.transform.rotation = Quaternion.Euler(0, Range(random, 0, 360), 0);
            instance.transform.localScale = Vector3.one * scale;
            if (name == "Fern" || (name == "Tree" && x * x + z * z > 75f * 75f))
                foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static float Range(System.Random random, float min, float max) =>
            min + (float)random.NextDouble() * (max - min);

        private static void BuildProp(string label, string folder, string id, bool fern)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Source/" + folder + "/" + id + ".fbx");
            if (model == null) throw new InvalidOperationException("Missing model " + id);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] assigned = renderer.sharedMaterials;
                for (int slot = 0; slot < assigned.Length; slot++)
                {
                    string sourceName = assigned[slot] == null ? "" : assigned[slot].name;
                    bool frond = fern && (sourceName.Contains("Frond") || renderer.name.Contains("Frond"));
                    string textureId = fern ? "nature-fern-kit_lady-" + (frond ? "FrondAtlas" : "Stalk") : id;
                    assigned[slot] = PropMaterial(label + (frond ? " Frond" : " Surface"), folder, textureId, frond);
                }
                renderer.sharedMaterials = assigned;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            string path = Root + "/Prefabs/" + label.Replace(' ', '-') + ".prefab";
            PrefabUtility.SaveAsPrefabAsset(instance, path);
            UnityEngine.Object.DestroyImmediate(instance);
        }

        private static Material PropMaterial(string label, string folder, string textureId, bool cutout)
        {
            string path = Root + "/Materials/" + label.Replace(' ', '-') + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard")) { name = label };
                AssetDatabase.CreateAsset(material, path);
            }
            string textures = Root + "/Source/" + folder + "/Textures/T_" + textureId;
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_BaseColor.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(textures + "_Normal.png");
            if (material.mainTexture == null || normal == null) throw new InvalidOperationException("Missing prop maps: " + textureId);
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Glossiness", .16f);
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

        private static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                bool normal = path.Contains("_Normal.") || path.Contains("_nor_gl_");
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal && !path.Contains("_ORM.") && !path.Contains("_rough_") && !path.Contains("_ao_");
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.mipmapEnabled = true;
                if (path.Contains("FrondAtlas_BaseColor"))
                {
                    importer.alphaSource = TextureImporterAlphaSource.FromInput;
                    importer.alphaIsTransparency = true;
                }
                importer.SaveAndReimport();
            }
        }
    }
}
