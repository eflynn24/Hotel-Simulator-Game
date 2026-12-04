using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private const float GuestRearDivider = -.54f;
        private const float GuestPartitionZ = 11.40f;
        private const float GuestDressingHallZ = 11.03f;
        private const float BathDoorX = .43f;
        private const float ClosetDoorX = -1.50f;
        private const float GuestAisleX = .22f;
        private static readonly float[] GuestBeds = { 8.15f, 10.00f };
        private readonly GameObject[,] guestCleanLinens = new GameObject[MotelService.RoomCount, 2];
        private readonly Light[] guestReadingLights = new Light[MotelService.RoomCount];
        private readonly Light[] guestBathLights = new Light[MotelService.RoomCount];
        private readonly Light[] guestDaylight = new Light[MotelService.RoomCount];
        private Material guestCarpet, guestWall, guestWood, guestTile, guestBathFloor, guestArtwork, guestScreen;

        private static Vector3 RoomPoint(int room, float x, float z) => new Vector3(RoomX[room] + x, FloorHeight(room), z);

        public static Vector3 GuestRoomThreshold(int room) => RoomDoor(room) + Vector3.forward * .67f;

        private static int GuestRoomSection(int room, Vector3 position) =>
            position.z < GuestPartitionZ ? 0 : position.x - RoomX[room] < GuestRearDivider ? 1 : 2;

        public static bool SameGuestRoomSection(int room, Vector3 a, Vector3 b) =>
            GuestRoomSection(room, a) == GuestRoomSection(room, b);

        public static void RouteInsideRoom(Queue<Vector3> route, int room, Vector3 origin, Vector3 destination)
        {
            int from = GuestRoomSection(room, origin), to = GuestRoomSection(room, destination);
            if (from == to)
            {
                // The long aisle stays clear when crossing from one end of the sleeping area to the other.
                if (from == 0 && Mathf.Abs(origin.z - destination.z) > 1.2f)
                {
                    route.Enqueue(RoomPoint(room, GuestAisleX, origin.z));
                    route.Enqueue(RoomPoint(room, GuestAisleX, destination.z));
                }
                route.Enqueue(destination);
                return;
            }

            if (from != 0)
            {
                float exit = from == 1 ? ClosetDoorX : BathDoorX;
                route.Enqueue(RoomPoint(room, exit, GuestPartitionZ + .27f));
                route.Enqueue(RoomPoint(room, exit, GuestDressingHallZ));
            }

            if (from == 0)
            {
                route.Enqueue(RoomPoint(room, GuestAisleX, origin.z));
                route.Enqueue(RoomPoint(room, GuestAisleX, GuestDressingHallZ));
            }
            if (to == 0)
            {
                route.Enqueue(RoomPoint(room, GuestAisleX, GuestDressingHallZ));
                route.Enqueue(RoomPoint(room, GuestAisleX, destination.z));
            }
            else
            {
                float entry = to == 1 ? ClosetDoorX : BathDoorX;
                route.Enqueue(RoomPoint(room, entry, GuestDressingHallZ));
                route.Enqueue(RoomPoint(room, entry, GuestPartitionZ + .27f));
            }
            route.Enqueue(destination);
        }

        private void PrepareGuestFinishes()
        {
            if (guestWall != null)
                return;
            guestWall = LobbySurface("Plaster", new Color32(229, 213, 184, 255), Vector2.one * .82f, .48f, 0, .63f);
            guestWood = LobbySurface("Wood", new Color32(172, 133, 89, 255), new Vector2(1.35f, .63f), .43f, .13f, .81f);
            guestCarpet = GuestFinish("Carpet", new Color32(172, 98, 86, 255), .86f, .34f);
            guestTile = GuestFinish("WallTile", new Color32(222, 230, 205, 255), .84f, .51f);
            guestBathFloor = GuestFinish("BathTile", new Color32(218, 200, 171, 255), 1.22f, .63f);
            guestArtwork = new Material(Resources.Load<Shader>("Lobby/PhotographedProp")) { name = "Desert print" };
            guestArtwork.SetTexture("_MainTex", Resources.Load<Texture2D>("Lobby/SaguaroSunset"));
            guestArtwork.SetFloat("_NormalStrength", 0f);
            guestArtwork.SetFloat("_Metalness", 0f);
            guestArtwork.SetFloat("_Roughness", .8f);
            guestScreen = Surface(new Color(.16f, .40f, .38f), .15f, 8, .56f);
            guestScreen.SetColor("_EmissionColor", new Color(.14f, .36f, .29f));
            materials.Add(guestArtwork);
            guestWall.SetFloat("_Contact", 0);
            guestWood.SetFloat("_Contact", 0);
            PrepareBenchmarkRoomFinishes();
        }

        private Material GuestFinish(string asset, Color color, float scale, float normal)
        {
            string path = "GuestRooms/Finishes/" + asset + "/";
            var material = new Material(Resources.Load<Shader>("Lobby/RoomFinish")) { name = "Guest room " + asset };
            material.SetTexture("_MainTex", Resources.Load<Texture2D>(path + "Albedo"));
            material.SetTexture("_NormalTex", Resources.Load<Texture2D>(path + "Normal"));
            material.SetTexture("_SurfaceTex", Resources.Load<Texture2D>(path + "Surface"));
            material.SetColor("_Tint", color);
            material.SetVector("_Scale", new Vector4(scale, scale, 0, 0));
            material.SetFloat("_NormalStrength", normal);
            material.SetFloat("_Variation", .84f);
            material.SetFloat("_Contact", 0);
            materials.Add(material);
            return material;
        }

        private Transform GuestModel(string model, Vector3 position, Vector3 scale, float heading = 0,
            Color32? tint = null, string role = "Paint") =>
            BoundModel("GuestRooms", model, position, scale, heading, tint, role, .017f);

        private void GuestCollision(string name, Vector3 position, Vector3 size) =>
            Box(name, position, size, guestWall, SolidLayer).GetComponent<MeshRenderer>().enabled = false;

        private void BuildGuestFrontWindow(float x, bool overview)
        {
            if (overview)
            {
                Box("Room front wall", new Vector3(x + 1.54f, 1.45f, 6.52f), new Vector3(1.91f, 2.9f, .19f), facade, SolidLayer);
                Box("Shadowed window recess", new Vector3(x + 1.54f, 1.64f, 6.396f), new Vector3(1.40f, 1.12f, .05f), window);
                ExteriorModel("Sash", new Vector3(x + 1.54f, 1.071f, 6.355f), new Vector3(1.11f, .61f, .79f),
                    180, new Color32(230, 219, 195, 255), "Paint_White");
                return;
            }

            const float z = 6.52f;
            x += 1.54f;
            Box("Room window knee wall", new Vector3(x, .535f, z), new Vector3(1.91f, 1.07f, .19f), facade, SolidLayer);
            Box("Room window header", new Vector3(x, 2.547f, z), new Vector3(1.91f, .707f, .19f), facade, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
                Box("Room window jamb", new Vector3(x + side * .814f, 1.63f, z), new Vector3(.282f, 1.12f, .19f), facade, SolidLayer);
            GuestCollision("Sash glazing collision", new Vector3(x, 1.63f, z), new Vector3(1.35f, 1.12f, .16f));
            Transform sash = ImportedLobbyModel("SashWindow", "Glazed guest room sash", new Vector3(x, 1.065f, z),
                new Vector3(1.09f, .615f, .90f), 0);
            TintImportedParts(sash, "Paint_White", LobbyCream);
        }

        private void BuildGuestSuite(int room)
        {
            float x = RoomX[room];
            BuildGuestSleepingArea(room, x);
            BuildGuestRearRooms(room, x);
            if (room == BenchmarkRoom)
                BuildBenchmarkRoomDetails(x);
        }

        private void BuildGuestSleepingArea(int room, float x)
        {
            GuestModel("Curtains", new Vector3(x + 1.54f, .86f, 6.70f), new Vector3(.69f, .60f, .74f),
                0, new Color32(168, 111, 82, 255), "Velvet_Wine");
            Box("Oak window stool", new Vector3(x + 1.54f, 1.053f, 6.65f), new Vector3(1.48f, .060f, .22f), guestWood);
            ExteriorModel("Condenser", new Vector3(x + 1.56f, .01f, 6.63f), new Vector3(.87f, .60f, .55f));
            guestDaylight[room] = WarmLight(new Vector3(x + 1.52f, 1.83f, 6.79f), 4.6f, .78f);
            guestDaylight[room].type = LightType.Spot;
            guestDaylight[room].spotAngle = 105;
            guestDaylight[room].transform.rotation = Quaternion.LookRotation(new Vector3(-.31f, -.23f, .92f));
            guestDaylight[room].color = new Color(.78f, .88f, 1f);

            Color32 cover = (room % 3) switch
            {
                1 => new Color32(173, 126, 97, 255),
                2 => new Color32(133, 157, 149, 255),
                _ => new Color32(151, 157, 105, 255)
            };
            for (int index = 0; index < GuestBeds.Length; index++)
            {
                float z = GuestBeds[index];
                Transform bed = GuestModel("TwinBed", new Vector3(x - 1.32f, .01f, z),
                    new Vector3(1.10f, 1.06f, 1.02f), 90, cover, "Linen_Blue");
                if (room == BenchmarkRoom)
                    foreach (MeshRenderer renderer in bed.GetComponentsInChildren<MeshRenderer>())
                    {
                        Material[] finishes = renderer.sharedMaterials;
                        for (int slot = 0; slot < finishes.Length; slot++)
                            if (finishes[slot].name == "Linen_Blue")
                                finishes[slot] = benchmarkBedspread;
                        renderer.sharedMaterials = finishes;
                    }
                GuestCollision("Bed footprint", new Vector3(x - 1.32f, .31f, z), new Vector3(2.06f, .62f, 1.13f));
                foreach (Transform part in bed.GetComponentsInChildren<Transform>())
                    if (part.name == "Clean_Linens")
                    {
                        guestCleanLinens[room, index] = part.gameObject;
                        break;
                    }
            }
            GuestModel("Nightstand", new Vector3(x - 2.02f, .009f, 9.07f), new Vector3(.98f, 1f, 1f), 90);
            GuestCollision("Nightstand footprint", new Vector3(x - 2.02f, .31f, 9.07f), new Vector3(.46f, .62f, .55f));
            GuestModel("Sconce", new Vector3(x - 2.365f, 1.09f, 9.07f), Vector3.one * .78f, 90);
            guestReadingLights[room] = WarmLight(new Vector3(x - 1.98f, 1.72f, 9.07f), 3.2f, .80f);
            guestReadingLights[room].color = new Color(1f, .82f, .59f);
            if (room != BenchmarkRoom)
            {
                Box("Stained oak bed-wall wainscot", new Vector3(x - 2.338f, .48f, 9.0f),
                    new Vector3(.034f, .92f, 4.64f), guestWood);
                Box("Beveled bed-wall cap", new Vector3(x - 2.303f, .948f, 9.0f),
                    new Vector3(.086f, .043f, 4.65f), oak);
                Box("Bed-wall baseboard", new Vector3(x - 2.303f, .06f, 9.0f),
                    new Vector3(.063f, .105f, 4.64f), oak);
            }
            Box("Walnut desert print frame", new Vector3(x - 2.337f, 1.59f, 8.10f), new Vector3(.05f, .53f, .68f), guestWood);
            Box("Desert print mat", new Vector3(x - 2.307f, 1.59f, 8.10f), new Vector3(.017f, .47f, .62f), trim);
            Box("Desert print", new Vector3(x - 2.294f, 1.59f, 8.10f), new Vector3(.010f, .39f, .54f), guestArtwork);

            GuestModel("Table", new Vector3(x + 1.94f, .007f, 7.65f), new Vector3(.70f, 1.015f, .66f), -90);
            GuestCollision("Writing desk footprint", new Vector3(x + 1.94f, .34f, 7.65f), new Vector3(.40f, .68f, .97f));
            roomServiceTray[room] = Node("Room service tray", new Vector3(x + 1.91f, .781f, 7.61f)).gameObject;
            Piece(roomServiceTray[room].transform, "Meal tray", new Vector3(0, .035f, 0), new Vector3(.32f, .055f, .38f), iron);
            Piece(roomServiceTray[room].transform, "Covered plate", new Vector3(-.025f, .14f, -.056f),
                new Vector3(.24f, .15f, .21f), cream);
            Piece(roomServiceTray[room].transform, "Drink", new Vector3(.088f, .14f, .12f), new Vector3(.09f, .16f, .09f), teal);
            roomServiceTray[room].SetActive(false);

            GuestModel("Minibar", new Vector3(x + 2.12f, .01f, 9.46f), new Vector3(1.22f, .93f, .54f), -90);
            GuestCollision("Minibar footprint", new Vector3(x + 2.12f, .42f, 9.46f), new Vector3(.50f, .84f, .89f));
            GuestModel("Television", new Vector3(x + 2.08f, .871f, 9.43f), Vector3.one * .87f, -90);
            tvIndicator[room] = Box("Active CRT picture", new Vector3(x + 1.827f, 1.103f, 9.383f),
                new Vector3(.012f, .213f, .292f), guestScreen);
            tvIndicator[room].SetActive(false);

            Transform fan = LobbyAsset("ceiling_fan", "Guest room ceiling fan",
                new Vector3(x - .22f, 2.43f, 9.02f) + roomBuildOffset, Vector3.one * .73f);
            foreach (Transform part in fan.GetComponentsInChildren<Transform>())
                if (part.name.Contains("blades"))
                {
                    fans.Add(part);
                    break;
                }
            roomLighting[room] = WarmLight(new Vector3(x - .38f, 2.36f, 8.91f), 4.9f, 1.18f);
            roomLighting[room].color = new Color(1f, .87f, .71f);
        }

        private void BuildGuestRearRooms(int room, float x)
        {
            const float left = -2.43f, right = 2.43f;
            const float halfOpening = .555f;
            GuestPartition(x, left, ClosetDoorX - halfOpening);
            GuestPartition(x, ClosetDoorX + halfOpening, BathDoorX - halfOpening);
            GuestPartition(x, BathDoorX + halfOpening, right);
            foreach (float doorX in new[] { ClosetDoorX, BathDoorX })
                Box("Room partition lintel", new Vector3(x + doorX, 2.54f, GuestPartitionZ),
                    new Vector3(1.11f, .72f, .13f), guestWall, SolidLayer);
            Box("Bathroom and closet dividing wall", new Vector3(x + GuestRearDivider, 1.44f, 12.34f),
                new Vector3(.14f, 2.88f, 1.86f), guestWall, SolidLayer);
            GuestModel("BathCasing", new Vector3(x + BathDoorX, .01f, GuestPartitionZ), Vector3.one);
            GuestModel("ClosetCasing", new Vector3(x + ClosetDoorX, .01f, GuestPartitionZ), Vector3.one);

            Material bathWall = room == BenchmarkRoom ? benchmarkBathTile : guestTile;
            Box("Bathroom floor tiles", new Vector3(x + .957f, .012f, 12.33f), new Vector3(2.826f, .026f, 1.80f), guestBathFloor, GroundLayer);
            Box("Bathroom tiled back wall", new Vector3(x + .954f, .99f, 13.194f), new Vector3(2.82f, 1.96f, .045f), bathWall);
            Box("Bathroom tiled shower wall", new Vector3(x + 2.35f, .99f, 12.32f), new Vector3(.042f, 1.96f, 1.74f), bathWall);
            Box("Bathroom tiled divider", new Vector3(x + GuestRearDivider + .077f, .99f, 12.34f),
                new Vector3(.030f, 1.96f, 1.78f), bathWall);
            Box("Teal bath tile band", new Vector3(x + .954f, 1.14f, 13.164f), new Vector3(2.82f, .097f, .018f), railPaint);
            Box("Teal shower tile band", new Vector3(x + 2.321f, 1.14f, 12.32f), new Vector3(.016f, .097f, 1.74f), railPaint);

            GuestModel("Vanity", new Vector3(x + .85f, .025f, 12.97f), new Vector3(1.12f, .96f, .86f), 180);
            GuestCollision("Vanity footprint", new Vector3(x + .85f, .44f, 12.96f), new Vector3(.71f, .84f, .40f));
            GuestModel("Mirror", new Vector3(x + .85f, 1.18f, 13.142f), new Vector3(1.05f, .97f, .68f), 180);
            GuestModel("Shower", new Vector3(x + 1.87f, .024f, 12.71f), new Vector3(.92f, .99f, .96f), -90);
            GuestCollision("Shower enclosure collision", new Vector3(x + 1.88f, 1.01f, 12.73f),
                new Vector3(.83f, 1.98f, .83f));
            GuestModel("Toilet", new Vector3(x - .10f, .024f, 12.84f), Vector3.one, 180);
            GuestCollision("Toilet footprint", new Vector3(x - .10f, .24f, 12.84f), new Vector3(.39f, .45f, .59f));
            GuestModel("ToiletPaper", new Vector3(x - .426f, .67f, 12.57f), Vector3.one, 90);
            GuestModel("TowelRail", new Vector3(x + 2.297f, .39f, 11.87f), new Vector3(.83f, .71f, .85f), -90);
            GuestModel("Sconce", new Vector3(x + .85f, 1.66f, 13.13f), Vector3.one * .59f, 180);
            guestBathLights[room] = WarmLight(new Vector3(x + .85f, 2.19f, 12.72f), 2.38f, 1.14f);
            guestBathLights[room].color = new Color(1f, .93f, .83f);

            Box("Cedar closet floor", new Vector3(x - 1.476f, .012f, 12.34f), new Vector3(1.79f, .026f, 1.80f), guestWood, GroundLayer);
            GuestModel("ClosetFitout", new Vector3(x - 1.48f, .025f, 12.94f),
                new Vector3(1.02f, .99f, .93f), 180);
            GuestCollision("Closet storage footprint", new Vector3(x - 1.48f, 1.02f, 12.99f), new Vector3(1.60f, 2f, .43f));
            Vector3 rack = RackPosition(room) - roomBuildOffset;
            GuestModel("LuggageRack", new Vector3(rack.x, .024f, rack.z), Vector3.one, 180);
            GuestCollision("Luggage rack footprint", new Vector3(rack.x, .25f, rack.z), new Vector3(.71f, .48f, .43f));
        }

        private void GuestPartition(float x, float left, float right) =>
            Box("Guest suite privacy wall", new Vector3(x + (left + right) / 2f, 1.44f, GuestPartitionZ),
                new Vector3(right - left, 2.88f, .13f), guestWall, SolidLayer);

        private void UpdateGuestDaylight(float daylight)
        {
            foreach (Light light in guestDaylight)
                if (light != null)
                    light.intensity = .80f * daylight;
        }
    }
}
