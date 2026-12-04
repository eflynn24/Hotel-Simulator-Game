using System;
using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Material forestTrunk;
        private Material forestCanopy;
        private Material forestCanopyLight;
        private Material forestMoss;
        private Material forestWater;

        private void BuildForestCounty()
        {
            forestTrunk = Surface(new Color32(65, 53, 43, 255), .72f, 18f, .23f, grainStretch: .34f);
            forestCanopy = Surface(new Color32(31, 65, 55, 255), .64f, 9f, .16f);
            forestCanopyLight = Surface(new Color32(62, 102, 76, 255), .57f, 8f, .18f);
            forestMoss = ExteriorFinish("ErodedRock", new Color32(77, 91, 72, 255), Vector2.one * .36f, .72f);
            forestWater = Surface(new Color32(39, 91, 96, 255), .12f, 6f, .62f);
            forestWater.SetFloat("_Metallic", .08f);

            // A shallow creek follows the natural low side of the property and gives
            // the motel a believable drainage boundary without changing circulation.
            Box("Forest creek", new Vector3(25.5f, -.12f, 8.4f), new Vector3(6.4f, .08f, 54f), forestWater);
            for (int rock = 0; rock < 18; rock++)
            {
                float z = -17f + rock * 3.1f;
                ScannedProp("WeatheredBoulder", new Vector3(22.1f + Mathf.Sin(rock * 1.7f) * .7f,
                    -.02f, z), Vector3.one * (.25f + (rock % 3) * .09f), rock * 29, .012f);
            }

            // Layered ridges conceal the old hard map edge and establish a county scale.
            var ridge = Surface(new Color32(49, 67, 57, 255), .76f, .32f);
            for (int index = 0; index < 12; index++)
            {
                float angle = (index * 31f + 8f) * Mathf.Deg2Rad;
                float distance = 58f + (index % 4) * 18f;
                Ridge(new Vector3(Mathf.Cos(angle) * distance, -.05f, Mathf.Sin(angle) * distance),
                    18f + (index % 3) * 7f, 16f + (index % 4) * 5f, ridge, 800 + index);
            }

            var random = new System.Random(7319);
            for (int index = 0; index < 52; index++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = 23f + (float)random.NextDouble() * 52f;
                Vector3 position = new Vector3(Mathf.Cos(angle) * distance, -.02f,
                    Mathf.Sin(angle) * distance);
                if (Mathf.Abs(position.z + 17f) < 4.3f || Mathf.Abs(position.x) < 18f && position.z > -4f)
                {
                    index--;
                    continue;
                }
                BuildEvergreen(position, .78f + (float)random.NextDouble() * .72f, index);
            }

            for (int index = 0; index < 24; index++)
            {
                float x = -20f + (index * 17.31f) % 58f;
                float z = -13f + (index * 9.17f) % 33f;
                if (Mathf.Abs(x) < 16f && z > -4f)
                    continue;
                BuildSapling(new Vector3(x, -.01f, z), .34f + (index % 4) * .08f, index);
            }

            // A safe, graded shoulder for the future vehicle route.
            Box("Forest road shoulder", new Vector3(0, -.02f, -14.05f), new Vector3(330f, .10f, 1.45f), forestMoss);
            for (int side = -1; side <= 1; side += 2)
            {
                for (int post = -12; post <= 12; post++)
                {
                    float x = post * 11.5f;
                    Cylinder("Roadside timber marker", new Vector3(x, .43f, -13.57f + side * .36f),
                        new Vector3(.055f, .86f, .055f), forestTrunk, SolidLayer);
                }
            }
        }

        private void BuildEvergreen(Vector3 position, float scale, int seed)
        {
            Transform tree = Node("Douglas fir", position);
            tree.localRotation = Quaternion.Euler(0f, seed * 37f % 360f, 0f);
            tree.localScale = Vector3.one * scale;
            GameObject trunk = Cylinder("Evergreen trunk", position + Vector3.up * 2.05f,
                new Vector3(.24f, 4.1f, .24f), forestTrunk);
            trunk.transform.SetParent(tree, true);
            trunk.transform.localPosition = Vector3.up * 2.05f;
            Transform[] foliage = new Transform[4];
            float[] heights = { 2.05f, 3.05f, 4.12f, 5.05f };
            for (int layer = 0; layer < foliage.Length; layer++)
            {
                float width = 2.4f - layer * .39f;
                GameObject branch = Sphere("Layered evergreen boughs", Vector3.up * heights[layer],
                    new Vector3(width, .92f - layer * .08f, width * .82f), layer % 3 == 0 ? forestCanopyLight : forestCanopy);
                branch.transform.SetParent(tree, true);
                foliage[layer] = branch.transform;
            }
            tree.gameObject.AddComponent<ForestWind>().Initialize(foliage, .7f + (seed % 5) * .08f);
        }

        private void BuildSapling(Vector3 position, float scale, int seed)
        {
            Transform sapling = Node("Forest sapling", position);
            sapling.localRotation = Quaternion.Euler(0f, seed * 53f % 360f, 0f);
            sapling.localScale = Vector3.one * scale;
            GameObject trunk = Cylinder("Sapling trunk", position + Vector3.up * .75f,
                new Vector3(.12f, 1.5f, .12f), forestTrunk);
            trunk.transform.SetParent(sapling, true);
            trunk.transform.localPosition = Vector3.up * .75f;
            for (int layer = 0; layer < 3; layer++)
            {
                float width = 1.15f - layer * .22f;
                GameObject branch = Sphere("Sapling boughs", Vector3.up * (1.05f + layer * .55f),
                    new Vector3(width, .52f, width * .80f), layer == 0 ? forestCanopyLight : forestCanopy);
                branch.transform.SetParent(sapling, true);
            }
        }

        private GameObject Sphere(string name, Vector3 position, Vector3 scale, Material material)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = name;
            sphere.layer = 0;
            sphere.transform.SetParent(root, false);
            sphere.transform.localPosition = position + roomBuildOffset;
            sphere.transform.localScale = scale;
            sphere.GetComponent<MeshRenderer>().sharedMaterial = material;
            UnityEngine.Object.Destroy(sphere.GetComponent<SphereCollider>());
            return sphere;
        }
    }

    internal sealed class ForestWind : MonoBehaviour
    {
        private Transform[] boughs;
        private float strength;
        private float phase;

        public void Initialize(Transform[] targets, float amount)
        {
            boughs = targets;
            strength = amount;
            phase = transform.position.x * .17f + transform.position.z * .09f;
        }

        private void Update()
        {
            if (boughs == null)
                return;
            float sway = Mathf.Sin(Time.time * .72f + phase) * strength;
            for (int index = 0; index < boughs.Length; index++)
                boughs[index].localRotation = Quaternion.Euler(sway * (index + 1) * .32f,
                    sway * .16f, -sway * (index + 1) * .22f);
        }
    }
}
