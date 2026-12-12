using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DesertLantern.Editor
{
    public static class LocomotionTestSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/LocomotionTest.unity";
        private const string MaterialFolder = "Assets/Scenes/LocomotionTestMaterials";
        private const int GroundLayer = 9;

        [MenuItem("Forest Motel/Build Locomotion Test Scene")]
        public static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "LocomotionTest";
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Scenes", "LocomotionTestMaterials");
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(116, 125, 124, 255);
            RenderSettings.ambientIntensity = .9f;

            Material floor = Material("Practice concrete", new Color32(107, 117, 113, 255));
            Material ramp = Material("Slope concrete", new Color32(132, 127, 112, 255));
            Material curb = Material("Curb concrete", new Color32(172, 163, 142, 255));
            Material stair = Material("Stair timber", new Color32(117, 81, 55, 255));
            Material marking = Material("Test lane marking", new Color32(224, 201, 143, 255));

            Block("Locomotion test ground", Vector3.down * .11f, new Vector3(31, .22f, 27), floor, GroundLayer);
            Block("Slope practice ramp", new Vector3(-7.3f, .96f, .5f), new Vector3(3.2f, .20f, 9.0f), ramp, GroundLayer)
                .transform.rotation = Quaternion.Euler(-12f, 0, 0);
            Block("Low curb", new Vector3(-2.6f, .09f, -.1f), new Vector3(2.8f, .18f, .65f), curb, GroundLayer);
            Block("High curb", new Vector3(-2.6f, .17f, 1.45f), new Vector3(2.8f, .34f, .65f), curb, GroundLayer);

            for (int i = 0; i < 7; i++)
            {
                float height = .10f + (i % 3) * .06f;
                float x = 1.1f + i * 1.02f;
                float z = 3.7f + (i % 2) * .38f;
                Block("Uneven terrain sample", new Vector3(x, height * .5f, z),
                    new Vector3(.86f, height, .90f), i % 2 == 0 ? curb : ramp, GroundLayer);
            }

            BuildStepLane(7f, -5f, 12, .18f, .48f, stair, "Short riser staircase");
            BuildProductionStair(stair);
            for (int lane = 0; lane < 3; lane++)
            {
                float x = -13f + lane * 12f;
                Block("Lane start marker", new Vector3(x, .012f, -10.2f), new Vector3(.10f, .025f, 1.1f), marking);
                Block("Lane turn marker", new Vector3(x, .012f, 10.3f), new Vector3(.10f, .025f, 1.1f), marking);
            }

            Label("SLOPE", new Vector3(-7.3f, 2.5f, -3.2f));
            Label("CURBS + UNEVEN GROUND", new Vector3(-1.6f, 1.25f, 3.0f));
            Label("LOWER STAIR", new Vector3(7f, 2.8f, .9f));
            Label("PRODUCTION TREADS · ASCEND / DESCEND", new Vector3(14.83f, 4.2f, .2f));

            var lightObject = new GameObject("Locomotion test key light");
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.15f;
            light.color = new Color32(255, 238, 210, 255);

            var driver = new GameObject("Locomotion review harness");
            driver.AddComponent<LocomotionTestDriver>();
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"Locomotion test scene created at {ScenePath}; it is intentionally not in the browser build scene list.");
        }

        public static void BuildAndRegenerateRegion()
        {
            Build();
            RiversideEastSceneBuilder.Build();
        }

        private static void BuildStepLane(float x, float firstZ, int steps, float rise, float run,
            Material material, string prefix)
        {
            for (int step = 0; step < steps; step++)
            {
                float top = (step + 1) * rise;
                float z = firstZ + (step + .5f) * run;
                Block(prefix + " · tread " + (step + 1), new Vector3(x, top * .5f, z),
                    new Vector3(2.2f, top, run + .02f), material, GroundLayer);
            }
            Block(prefix + " · landing", new Vector3(x, steps * rise - .08f, firstZ + steps * run + 1.1f),
                new Vector3(2.2f, .16f, 2.2f), material, GroundLayer);
        }

        private static void BuildProductionStair(Material material)
        {
            const float footZ = .08f, topY = 3.08f, topZ = 5.75f;
            const float offsetY = -.13f, scaleY = 1.27f, modelLength = 3.98f;
            float run = topZ - footZ;
            for (int tread = 0; tread < 13; tread++)
            {
                float modelZ = 1.63f - (tread + .5f) * .25f;
                float z = footZ + run * .43f - modelZ * run / modelLength;
                float height = offsetY + (.19f + tread * .19f) * scaleY;
                Block("Stair walking surface", new Vector3(14.83f, height - .06f, z),
                    new Vector3(1.85f, .12f, .43f), material, GroundLayer);
            }
            Block("Production stair top landing", new Vector3(14.83f, topY - .08f, 6.2f),
                new Vector3(2.3f, .16f, 1.45f), material, GroundLayer);
        }

        private static GameObject Block(string name, Vector3 position, Vector3 size, Material material, int layer = 0)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.layer = layer;
            block.transform.position = position;
            block.transform.localScale = size;
            block.GetComponent<MeshRenderer>().sharedMaterial = material;
            return block;
        }

        private static Material Material(string label, Color color)
        {
            string path = MaterialFolder + "/" + label.Replace(' ', '-') + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard")) { name = label, color = color };
                AssetDatabase.CreateAsset(material, path);
            }
            else
            {
                material.color = color;
                EditorUtility.SetDirty(material);
            }
            return material;
        }

        private static void Label(string label, Vector3 position)
        {
            var sign = new GameObject(label);
            sign.transform.position = position;
            sign.transform.rotation = Quaternion.Euler(0, 180, 0);
            var text = sign.AddComponent<TextMesh>();
            text.text = label;
            text.fontSize = 44;
            text.characterSize = .12f;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = new Color32(35, 43, 38, 255);
        }
    }
}
