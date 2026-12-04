using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        public static readonly Vector3 ReceptionSeat = new Vector3(-11.47f, .012f, 5.87f);
        private readonly Dictionary<string, Material> lobbyFinishes = new Dictionary<string, Material>();
        private Light lobbyWelcomeGlow, lobbyTaskLight, lobbyEastWindow;
        private ReflectionProbe receptionProbe;
        private Cubemap lobbyDayReflection, lobbyNightReflection;

        private Transform LobbyAsset(string asset, string name, Vector3 position, Vector3 scale, float angle = 0f)
        {
            string path = "Lobby/" + asset + "/";
            GameObject source = Resources.Load<GameObject>(path + "Model");
            if (!lobbyFinishes.TryGetValue(asset, out Material finish))
            {
                finish = new Material(Resources.Load<Shader>("Lobby/PhotographedProp")) { name = name + " finish" };
                finish.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "Albedo"));
                finish.SetTexture("_NormalTex", Resources.Load<Texture2D>(path + "Normal"));
                finish.SetTexture("_SurfaceTex", Resources.Load<Texture2D>(path + "Surface"));
                materials.Add(finish);
                lobbyFinishes.Add(asset, finish);
            }

            Transform instance = Object.Instantiate(source, root).transform;
            instance.name = name;
            instance.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
            instance.localScale = scale;
            MeshRenderer[] renderers = instance.GetComponentsInChildren<MeshRenderer>();
            foreach (MeshRenderer renderer in renderers)
                renderer.sharedMaterial = finish;
            LODGroup group = instance.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(.019f, renderers) });
            group.RecalculateBounds();
            return instance;
        }

        private void BuildLobbyFurniture()
        {
            // The west side is for waiting. Leave the center aisle and staff turn open.
            for (int seat = 0; seat < 2; seat++)
            {
                Vector3 position = ReceptionSeat - Vector3.forward * ((1 - seat) * .91f);
                LobbyAsset("mid_century_lounge_chair", "Upholstered lobby chair", position, Vector3.one * .70f, 90);
                LobbyFootprint(position, new Vector3(.69f, .55f, .65f));
            }
            Vector3 sideTable = new Vector3(-11.56f, .013f, 4.43f);
            LobbyAsset("side_table_01", "Waiting area side table", sideTable, Vector3.one * .78f);
            LobbyFootprint(sideTable, new Vector3(.38f, .42f, .32f));

            Vector3 table = new Vector3(-10.68f, .013f, 5.38f);
            LobbyAsset("coffee_table_round_01", "Waiting area coffee table", table, Vector3.one * .47f);
            LobbyFootprint(table, new Vector3(.53f, .23f, .53f));
            LobbyAsset("potted_plant_04", "Potted succulent", sideTable + Vector3.up * .44f, Vector3.one * .89f);
            LobbyAsset("vintage_telephone_wall_clock", "Vintage wall telephone", new Vector3(-10.25f, 1.38f, 9.39f),
                Vector3.one * .78f, 180);
            LobbyAsset("drawer_cabinet", "Reception filing cabinet", new Vector3(-11.30f, .013f, 9.18f),
                new Vector3(.69f, .54f, .69f), 180);
            LobbyFootprint(new Vector3(-11.30f, .013f, 9.18f), new Vector3(.78f, 1.02f, .32f));

            Transform fan = LobbyAsset("ceiling_fan", "Ceiling fan fixture", new Vector3(-9.56f, 2.47f, 5.78f),
                Vector3.one * .77f);
            foreach (Transform part in fan.GetComponentsInChildren<Transform>())
                if (part.name.Contains("blades"))
                {
                    // The mesh is centered on the shaft, so its local Y axis is the spin axis.
                    receptionFan = part;
                    break;
                }
            BuildLobbyWallDisplay();
            BuildLobbyReflections();
        }

        private void BuildLobbyWallDisplay()
        {
            var wall = new Vector3(-7.44f, 1.81f, 4.94f);
            var photograph = new Material(Shader.Find("Standard"))
            {
                mainTexture = Resources.Load<Texture2D>("Lobby/SaguaroSunset")
            };
            photograph.SetFloat("_Glossiness", .18f);
            materials.Add(photograph);
            Box("Walnut gallery frame", wall, new Vector3(.058f, .59f, .71f), oak);
            Box("Archival photo mat", wall + Vector3.left * .031f, new Vector3(.013f, .52f, .64f), linen);
            Transform print = Node("Framed Saguaro National Park photograph", wall + Vector3.left * .039f);
            print.localRotation = Quaternion.Euler(0f, 90f, 0f);
            var printMesh = new Mesh
            {
                name = "Saguaro print",
                vertices = new[]
                {
                    new Vector3(-.27f, -.215f, 0f), new Vector3(-.27f, .215f, 0f),
                    new Vector3(.27f, .215f, 0f), new Vector3(.27f, -.215f, 0f)
                },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            printMesh.RecalculateNormals();
            printMesh.RecalculateTangents();
            meshes.Add(printMesh);
            print.gameObject.AddComponent<MeshFilter>().sharedMesh = printMesh;
            print.gameObject.AddComponent<MeshRenderer>().sharedMaterial = photograph;

            for (int slot = 0; slot < 3; slot++)
            {
                var basePosition = new Vector3(-7.51f, 1.12f + slot * .19f, 5.45f);
                Box("Brochure holder ledge", basePosition, new Vector3(.19f, .022f, .31f), oak);
                for (int card = 0; card < 3; card++)
                {
                    var position = basePosition + new Vector3(-.016f, .09f, (card - 1) * .085f);
                    GameObject brochure = Box("Printed desert brochure", position, new Vector3(.016f, .16f, .072f), slot == 0 ? teal : linen);
                    brochure.transform.Rotate(0f, 0f, -12f);
                }
            }
        }

        private void LobbyFootprint(Vector3 floor, Vector3 size)
        {
            Transform footprint = Node("Furniture collision", floor);
            footprint.gameObject.layer = SolidLayer;
            BoxCollider collider = footprint.gameObject.AddComponent<BoxCollider>();
            collider.center = Vector3.up * size.y * .5f;
            collider.size = size;
        }

        private void BuildLobbyReflections()
        {
            receptionProbe = Node("Reception reflection probe", new Vector3(-9.65f, 1.47f, 6.8f)).gameObject.AddComponent<ReflectionProbe>();
            receptionProbe.mode = ReflectionProbeMode.Custom;
            receptionProbe.size = new Vector3(4.6f, 2.9f, 5.45f);
            receptionProbe.blendDistance = .72f;
            receptionProbe.boxProjection = true;
            receptionProbe.intensity = .83f;
            lobbyDayReflection = LobbyReflection(true);
            lobbyNightReflection = LobbyReflection(false);
            receptionProbe.customBakedTexture = lobbyDayReflection;
        }

        // Low-resolution directional room lighting for glossy finishes on desktop and WebGL.
        private static Cubemap LobbyReflection(bool day)
        {
            const int size = 32;
            var cube = new Cubemap(size, TextureFormat.RGBA32, true)
            {
                name = day ? "Lobby daytime reflection" : "Lobby nighttime reflection",
                filterMode = FilterMode.Trilinear
            };
            var pixels = new Color[size * size];
            var sides = new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            var across = new[] { Vector3.back, Vector3.forward, Vector3.right, Vector3.right, Vector3.right, Vector3.left };
            var up = new[] { Vector3.up, Vector3.up, Vector3.back, Vector3.forward, Vector3.up, Vector3.up };
            for (int face = 0; face < sides.Length; face++)
            {
                for (int row = 0; row < size; row++)
                    for (int col = 0; col < size; col++)
                    {
                        Vector3 ray = (sides[face] + across[face] * ((col + .5f) * 2f / size - 1f) +
                            up[face] * ((row + .5f) * 2f / size - 1f)).normalized;
                        float window = Mathf.Pow(Mathf.Max(0f, Vector3.Dot(ray, new Vector3(-.83f, .26f, -.49f))), 12f);
                        float overhead = Mathf.Pow(Mathf.Max(0f, ray.y), 16f);
                        Color floor = new Color(.15f, .085f, .048f);
                        Color ceiling = new Color(.28f, .22f, .16f) * (day ? 1f : .65f);
                        pixels[row * size + col] = Color.Lerp(floor, ceiling, ray.y * .5f + .5f) +
                            new Color(.56f, .73f, 1f) * window * (day ? .83f : .15f) +
                            new Color(1f, .72f, .39f) * overhead * (day ? .43f : .78f);
                    }
                cube.SetPixels(pixels, (CubemapFace)face);
            }
            cube.Apply(true, true);
            return cube;
        }

        private void UpdateReceptionLighting(float daylight, float warmth, int quality)
        {
            if (receptionProbe == null)
                return;
            receptionProbe.customBakedTexture = daylight > .29f ? lobbyDayReflection : lobbyNightReflection;
            if (guestRoomProbe != null)
            {
                guestRoomProbe.customBakedTexture = receptionProbe.customBakedTexture;
                guestRoomProbe.intensity = Mathf.Lerp(.43f, .63f, daylight);
            }
            receptionScreenMaterial?.SetTexture("_ReflectionTex", receptionProbe.customBakedTexture);
            receptionProbe.intensity = Mathf.Lerp(.62f, .87f, daylight);
            lobbyWelcomeGlow.intensity = Mathf.Lerp(1.08f, .29f, daylight);
            lobbyTaskLight.intensity = Mathf.Lerp(1.32f, .57f, daylight);
            lobbyEastWindow.intensity = .73f * daylight;
            receptionWindowFill.intensity = 1.21f * daylight;
            receptionWindowFill.color = Color.Lerp(new Color(.78f, .87f, 1f), new Color(1f, .70f, .42f), warmth);
            receptionWindowFill.shadows = quality > 0 && daylight > .35f ? LightShadows.Soft : LightShadows.None;
            receptionWindowFill.shadowStrength = .60f;
            receptionWindowFill.shadowBias = .09f;
            receptionWindowFill.shadowResolution = quality == 2 ? LightShadowResolution.High : LightShadowResolution.Medium;
        }
    }
}
