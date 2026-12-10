using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        public const int SolidLayer = 8;
        public const int GroundLayer = 9;
        // Start the player on the staff side of the reception counter.
        public static readonly Vector3 Spawn = new Vector3(-9.43f, 0, 8.18f);
        public static readonly Vector3 OfficeApproach = new Vector3(-9.75f, 0, 3.4f);
        public static readonly Vector3 GuestSpawn = new Vector3(-8.87f, 0, 6.42f);
        public static readonly Vector3 OfficeSign = new Vector3(-9.55f, 4.1f, 3.60f);
        public const float UpperFloor = 3.08f;
        public static readonly float[] RoomX = { -4f, 1f, 6f, 11f, -4f, 1f, 6f, 11f, 19.5f, 24.5f, 19.5f, 24.5f };
        public static readonly Vector3 StairFoot = new Vector3(14.83f, 0, .08f);
        public static readonly Vector3 StairTop = new Vector3(14.83f, UpperFloor, 5.75f);
        public static float FloorHeight(int room) => (room >= 4 && room < 8) || room >= 10 ? UpperFloor : 0f;
        public static bool NearFloor(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) < .75f;
        public static bool OnStairs(Vector3 p) => p.x > 13.8f && p.x < 15.9f && p.z > .08f && p.z < 5.69f;
        public static Vector3 RoomApproach(int room) => new Vector3(RoomX[room], FloorHeight(room), 5.75f);
        public static Vector3 RoomSign(int room) => new Vector3(RoomX[room], FloorHeight(room) + 2.9f, 6.48f);
        private Vector3 roomBuildOffset;

        private readonly Transform root;
        private readonly Shader shader;
        private readonly Font signFont;
        private readonly Material signMaterial;
        private readonly List<Material> materials = new List<Material>();
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly Material sand, asphalt, plaster, wood, teal, roof, window, cream, iron;
        private readonly bool pineHavenWorld;
        private readonly bool nativeForestWorld;
        private NativeForestEnvironment nativeEnvironment;

        public MotelWorld(Transform parent, bool overview)
        {
            pineHavenWorld = !overview;
            nativeForestWorld = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "ForestMotel";
            if (nativeForestWorld)
                nativeEnvironment = Object.FindFirstObjectByType<NativeForestEnvironment>();
            root = new GameObject("Desert Lantern Property").transform;
            root.SetParent(parent, false);
            shader = Resources.Load<Shader>("MotelModel");
            signFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            signMaterial = new Material(Resources.Load<Shader>("MotelSign"));
            materials.Add(signMaterial);
            RefreshSignAtlas(signFont);
            Font.textureRebuilt += RefreshSignAtlas;
            sand = nativeForestWorld ? Surface(new Color32(62, 69, 49, 255), .8f, 32f) :
                ExteriorFinish("Ground", new Color(1f, .88f, .70f), Vector2.one * .39f, .60f);
            asphalt = nativeEnvironment != null ? Object.Instantiate(nativeEnvironment.asphalt) :
                ExteriorFinish("Asphalt", new Color(.94f, .91f, .88f), Vector2.one * .33f, .68f);
            if (nativeEnvironment != null) materials.Add(asphalt);
            plaster = Surface(new Color32(178, 164, 141, 255), .36f, 22, .16f);
            wood = Surface(new Color32(97, 74, 55, 255), .43f, 15, .24f, grainStretch: .18f);
            teal = Surface(new Color32(49, 91, 85, 255), .49f, 20, .21f);
            roof = ExteriorFinish("Roof", new Color(.83f, .76f, .70f), new Vector2(.53f, .56f), .85f);
            window = Surface(new Color32(52, 61, 63, 255), .14f, 9, .75f);
            cream = Surface(new Color32(232, 185, 111, 255), .38f, 10);
            iron = Surface(new Color32(102, 87, 68, 255), .78f, 8);

            ApplySurfaceDetail(plaster, "Plaster", .34f, .62f);
            ApplySurfaceDetail(wood, "Wood", 1.20f, .76f);
            CreateFinishes();
            PrepareExteriorFinishes();
            PrepareBenchmarkFinishes();
            if (!overview)
                PrepareReconstructionFinishes();
            Lighting(overview);
            if (overview)
                Box("Desert floor", new Vector3(0, -.32f, 0), new Vector3(760, .6f, 760), sand);
            else if (!nativeForestWorld)
                BuildPineHavenEnvironment();
            Box("Parking lot", new Vector3(0, -.14f, -2.4f), new Vector3(34, .28f, 25), asphalt, GroundLayer);
            if (overview)
            {
                Box("Highway", new Vector3(0, -.075f, -17), new Vector3(330, .16f, 5.3f),
                    ExteriorFinish("Cracked", new Color(.77f, .75f, .71f), new Vector2(.19f, .29f), .72f));
                for (int i = -20; i <= 20; i++)
                    ForecourtMark(new Vector3(i * 7, .009f, -17), new Vector2(2.8f, .09f), 0, chippedPaint);
            }

            BuildRoomWing(overview);
            BuildExpansionGrounds();
            BuildUpperWalkway(overview);
            BuildExternalStairs();
            BuildReception(overview);
            BuildUtilityRoom(overview);
            BuildRoadsideFeatures();
            if (overview)
            {
                BuildDesert();
                BuildPlanting();
            }
            if (overview)
                BuildDesertProps(true);
            if (!overview)
            {
                BuildForecourtDetails();
                BuildExteriorForecourt();
            }
            BuildParking(overview);
            if (!overview)
                BuildForestRoadNetwork();
            FlushForecourtMarkings();
            if (!overview)
            {
                BuildSupplyDelivery();
                BuildLaundry();
                BuildOutdoorLights();
            }
        }

        private void BuildDesert()
        {
            Material rock = Surface(new Color32(137, 111, 93, 255), .85f, .45f);
            var random = new System.Random(138);
            for (int i = 0; i < 21; i++)
            {
                float degrees = i * 17f + 8f;
                float angle = degrees * Mathf.Deg2Rad;
                float distance = 43 + random.Next(12, 87);
                float height = random.Next(6, 25);
                Ridge(new Vector3(Mathf.Cos(angle) * distance, -.04f, Mathf.Sin(angle) * distance),
                    random.Next(14, 33), height, rock, random.Next());
            }

        }

        private void Ridge(Vector3 position, float radius, float height, Material material, int seed)
        {
            const int sides = 15;
            var random = new System.Random(seed);
            var vertices = new Vector3[sides * 3 + 1];
            for (int layer = 0; layer < 3; layer++)
            {
                float scale = layer == 0 ? 1f : layer == 1 ? .68f : .32f;
                for (int i = 0; i < sides; i++)
                {
                    float angle = i * (2 * Mathf.PI / sides);
                    float r = radius * scale * (.72f + (float)random.NextDouble() * .52f);
                    float y = height * (.43f * layer + (float)random.NextDouble() * .10f);
                    vertices[layer * sides + i] = new Vector3(Mathf.Cos(angle) * r, y,
                        Mathf.Sin(angle) * r * .68f);
                }
            }
            vertices[sides * 3] = new Vector3(.1f * radius, height, 0);
            var indices = new List<int>();
            for (int layer = 0; layer < 2; layer++)
            {
                for (int i = 0; i < sides; i++)
                {
                    int a = layer * sides + i;
                    int b = layer * sides + (i + 1) % sides;
                    indices.AddRange(new[] { a, a + sides, b + sides, a, b + sides, b });
                }
            }
            for (int i = 0; i < sides; i++)
                indices.AddRange(new[] { 2 * sides + i, 3 * sides, 2 * sides + (i + 1) % sides });
            var mesh = new Mesh { name = "Desert ridge" };
            mesh.vertices = vertices;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateNormals();
            meshes.Add(mesh);

            var ridge = new GameObject("Desert ridge");
            ridge.transform.SetParent(root, false);
            ridge.transform.localPosition = position;
            ridge.AddComponent<MeshFilter>().sharedMesh = mesh;
            ridge.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        private TextMesh Sign(string text, Vector3 position, float size, Color color)
        {
            var sign = new GameObject(text);
            sign.transform.SetParent(root, false);
            sign.transform.localPosition = position + roomBuildOffset;
            TextMesh mesh = sign.AddComponent<TextMesh>();
            mesh.font = signFont;
            mesh.GetComponent<MeshRenderer>().sharedMaterial = signMaterial;
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.fontSize = 86;
            mesh.characterSize = size * .115f;
            mesh.color = color;
            return mesh;
        }

        private void RefreshSignAtlas(Font rebuilt)
        {
            if (rebuilt == signFont)
                signMaterial.mainTexture = rebuilt.material.mainTexture;
        }

        private Texture2D PropertyArtwork() => nativeEnvironment != null
            ? nativeEnvironment.terrain.terrainData.terrainLayers[2].diffuseTexture
            : Resources.Load<Texture2D>("Lobby/SaguaroSunset");

        private Light daylightSun;
        private ReflectionProbe forestReflections;
        private Material motelSky;
        private Light receptionWindowFill;
        private Transform clockHour;
        private Transform clockMinuteHand;
        private int lastShownMinute = -1;

        private int lastLightingQuality = -1;

        public void ShowClock(int absoluteMinute, Camera camera, int quality = 1)
        {
            if (receptionFan != null)
                receptionFan.Rotate(0f, 58f * Time.deltaTime, 0f);
            if (absoluteMinute == lastShownMinute && quality == lastLightingQuality)
                return;
            lastShownMinute = absoluteMinute;
            lastLightingQuality = quality;
            float hour = absoluteMinute % MotelService.MinutesPerDay / 60f;
            float elevation = Mathf.Sin((hour - 6.63f) * Mathf.PI / 12f) + .13f;
            float daylight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.22f, .38f, elevation));
            float sunlight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.065f, .44f, elevation));
            float twilight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.025f, .54f, Mathf.Abs(elevation)));
            float warm = twilight * Mathf.Lerp(.76f, 1f, Mathf.InverseLerp(11f, 18f, hour));
            daylightSun.transform.rotation = Quaternion.Euler(Mathf.Max(2f, elevation * 48f), hour * 10f - 71f, 0);
            daylightSun.intensity = 1.38f * sunlight;
            daylightSun.color = Color.Lerp(new Color(1f, .96f, .89f), new Color(1f, .65f, .38f), warm);
            Color skyFill = Color.Lerp(new Color(.175f, .218f, .32f), new Color(.47f, .54f, .65f), daylight);
            RenderSettings.ambientSkyColor = Color.Lerp(skyFill,
                pineHavenWorld ? new Color(.34f, .39f, .38f) : new Color(.36f, .37f, .54f), twilight * .38f);
            RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.115f, .143f, .194f),
                pineHavenWorld ? new Color(.31f, .37f, .33f) : new Color(.36f, .37f, .38f), daylight);
            RenderSettings.ambientGroundColor = Color.Lerp(new Color(.085f, .076f, .09f),
                pineHavenWorld ? new Color(.23f, .27f, .20f) : new Color(.34f, .285f, .22f), daylight);
            Color sky = Color.Lerp(new Color(.058f, .082f, .15f), new Color(.68f, .75f, .83f), daylight);
            camera.backgroundColor = Color.Lerp(sky, new Color(.73f, .52f, .47f), warm * .51f);
            RenderSettings.fogColor = pineHavenWorld
                ? Color.Lerp(camera.backgroundColor, new Color(.41f, .51f, .43f), .30f)
                : camera.backgroundColor;
            RenderSettings.fogStartDistance = Mathf.Lerp(pineHavenWorld ? 24f : 29f,
                pineHavenWorld ? 41f : 47f, daylight);
            RenderSettings.fogEndDistance = Mathf.Lerp(pineHavenWorld ? 170f : 245f,
                pineHavenWorld ? 255f : 294f, daylight);
            if (nativeForestWorld)
            {
                daylightSun.intensity = .94f * sunlight;
                daylightSun.color = new Color(1f, .975f, .938f);
                daylightSun.shadowStrength = .78f;
                forestReflections.intensity = Mathf.Lerp(.10f, .72f, daylight);
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(.10f,.13f,.18f), new Color(.63f,.70f,.74f), daylight);
                RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.06f,.08f,.10f), new Color(.39f,.46f,.44f), daylight);
                RenderSettings.ambientGroundColor = Color.Lerp(new Color(.03f,.04f,.04f), new Color(.24f,.27f,.22f), daylight);
                RenderSettings.fogColor = Color.Lerp(new Color(.10f,.13f,.18f), new Color(.66f,.71f,.71f), daylight);
                RenderSettings.fogStartDistance = 79;
                RenderSettings.fogEndDistance = 265;
                camera.backgroundColor = RenderSettings.fogColor;
            }
            if (motelSky != null)
            {
                if (camera.clearFlags != CameraClearFlags.Skybox)
                {
                    camera.gameObject.AddComponent<Skybox>().material = motelSky;
                    camera.clearFlags = CameraClearFlags.Skybox;
                }
                motelSky.SetFloat("_Daylight", daylight);
                motelSky.SetColor("_Horizon", camera.backgroundColor);
                motelSky.SetVector("_SunDirection", -daylightSun.transform.forward);
                motelSky.SetFloat("_GoldenHour", warm);
                if (nativeForestWorld) motelSky.SetFloat("_Overcast", .77f);
            }
            foreach (Light light in outdoorLights)
                light.intensity = Mathf.Lerp(2.6f, light.range < 8f ? .39f : 0f, daylight);
            UpdateExteriorLights(daylight);
            UpdateBenchmarkLights(daylight);
            UpdateGuestDaylight(daylight);
            UpdateReceptionLighting(daylight, warm, quality);
            clockHour.localRotation = Quaternion.Euler(0, 0, -hour * 30f);
            clockMinuteHand.localRotation = Quaternion.Euler(0, 0, -(absoluteMinute % 60) * 6f);
        }

        private void Lighting(bool overview)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = overview ? new Color(.57f, .63f, .69f) : new Color(.49f, .56f, .58f);
            RenderSettings.ambientEquatorColor = overview ? new Color(.47f, .49f, .49f) : new Color(.37f, .43f, .40f);
            RenderSettings.ambientGroundColor = overview ? new Color(.42f, .37f, .30f) : new Color(.20f, .21f, .16f);
            RenderSettings.fog = !overview;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = overview ? new Color(.63f, .70f, .71f) : new Color(.43f, .54f, .49f);
            RenderSettings.fogStartDistance = overview ? 44 : 35;
            RenderSettings.fogEndDistance = overview ? 335 : 245;
            var sun = new GameObject(overview ? "Desert sun" : "Forest motel sun").AddComponent<Light>();
            sun.transform.SetParent(root, false);
            sun.transform.rotation = Quaternion.Euler(45, -31, 0);
            sun.type = LightType.Directional;
            sun.color = new Color(1, .92f, .78f);
            sun.intensity = 1.12f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .82f;
            sun.shadowNormalBias = .28f;
            RenderSettings.sun = daylightSun = sun;
            if (nativeForestWorld)
            {
                forestReflections = Node("Forest forecourt reflection probe", new Vector3(0, 2, -13))
                    .gameObject.AddComponent<ReflectionProbe>();
                forestReflections.mode = ReflectionProbeMode.Custom;
                forestReflections.customBakedTexture = Resources.Load<Cubemap>("Exterior/ForestSlope");
                forestReflections.size = new Vector3(190, 20, 70);
                forestReflections.blendDistance = 3f;
                forestReflections.importance = 0;
                sun.shadowBias = .22f;
                sun.shadowNormalBias = .40f;
            }
            if (!overview && Resources.Load<Shader>("MotelSky") is Shader skyShader && skyShader.isSupported)
            {
                motelSky = new Material(skyShader);
                motelSky.SetTexture("_DaySky", Resources.Load<Texture2D>("Exterior/DaySky"));
                motelSky.SetTexture("_EveningSky", Resources.Load<Texture2D>("Exterior/EveningSky"));
                materials.Add(motelSky);
            }
        }

        private GameObject Box(string name, Vector3 position, Vector3 scale, Material material, int layer = 0)
        {
            var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.layer = layer;
            piece.transform.SetParent(root, false);
            piece.transform.localPosition = position + roomBuildOffset;
            piece.transform.localScale = scale;
            piece.GetComponent<MeshRenderer>().sharedMaterial = material;
            piece.GetComponent<BoxCollider>().enabled = layer != 0;
            return piece;
        }

        private Material Surface(Color color, float wear, float grain, float smoothness = .18f,
            float metallic = 0f, float grainStretch = 1f)
        {
            var material = new Material(shader) { color = color };
            material.SetFloat("_Wear", wear);
            material.SetFloat("_Grain", grain);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_GrainStretch", grainStretch);
            materials.Add(material);
            return material;
        }

        private static void ApplySurfaceDetail(Material material, string name, float repeatsPerMetre, float strength)
        {
            Texture2D detail = Resources.Load<Texture2D>("SurfaceDetail/" + name);
            if (detail == null)
                return;
            material.SetTexture("_DetailMap", detail);
            material.SetFloat("_DetailScale", repeatsPerMetre);
            material.SetFloat("_DetailStrength", strength);
        }

        public void Dispose()
        {
            Font.textureRebuilt -= RefreshSignAtlas;
            foreach (Material material in materials)
                Object.Destroy(material);
            if (lobbyDayReflection != null) Object.Destroy(lobbyDayReflection);
            if (lobbyNightReflection != null) Object.Destroy(lobbyNightReflection);
            foreach (Mesh mesh in meshes)
                Object.Destroy(mesh);
        }
    }
}
