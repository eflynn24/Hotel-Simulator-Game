using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private static readonly Bounds MotelForestClearing =
            new Bounds(new Vector3(3f, 0f, -1f), new Vector3(82f, 80f, 60f));
        private PineForestRenderer pineForestRenderer;

        private void BuildPineHavenEnvironment()
        {
            GameObject forestRoot = new("Poly Haven Pine Forest · source scene composition");
            forestRoot.transform.SetParent(root, false);
            PineForestEnvironment renderDriver = forestRoot.AddComponent<PineForestEnvironment>();
            pineForestRenderer = forestRoot.AddComponent<PineForestRenderer>();
            // Exact evaluated source placements drive the forest. The motel site is
            // the only authored clearing; a graded feather eases the original hills
            // back into the untouched source terrain.
            pineForestRenderer.Build(forestRoot.transform, true, MotelForestClearing, -.04f, 13f);
            renderDriver.AttachForestRenderer(pineForestRenderer);
        }

        private void BuildForestRoadNetwork()
        {
            Material shoulders = nativeEnvironment != null ? nativeEnvironment.gravel : Surface(new Color32(91, 82, 64, 255), .76f, 30f, .12f);
            Material roadSurface = nativeEnvironment != null ? nativeEnvironment.asphalt : Surface(new Color32(53, 57, 54, 255), .48f, 24f, .14f);
            Material centerline = Surface(new Color32(213, 188, 112, 255), .54f, 16f, .21f);

            Vector3[] mainRoute =
            {
                new(-101f, 0f, -53f), new(-88f, 0f, -45f), new(-71f, 0f, -35f),
                new(-53f, 0f, -32f), new(-36f, 0f, -39f), new(-17f, 0f, -44f),
                new(2f, 0f, -40f), new(19f, 0f, -34f), new(38f, 0f, -31f),
                new(56f, 0f, -35f), new(74f, 0f, -43f), new(91f, 0f, -44f),
                new(103f, 0f, -38f)
            };
            Vector3[] driveway =
            {
                new(8.4f, 0f, -14.2f), new(12.7f, 0f, -20.3f),
                new(16.6f, 0f, -26.0f), new(13.8f, 0f, -31.0f),
                new(8.2f, 0f, -36.0f)
            };

            if (nativeForestWorld) { mainRoute = ForestLayout.Road; driveway = ForestLayout.Driveway; }

            BuildTiledRoad("Forest road · through route", mainRoute, 10.2f, shoulders, false);
            BuildTiledRoad("Forest road · two lane pavement", mainRoute, 7.2f, roadSurface, true);
            BuildTiledRoad("Motel driveway · shoulder", driveway, 9.2f, shoulders, false);
            BuildTiledRoad("Motel driveway · pavement", driveway, 6.2f, roadSurface, true);
            BuildTiledCenterline("Forest road · dashed centerline", mainRoute, centerline);
            Material edgePaint = Surface(new Color32(214, 217, 205, 255), .35f, 20f, .08f);
            BuildTiledCenterline("Forest road · left edge", mainRoute, edgePaint, -3.25f, true);
            BuildTiledCenterline("Forest road · right edge", mainRoute, edgePaint, 3.25f, true);
        }

        private readonly Dictionary<Terrain, List<Mesh>> regionalRoadMeshes = new();
        private Material regionalCenterPaint, regionalEdgePaint;

        public void BuildRegionalRoadNetwork(Terrain terrain)
        {
            Transform parent = terrain.transform.parent;
            int firstMesh = meshes.Count;
            BuildTiledRoad("Riverside Scenic Route · shoulder", ForestRegion.Highway, 10.2f, nativeEnvironment.gravel, false, terrain, parent);
            BuildTiledRoad("Riverside Scenic Route · pavement", ForestRegion.Highway, 7.2f, nativeEnvironment.asphalt, true, terrain, parent);
            BuildTiledRoad("Hotel entrance lane", ForestRegion.HotelDrive, 5.7f, nativeEnvironment.asphalt, true, terrain, parent);
            BuildTiledRoad("Evergreen entrance lane", EvergreenLayout.Drive, 7.25f, nativeEnvironment.asphalt, true, terrain, parent);
            BuildTiledRoad("Grand Evergreen entrance lane", ForestRegion.UpscaleDrive, 7.5f, nativeEnvironment.asphalt, true, terrain, parent);
            BuildTiledRoad("Overlook access road", ForestRegion.OverlookDrive, 5.4f, nativeEnvironment.gravel, true, terrain, parent);
            for (int index = 0; index < ForestRegion.CityRoads.Length; index++)
            {
                Vector3[] route = ForestRegion.CityRoads[index];
                float width = index == 0 ? 8.4f : 7.0f;
                BuildTiledRoad($"Evergreen County street {index + 1} · shoulder", route, width + 2.5f,
                    nativeEnvironment.gravel, false, terrain, parent);
                BuildTiledRoad($"Evergreen County street {index + 1} · pavement", route, width,
                    nativeEnvironment.asphalt, true, terrain, parent);
            }
            regionalCenterPaint ??= Surface(new Color32(213, 188, 112, 255), .54f, 16f, .21f);
            BuildTiledCenterline("Riverside Scenic Route · centerline", ForestRegion.Highway, regionalCenterPaint, terrain: terrain, parent: parent);
            BuildTiledCenterline("County Boulevard · centerline", ForestRegion.CityBoulevard, regionalCenterPaint, terrain: terrain, parent: parent);
            regionalEdgePaint ??= Surface(new Color32(214, 217, 205, 255), .35f, 20f, .08f);
            BuildTiledCenterline("Riverside Scenic Route · left edge", ForestRegion.Highway, regionalEdgePaint, -3.25f, true, terrain, parent);
            BuildTiledCenterline("Riverside Scenic Route · right edge", ForestRegion.Highway, regionalEdgePaint, 3.25f, true, terrain, parent);
            regionalRoadMeshes.Add(terrain, meshes.GetRange(firstMesh, meshes.Count - firstMesh));
        }

        public void BuildRegionalRoadFurniture(Terrain terrain)
        {
            var parent = terrain.transform.parent;
            var route = ForestLayout.Sample(ForestRegion.Highway, 45);
            for (int index = 1; index < route.Count; index += 2)
            {
                var point = route[index] + RoadSide(route, index) * 8.5f;
                if (!OwnsRoadSegment(terrain, point) || ForestRegion.NearJunction(point))
                    continue;
                Place("PowerPole", point, Vector3.one * .84f, 0);
            }

            var boulevard = ForestLayout.Sample(ForestRegion.CityBoulevard, 26);
            for (int index = 1; index < boulevard.Count; index += 3)
            {
                Vector3 point = boulevard[index] + RoadSide(boulevard, index) * 6.5f;
                if (!OwnsRoadSegment(terrain, point) || ForestRegion.NearJunction(point))
                    continue;
                Place("ParkingLight", point, new Vector3(.62f, .58f, .62f), 0);
            }

            if (!OwnsRoadSegment(terrain, ForestRegion.Hotel))
                return;
            for (int side = -1; side <= 1; side += 2)
                for (int row = 0; row < 2; row++)
                    Place("ParkingLight", ForestRegion.Hotel + new Vector3(side * 12, 0, -11 - row * 12),
                        new Vector3(.67f, .60f, .66f), side > 0 ? 180 : 0);

            void Place(string asset, Vector3 point, Vector3 scale, float heading)
            {
                point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
                var model = ExteriorModel(asset, point, scale, heading);
                model.SetParent(parent, true);
            }
        }

        public void ReleaseRegionalRoadNetwork(Terrain terrain)
        {
            if (!regionalRoadMeshes.Remove(terrain, out var ownedMeshes))
                return;
            foreach (Mesh mesh in ownedMeshes)
            {
                meshes.Remove(mesh);
                UnityEngine.Object.Destroy(mesh);
            }
        }

        private static bool OwnsRoadSegment(Terrain terrain, Vector3 point)
        {
            if (terrain == null) return true;
            Vector3 minimum = terrain.transform.position;
            Vector3 size = terrain.terrainData.size;
            return point.x >= minimum.x && point.x < minimum.x + size.x &&
                point.z >= minimum.z && point.z < minimum.z + size.z;
        }

        private void BuildTiledRoad(string name, IReadOnlyList<Vector3> controls, float width,
            Material material, bool addCollider, Terrain terrain = null, Transform parent = null)
        {
            List<Vector3> samples = ForestLayout.Sample(controls);
            var tiles = new Dictionary<Vector2Int, RoadTileMesh>();
            float distance = 0;
            float lift = addCollider ? .035f : 0;
            // Put the driveway just below the through pavement where the strips meet.
            if (ReferenceEquals(controls, ForestLayout.Driveway) ||
                ReferenceEquals(controls, ForestRegion.HotelDrive) || ReferenceEquals(controls, EvergreenLayout.Drive) ||
                ReferenceEquals(controls, ForestRegion.OverlookDrive) || ReferenceEquals(controls, ForestRegion.UpscaleDrive)) lift -= .009f;
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Vector3 start = samples[i], end = samples[i+1];
                Vector3 a = RoadSide(samples, i) * (width * .5f);
                Vector3 b = RoadSide(samples, i+1) * (width * .5f);
                if (OwnsRoadSegment(terrain, (start + end) * .5f))
                    AddRoadQuad(Tile(tiles, (start + end) * .5f), RoadPoint(start+a,lift,terrain),
                    RoadPoint(start-a,lift,terrain), RoadPoint(end+b,lift,terrain), RoadPoint(end-b,lift,terrain), distance, parent);
                distance += Vector3.Distance(start,end);
            }
            CreateRoadTiles(name, tiles, material, addCollider, parent);
        }

        private void BuildTiledCenterline(string name, IReadOnlyList<Vector3> controls, Material material,
            float offset = 0, bool continuous = false, Terrain terrain = null, Transform parent = null)
        {
            List<Vector3> samples = ForestLayout.Sample(controls, 1);
            var tiles = new Dictionary<Vector2Int, RoadTileMesh>();
            float distance = 0;
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Vector3 a = samples[i], b = samples[i+1];
                float length = Vector3.Distance(a,b);
                Vector3 left = RoadSide(samples,i), right = RoadSide(samples,i+1);
                Vector3 mid = (a + b) * .5f;
                bool junction = terrain != null ? ForestRegion.NearJunction(mid) :
                    nativeForestWorld && ForestLayout.DriveDistance(mid.x, mid.z) < 6f;
                if (OwnsRoadSegment(terrain, mid) && (!junction || offset < 0))
                {
                    if (continuous)
                        AddLine(a,b,left,right,offset,distance);
                    else
                    {
                        const float interval = 9, dashLength = 3.4f;
                        float dash = Mathf.Floor(distance/interval)*interval;
                        for (; dash < distance+length; dash+=interval)
                        {
                            float from = Mathf.Clamp01((dash-distance)/length);
                            float to = Mathf.Clamp01((dash+dashLength-distance)/length);
                            if (to <= from) continue;
                            AddLine(Vector3.Lerp(a,b,from), Vector3.Lerp(a,b,to),
                                Vector3.Lerp(left,right,from), Vector3.Lerp(left,right,to), 0, distance);
                        }
                    }
                }
                distance += length;
            }
            CreateRoadTiles(name, tiles, material, false, parent);

            void AddLine(Vector3 a, Vector3 b, Vector3 left, Vector3 right, float lateral, float travelled)
            {
                const float halfWidth = .065f, lift = .052f;
                AddRoadQuad(Tile(tiles,(a+b)*.5f), RoadPoint(a+left*(lateral+halfWidth),lift,terrain),
                    RoadPoint(a+left*(lateral-halfWidth),lift,terrain), RoadPoint(b+right*(lateral+halfWidth),lift,terrain),
                    RoadPoint(b+right*(lateral-halfWidth),lift,terrain), travelled, parent);
            }
        }

        private Vector3 RoadPoint(Vector3 point, float lift, Terrain terrain)
        {
            float surface = terrain == null ? RoadSurfaceHeight(point) : terrain.SampleHeight(point) + terrain.transform.position.y + .015f;
            point.y = surface + lift;
            return point;
        }

        private static Vector3 RoadSide(List<Vector3> points, int index)
        {
            Vector3 direction = points[Mathf.Min(index + 1, points.Count-1)] - points[Mathf.Max(0,index-1)];
            return new Vector3(-direction.z,0,direction.x).normalized;
        }

        private static RoadTileMesh Tile(Dictionary<Vector2Int, RoadTileMesh> tiles, Vector3 point)
        {
            Vector2Int key = RoadTileAt(point);
            if (!tiles.TryGetValue(key, out RoadTileMesh tile))
                tiles.Add(key, tile = new RoadTileMesh());
            return tile;
        }

        private float RoadSurfaceHeight(Vector3 point)
        {
            if (nativeEnvironment != null) return nativeEnvironment.Ground(point.x, point.z) + .015f;
            if (pineForestRenderer != null && pineForestRenderer.TryGetGroundHeight(point.x, point.z, out float height))
                return height + .045f;
            return -.02f;
        }

        private static Vector2Int RoadTileAt(Vector3 point) => new(
            Mathf.FloorToInt((point.x + 160f) / 80f),
            Mathf.FloorToInt((point.z + 160f) / 80f));

        private void CreateRoadTiles(string name, Dictionary<Vector2Int, RoadTileMesh> tiles,
            Material material, bool addCollider, Transform parent)
        {
            foreach (KeyValuePair<Vector2Int, RoadTileMesh> entry in tiles)
            {
                RoadTileMesh data = entry.Value;
                if (data.vertices.Count < 4)
                    continue;
                var mesh = new Mesh { name = name + " · mesh" };
                if (data.vertices.Count > 65000)
                    mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(data.vertices);
                mesh.SetUVs(0, data.uvs);
                mesh.SetTriangles(data.triangles, 0, true);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                meshes.Add(mesh);
                var tile = new GameObject($"{name} · region [{entry.Key.x},{entry.Key.y}]");
                tile.transform.SetParent(parent ?? root, false);
                tile.layer = GroundLayer;
                tile.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer renderer = tile.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                if (addCollider)
                    tile.AddComponent<MeshCollider>().sharedMesh = mesh;
            }
        }

        private void AddRoadQuad(RoadTileMesh tile, Vector3 leftStart, Vector3 rightStart,
            Vector3 leftEnd, Vector3 rightEnd, float distance, Transform parent)
        {
            Transform space = parent ?? root;
            int first = tile.vertices.Count;
            tile.vertices.Add(space.InverseTransformPoint(leftStart));
            tile.vertices.Add(space.InverseTransformPoint(rightStart));
            tile.vertices.Add(space.InverseTransformPoint(leftEnd));
            tile.vertices.Add(space.InverseTransformPoint(rightEnd));
            tile.uvs.Add(new Vector2(0f, distance));
            tile.uvs.Add(new Vector2(1f, distance));
            tile.uvs.Add(new Vector2(0f, distance + Vector3.Distance(leftStart, leftEnd)));
            tile.uvs.Add(new Vector2(1f, distance + Vector3.Distance(rightStart, rightEnd)));
            tile.triangles.Add(first);
            tile.triangles.Add(first + 2);
            tile.triangles.Add(first + 1);
            tile.triangles.Add(first + 1);
            tile.triangles.Add(first + 2);
            tile.triangles.Add(first + 3);
        }

        private sealed class RoadTileMesh
        {
            public readonly List<Vector3> vertices = new();
            public readonly List<Vector2> uvs = new();
            public readonly List<int> triangles = new();
        }
    }
}
