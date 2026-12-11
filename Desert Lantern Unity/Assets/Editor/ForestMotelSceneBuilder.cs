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
            ConfigureLargeWebTextures();
            ForestMotelLodBuilder.Prepare();
            BuildProp("Fern Lady", "Ferns", "nature-fern-kit_lady", true);
            BuildProp("Fern Bracken", "Ferns", "nature-fern-kit_bracken", true);
            BuildProp("Boulder Oval", "Boulders", "nature-boulder-rounded-kit_river-oval", false);
            BuildProp("Boulder Block", "Boulders", "nature-boulder-rounded-kit_mountain-block", false);
            BuildProp("Log Rotten", "Logs", "nature-log-kit_rotten", false);
            BuildProp("Log Felled", "Logs", "nature-log-kit_felled", false);

            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MotelExterior.unity", OpenSceneMode.Single);
            var environment = new GameObject("Native forest environment - 80m regions").transform;
            string terrainPath = Root + "/Terrain/ForestMotelTerrain.asset";
            Directory.CreateDirectory(Root + "/Terrain");
            var terrainData = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
            if (terrainData == null)
            {
                terrainData = new TerrainData();
                AssetDatabase.CreateAsset(terrainData, terrainPath);
            }
            ConfigureTerrain(terrainData);
            EditorUtility.SetDirty(terrainData);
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
            var native = environment.gameObject.AddComponent<NativeForestEnvironment>();
            native.terrain = terrain;
            native.asphalt = RoadMaterial("Asphalt", new Color(.58f, .62f, .64f), 3.6f);
            native.gravel = RoadMaterial("Gravel", new Color(.49f, .53f, .51f), 1.8f);
            native.buildId = "native-forest";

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
                    if (ForestLayout.Reserved(px, pz, 2.5f) || random.NextDouble() > .76) continue;
                    int species = random.Next(100) < 52 ? 0 : random.Next(100) < 55 ? 2 : 1;
                    float scale = Range(random, .70f, 1.12f);
                    Place(treePrefabs[species], "Tree", px, pz, scale, random, regions, terrainData);
                    trees++;
                }
            for (int i = 0; i < 760; i++)
            {
                float x = Range(random, -151, 151), z = Range(random, -151, 151);
                if (ForestLayout.Reserved(x, z)) continue;
                Place(fernPrefabs[random.Next(fernPrefabs.Length)], "Fern", x, z,
                    Range(random, .75f, 1.45f), random, regions, terrainData);
                ferns++;
            }
            for (int i = 0; i < 105; i++)
            {
                float x = Range(random, -150, 150), z = Range(random, -150, 150);
                if (ForestLayout.Reserved(x, z)) continue;
                Place(rockPrefabs[random.Next(rockPrefabs.Length)], "Boulder", x, z,
                    Range(random, .65f, 1.65f), random, regions, terrainData);
                boulders++;
            }
            for (int i = 0; i < 55; i++)
            {
                float x = Range(random, -150, 150), z = Range(random, -150, 150);
                if (ForestLayout.Reserved(x, z)) continue;
                Place(logPrefabs[random.Next(logPrefabs.Length)], "Fallen log", x, z,
                    Range(random, .75f, 1.3f), random, regions, terrainData);
                logs++;
            }

            // Small clusters on the clearing edge and alongside the approach road.
            foreach (var patch in new[] { new Vector2(-29,-13), new Vector2(26,-23), new Vector2(-12,-25),
                                          new Vector2(37,-20), new Vector2(-36,-25), new Vector2(30,24),
                                          new Vector2(48,-29), new Vector2(62,-23), new Vector2(-58,-24),
                                          new Vector2(18,-20), new Vector2(3,-20), new Vector2(-21,-17) })
                for (int i = 0; i < 17; i++)
                {
                    float x = patch.x + Range(random,-4,4), z = patch.y + Range(random,-3,3);
                    if (ForestLayout.Reserved(x,z,-2f)) continue;
                    Place(fernPrefabs[random.Next(2)], "Fern", x,z,Range(random,.7f,1.35f),random,regions,terrainData);
                    ferns++;
                }

            foreach (var grove in new[] { new Vector2(24,-22), new Vector2(-14,-25), new Vector2(-25,-19),
                                          new Vector2(34,-25), new Vector2(44,-22), new Vector2(35,20),
                                          new Vector2(-30,18), new Vector2(-40,-26), new Vector2(19,-49) })
                for (int i = 0; i < 5; i++)
                {
                    float x = grove.x + Range(random,-5,5), z = grove.y + Range(random,-4,4);
                    if (ForestLayout.Reserved(x,z,-.8f)) continue;
                    Place(treePrefabs[random.Next(treePrefabs.Length)], "Tree", x,z,Range(random,.27f,.51f),random,regions,terrainData);
                    trees++;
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
            RiversideEastSceneBuilder.Build();
            Debug.Log($"NATIVE_FOREST scene={Scene} trees={trees} ferns={ferns} boulders={boulders} logs={logs} regions=16");
        }

        private static Material RoadMaterial(string surface, Color tint, float scale)
        {
            string path = Root + "/Materials/Road-" + surface + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Forest Motel/World Surface"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.mainTexture = Resources.Load<Texture2D>($"Exterior/Finishes/{surface}/Albedo");
            material.SetTexture("_BumpMap", Resources.Load<Texture2D>($"Exterior/Finishes/{surface}/Normal"));
            material.color = tint;
            material.SetFloat("_MetersPerTile", scale);
            EditorUtility.SetDirty(material);
            return material;
        }

        public static void BuildWebGL() => BuildPlayer(false);

        public static void BuildWebGLDevelopment() => BuildPlayer(true);

        private static void BuildPlayer(bool development)
        {
            Build();
            string[] arguments = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(arguments, "-buildOutput");
            string output = index >= 0 && index + 1 < arguments.Length
                ? arguments[index + 1] : "Builds/ForestMotel/" + (development ? "WebGL-Dev" : "WebGL");
            var scene = EditorSceneManager.GetActiveScene();
            var native = UnityEngine.Object.FindFirstObjectByType<NativeForestEnvironment>();
            native.buildId = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            EditorSceneManager.MarkSceneDirty(scene);
            Debug.Log($"FOREST_BUILD id={native.buildId} development={development}");
            var previousCompression = PlayerSettings.WebGL.compressionFormat;
            var previousFallback = PlayerSettings.WebGL.decompressionFallback;
            var previousThreads = PlayerSettings.WebGL.threadsSupport;
            var previousCache = PlayerSettings.WebGL.dataCaching;
            try
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.threadsSupport = false;
                if (development) PlayerSettings.WebGL.dataCaching = false;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes = Array.ConvertAll(EditorBuildSettings.scenes, entry => entry.path),
                    locationPathName = Path.GetFullPath(output),
                    options = development ? BuildOptions.Development : BuildOptions.None,
                    target = BuildTarget.WebGL
                });
                if (report.summary.result != BuildResult.Succeeded)
                    throw new BuildFailedException("Native forest WebGL build failed: " + report.summary.result);
                Debug.Log("NATIVE_FOREST WebGL built successfully: " + report.summary.totalSize + " bytes");
                if (development)
                {
                    var assetSizes = new System.Collections.Generic.List<string>();
                    foreach (var pack in report.packedAssets)
                        foreach (var asset in pack.contents)
                            if (asset.packedSize >= 128 * 1024)
                                assetSizes.Add($"{asset.packedSize}\t{asset.sourceAssetPath}");
                    File.WriteAllLines(Path.Combine(output, "packed-assets.tsv"), assetSizes);
                }
            }
            finally
            {
                PlayerSettings.WebGL.compressionFormat = previousCompression;
                PlayerSettings.WebGL.decompressionFallback = previousFallback;
                PlayerSettings.WebGL.threadsSupport = previousThreads;
                PlayerSettings.WebGL.dataCaching = previousCache;
                native.buildId = "native-forest";
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
        }

        private static GameObject Load(string suffix) => AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/" + suffix)
            ?? throw new InvalidOperationException("Missing forest prefab: " + suffix);

        private static void ConfigureTerrain(TerrainData data)
        {
            data.heightmapResolution = 257;
            data.alphamapResolution = 256;
            data.baseMapResolution = 512;
            data.size = new Vector3(WorldSize, 22, WorldSize);
            var heights = new float[257, 257];
            for (int z = 0; z < 257; z++)
                for (int x = 0; x < 257; x++)
                {
                    float wx = x * (WorldSize / 256f) - WorldSize / 2f;
                    float wz = z * (WorldSize / 256f) - WorldSize / 2f;
                    heights[z, x] = (ForestLayout.GroundHeight(wx, wz) + 3f) / 22f;
                }
            data.SetHeights(0, 0, heights);
            string[] names = { "forest_ground_04", "forest_floor", "forrest_ground_01" };
            var layers = new TerrainLayer[names.Length];
            Directory.CreateDirectory(Root + "/Terrain");
            for (int i = 0; i < names.Length; i++)
            {
                string path = Root + "/Terrain/Layer-" + names[i] + ".terrainlayer";
                var layer = AssetDatabase.LoadAssetAtPath<TerrainLayer>(path);
                if (layer == null)
                {
                    layer = new TerrainLayer();
                    AssetDatabase.CreateAsset(layer, path);
                }
                layer.diffuseTexture = MakeGroundAlbedo(names[i], i == 2
                    ? new Color(.64f,.82f,.68f) : i == 1 ? new Color(.67f,.72f,.69f) : new Color(.76f,.79f,.78f));
                layer.normalMapTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "/Textures/Ground/" + names[i] + "/" + names[i] + "_nor_gl_1k.jpg");
                layer.tileSize = Vector2.one * (i == 2 ? 4.5f : 3.2f);
                layer.metallic = 0;
                layer.smoothness = .12f;
                if (layer.diffuseTexture == null || layer.normalMapTexture == null)
                    throw new InvalidOperationException("Missing 1K forest terrain maps: " + names[i]);
                EditorUtility.SetDirty(layer);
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
                    float moss = .42f + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.34f, .72f, n));
                    float duff = .06f + Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.52f, .23f, n)) * .25f;
                    float sum = .16f + moss + duff;
                    splats[z, x, 0] = .16f / sum;
                    splats[z, x, 1] = duff / sum;
                    splats[z, x, 2] = moss / sum;
                }
            data.SetAlphamaps(0, 0, splats);
        }

        // The Built-in Terrain shader does not use TerrainLayer's HDRP/URP color tint.
        // Grade the existing photographic albedo once during authoring, with no extra runtime pass.
        private static Texture2D MakeGroundAlbedo(string name, Color tint)
        {
            string folder = $"{Root}/Textures/Ground/{name}";
            var texture = new Texture2D(2,2,TextureFormat.RGB24,false);
            if (!ImageConversion.LoadImage(texture, File.ReadAllBytes($"{folder}/{name}_diff_1k.jpg")))
                throw new InvalidOperationException("Could not decode ground albedo: " + name);
            Color32[] pixels = texture.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 pixel = pixels[i];
                pixels[i] = new Color32((byte)(pixel.r*tint.r), (byte)(pixel.g*tint.g), (byte)(pixel.b*tint.b), 255);
            }
            texture.SetPixels32(pixels);
            texture.Apply();
            string path = $"{folder}/{name}_pnw_1k.jpg";
            File.WriteAllBytes(path, ImageConversion.EncodeToJPG(texture, 94));
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.maxTextureSize = 1024;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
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
            if (name == "Fern" || name == "Boulder" || name == "Fallen log")
            {
                // The model's base follows the terrain instead of hanging over a slope.
                Vector3 normal = terrain.GetInterpolatedNormal((x + 160) / 320f, (z + 160) / 320f);
                instance.transform.rotation = Quaternion.FromToRotation(Vector3.up, normal) * instance.transform.rotation;
                instance.transform.position -= Vector3.up * (name == "Fern" ? .025f : .09f);
            }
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
            LODGroup visibility = instance.AddComponent<LODGroup>();
            visibility.SetLODs(new[] { new LOD(fern ? .021f : .018f, instance.GetComponentsInChildren<Renderer>()) });
            visibility.RecalculateBounds();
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
            material.shader = Shader.Find(cutout ? "Forest Motel/Foliage" : "Standard");
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Glossiness", .16f);
            material.enableInstancing = true;
            if (cutout)
            {
                material.color = new Color(.86f, .92f, .85f);
                material.SetFloat("_Cutoff", .42f);
                material.SetOverrideTag("RenderType", "TransparentCutout");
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
                importer.anisoLevel = path.Contains("/Ground/") ? 4 : 2;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureLargeWebTextures()
        {
            // These six 2K character maps are the largest textures in the WebGL build report.
            string[] maps = {
                "Caretaker/Textures/look_1vkxd4p.png", "Caretaker/Textures/hair_short02.png",
                "Guest-Eli/Textures/hair_short04.png", "Guest-June/Textures/hair_ponytail01.png",
                "Guest-Mara/Textures/hair_bob02.png", "Guest-Vic/Textures/look_y1ejq6.png"
            };
            foreach (string path in maps)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath("Assets/Art/LegacyCharacterTextures/" + path);
                var settings = importer.GetPlatformTextureSettings("WebGL");
                if (settings.overridden && settings.maxTextureSize <= 1024) continue;
                settings.overridden = true;
                settings.maxTextureSize = 1024;
                settings.textureCompression = TextureImporterCompression.Compressed;
                importer.SetPlatformTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }
    }
}
