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
            Material shoulders = Surface(new Color32(91, 82, 64, 255), .76f, 30f, .12f);
            Material roadSurface = Surface(new Color32(53, 57, 54, 255), .48f, 24f, .14f);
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

            BuildTiledRoad("Forest road · through route", mainRoute, 10.2f, shoulders, false);
            BuildTiledRoad("Forest road · two lane pavement", mainRoute, 7.2f, roadSurface, true);
            BuildTiledRoad("Motel driveway · shoulder", driveway, 9.2f, shoulders, false);
            BuildTiledRoad("Motel driveway · pavement", driveway, 6.2f, roadSurface, true);
            BuildTiledCenterline("Forest road · dashed centerline", mainRoute, centerline);
            BuildTiledCenterline("Motel driveway · centerline", driveway, centerline);
        }

        private void BuildTiledRoad(string name, IReadOnlyList<Vector3> controls, float width,
            Material material, bool addCollider)
        {
            List<Vector3> samples = SampleForestSpline(controls, 2.25f);
            var tiles = new Dictionary<Vector2Int, RoadTileMesh>();
            for (int index = 0; index < samples.Count - 1; index++)
            {
                Vector3 start = samples[index];
                Vector3 end = samples[index + 1];
                Vector3 tangent = end - start;
                tangent.y = 0f;
                if (tangent.sqrMagnitude < .001f)
                    continue;
                tangent.Normalize();
                Vector3 side = new(-tangent.z, 0f, tangent.x);
                Vector3 aLeft = start + side * width * .5f;
                Vector3 aRight = start - side * width * .5f;
                Vector3 bLeft = end + side * width * .5f;
                Vector3 bRight = end - side * width * .5f;
                aLeft.y = RoadSurfaceHeight(aLeft);
                aRight.y = RoadSurfaceHeight(aRight);
                bLeft.y = RoadSurfaceHeight(bLeft);
                bRight.y = RoadSurfaceHeight(bRight);
                Vector3 midpoint = (start + end) * .5f;
                Vector2Int tile = RoadTileAt(midpoint);
                if (!tiles.TryGetValue(tile, out RoadTileMesh chunk))
                    tiles.Add(tile, chunk = new RoadTileMesh());
                AddRoadQuad(chunk, aLeft, aRight, bLeft, bRight, index * 2.25f);
            }
            CreateRoadTiles(name, tiles, material, addCollider);
        }

        private void BuildTiledCenterline(string name, IReadOnlyList<Vector3> controls, Material material)
        {
            List<Vector3> samples = SampleForestSpline(controls, 1.1f);
            var tiles = new Dictionary<Vector2Int, RoadTileMesh>();
            float distance = 0f;
            float nextDash = 0f;
            for (int index = 0; index < samples.Count - 1; index++)
            {
                Vector3 start = samples[index];
                Vector3 end = samples[index + 1];
                Vector3 delta = end - start;
                delta.y = 0f;
                float length = delta.magnitude;
                if (length < .001f)
                    continue;
                Vector3 direction = delta / length;
                while (nextDash < distance + length)
                {
                    float localStart = Mathf.Max(0f, nextDash - distance);
                    float localEnd = Mathf.Min(length, localStart + 3.1f);
                    if (localEnd - localStart > .15f)
                    {
                        Vector3 centerA = start + direction * localStart;
                        Vector3 centerB = start + direction * localEnd;
                        Vector3 side = new Vector3(-direction.z, 0f, direction.x) * .075f;
                        Vector3 aLeft = centerA + side;
                        Vector3 aRight = centerA - side;
                        Vector3 bLeft = centerB + side;
                        Vector3 bRight = centerB - side;
                        aLeft.y = RoadSurfaceHeight(aLeft) + .035f;
                        aRight.y = RoadSurfaceHeight(aRight) + .035f;
                        bLeft.y = RoadSurfaceHeight(bLeft) + .035f;
                        bRight.y = RoadSurfaceHeight(bRight) + .035f;
                        Vector2Int tile = RoadTileAt((centerA + centerB) * .5f);
                        if (!tiles.TryGetValue(tile, out RoadTileMesh chunk))
                            tiles.Add(tile, chunk = new RoadTileMesh());
                        AddRoadQuad(chunk, aLeft, aRight, bLeft, bRight, nextDash);
                    }
                    nextDash += 8.4f;
                }
                distance += length;
            }
            CreateRoadTiles(name, tiles, material, false);
        }

        private List<Vector3> SampleForestSpline(IReadOnlyList<Vector3> controls, float spacing)
        {
            var samples = new List<Vector3>();
            for (int segment = 0; segment < controls.Count - 1; segment++)
            {
                Vector3 p0 = controls[Mathf.Max(0, segment - 1)];
                Vector3 p1 = controls[segment];
                Vector3 p2 = controls[segment + 1];
                Vector3 p3 = controls[Mathf.Min(controls.Count - 1, segment + 2)];
                float estimateLength = Vector3.Distance(p1, p2);
                int steps = Mathf.Max(2, Mathf.CeilToInt(estimateLength / spacing));
                for (int step = 0; step < steps; step++)
                {
                    float t = step / (float)steps;
                    float t2 = t * t;
                    float t3 = t2 * t;
                    Vector3 point = .5f * ((2f * p1) + (-p0 + p2) * t +
                        (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                        (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
                    point.y = RoadSurfaceHeight(point);
                    samples.Add(point);
                }
            }
            Vector3 last = controls[controls.Count - 1];
            last.y = RoadSurfaceHeight(last);
            samples.Add(last);
            return samples;
        }

        private float RoadSurfaceHeight(Vector3 point)
        {
            if (pineForestRenderer != null && pineForestRenderer.TryGetGroundHeight(point.x, point.z, out float height))
                return height + .045f;
            return -.02f;
        }

        private static Vector2Int RoadTileAt(Vector3 point) => new(
            Mathf.FloorToInt((point.x + 110f) / 50f),
            Mathf.FloorToInt((point.z + 110f) / 50f));

        private void CreateRoadTiles(string name, Dictionary<Vector2Int, RoadTileMesh> tiles,
            Material material, bool addCollider)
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
                mesh.RecalculateBounds();
                meshes.Add(mesh);
                var tile = new GameObject($"{name} · region [{entry.Key.x},{entry.Key.y}]");
                tile.transform.SetParent(root, false);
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
            Vector3 leftEnd, Vector3 rightEnd, float distance)
        {
            int first = tile.vertices.Count;
            tile.vertices.Add(root.InverseTransformPoint(leftStart));
            tile.vertices.Add(root.InverseTransformPoint(rightStart));
            tile.vertices.Add(root.InverseTransformPoint(leftEnd));
            tile.vertices.Add(root.InverseTransformPoint(rightEnd));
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
