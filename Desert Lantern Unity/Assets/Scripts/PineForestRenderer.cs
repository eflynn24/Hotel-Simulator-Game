using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    public sealed class PineForestRenderer : MonoBehaviour
    {
        private const string ResourceRoot = "Forest/PineHaven/";
        private const float DetailedTreeRange = 16f;
        private const float RegionTileSize = 50f;
        private const float RegionCullDistance = 240f;
        private const int MaximumInstancesPerDraw = 1023;
        private readonly Dictionary<string, List<MeshPart>> prototypes = new();
        private readonly Dictionary<string, List<DetailVariant>> detailedTrees = new();
        private readonly Dictionary<Vector2Int, ForestRegion> regions = new();
        private readonly List<ForestRegion> orderedRegions = new();
        private readonly Dictionary<int, Material> instancedMaterials = new();
        private readonly Dictionary<int, Material> adaptedMaterials = new();
        private readonly Dictionary<string, float> prototypeHeights = new();
        private GameObject prototypeLibrary;
        private Vector3 lastLodCameraPosition = new(float.PositiveInfinity, 0f, 0f);
        private Transform regionsRoot;
        private int cameraRenderCallbackCount;
        private int lastDrawFrame = -1;
        private int lastDrawCameraId;

        public int AuthoredInstanceCount { get; private set; }
        public int DrawGroupCount
        {
            get
            {
                int count = 0;
                foreach (ForestRegion region in orderedRegions)
                    count += region.fixedGroups.Count + region.lowTreeGroups.Count + region.highTreeGroups.Count;
                return count;
            }
        }
        public Vector3 BenchmarkCameraPosition { get; private set; }
        public Quaternion BenchmarkCameraRotation { get; private set; }
        public float BenchmarkCameraFieldOfView { get; private set; }
        public int RegionCount => orderedRegions.Count;
        private MeshCollider groundCollider;

        public void LogDebugSnapshot()
        {
            int treeCount = 0;
            foreach (ForestRegion region in orderedRegions)
                treeCount += region.trees.Count;
            Camera camera = Camera.main;
            Debug.Log($"PineForest runtime: placements={AuthoredInstanceCount}, regions={RegionCount}, " +
                $"drawGroups={DrawGroupCount}, detailedTreePlacements={treeCount}, " +
                $"camera={(camera != null ? camera.transform.position.ToString() : "missing")}, " +
                $"terrainCollider={(groundCollider != null ? groundCollider.sharedMesh?.name : "missing")}, " +
                $"materials={instancedMaterials.Count}, prototypes={prototypes.Count}, " +
                $"active={isActiveAndEnabled}, renderCallbacks={cameraRenderCallbackCount}.");
            foreach (ForestRegion region in orderedRegions)
                Debug.Log($"PineForest region {region.coordinates}: fixed={region.fixedGroups.Count}, " +
                    $"low={region.lowTreeGroups.Count}, high={region.highTreeGroups.Count}, " +
                    $"trees={region.trees.Count}, bounds={region.bounds}.");
        }

        private void OnEnable() => Camera.onPreRender += RenderForCamera;

        private void OnDisable() => Camera.onPreRender -= RenderForCamera;

        public void Build(Transform environmentRoot, bool addNavigationCollider,
            Bounds? clearingArea = null, float clearingHeight = .28f, float clearingFeather = 12f)
        {
            GameObject terrainPrefab = LoadForestAsset("forest_terrain");
            GameObject terrain = Instantiate(terrainPrefab, environmentRoot, false);
            terrain.name = "Poly Haven terrain, path, river and hand-placed forest floor";
            if (clearingArea.HasValue)
                GradeTerrain(terrain, clearingArea.Value, clearingHeight, clearingFeather);
            AdaptRenderers(terrain);
            if (addNavigationCollider)
                groundCollider = AddTerrainNavigationCollider(terrain);

            GameObject handPlacedPrefab = Resources.Load<GameObject>(ResourceRoot + "forest_hand_placed_assets");
            if (handPlacedPrefab != null)
            {
                GameObject handPlaced = Instantiate(handPlacedPrefab, environmentRoot, false);
                handPlaced.name = "Poly Haven hand-placed ruins and rock groups";
                AdaptRenderers(handPlaced);
            }

            TextAsset placementsAsset = Resources.Load<TextAsset>(ResourceRoot + "forest_placements");
            if (placementsAsset == null)
                throw new InvalidOperationException("The evaluated Poly Haven forest placements are missing.");
            ForestPlacementFile data = JsonUtility.FromJson<ForestPlacementFile>(placementsAsset.text);
            if (data == null || data.placements == null || data.placements.Length == 0)
                throw new InvalidOperationException("The evaluated Poly Haven forest placement file is empty.");
            AuthoredInstanceCount = data.instanceCount;
            if (data.benchmarkCamera != null)
            {
                float[] position = data.benchmarkCamera.position;
                float[] rotation = data.benchmarkCamera.rotation;
                BenchmarkCameraPosition = new Vector3(position[0], position[1], position[2]);
                BenchmarkCameraRotation = new Quaternion(rotation[0], rotation[1], rotation[2], rotation[3]);
                BenchmarkCameraFieldOfView = data.benchmarkCamera.fieldOfViewDegrees;
            }
            foreach (ForestPrototypeSize size in data.prototypeHeights)
                prototypeHeights[size.name] = size.height;

            prototypeLibrary = Instantiate(LoadForestAsset("PineForestPrototypes"), environmentRoot, false);
            prototypeLibrary.name = "Shared evaluated forest mesh library";
            prototypeLibrary.SetActive(false);
            CollectPrototypeMeshes(data.prototypeNames);
            LoadDetailedTrees(environmentRoot);
            regionsRoot = new GameObject("Poly Haven forest regions · 50m tiles").transform;
            regionsRoot.SetParent(environmentRoot, false);
            PlaceAuthoredInstances(data.placements, clearingArea);
            foreach (ForestRegion region in orderedRegions)
                PrepareGroups(region.fixedGroups, region.anchor.localToWorldMatrix);
        }

        private static GameObject LoadForestAsset(string name)
        {
            GameObject asset = Resources.Load<GameObject>(ResourceRoot + name);
            if (asset == null)
                throw new InvalidOperationException($"The Poly Haven runtime asset {name} is missing from Resources.");
            return asset;
        }

        private static void GradeTerrain(GameObject terrain, Bounds clearing, float height, float feather)
        {
            foreach (MeshFilter filter in terrain.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.EndsWith("terrain_main", StringComparison.OrdinalIgnoreCase) ||
                    filter.sharedMesh == null)
                    continue;
                Mesh graded = Instantiate(filter.sharedMesh);
                graded.name = filter.sharedMesh.name + " · motel clearing grade";
                Vector3[] vertices = graded.vertices;
                float blendWidth = Mathf.Max(.1f, feather);
                for (int index = 0; index < vertices.Length; index++)
                {
                    Vector3 world = filter.transform.TransformPoint(vertices[index]);
                    float dx = Mathf.Max(0f, Mathf.Abs(world.x - clearing.center.x) - clearing.extents.x);
                    float dz = Mathf.Max(0f, Mathf.Abs(world.z - clearing.center.z) - clearing.extents.z);
                    float distance = Mathf.Max(dx, dz);
                    if (distance >= blendWidth)
                        continue;
                    float blend = Mathf.SmoothStep(0f, 1f, distance / blendWidth);
                    world.y = Mathf.Lerp(height, world.y, blend);
                    vertices[index] = filter.transform.InverseTransformPoint(world);
                }
                graded.vertices = vertices;
                graded.RecalculateNormals();
                graded.RecalculateBounds();
                filter.sharedMesh = graded;
                break;
            }
        }

        private void AdaptRenderers(GameObject root)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                Material[] source = renderer.sharedMaterials;
                for (int index = 0; index < source.Length; index++)
                    source[index] = AdaptMaterial(source[index]);
                renderer.sharedMaterials = source;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
        }

        private Material AdaptMaterial(Material source)
        {
            if (source == null)
                return null;
            int id = source.GetInstanceID();
            if (adaptedMaterials.TryGetValue(id, out Material cached))
                return cached;
            Shader standard = Shader.Find("Standard");
            if (standard == null || source.shader == standard)
                return adaptedMaterials[id] = source;
            var material = new Material(standard) { name = "Pine Haven · " + source.name };
            Texture albedo = source.mainTexture;
            material.mainTexture = albedo;
            material.mainTextureScale = source.mainTextureScale;
            material.mainTextureOffset = source.mainTextureOffset;
            material.color = source.HasProperty("_Color") ? source.color : Color.white;
            if (source.HasProperty("_BumpMap"))
            {
                material.SetTexture("_BumpMap", source.GetTexture("_BumpMap"));
                if (source.GetTexture("_BumpMap") != null)
                {
                    material.EnableKeyword("_NORMALMAP");
                    material.SetFloat("_BumpScale", source.GetFloat("_BumpScale"));
                }
            }
            bool foliage = source.name.IndexOf("fern", StringComparison.OrdinalIgnoreCase) >= 0 ||
                source.name.IndexOf("twig", StringComparison.OrdinalIgnoreCase) >= 0 ||
                source.name.IndexOf("needle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (albedo != null && albedo.name.IndexOf("alpha", StringComparison.OrdinalIgnoreCase) >= 0);
            bool water = source.name.IndexOf("river", StringComparison.OrdinalIgnoreCase) >= 0;
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Glossiness", water ? .68f : .2f);
            if (foliage)
            {
                material.SetFloat("_Mode", 1f);
                material.SetFloat("_Cutoff", .16f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.renderQueue = 2450;
            }
            adaptedMaterials[id] = material;
            return material;
        }

        private static MeshCollider AddTerrainNavigationCollider(GameObject terrain)
        {
            foreach (MeshFilter filter in terrain.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!filter.name.EndsWith("terrain_main", StringComparison.OrdinalIgnoreCase) ||
                    filter.sharedMesh == null)
                    continue;
                MeshCollider collider = filter.GetComponent<MeshCollider>();
                if (collider == null)
                    collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
                filter.gameObject.layer = 9;
                return collider;
            }
            return null;
        }

        public bool TryGetGroundHeight(float x, float z, out float height)
        {
            if (groundCollider != null)
            {
                Ray ray = new(new Vector3(x, 100f, z), Vector3.down);
                if (groundCollider.Raycast(ray, out RaycastHit hit, 200f))
                {
                    height = hit.point.y;
                    return true;
                }
            }
            height = 0f;
            return false;
        }

        private void CollectPrototypeMeshes(string[] prototypeNames)
        {
            var names = new HashSet<string>(prototypeNames);
            foreach (MeshFilter filter in prototypeLibrary.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                string prototypeName = ResolvePrototypeName(filter, names);
                if (string.IsNullOrEmpty(prototypeName))
                    continue;
                if (!prototypes.TryGetValue(prototypeName, out List<MeshPart> parts))
                {
                    parts = new List<MeshPart>();
                    prototypes.Add(prototypeName, parts);
                }
                Material[] materials = filter.GetComponent<MeshRenderer>()?.sharedMaterials ?? Array.Empty<Material>();
                int submeshCount = Mathf.Min(mesh.subMeshCount, materials.Length);
                Matrix4x4 localMatrix = prototypeLibrary.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                for (int submesh = 0; submesh < submeshCount; submesh++)
                {
                    Material material = SharedInstancedMaterial(materials[submesh]);
                    if (material == null)
                        continue;
                    parts.Add(new MeshPart(mesh, submesh, material, localMatrix));
                }
            }
        }

        private static string ResolvePrototypeName(MeshFilter filter, HashSet<string> names)
        {
            foreach (Transform child in filter.GetComponentsInParent<Transform>(true))
            {
                const string sourcePrefix = "PFProto_";
                if (!child.name.StartsWith(sourcePrefix, StringComparison.Ordinal))
                    continue;
                string sourceName = child.name.Substring(sourcePrefix.Length);
                if (names.Contains(sourceName))
                    return sourceName;
            }
            string meshName = filter.sharedMesh.name;
            const string sourcePrefixForMesh = "PFProto_";
            const string exportedSuffix = "_Mesh";
            if (meshName.StartsWith(sourcePrefixForMesh, StringComparison.Ordinal) &&
                meshName.EndsWith(exportedSuffix, StringComparison.Ordinal))
            {
                string sourceName = meshName.Substring(sourcePrefixForMesh.Length,
                    meshName.Length - sourcePrefixForMesh.Length - exportedSuffix.Length);
                if (names.Contains(sourceName))
                    return sourceName;
            }
            return names.Contains(filter.name) ? filter.name : null;
        }

        private Material SharedInstancedMaterial(Material source)
        {
            if (source == null)
                return null;
            int sourceId = source.GetInstanceID();
            if (instancedMaterials.TryGetValue(sourceId, out Material cached))
                return cached;
            Material adapted = AdaptMaterial(source);
            Material material = new(adapted) { enableInstancing = true };
            material.name = source.name + " · forest instanced";
            material.hideFlags = HideFlags.DontSave;
            instancedMaterials.Add(sourceId, material);
            return material;
        }

        private void LoadDetailedTrees(Transform environmentRoot)
        {
            AddDetailedTreeFamily("fir_proxy_small", "fir_saplings_near");
            AddDetailedTreeFamily("fir_proxy_medium", "fir_trees_near");
            AddDetailedTreeFamily("fir_proxy_large", "fir_trees_near");
            AddDetailedTreeFamily("pine_proxy_small", "pine_saplings_near");
            AddDetailedTreeFamily("pine_proxy_medium", "Pines/pine_02_near");
            AddDetailedTreeFamily("pine_proxy_large", "Pines/pine_03_near");
        }

        private void AddDetailedTreeFamily(string proxyName, string resource)
        {
            GameObject model = LoadForestAsset(resource);
            var temporary = Instantiate(model, transform, false);
            temporary.name = "LOD source " + resource;
            temporary.SetActive(false);
            Transform[] variants = new Transform[temporary.transform.childCount];
            if (variants.Length == 0)
                variants = new[] { temporary.transform };
            else
                for (int index = 0; index < variants.Length; index++)
                    variants[index] = temporary.transform.GetChild(index);

            var family = new List<DetailVariant>(variants.Length);
            foreach (Transform variant in variants)
            {
                MeshFilter[] filters = variant.GetComponentsInChildren<MeshFilter>(true);
                var parts = new List<MeshPart>();
                Bounds bounds = new Bounds();
                bool hasBounds = false;
                foreach (Renderer renderer in variant.GetComponentsInChildren<Renderer>(true))
                {
                    if (!hasBounds)
                    {
                        bounds = renderer.bounds;
                        hasBounds = true;
                    }
                    else
                        bounds.Encapsulate(renderer.bounds);
                }
                if (!hasBounds || bounds.size.y <= .01f)
                    continue;
                foreach (MeshFilter filter in filters)
                {
                    Mesh mesh = filter.sharedMesh;
                    if (mesh == null)
                        continue;
                    Material[] materials = filter.GetComponent<MeshRenderer>()?.sharedMaterials ?? Array.Empty<Material>();
                    int submeshCount = Mathf.Min(mesh.subMeshCount, materials.Length);
                    Matrix4x4 localMatrix = temporary.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                    for (int submesh = 0; submesh < submeshCount; submesh++)
                    {
                        Material material = SharedInstancedMaterial(materials[submesh]);
                        if (material != null)
                            parts.Add(new MeshPart(mesh, submesh, material, localMatrix));
                    }
                }
                if (parts.Count > 0)
                    family.Add(new DetailVariant(parts, bounds.min.y, bounds.size.y));
            }
            if (family.Count == 0)
            {
                Debug.LogWarning($"No detailed tree meshes were found in {resource}.");
                return;
            }
            detailedTrees[proxyName] = family;
        }

        private void PlaceAuthoredInstances(ForestPlacement[] placements, Bounds? clearingArea)
        {
            foreach (ForestPlacement placement in placements)
            {
                if (!prototypes.TryGetValue(placement.i, out List<MeshPart> parts))
                    throw new InvalidOperationException($"The forest mesh library does not contain {placement.i}.");
                Vector3 position = new(placement.p[0], placement.p[1], placement.p[2]);
                if (clearingArea.HasValue)
                {
                    Bounds clearing = clearingArea.Value;
                    if (Mathf.Abs(position.x - clearing.center.x) <= clearing.extents.x &&
                        Mathf.Abs(position.z - clearing.center.z) <= clearing.extents.z)
                        continue;
                }
                Quaternion rotation = new(placement.r[0], placement.r[1], placement.r[2], placement.r[3]);
                Vector3 scale = new(placement.s[0], placement.s[1], placement.s[2]);
                Matrix4x4 placementMatrix = Matrix4x4.TRS(position, rotation, scale);
                Vector2Int coordinates = placement.t != null && placement.t.Length >= 2
                    ? new Vector2Int(placement.t[0], placement.t[1])
                    : new Vector2Int(Mathf.FloorToInt((position.x + 110f) / RegionTileSize),
                        Mathf.FloorToInt((position.z + 110f) / RegionTileSize));
                ForestRegion region = GetOrCreateRegion(coordinates);
                Matrix4x4 regionLocalMatrix = region.anchor.worldToLocalMatrix * placementMatrix;
                if (detailedTrees.TryGetValue(placement.i, out List<DetailVariant> family))
                {
                    int seed = Mathf.Abs(Mathf.RoundToInt(position.x * 113f + position.z * 357f));
                    DetailVariant variant = family[seed % family.Count];
                    float expectedHeight = prototypeHeights.TryGetValue(placement.i, out float height)
                        ? height
                        : variant.height;
                    region.trees.Add(new TreePlacement(placement.i,
                        region.anchor.InverseTransformPoint(position), rotation, scale,
                        regionLocalMatrix, variant, expectedHeight));
                    continue;
                }
                AddPrototypeParts(region.fixedGroups, placement.i, parts, regionLocalMatrix);
            }
        }

        private ForestRegion GetOrCreateRegion(Vector2Int coordinates)
        {
            if (regions.TryGetValue(coordinates, out ForestRegion existing))
                return existing;
            var tile = new GameObject($"Forest region [{coordinates.x},{coordinates.y}]");
            tile.transform.SetParent(regionsRoot, false);
            tile.transform.localPosition = new Vector3(coordinates.x * RegionTileSize - 85f, 0f,
                coordinates.y * RegionTileSize - 85f);
            var region = new ForestRegion(coordinates, tile.transform,
                new Bounds(tile.transform.position + Vector3.up * 2f,
                    new Vector3(RegionTileSize, 80f, RegionTileSize)));
            regions.Add(coordinates, region);
            orderedRegions.Add(region);
            return region;
        }

        private static void AddPrototypeParts(Dictionary<string, DrawGroup> groups,
            string name, List<MeshPart> parts, Matrix4x4 rootMatrix)
        {
            foreach (MeshPart part in parts)
            {
                string key = GroupKey(name, part);
                if (!groups.TryGetValue(key, out DrawGroup group))
                {
                    group = new DrawGroup(part.mesh, part.submesh, part.material);
                    groups.Add(key, group);
                }
                group.Add(rootMatrix * part.localMatrix);
            }
        }

        private static void PrepareGroups(Dictionary<string, DrawGroup> groups, Matrix4x4 localToWorld)
        {
            foreach (DrawGroup group in groups.Values)
                group.Prepare(localToWorld);
        }

        public void PrepareForCamera(Camera camera)
        {
            if (camera == null)
                return;
            if ((camera.transform.position - lastLodCameraPosition).sqrMagnitude > 4f)
            {
                foreach (ForestRegion region in orderedRegions)
                    RebuildTreeLodGroups(region, camera.transform.position);
                lastLodCameraPosition = camera.transform.position;
            }
        }

        private void LateUpdate() => RenderForCamera(Camera.main);

        public void RenderForCamera(Camera camera)
        {
            if (!isActiveAndEnabled || camera == null || orderedRegions.Count == 0)
                return;
            int cameraId = camera.GetInstanceID();
            if (lastDrawFrame == Time.frameCount && lastDrawCameraId == cameraId)
                return;
            lastDrawFrame = Time.frameCount;
            lastDrawCameraId = cameraId;
            PrepareForCamera(camera);
            cameraRenderCallbackCount++;
            Plane[] frustum = GeometryUtility.CalculateFrustumPlanes(camera);
            float cullDistanceSquared = RegionCullDistance * RegionCullDistance;
            foreach (ForestRegion region in orderedRegions)
            {
                if (region.bounds.SqrDistance(camera.transform.position) > cullDistanceSquared ||
                    !GeometryUtility.TestPlanesAABB(frustum, region.bounds))
                    continue;
                DrawGroups(region.fixedGroups, camera);
                DrawGroups(region.lowTreeGroups, camera);
                DrawGroups(region.highTreeGroups, camera);
            }
        }

        private void RebuildTreeLodGroups(ForestRegion region, Vector3 cameraPosition)
        {
            region.lowTreeGroups.Clear();
            region.highTreeGroups.Clear();
            float rangeSquared = DetailedTreeRange * DetailedTreeRange;
            foreach (TreePlacement tree in region.trees)
            {
                Vector3 worldPosition = region.anchor.TransformPoint(tree.position);
                bool useDetailedModel = (worldPosition - cameraPosition).sqrMagnitude <= rangeSquared;
                if (!useDetailedModel)
                {
                    AddPrototypeParts(region.lowTreeGroups, tree.source, prototypes[tree.source], tree.placementMatrix);
                    continue;
                }

                float modelScale = tree.expectedHeight / tree.detail.height;
                Vector3 adjustedPosition = tree.position + tree.rotation *
                    (Vector3.up * (-tree.detail.minimumHeight * modelScale * tree.scale.y));
                Vector3 adjustedScale = tree.scale * modelScale;
                Matrix4x4 detailedRoot = Matrix4x4.TRS(adjustedPosition, tree.rotation, adjustedScale);
                AddPrototypeParts(region.highTreeGroups, tree.source, tree.detail.parts, detailedRoot);
            }
            PrepareGroups(region.lowTreeGroups, region.anchor.localToWorldMatrix);
            PrepareGroups(region.highTreeGroups, region.anchor.localToWorldMatrix);
        }

        private static void DrawGroups(Dictionary<string, DrawGroup> groups, Camera camera)
        {
            foreach (DrawGroup group in groups.Values)
            {
                if (group.batches == null)
                    continue;
                foreach (Matrix4x4[] batch in group.batches)
                {
                    Graphics.DrawMeshInstanced(group.mesh, group.submesh, group.material,
                        batch, batch.Length, null, ShadowCastingMode.On, true,
                        0, camera, LightProbeUsage.BlendProbes);
                }
            }
        }

        private static string GroupKey(string name, MeshPart part)
        {
            return name + ":" + part.mesh.GetInstanceID() + ":" + part.submesh + ":" +
                part.material.GetInstanceID();
        }

        [Serializable]
        private sealed class ForestPlacementFile
        {
            public int instanceCount;
            public ForestCamera benchmarkCamera;
            public string[] prototypeNames;
            public ForestPrototypeSize[] prototypeHeights;
            public ForestPlacement[] placements;
        }

        [Serializable]
        private sealed class ForestCamera
        {
            public float[] position;
            public float[] rotation;
            public float fieldOfViewDegrees;
        }

        [Serializable]
        private sealed class ForestPrototypeSize
        {
            public string name;
            public float height;
        }

        [Serializable]
        private sealed class ForestPlacement
        {
            public string i;
            public float[] p;
            public float[] r;
            public float[] s;
            public int[] t;
        }

        private sealed class ForestRegion
        {
            public readonly Vector2Int coordinates;
            public readonly Transform anchor;
            public readonly Bounds bounds;
            public readonly Dictionary<string, DrawGroup> fixedGroups = new();
            public readonly Dictionary<string, DrawGroup> lowTreeGroups = new();
            public readonly Dictionary<string, DrawGroup> highTreeGroups = new();
            public readonly List<TreePlacement> trees = new();

            public ForestRegion(Vector2Int coordinates, Transform anchor, Bounds bounds)
            {
                this.coordinates = coordinates;
                this.anchor = anchor;
                this.bounds = bounds;
            }
        }

        private sealed class MeshPart
        {
            public readonly Mesh mesh;
            public readonly int submesh;
            public readonly Material material;
            public readonly Matrix4x4 localMatrix;

            public MeshPart(Mesh mesh, int submesh, Material material, Matrix4x4 localMatrix)
            {
                this.mesh = mesh;
                this.submesh = submesh;
                this.material = material;
                this.localMatrix = localMatrix;
            }
        }

        private sealed class DrawGroup
        {
            public readonly Mesh mesh;
            public readonly int submesh;
            public readonly Material material;
            private readonly List<Matrix4x4> pending = new();
            public Matrix4x4[][] batches;

            public DrawGroup(Mesh mesh, int submesh, Material material)
            {
                this.mesh = mesh;
                this.submesh = submesh;
                this.material = material;
            }

            public void Add(Matrix4x4 matrix) => pending.Add(matrix);

            public void Prepare(Matrix4x4 localToWorld)
            {
                int batchCount = (pending.Count + MaximumInstancesPerDraw - 1) / MaximumInstancesPerDraw;
                batches = new Matrix4x4[batchCount][];
                for (int batch = 0; batch < batchCount; batch++)
                {
                    int offset = batch * MaximumInstancesPerDraw;
                    int count = Mathf.Min(MaximumInstancesPerDraw, pending.Count - offset);
                    batches[batch] = new Matrix4x4[count];
                    for (int index = 0; index < count; index++)
                        batches[batch][index] = localToWorld * pending[offset + index];
                }
                pending.Clear();
            }
        }

        private sealed class DetailVariant
        {
            public readonly List<MeshPart> parts;
            public readonly float minimumHeight;
            public readonly float height;

            public DetailVariant(List<MeshPart> parts, float minimumHeight, float height)
            {
                this.parts = parts;
                this.minimumHeight = minimumHeight;
                this.height = height;
            }
        }

        private sealed class TreePlacement
        {
            public readonly string source;
            public readonly Vector3 position;
            public readonly Quaternion rotation;
            public readonly Vector3 scale;
            public readonly Matrix4x4 placementMatrix;
            public readonly DetailVariant detail;
            public readonly float expectedHeight;

            public TreePlacement(string source, Vector3 position, Quaternion rotation, Vector3 scale,
                Matrix4x4 placementMatrix, DetailVariant detail, float expectedHeight)
            {
                this.source = source;
                this.position = position;
                this.rotation = rotation;
                this.scale = scale;
                this.placementMatrix = placementMatrix;
                this.detail = detail;
                this.expectedHeight = expectedHeight;
            }
        }
    }
}
