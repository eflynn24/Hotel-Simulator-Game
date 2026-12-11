using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Material riversideStone, riversideWall, riversideTimber, riversideGreen, riversideGold,
            riversideGlass, riversideCarpet, riversideLinen, riversideLamp;
        private static readonly Color HotelBrand = new Color32(29, 55, 50, 255);
        private static readonly Color HotelLettering = new Color32(242, 220, 170, 255);

        private Material RegionalSignBoard => riversideGreen ??= Surface(HotelBrand, .17f, 14);

        public Renderer BuildRiversideHotel(Transform site, Material pavement, Transform[] doors, GameObject[] furnishings)
        {
            _ = RegionalSignBoard;
            riversideStone ??= LobbySurface("Plaster", new Color32(171, 159, 138, 255), new Vector2(.7f, .7f), .32f, .12f);
            riversideWall ??= Surface(new Color32(223, 215, 200, 255), .2f, 16);
            riversideTimber ??= Surface(new Color32(113, 78, 46, 255), .44f, 12);
            riversideGold ??= Surface(new Color32(177, 137, 75, 255), .19f, 16, .37f);
            if (riversideGlass == null)
            {
                riversideGlass = new Material(Resources.Load<Shader>("Lobby/Glazing")) { name = "Riverside glazing" };
                riversideGlass.SetFloat("_Window", 1);
                riversideGlass.SetTexture("_Sky", Resources.Load<Texture2D>("Exterior/DaySky"));
                materials.Add(riversideGlass);
            }
            riversideCarpet ??= Surface(new Color32(61, 76, 74, 255), .32f, 24);
            riversideLinen ??= Surface(new Color32(245, 234, 214, 255), .24f, 23);
            riversideLamp ??= Surface(new Color32(252, 221, 161, 255), 0, 13, .3f);

            RiversideBox(site, "Arrival court and parking", 0, -.09f, -21.15f, 47, .21f, 26.3f, pavement, GroundLayer);
            RiversideBox(site, "Arrival terrace", 0, -.07f, -7.8f, 36, .17f, 3.2f, riversideStone, GroundLayer);
            RiversideBox(site, "East pedestrian path", 23.8f, -.07f, -22f, 1.6f, .16f, 25.8f, riversideStone, GroundLayer);
            RiversideBox(site, "Terrace path connector", 20.8f, -.07f, -7.83f, 6.2f, .16f, 1.2f, riversideStone, GroundLayer);
            RiversideBox(site, "Porte cochere", 0, 3.62f, -9.55f, 22, .31f, 8.4f, riversideGreen, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
            {
                RiversideBox(site, "Canopy pier", 10.2f * side, 1.78f, -12.1f, .4f, 3.56f, .48f, riversideTimber, SolidLayer);
                RiversideBox(site, "Canopy lantern", 7.2f * side, 3.4f, -10f, 3.4f, .06f, .19f, riversideLamp);
                RiversideBox(site, "Terrace garden", side * 16.8f, .29f, -9.5f, 4.3f, .58f, .9f, riversideStone, SolidLayer);
                for (int shrub = -1; shrub <= 1; shrub++)
                    RiversideModel(site, ExteriorModel("Shrub", new Vector3(side * 16.8f + shrub * 1.35f, .56f, -9.5f),
                        Vector3.one * .61f));
                RiversideModel(site, ExteriorModel("Bench", new Vector3(side * 14.1f, .03f, -7.7f), Vector3.one, 180));
                for (int stall = 0; stall < 4; stall++)
                {
                    float z = -17.3f - stall * 3.6f;
                    RiversideBox(site, "Guest parking stripe", side * 19.9f, .023f, z, 5.4f, .006f, .09f, riversideLinen);
                }
            }
            RiversideSign(site, "RIVERSIDE HOTEL", new Vector3(0, 4.98f, -6.67f), 11.7f, 1.0f);
            RiversideSign(site, "RECEPTION", new Vector3(0, 3.64f, -6.5f), 3.3f, .49f);
            Renderer facade = RiversideBox(site, "Lobby timber fascia", 0, 4.94f, -6.53f, 34.9f, 1.15f, .25f, riversideTimber).GetComponent<Renderer>();
            RiversideBox(site, "Brass fascia edge", 0, 4.45f, -6.67f, 34.8f, .07f, .09f, riversideGold);
            BuildRiversideLobby(site);
            BuildRiversideWing(site, doors, furnishings);
            return facade;
        }

        private void BuildRiversideLobby(Transform site)
        {
            RiversideBox(site, "Stone lobby floor", 0, -.07f, .7f, 34.7f, .18f, 14.7f, riversideStone, GroundLayer);
            RiversideBox(site, "Raised central lobby roof", 0, 5.25f, .68f, 35.2f, .35f, 15.3f, riversideGreen, SolidLayer);
            RiversideBox(site, "Guest hall clerestory", 0, 4.22f, 7.8f, 6.6f, 1.9f, .13f, riversideGlass, SolidLayer);
            for (int post = -2; post <= 2; post++)
                RiversideBox(site, "Clerestory mullion", post * 1.62f, 4.24f, 7.72f, .12f, 1.9f, .18f, riversideGreen);
            RiversideBox(site, "Entry ceiling", 0, 4.15f, -5.6f, 21.9f, .14f, 2.2f, riversideTimber);
            for (int side = -1; side <= 1; side += 2)
            {
                RiversideBox(site, "Outer lodge side", side * 17.32f, 2.56f, .67f, .22f, 5.12f, 14.45f, riversideStone, SolidLayer);
                RiversideBox(site, "Service wing rear", side * 14.2f, 2.55f, 7.8f, 6.25f, 5.1f, .2f, riversideStone, SolidLayer);
                RiversideBox(site, "Lobby rear", side * 7.02f, 2.55f, 7.8f, 7.48f, 5.1f, .2f, riversideWall, SolidLayer);
                RiversideBox(site, "Glazed façade base", side * 9.46f, .37f, -6.46f, 15.72f, .74f, .23f, riversideStone, SolidLayer);
                RiversideBox(site, "Lobby glazing", side * 9.46f, 2.42f, -6.46f, 15.72f, 3.36f, .12f, riversideGlass, SolidLayer);
                for (int mullion = 0; mullion <= 7; mullion++)
                    RiversideBox(site, "Dark glazing mullion", side * (1.57f + mullion * 2.24f), 2.24f, -6.54f,
                        .13f, 4.48f, .21f, riversideGreen);
                RiversideBox(site, "Staff area partition front", side * 10.84f, 1.63f, -4.18f, .16f, 3.26f, 4.45f, riversideTimber, SolidLayer);
                RiversideBox(site, "Staff area partition rear", side * 10.84f, 1.63f, 4.15f, .16f, 3.26f, 7.2f, riversideTimber, SolidLayer);
                RiversideBox(site, "Staff area room divider", side * 15.02f, 1.6f, 2.55f, 4.4f, 3.2f, .16f, riversideWall, SolidLayer);
                for (int slat = 0; slat < 9; slat++)
                    RiversideBox(site, "Lobby timber screen", side * (3.74f + .19f * slat), 3.45f, 7.67f,
                        .082f, 3.08f, .08f, riversideTimber);
                RiversideBox(site, "Lobby lounge light bar", side * 7, 4.36f, -.55f, 3.1f, .09f, .24f, riversideLamp);
            }

            RiversideModel(site, ImportedLobbyModel("WalnutCounter", "Riverside reception counter", new Vector3(5.8f, .03f, 2.15f),
                new Vector3(1.15f, 1, .85f)));
            RiversideBox(site, "Reception desk collision", 5.8f, .52f, 2.18f, 4.5f, .98f, .86f, riversideTimber, SolidLayer)
                .GetComponent<MeshRenderer>().enabled = false;
            RiversideModel(site, ImportedLobbyModel("RetroWorkstation", "Riverside reception computer", RiversideHotelLayout.Computer,
                new Vector3(.93f, .91f, .78f)));
            RiversideSign(site, "GUEST SERVICES", new Vector3(6.75f, 2.63f, 7.64f), 4.65f, .68f);
            RiversideSign(site, "GUEST ROOMS", new Vector3(0, 2.9f, 7.61f), 3.9f, .64f);
            RiversideSign(site, "STAFF / HOUSEKEEPING", new Vector3(-13.6f, 2.18f, 2.44f), 3.5f, .46f);
            RiversideSign(site, "INVENTORY", new Vector3(14.1f, 2.05f, 7.62f), 2.7f, .47f);
            RiversideSign(site, "MAINTENANCE", new Vector3(14f, 2.3f, 2.44f), 2.65f, .46f);
            RiversideBox(site, "Lobby runner", 0, .026f, .23f, 2.5f, .012f, 12.8f, riversideCarpet);
            RiversideSofa(site, -7.35f, -2.5f);
            RiversideSofa(site, -7.35f, 2.15f);
            RiversideModel(site, ExteriorModel("Vending", new Vector3(9.5f, .02f, 6.7f), Vector3.one, 180));
            RiversideModel(site, GuestModel("Table", new Vector3(-7.35f, .034f, -.15f), new Vector3(1.5f, .7f, 1.15f), 90));
            for (int i = 0; i < 3; i++)
            {
                float x = 13.5f + i * 1.05f;
                RiversideBox(site, "Inventory rack upright", x, 1.05f, 6.84f, .07f, 2.1f, .65f, riversideGreen, SolidLayer);
                RiversideBox(site, "Inventory carton", x + .2f, .75f + i * .31f, 6.9f, .43f, .42f, .53f, riversideTimber);
            }
            RiversideBox(site, "Inventory rack shelf", 14.65f, .41f, 6.88f, 2.7f, .12f, .69f, riversideGreen, SolidLayer);
            foreach (float x in new[] { -14.25f, -15.3f })
            {
                RiversideBox(site, "Linen washer cabinet", x, .53f, 6.78f, .92f, 1.03f, .87f, riversideLinen, SolidLayer);
                var drum = Cylinder("Laundry drum", new Vector3(x, .54f, 6.335f), new Vector3(.25f, .035f, .25f), riversideGlass);
                RiversideModel(site, drum.transform);
                drum.transform.localRotation = Quaternion.Euler(90, 0, 0);
            }
            RiversideBox(site, "Linen sorting counter", -15.45f, .51f, .33f, 1.9f, 1.02f, 1.25f, riversideTimber, SolidLayer);
            RiversideBox(site, "Clean towel bundles", -15.45f, 1.12f, .33f, .95f, .22f, .67f, riversideLinen);
            RiversideBox(site, "Maintenance workbench", 15.8f, .51f, -1.25f, 1.7f, 1.02f, 2.4f, riversideTimber, SolidLayer);
            RiversideBox(site, "Toolbox", 15.8f, 1.18f, -1.45f, .5f, .30f, .8f, riversideGreen);
            AddRiversideLight(site, "Lobby lighting", new Vector3(-5.6f, 3.86f, -.5f), 11, 1.48f);
            AddRiversideLight(site, "Reception lighting", new Vector3(5.8f, 3.86f, 2.4f), 10, 1.5f);
        }

        private void RiversideSofa(Transform parent, float x, float z)
        {
            RiversideBox(parent, "Upholstered lounge seat", x, .26f, z, 3.24f, .52f, 1.05f, riversideCarpet, SolidLayer);
            float direction = Mathf.Sign(z);
            RiversideBox(parent, "Upholstered lounge back", x, .72f, z + direction * .43f, 3.24f, .65f, .26f, riversideCarpet);
            foreach (float end in new[] { -1.51f, 1.51f })
                RiversideBox(parent, "Lounge arm", x + end, .61f, z, .25f, .35f, .99f, riversideTimber);
        }

        private void BuildRiversideWing(Transform site, Transform[] doors, GameObject[] furnishings)
        {
            float span = RiversideHotelLayout.WingEnd - RiversideHotelLayout.WingStart;
            float middle = RiversideHotelLayout.WingStart + span * .5f;
            const float outside = RiversideHotelLayout.HallHalfWidth + RiversideHotelLayout.RoomDepth;
            RiversideBox(site, "Guest wing floor", 0, -.07f, middle, 2 * outside, .18f, span, riversideStone, GroundLayer);
            RiversideBox(site, "Guest corridor runner", 0, .026f, middle, 2.35f, .012f, span, riversideCarpet);
            RiversideBox(site, "Guest wing roof", 0, 3.48f, middle, 2 * outside + .58f, .26f, span + .47f, riversideGreen, SolidLayer);
            RiversideBox(site, "End wall", 0, 1.65f, RiversideHotelLayout.WingEnd, 2 * outside, 3.3f, .2f, riversideStone, SolidLayer);
            for (int room = 0; room < doors.Length; room++)
            {
                var suite = new GameObject($"Room {RiversideHotelLayout.Number(room)} · {RiversideHotelLayout.Category(room)}").transform;
                suite.SetParent(site, false);
                suite.SetLocalPositionAndRotation(RiversideHotelLayout.Door(room), RiversideHotelLayout.RoomHeading(room));
                doors[room] = BuildRiversideSuite(suite, room, out furnishings[room]);
                if (room % RiversideHotelLayout.RoomsPerWing % 3 == 1)
                    AddRiversideLight(suite, "Recessed room lighting", new Vector3(0, 2.75f, 3.05f), 5.2f, .7f);
            }
            for (int i = 0; i < 7; i++)
            {
                RiversideBox(site, "Corridor ceiling strip", 0, 3.28f, 10.5f + i * 6.5f, 2, .06f, .25f, riversideLamp);
                if (i % 2 == 0)
                    AddRiversideLight(site, "Corridor lighting", new Vector3(0, 2.9f, 10.5f + i * 6.5f), 8.5f, 1.04f);
            }
        }

        private Transform BuildRiversideSuite(Transform suite, int room, out GameObject furniture)
        {
            const float width = RiversideHotelLayout.RoomWidth;
            const float depth = RiversideHotelLayout.RoomDepth;
            for (int side = -1; side <= 1; side += 2)
            {
                RiversideBox(suite, "Door return", side * 1.42f, 1.65f, 0, 1.55f, 3.3f, .18f, riversideWall, SolidLayer);
                if (side > 0 || room % RiversideHotelLayout.RoomsPerWing == 0)
                    RiversideBox(suite, "Room dividing wall", side * width * .5f, 1.65f, depth * .5f, .16f, 3.3f, depth,
                        riversideWall, SolidLayer);
                RiversideBox(suite, "Window pier", side * 1.64f, 1.65f, depth, 1.12f, 3.3f, .22f, riversideStone, SolidLayer);
            }
            RiversideBox(suite, "Door lintel", 0, 2.84f, 0, 1.3f, .94f, .18f, riversideTimber, SolidLayer);
            RiversideBox(suite, "Window apron", 0, .53f, depth, 2.22f, 1.06f, .22f, riversideStone, SolidLayer);
            RiversideBox(suite, "Guest window", 0, 1.96f, depth, 2.22f, 1.82f, .18f, riversideGlass, SolidLayer);
            RiversideBox(suite, "Window header", 0, 3.08f, depth, 2.22f, .44f, .22f, riversideStone, SolidLayer);
            RiversideBox(suite, "Glazing mullion", 0, 1.96f, depth + .11f, .1f, 1.82f, .11f, riversideGreen);
            RiversideSign(suite, RiversideHotelLayout.Number(room).ToString(), new Vector3(.99f, 1.62f, -.13f), .65f, .39f);
            var hinge = new GameObject("Guest room door hinge").transform;
            hinge.SetParent(suite, false);
            hinge.localPosition = new Vector3(-.62f, 0, 0);
            RiversideModel(hinge, ExteriorModel("RoomDoor", new Vector3(.62f, .015f, 0), new Vector3(1.30f, 1.07f, 1)));
            var door = RiversideBox(hinge, "Guest room door collider", .62f, 1.20f, 0, 1.23f, 2.38f, .10f, riversideTimber, SolidLayer);
            door.GetComponent<MeshRenderer>().enabled = false;

            var contents = new GameObject("Room furnishings").transform;
            contents.SetParent(suite, false);
            furniture = contents.gameObject;
            int tier = RiversideHotelLayout.Tier(room);
            RiversideBox(contents, "Bedroom rug", 0, .028f, 4.66f, 3.92f, .012f, 4.42f, riversideCarpet);
            RiversideBox(contents, "Bathroom privacy wall", 1.24f, 1.44f, 2.56f, 1.92f, 2.88f, .10f, riversideWall, SolidLayer);
            RiversideBox(contents, "Ceramic bathroom floor", 1.23f, .029f, 1.32f, 1.77f, .013f, 2.32f, riversideLinen, GroundLayer);
            RiversideModel(contents, GuestModel("Shower", new Vector3(1.63f, .025f, 2.02f), Vector3.one * .92f, -90));
            RiversideModel(contents, GuestModel("Toilet", new Vector3(1.67f, .025f, .63f), Vector3.one, -90));
            RiversideModel(contents, GuestModel("Vanity", new Vector3(1.88f, .025f, 1.28f), new Vector3(.86f, .94f, .86f), -90));
            RiversideBox(contents, "Bathroom fixtures collision", 1.73f, .47f, 1.30f, .79f, .9f, 2.1f, riversideTimber, SolidLayer)
                .GetComponent<MeshRenderer>().enabled = false;
            Color32 cover = tier == 2 ? new(65, 106, 98, 255) : tier == 1 ? new(156, 119, 72, 255) : new(117, 139, 139, 255);
            float bedWidth = 1.11f + tier * .32f;
            RiversideModel(contents, GuestModel("TwinBed", new Vector3(-.94f, .022f, 4.12f),
                new Vector3(bedWidth, 1.05f, 1.03f), 90, cover, "Linen_Blue"));
            RiversideBox(contents, "Bed collision", -.94f, .37f, 4.12f, 2.11f, .70f, bedWidth, riversideTimber, SolidLayer)
                .GetComponent<MeshRenderer>().enabled = false;
            RiversideModel(contents, GuestModel("Nightstand", new Vector3(-1.79f, .022f, 5.37f), Vector3.one, 90));
            RiversideModel(contents, GuestModel("Table", new Vector3(1.57f, .025f, 6.25f), new Vector3(1.03f, .93f, .77f), -90));
            if (tier > 0)
                RiversideModel(contents, GuestModel(tier == 2 ? "Minibar" : "LuggageRack",
                    new Vector3(-1.55f, .025f, 1.23f), Vector3.one, 0));
            AddRiversideLight(contents, "Guest room lamp", new Vector3(.1f, 2.65f, 4.8f), 6, .85f);
            contents.gameObject.SetActive(false);
            return hinge;
        }

        private GameObject RiversideBox(Transform parent, string name, float x, float y, float z,
            float width, float height, float depth, Material material, int layer = 0)
        {
            GameObject box = Box(name, new Vector3(x, y, z), new Vector3(width, height, depth), material, layer);
            box.transform.SetParent(parent, false);
            return box;
        }

        private static void RiversideModel(Transform parent, Transform model) => model.SetParent(parent, false);

        public void BuildRegionalSign(Transform parent, string caption, Vector3 at, float width, float height,
            Color ink)
        {
            RiversideBox(parent, caption + " board", at.x, at.y, at.z, width, height, .12f, RegionalSignBoard);
            var lettering = Sign(caption, at + Vector3.back * .071f, height * 1.15f, ink);
            lettering.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            lettering.transform.SetParent(parent, false);
        }

        private void RiversideSign(Transform parent, string text, Vector3 at, float width, float height) =>
            BuildRegionalSign(parent, text, at, width, height, HotelLettering);

        private static void AddRiversideLight(Transform parent, string name, Vector3 position, float range, float intensity)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            var light = node.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .91f, .74f);
            light.range = range;
            light.intensity = intensity;
            light.renderMode = LightRenderMode.ForceVertex;
        }
    }
}
