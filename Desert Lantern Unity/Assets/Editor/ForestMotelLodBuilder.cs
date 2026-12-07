using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern.Editor
{
    internal static class ForestMotelLodBuilder
    {
        public static void Prepare()
        {
            System.IO.Directory.CreateDirectory("Assets/ForestMotel/Meshes");
            foreach (string species in new[] { "spruce", "scots-pine", "fir" })
            {
                string path = $"Assets/ForestMotel/Prefabs/Conifer-{species}.prefab";
                string modelPath = $"Assets/ForestMotel/Source/Conifers/nature-tree-conifer-kit_tree-{species}.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
                bool readable = importer.isReadable;
                if (!readable) { importer.isReadable = true; importer.SaveAndReimport(); }
                GameObject tree = PrefabUtility.LoadPrefabContents(path);
                var previous = tree.transform.Find("LOD1");
                if (previous != null) Object.DestroyImmediate(previous.gameObject);
                var near = tree.GetComponentsInChildren<MeshRenderer>();
                var far = new List<Renderer>();
                var distant = new GameObject("LOD1").transform;
                distant.SetParent(tree.transform, false);
                int fullCount = 0, reducedCount = 0;
                foreach (var renderer in near)
                {
                    var source = renderer.GetComponent<MeshFilter>().sharedMesh;
                    bool leaf = false;
                    foreach (Material mat in renderer.sharedMaterials)
                        if (mat.name.Contains("Foliage"))
                        {
                            leaf = true;
                            mat.shader = Shader.Find("Forest Motel/Foliage");
                            mat.color = new Color(.86f,.92f,.85f);
                            mat.SetFloat("_Glossiness", .08f);
                            mat.enableInstancing = true;
                            EditorUtility.SetDirty(mat);
                        }
                    Mesh mesh = leaf ? ThinLeafCards(source) : source;
                    if (leaf)
                    {
                        string meshPath = $"Assets/ForestMotel/Meshes/{species}-Foliage-LOD1.asset";
                        var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                        if (existing == null) AssetDatabase.CreateAsset(mesh, meshPath);
                        else { EditorUtility.CopySerialized(mesh, existing); Object.DestroyImmediate(mesh); mesh = existing; }
                    }
                    fullCount += (int)source.GetIndexCount(0) / 3;
                    reducedCount += (int)mesh.GetIndexCount(0) / 3;
                    var child = new GameObject(renderer.name);
                    child.transform.SetParent(distant, false);
                    child.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                    child.transform.localScale = renderer.transform.lossyScale;
                    // The source kit is metres, with unit scale at every renderer.
                    child.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var output = child.AddComponent<MeshRenderer>();
                    output.sharedMaterials = renderer.sharedMaterials;
                    output.shadowCastingMode = ShadowCastingMode.Off;
                    output.receiveShadows = true;
                    far.Add(output);
                }
                if (!tree.TryGetComponent(out LODGroup group)) group = tree.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(.28f, near), new LOD(.085f, far.ToArray()) });
                group.RecalculateBounds();
                if (!tree.TryGetComponent(out CapsuleCollider capsule)) capsule = tree.AddComponent<CapsuleCollider>();
                capsule.center = new Vector3(0,4,0);
                capsule.height = 8;
                capsule.radius = .28f;
                tree.layer = 8;
                PrefabUtility.SaveAsPrefabAsset(tree, path);
                PrefabUtility.UnloadPrefabContents(tree);
                if (!readable) { importer.isReadable = false; importer.SaveAndReimport(); }
                Debug.Log($"FOREST_LOD {species} triangles={fullCount} distant={reducedCount}");
            }
        }

        // Leaf cards are disconnected components in these authored meshes. Retain complete
        // cards at distance so texture UVs, silhouettes and branch geometry stay intact.
        private static Mesh ThinLeafCards(Mesh source)
        {
            int[] parent = new int[source.vertexCount];
            for (int i=0;i<parent.Length;i++) parent[i]=i;
            int Find(int x) { while (parent[x]!=x) { parent[x]=parent[parent[x]]; x=parent[x]; } return x; }
            var triangles = source.triangles;
            for (int i=0;i<triangles.Length;i+=3)
            {
                int a=Find(triangles[i]), b=Find(triangles[i+1]), c=Find(triangles[i+2]);
                parent[b]=a; parent[c]=a;
            }
            var ids = new Dictionary<int,int>();
            var result = new List<int>();
            for (int i=0;i<triangles.Length;i+=3)
            {
                int component=Find(triangles[i]);
                if (!ids.TryGetValue(component,out int id)) { id=ids.Count; ids.Add(component,id); }
                if (id%3==2) continue;
                result.Add(triangles[i]); result.Add(triangles[i+1]); result.Add(triangles[i+2]);
            }
            var mesh=Object.Instantiate(source);
            mesh.name=source.name+" complete leaf cards LOD1";
            mesh.triangles=result.ToArray();
            mesh.Optimize();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
