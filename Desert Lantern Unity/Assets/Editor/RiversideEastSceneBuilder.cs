using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;

namespace DesertLantern.Editor
{
    public static class RiversideEastSceneBuilder
    {
        private const string ForestAssets = "Assets/ForestMotel/";
        public const string ScenePath = "Assets/Scenes/RiversideEast.unity";
        public static string TilePath(int index) => $"Assets/Scenes/{ForestRegion.TileScene(index)}.unity";

        [MenuItem("Forest Motel/Build Riverside East Scene")]
        public static void Build()
        {
            TerrainData west = AssetDatabase.LoadAssetAtPath<TerrainData>(ForestAssets + "Terrain/ForestMotelTerrain.asset");
            if (west == null) throw new InvalidOperationException("Build the native forest terrain first.");
            for (int index = 0; index < ForestRegion.TileCount; index++)
                west = BuildTile(index, west);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Forest Motel/Rebuild Riverside Hotel Site")]
        public static void RebuildHotelSite()
        {
            int index = ForestRegion.TileAt(ForestRegion.Hotel.x);
            var west = AssetDatabase.LoadAssetAtPath<TerrainData>(
                ForestAssets + "Terrain/" + ForestRegion.TileScene(index - 1) + "Terrain.asset");
            BuildTile(index, west);
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Forest Motel/Rebuild Evergreen Lodge Site")]
        public static void RebuildEvergreenSite()
        {
            int index = ForestRegion.TileAt(EvergreenLayout.Origin.x);
            var west = AssetDatabase.LoadAssetAtPath<TerrainData>(
                ForestAssets + "Terrain/" + ForestRegion.TileScene(index - 1) + "Terrain.asset");
            BuildTile(index, west);
            AssetDatabase.SaveAssets();
        }

        private static TerrainData BuildTile(int index, TerrainData west)
        {
            string sceneName = ForestRegion.TileScene(index);
            string terrainPath = ForestAssets + "Terrain/" + sceneName + "Terrain.asset";
            float start = ForestRegion.TileStart(index);
            var data = AssetDatabase.LoadAssetAtPath<TerrainData>(terrainPath);
            if (data == null)
            {
                data = new TerrainData();
                AssetDatabase.CreateAsset(data, terrainPath);
            }

            var route = ForestLayout.Sample(ForestRegion.Highway, 3).FindAll(p => p.x > start - 40 && p.x < start + ForestRegion.TileWidth + 40);
            var entrance = ForestLayout.Sample(ForestRegion.HotelDrive, 2);
            var spur = ForestLayout.Sample(ForestRegion.OverlookDrive, 2);
            var lodge = ForestLayout.Sample(EvergreenLayout.Drive, 2);
            var upscale = ForestLayout.Sample(ForestRegion.UpscaleDrive, 2);
            var cityRoads = Array.ConvertAll(ForestRegion.CityRoads, road => ForestLayout.Sample(road, 2));
            float RoadDistance(float x, float z)
            {
                float distance = Mathf.Min(Mathf.Min(ForestLayout.Distance(route, x, z),
                    Mathf.Min(ForestLayout.Distance(entrance, x, z), ForestLayout.Distance(spur, x, z))),
                    Mathf.Min(ForestLayout.Distance(lodge, x, z), ForestLayout.Distance(upscale, x, z)));
                foreach (var cityRoad in cityRoads)
                    distance = Mathf.Min(distance, ForestLayout.Distance(cityRoad, x, z));
                return distance;
            }

            int resolution = west.heightmapResolution;
            data.heightmapResolution = resolution;
            data.alphamapResolution = 128;
            data.baseMapResolution = 256;
            data.size = west.size;
            data.terrainLayers = west.terrainLayers;
            var heights = new float[resolution, resolution];
            var seam = west.GetHeights(resolution - 1, 0, 1, resolution);
            var splats = new float[128, 128, west.terrainLayers.Length];
            for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                float wx = start + x * (data.size.x / (resolution - 1));
                float wz = -160f + z * (data.size.z / (resolution - 1));
                float noise = Mathf.PerlinNoise(wx * .009f, (wz + 490) * .012f);
                float hill = 1.3f + (noise - .42f) * 11f + Mathf.PerlinNoise(wx * .038f, wz * .029f) * 1.15f;
                float grade = 1.3f + .35f * Mathf.Sin(wx * .036f);
                float roadside = Mathf.Lerp(grade, hill, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5, 20, RoadDistance(wx, wz))));
                float clearing = RiversideHotelLayout.SiteEdge(wx, wz);
                float ground = Mathf.Lerp(ForestRegion.Hotel.y, roadside, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 14, clearing)));
                ground = Mathf.Lerp(EvergreenLayout.Origin.y, ground,
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 13, EvergreenLayout.SiteEdge(wx, wz))));
                ground = Mathf.Lerp(UpscaleHotelLayout.Origin.y, ground,
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 17, UpscaleHotelLayout.SiteEdge(wx, wz))));
                ground = Mathf.Lerp(ground, 1.25f,
                    1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 15, CityBusinessLayout.SiteEdge(wx, wz))));
                ground = Mathf.Lerp(ForestRegion.LakeCenter.y, ground,
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 18, ForestRegion.LakeSiteEdge(wx, wz))));
                heights[z, x] = index == 0
                    ? Mathf.Lerp(seam[z, 0], (ground + 3f) / data.size.y, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 22, wx - start)))
                    : (ground + 3f) / data.size.y;
            }
            data.SetHeights(0, 0, heights);
            for (int z = 0; z < 128; z++)
            for (int x = 0; x < 128; x++)
            {
                float drift = Mathf.PerlinNoise((x + 350) * .10f, (z + 55) * .09f);
                splats[z, x, 0] = .18f;
                splats[z, x, 1] = .49f * drift;
                splats[z, x, 2] = .82f - splats[z, x, 1];
            }
            data.SetAlphamaps(0, 0, splats);
            EditorUtility.SetDirty(data);

            Scene previous = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(previous.path))
                previous = EditorSceneManager.OpenScene("Assets/Scenes/ForestMotel.unity");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var root = new GameObject(sceneName);
            var tile = Terrain.CreateTerrainGameObject(data);
            tile.name = "Riverside East terrain";
            tile.layer = 9;
            tile.transform.SetParent(root.transform, false);
            tile.transform.position = new Vector3(start, -3, -160);
            var terrain = tile.GetComponent<Terrain>();
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 12;
            terrain.basemapDistance = 80;

            GameObject[] scenery = Array.ConvertAll(new[] { "Conifer-spruce", "Conifer-fir", "Conifer-scots-pine",
                "Fern-Lady", "Boulder-Oval", "Log-Felled" },
                name => AssetDatabase.LoadAssetAtPath<GameObject>(ForestAssets + "Prefabs/" + name + ".prefab"));
            var random = new System.Random(41882 + index);
            for (int ix = 0; ix < 4; ix++)
            for (int iz = 0; iz < 4; iz++)
            {
                var grove = new GameObject($"Woodland {ix},{iz}").transform;
                grove.SetParent(root.transform, false);
                for (int j = 0; j < (index == 0 ? 69 : 47); j++)
                {
                    float x = start + 1 + ix * 80 + (float)random.NextDouble() * 77;
                    float z = -159 + iz * 80 + (float)random.NextDouble() * 77;
                    if (RoadDistance(x, z) < 8 || RiversideHotelLayout.SiteEdge(x, z) < 5 ||
                        EvergreenLayout.SiteEdge(x, z) < 5 || UpscaleHotelLayout.SiteEdge(x, z) < 5 ||
                        CityBusinessLayout.SiteEdge(x, z) < 5 || ForestRegion.LakeSiteEdge(x, z) < 5)
                        continue;
                    int selection = j < (index == 0 ? 42 : 31) ? j % 3 : 3 + j % 3;
                    var prop = (GameObject)PrefabUtility.InstantiatePrefab(scenery[selection], scene);
                    prop.transform.SetParent(grove, false);
                    var point = new Vector3(x, 0, z);
                    point.y = terrain.SampleHeight(point) - 3;
                    prop.transform.SetPositionAndRotation(point, Quaternion.Euler(0, random.Next(360), 0));
                    prop.transform.localScale = Vector3.one * (.72f + (float)random.NextDouble() * .42f);
                    foreach (Renderer renderer in prop.GetComponentsInChildren<Renderer>())
                        renderer.shadowCastingMode = selection < 3 ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
            }
            EditorSceneManager.SaveScene(scene, TilePath(index));
            SceneManager.SetActiveScene(previous);
            EditorSceneManager.CloseScene(scene, true);
            if (Array.FindIndex(EditorBuildSettings.scenes, entry => entry.path == TilePath(index)) < 0)
            {
                var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes)
                    { new EditorBuildSettingsScene(TilePath(index), true) };
                EditorBuildSettings.scenes = scenes.ToArray();
            }
            return data;
        }
    }
}
