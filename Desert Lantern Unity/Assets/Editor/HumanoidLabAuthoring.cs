using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace DesertLantern.Editor
{
    public static class HumanoidLabAuthoring
    {
        public const string ScenePath = "Assets/Scenes/HumanoidBiomechanicsLab.unity";

        [MenuItem("Tools/Humanoid/Build Biomechanics Lab")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.31f, .32f, .34f);
            var light = new GameObject("Key light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = .95f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(43, -28, 0);
            var fill = new GameObject("Fill light").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = .39f;
            fill.transform.rotation = Quaternion.Euler(25, 150, 0);

            var camera = new GameObject("Biomechanics Lab").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.165f, .20f, .22f);
            camera.orthographic = true;
            camera.orthographicSize = 1.12f;
            camera.nearClipPlane = .05f;
            camera.farClipPlane = 24;
            camera.GetComponent<Transform>().position = new Vector3(3.5f, .92f, 0);
            camera.transform.rotation = Quaternion.LookRotation(Vector3.left);
            var lab = camera.gameObject.AddComponent<HumanoidBiomechanicsLab>();
            lab.SetClips(MotelGaitAuthoring.Gait("CaretakerIdle"),
                MotelGaitAuthoring.Gait("CmuWalk"), MotelGaitAuthoring.Gait("CmuRun"));
            Color concrete = new(.28f, .33f, .35f);
            Material surfaces = MaterialAsset("Lab ground", concrete);
            Material props = MaterialAsset("Lab fixtures", new Color(.32f, .38f, .42f));
            Material handle = MaterialAsset("Reach target", new Color(.81f, .57f, .28f));
            Box("Support plane", new Vector3(0, -.15f, 4), new Vector3(26, .30f, 40), surfaces);
            var stairs = new GameObject("Stair fixture");
            for (int step = 0; step < 4; step++)
            {
                float height = (step + 1) * .18f;
                Box($"Stair tread {step + 1}", new Vector3(-4, height * .5f, .28f + step * .35f),
                    new Vector3(1.3f, height, .35f), props).transform.SetParent(stairs.transform);
            }
            Box("Upper landing", new Vector3(-4, .36f, 2.20f), new Vector3(1.3f, .72f, 1.39f), props)
                .transform.SetParent(stairs.transform);
            var seat = Box("Seat fixture", new Vector3(-.13f, .225f, .13f), new Vector3(.46f, .45f, .70f), props);
            seat.GetComponent<Collider>().enabled = false;
            var reach = new GameObject("Reach fixture");
            Box("Handle support", new Vector3(.40f, .51f, .47f), new Vector3(.035f, 1.02f, .045f), props)
                .transform.SetParent(reach.transform);
            Box("Handle", new Vector3(.32f, 1.03f, .44f), new Vector3(.18f, .020f, .027f), handle)
                .transform.SetParent(reach.transform);
            lab.SetFixtures(stairs, seat, reach);
            EditorSceneManager.SaveScene(scene, ScenePath);

            static GameObject Box(string name, Vector3 position, Vector3 scale, Material material)
            {
                var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
                box.name = name;
                box.layer = 9;
                box.transform.SetPositionAndRotation(position, Quaternion.identity);
                box.transform.localScale = scale;
                box.GetComponent<Renderer>().sharedMaterial = material;
                return box;
            }

            static Material MaterialAsset(string name, Color color)
            {
                string path = $"Assets/Scenes/HumanoidLab/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material != null)
                    return material;
                if (!AssetDatabase.IsValidFolder("Assets/Scenes/HumanoidLab"))
                    AssetDatabase.CreateFolder("Assets/Scenes", "HumanoidLab");
                material = new Material(Shader.Find("Standard")) { color = color };
                material.SetFloat("_Glossiness", .12f);
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
        }

        public static void Play()
        {
            Build();
            EditorSceneManager.OpenScene(ScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
