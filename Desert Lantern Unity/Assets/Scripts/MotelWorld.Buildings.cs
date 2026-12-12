using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        public const float ReceptionExtension = .9f;
        public const float ReceptionBackWall = 8.58f + ReceptionExtension;
        public static readonly Vector3 ComputerApproach = new Vector3(-10.22f, 0, 8.24f);
        public static readonly Vector3 DeskFrontCorner = new Vector3(-11.30f, 0, 6.72f);
        public static readonly Vector3 DeskBackCorner = new Vector3(-11.30f, 0, 8.24f);
        public Transform ReceptionComputer { get; private set; }
        public MeshCollider ReceptionScreen { get; private set; }
        private Material receptionScreenMaterial;
        private const float ReceptionDesktopInset = .035f;
        private Rect receptionDesktopViewport;

        internal static Rect FitReceptionDesktop(float glassAspect, float desktopAspect)
        {
            float span = 1 - 2 * ReceptionDesktopInset;
            float width = span * Mathf.Min(1, desktopAspect / glassAspect);
            float height = span * Mathf.Min(1, glassAspect / desktopAspect);
            return new Rect((1 - width) / 2, (1 - height) / 2, width, height);
        }

        public bool TryReceptionDesktopUv(Vector2 glassUv, out Vector2 desktopUv)
        {
            Rect viewport = receptionDesktopViewport;
            desktopUv = (glassUv - viewport.position) / viewport.size;
            return glassUv.x >= viewport.xMin && glassUv.x <= viewport.xMax &&
                glassUv.y >= viewport.yMin && glassUv.y <= viewport.yMax;
        }

        public void SetReceptionDesktop(RenderTexture desktop)
        {
            Vector3 glassSize = ReceptionScreen.bounds.size;
            receptionDesktopViewport = FitReceptionDesktop(glassSize.x / glassSize.y, (float)desktop.width / desktop.height);
            Rect viewport = receptionDesktopViewport;
            Vector2 scale = new Vector2(1 / viewport.width, 1 / viewport.height);
            receptionScreenMaterial.mainTexture = desktop;
            receptionScreenMaterial.mainTextureScale = scale;
            receptionScreenMaterial.mainTextureOffset = -Vector2.Scale(viewport.position, scale);
            var glow = new GameObject("CRT screen glow");
            glow.transform.SetParent(ReceptionScreen.transform, false);
            glow.transform.position = ReceptionScreen.bounds.center + Vector3.forward * .08f;
            Light light = glow.AddComponent<Light>();
            light.type = LightType.Point;
            light.renderMode = LightRenderMode.ForceVertex;
            light.color = new Color(.58f, .82f, .85f);
            light.intensity = .12f;
            light.range = .50f;
        }

        public static Vector3 RoomDoor(int room) => new Vector3(RoomX[room], FloorHeight(room), 6.43f);
        public static Vector3 BagDrop(int room) => RoomPoint(room, -1.43f, 11.83f);
        public static Vector3 RackPosition(int room) => RoomPoint(room, -1.58f, 12.32f) + Vector3.up * .545f;
        public static int InteriorRoom(Vector3 position)
        {
            if (position.z < 6.50f || position.z > 13.35f)
                return -1;
            for (int room = 0; room < RoomX.Length; room++)
                if (Mathf.Abs(position.x - RoomX[room]) < 2.42f && NearFloor(position, RoomDoor(room)))
                    return room;
            return -1;
        }

        private Material siding, oak, trim, linen, runner, carpet, tile, stone, leaf, lamp, dark, facade, railPaint, shadowGlass;
        private readonly Light[] roomLighting = new Light[MotelService.RoomCount];
        private readonly Transform[] roomDoors = new Transform[MotelService.RoomCount];
        private readonly List<Transform> fans = new List<Transform>();

        private void CreateFinishes()
        {
            facade = ExteriorFinish("Stucco", new Color(.97f, .88f, .77f), Vector2.one * .71f, .57f);
            facade.SetFloat("_WallWeathering", 1);
            railPaint = Surface(new Color32(69, 105, 94, 255), .53f, 21, .31f, .14f);
            shadowGlass = Surface(new Color32(62, 74, 78, 255), .24f, 23, .38f);
            siding = Surface(new Color32(106, 84, 68, 255), .46f, 19, .19f, grainStretch: .16f);
            oak = Surface(new Color32(144, 100, 60, 255), .29f, 17, .31f, grainStretch: .15f);
            ApplySurfaceDetail(oak, "Wood", 1.25f, .61f);
            trim = Surface(new Color32(219, 210, 188, 255), .25f, 9);
            linen = Surface(new Color32(231, 226, 213, 255), .19f, 34, .12f);
            runner = Surface(new Color32(105, 116, 82, 255), .43f, 24);
            carpet = Surface(new Color32(99, 56, 54, 255), .51f, 38, .08f);
            tile = Surface(new Color32(162, 149, 130, 255), .24f, 29, .36f);
            stone = Surface(new Color32(128, 129, 113, 255), .75f, 5);
            leaf = Surface(new Color32(56, 96, 58, 255), .35f, 9);
            lamp = Surface(new Color32(255, 235, 194, 255), 0, 1);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor", new Color(.37f, .23f, .10f));
            dark = Surface(new Color32(47, 47, 43, 255), .19f, 8);
        }

        private void BuildRoom(int room, bool overview)
        {
            float x = RoomX[room];
            if (!overview)
                PrepareGuestFinishes();
            Material wall = overview ? plaster : room == BenchmarkRoom ? benchmarkClay : guestWall;
            Box("Room floor", new Vector3(x, -.04f, 9.91f), new Vector3(4.92f, .10f, 6.92f), overview ? carpet : guestCarpet, GroundLayer);
            Box("Room back wall", new Vector3(x, 1.45f, 13.30f), new Vector3(5, 2.9f, .15f), wall, SolidLayer);
            Box("Room west wall", new Vector3(x - 2.43f, 1.45f, 9.89f), new Vector3(.15f, 2.9f, 6.8f), wall, SolidLayer);
            if (room == 3 || room == 7 || room == 9 || room == 11)
                Box("Wing east wall", new Vector3(x + 2.43f, 1.45f, 9.89f), new Vector3(.15f, 2.9f, 6.8f), wall, SolidLayer);
            Box("Room entry wall", new Vector3(x - 1.54f, 1.45f, 6.52f),
                new Vector3(1.91f, 2.9f, .19f), facade, SolidLayer);
            BuildGuestFrontWindow(x, overview);
            Box("Door header", new Vector3(x, 2.54f, 6.52f), new Vector3(1.22f, .72f, .19f), siding, SolidLayer);
            Box("Room ceiling", new Vector3(x, 2.91f, 9.90f), new Vector3(5.01f, .12f, 6.93f), linen, SolidLayer);
            Box("Crown molding", new Vector3(x, 2.79f, 13.19f), new Vector3(4.8f, .13f, .065f), oak);
            Box("Back baseboard", new Vector3(x, .11f, 13.19f), new Vector3(4.8f, .15f, .065f), oak);

            roomDoors[room] = Node("Door " + (room + 1) + " hinge", new Vector3(x - .55f, 0, 6.43f));
            Piece(roomDoors[room], "Door leaf collision", new Vector3(.55f, 1.08f, 0),
                new Vector3(1.10f, 2.14f, .075f), teal, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            Transform door = ExteriorModel("RoomDoor", new Vector3(x, .004f, 6.43f),
                new Vector3(1.28f, 1.02f, .83f), 180, new Color32(68, 101, 93, 255), "Paint_White");
            door.SetParent(roomDoors[room], true);
            for (int side = -1; side <= 1; side += 2)
                Box("Door trim", new Vector3(x + side * .59f, 1.08f, 6.39f), new Vector3(.10f, 2.17f, .10f), railPaint);
            bool benchmark = room == BenchmarkRoom && !overview;
            if (benchmark)
                BuildRoomNumberHousing(x);
            else
                Box("Room number enamel", new Vector3(x, 2.34f, 6.354f), new Vector3(.47f, .25f, .065f), teal);
            var numberColor = benchmark ? new Color32(26, 49, 45, 255) : new Color32(255, 221, 165, 255);
            TextMeshPro plate = LobbyLettering((room + 101).ToString(), new Vector3(x, 2.34f, benchmark ? 6.280f : 6.302f), .204f, numberColor);
            plate.fontStyle = FontStyles.Bold;
            if (!benchmark)
                exteriorRoomNumbers.Add(plate);
            // The facade remains the wall collider. Apply authored carpentry and equipment to its front.
            Box("Guest lintel", new Vector3(x, 2.49f, 6.37f), new Vector3(1.38f, .085f, .13f), oak);
            Box("Guest window header", new Vector3(x + 1.54f, 2.22f, 6.365f), new Vector3(1.58f, .080f, .13f), oak);
            Box("Facade belt course", new Vector3(x, .31f, 6.384f), new Vector3(4.86f, .09f, .082f), trim);
            Box("Stucco plinth", new Vector3(x + 1.50f, .151f, 6.414f), new Vector3(1.69f, .29f, .066f), exteriorConcrete);
            OutdoorLantern(new Vector3(x + .78f, 1.90f, 6.405f), 5.65f);

            ExteriorModel("Condenser", new Vector3(x + 1.54f, -.03f, 6.38f),
                new Vector3(.95f, .67f, .83f), 180);
            if (!overview && room < 4)
            {
                AuthoredModel("SandstoneBase", new Vector3(x - 1.54f, .006f, 6.407f), Vector3.one);
                AuthoredModel("SandstoneBase", new Vector3(x + 1.54f, .006f, 6.407f), Vector3.one);
            }
            else
                for (int side = -1; side <= 1; side += 2)
                    Box("Foot of stucco wall", new Vector3(x + side * 1.49f, .10f, 6.407f),
                        new Vector3(1.76f, .18f, .075f), stone);
            if (overview)
                return;

            int firstInteriorObject = root.childCount;
            BuildGuestSuite(room);
            BuildRoomMess(room);
            BuildFurniture(room);
            CacheRoomPresentation(room, firstInteriorObject);
        }

        private void BuildUpperWalkway(bool overview)
        {
            Box("Upper balcony floor", new Vector3(3.5f, 2.97f, 5.70f), new Vector3(20.45f, .22f, 2.18f), exteriorConcrete, GroundLayer);
            BuildBalconyRails(-6.72f, 20.45f, 4.70f, 8);
            if (overview)
                Box("Walkway fascia board", new Vector3(3.5f, 2.94f, 4.58f), new Vector3(20.73f, .24f, .12f), railPaint);
            else
                for (int bay = 0; bay < 4; bay++)
                    AuthoredModel("VerandaFascia", new Vector3(-4f + 5f * bay, 2.94f, 4.554f), Vector3.one);
            Box("Ground-floor walkway", new Vector3(3.5f, -.035f, 5.66f),
                new Vector3(20.3f, .09f, 2.22f), exteriorConcrete, GroundLayer);
            for (int joint = 0; joint < 16; joint++)
                Box("Walkway control joint", new Vector3(-6.17f + joint * 1.27f, .011f, 5.67f),
                    new Vector3(.014f, .002f, 2.18f), stone);
            for (int i = 0; i <= 4; i++)
            {
                float x = -6.5f + 5f * i;
                GameObject post = Box("Walkway timber post", new Vector3(x, 2.70f, 4.71f),
                    new Vector3(.185f, 5.40f, .20f), railPaint, SolidLayer);
                GameObject footing = Box("Cast concrete post base", new Vector3(x, .34f, 4.71f),
                    new Vector3(.31f, .68f, .34f), exteriorConcrete, SolidLayer);
                if (!overview)
                {
                    post.GetComponent<MeshRenderer>().enabled = false;
                    footing.GetComponent<MeshRenderer>().enabled = false;
                    AuthoredModel("VerandaColumn", new Vector3(x, 0f, 4.71f), Vector3.one);
                }
            }
            Box("Upper walkway soffit", new Vector3(3.5f, 6.08f, 5.67f), new Vector3(20.7f, .15f, 2.20f), siding);
            GableRoof("Wing gable", 3.5f, 6.18f, 9.36f, 20.80f, 9.50f, 1.55f, false);
            RoofGutter(3.5f, 6.17f, 4.55f, 20.90f);
            foreach (float end in new[] { -6.69f, 13.68f })
            {
                ExteriorModel("Downspout", new Vector3(end, .02f, 4.54f), new Vector3(.78f, .96f, .76f), 180);
                ExteriorModel("Downspout", new Vector3(end, 3.05f, 4.54f), new Vector3(.78f, .97f, .76f), 180);
            }
        }

        private const float StairModelOffsetY = -.13f;
        private const float StairModelScaleY = 1.27f;
        private const float StairModelLength = 3.98f;

        // Heights follow the imported oak tread spacing used by the production stair colliders.
        public static float StairTreadHeight(float worldZ)
        {
            float run = StairTop.z - StairFoot.z;
            float modelZ = (StairFoot.z + run * .43f - worldZ) * StairModelLength / run;
            if (modelZ > 1.63f)
                return StairFoot.y;
            int tread = Mathf.Clamp(Mathf.FloorToInt((1.63f - modelZ) / .25f), 0, 12);
            return StairModelOffsetY + (.19f + tread * .19f) * StairModelScaleY;
        }

        private void BuildExternalStairs()
        {
            Vector3 span = StairTop - StairFoot;
            float run = span.z;
            float rise = span.y;
            float length = span.magnitude;
            float angle = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            // Match the imported oak stair model with individual collision treads.
            // A continuous ramp lets the capsule glide while the legs run in place.
            const int treadCount = 13;
            for (int tread = 0; tread < treadCount; tread++)
            {
                float modelZ = 1.63f - (tread + .5f) * .25f;
                float z = StairFoot.z + run * .43f - modelZ * run / StairModelLength;
                float top = StairTreadHeight(z);
                var walkingSurface = Box("Stair walking surface", new Vector3(StairFoot.x, top - .06f, z),
                    new Vector3(1.85f, .12f, .43f), trim, GroundLayer);
                walkingSurface.GetComponent<MeshRenderer>().enabled = false;
            }
            ExteriorModel("StairFlight", new Vector3(StairFoot.x, StairModelOffsetY, StairFoot.z + run * .43f),
                new Vector3(1.90f, StairModelScaleY, run / StairModelLength), 180f,
                new Color32(101, 105, 91, 255), "Painted_White", 0f);
            Box("Upper stair landing", new Vector3(14.13f, UpperFloor - .10f, 5.97f),
                new Vector3(3.29f, .20f, 1.66f), trim, GroundLayer);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 railSide = Vector3.right * (side * .99f);
                var handrail = Box("Stair handrail collision", (StairFoot + StairTop) * .5f + railSide + Vector3.up * 1.08f,
                    new Vector3(.12f, .12f, length), railPaint, SolidLayer);
                handrail.transform.rotation = Quaternion.Euler(-angle, 0, 0);
                handrail.GetComponent<MeshRenderer>().enabled = false;
                for (int post = 0; post <= 6; post++)
                    Box("Stair rail post collision", StairFoot + span * (post / 6f) + railSide + Vector3.up * .50f,
                        new Vector3(.09f, 1f, .09f), railPaint, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
                for (int segment = 0; segment < 3; segment++)
                {
                    Vector3 center = StairFoot + span * ((segment + .5f) / 3f) + railSide;
                    Transform guard = ExteriorModel("BalconyRail", center, new Vector3(length / (2.53f * 3f), .91f, .82f), -90,
                        new Color32(93, 108, 105, 255), "Galvanized");
                    guard.localRotation = Quaternion.AngleAxis(-angle, Vector3.right) * guard.localRotation;
                }
            }
            Box("Landing guard", new Vector3(14.16f, UpperFloor + .92f, 6.79f),
                new Vector3(3.14f, .12f, .12f), railPaint, SolidLayer);
            Sign("UPPER ROOMS", new Vector3(14.84f, 1.35f, -.27f), .20f, Color.white);
        }

        private void BuildReception(bool overview)
        {
            const float x = -9.65f;
            Material officePlaster = overview ? oak : LobbySurface("Plaster", LobbyCream, new Vector2(.77f, .77f), .45f, 0, .81f);
            Material officeCeiling = overview ? linen : LobbySurface("Plaster", LobbyCream, new Vector2(.65f, .65f), .26f, 0, .61f);
            Box("Office floor", new Vector3(x, -.04f, 6.43f + ReceptionExtension / 2), new Vector3(4.65f, .095f, 4.65f + ReceptionExtension), overview ? tile : LobbySurface("Tile", LobbyClay * 1.40f, new Vector2(1.10f, 1.10f), .88f, 0, 1f), GroundLayer);
            Box("Rear office wall", new Vector3(x, 1.48f, 8.68f + ReceptionExtension), new Vector3(4.79f, 2.96f, .2f), officePlaster, SolidLayer);
            Box("West wall window base", new Vector3(-12, .38f, 6.42f + ReceptionExtension / 2), new Vector3(.20f, .76f, 4.69f + ReceptionExtension), officePlaster, SolidLayer);
            Box("West wall window header", new Vector3(-12, 2.68f, 6.42f + ReceptionExtension / 2), new Vector3(.20f, .56f, 4.69f + ReceptionExtension), officePlaster, SolidLayer);
            Box("West wall south jamb", new Vector3(-12, 1.58f, 4.65f + ReceptionExtension), new Vector3(.20f, 1.65f, 1.15f), officePlaster, SolidLayer);
            Box("West wall north jamb", new Vector3(-12, 1.58f, 8.0f + ReceptionExtension / 2), new Vector3(.20f, 1.65f, 1.40f + ReceptionExtension), officePlaster, SolidLayer);
            GameObject window = Box("Picture window collision", new Vector3(-12, 1.58f, 6.275f),
                new Vector3(.16f, 1.65f, 2.10f), dark, SolidLayer);
            window.GetComponent<MeshRenderer>().enabled = false;
            Box("East wall south pier", new Vector3(-7.31f, 1.48f, 4.98f), new Vector3(.20f, 2.96f, 1.73f), officePlaster, SolidLayer);
            Box("East wall north pier", new Vector3(-7.31f, 1.48f, 8.24f), new Vector3(.20f, 2.96f, 2.56f), officePlaster, SolidLayer);
            const float windowZ = 6.38f;
            Box("East window base", new Vector3(-7.31f, .56f, windowZ), new Vector3(.20f, 1.12f, 1.17f), officePlaster, SolidLayer);
            Box("East window header", new Vector3(-7.31f, 2.57f, windowZ), new Vector3(.20f, .78f, 1.17f), officePlaster, SolidLayer);
            Box("East glazing collision", new Vector3(-7.31f, 1.66f, windowZ),
                new Vector3(.15f, 1.06f, 1.17f), shadowGlass, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            Box("Entrance left jamb wall", new Vector3(-11.27f, 1.48f, 4.10f), new Vector3(1.65f, 2.96f, .20f), facade, SolidLayer);
            if (overview)
                Box("Entrance right jamb wall", new Vector3(-8.14f, 1.48f, 4.10f), new Vector3(1.86f, 2.96f, .20f), facade, SolidLayer);
            else
                BuildReceptionFrontWindow(facade);
            Box("Entrance header", new Vector3(-9.75f, 2.64f, 4.10f), new Vector3(1.45f, .64f, .22f), siding, SolidLayer);
            Box("Office ceiling", new Vector3(x, 2.96f, 6.36f + ReceptionExtension / 2), new Vector3(4.95f, .15f, 4.98f + ReceptionExtension), officeCeiling, SolidLayer);
            if (overview)
                Glazing(-8.18f, 1.55f, 3.96f, 1.35f, .91f);
            GableRoof("Office main roof", x, 3.03f, 6.31f + ReceptionExtension / 2, 5.25f, 5.50f + ReceptionExtension, 1.39f, true, !overview);
            GableRoof("Office entry porch", x, 2.62f, 3.62f, 5.28f, 2.13f, 1.03f, true, !overview);
            ExteriorModel("Downspout", new Vector3(-11.99f, 0, 3.97f), new Vector3(.67f, .84f, .63f), 180);
            RoofGutter(x, 3.03f, 4.08f, 5.23f);
            for (int side = -1; side <= 1; side += 2)
            {
                float postX = x + side * 2.30f;
                Box("Porch support", new Vector3(postX, 1.35f, 2.75f), new Vector3(.19f, 2.70f, .19f), fasciaPaint, SolidLayer);
                Box("Porch stone pedestal", new Vector3(postX, .39f, 2.75f), new Vector3(.42f, .78f, .42f), stone, SolidLayer);
            }
            if (!overview)
                BuildReceptionPorchFinish(x);
            Box("Motel porcelain enamel sign", new Vector3(x, 3.15f, 2.48f), new Vector3(2.87f, .79f, .09f), fasciaPaint);
            Box("Sign brass inlay", new Vector3(x, 2.78f, 2.427f), new Vector3(2.74f, .027f, .025f), cream);
            LobbyLettering("Desert Lantern", new Vector3(x, 3.31f, 2.419f), .30f, new Color32(247, 215, 156, 255));
            LobbyLettering("M O T E L", new Vector3(x, 3.03f, 2.419f), .23f, new Color32(247, 215, 156, 255));
            Box("Reception plaque", new Vector3(x, 2.63f, 2.47f), new Vector3(1.23f, .21f, .08f), teal);
            Sign("RECEPTION", new Vector3(x, 2.63f, 2.42f), .16f, new Color32(250, 222, 170, 255));
            Box("Office entrance landing", new Vector3(-9.75f, -.045f, 3.3f), new Vector3(3.99f, .105f, 1.60f), tile, GroundLayer);
            if (overview)
                return;

            Material walnut = LobbySurface("Wood", LobbyWalnut * 1.20f, new Vector2(1.8f, .65f), .52f, .13f);
            Material honey = LobbySurface("Wood", LobbyHoney, new Vector2(1.8f, .65f), .45f, .04f);
            Material paneling = LobbySurface("Wood", LobbyHoney * .94f, new Vector2(.75f, .58f), .57f, .85f, .82f);
            Material tealPaint = LobbySurface("Plaster", LobbyTeal * 1.34f, new Vector2(1.05f, 1.05f), .41f, 0, .56f);
            Material brass = Surface(new Color32(173, 128, 72, 255), .31f, 20, .54f, .79f);
            ApplySurfaceDetail(brass, "Wood", 2.4f, .09f);
            Box("Staff wall walnut wainscot", new Vector3(-9.66f, .59f, 9.474f),
                new Vector3(4.54f, 1.16f, .026f), paneling);
            Box("Continuous staff wall chair rail", new Vector3(-9.66f, 1.175f, 9.445f),
                new Vector3(4.55f, .061f, .085f), honey);
            Box("Walnut waiting wall paneling", new Vector3(-11.884f, 1.55f, 8.01f),
                new Vector3(.021f, 2.65f, 2.23f), paneling);
            Box("Painted teal wainscot", new Vector3(-7.416f, .532f, 6.76f),
                new Vector3(.014f, 1.02f, 5.18f), tealPaint);
            Box("Counter collision", new Vector3(-9.37f, .54f, 7.43f),
                new Vector3(2.87f, 1.08f, .79f), oak, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            BuildReceptionFinish(walnut, honey, paneling);
            BuildReceptionReconstruction();
            BuildReceptionComputer();
            BuildReceptionArchitecture(walnut, honey);
            BuildReceptionGrille(tealPaint);
            heldReceptionKey = Node("Held room key", Vector3.zero);
            Piece(heldReceptionKey, "Held key bow", new Vector3(0, .045f, 0), new Vector3(.057f, .052f, .023f), brass);
            Piece(heldReceptionKey, "Held key shaft", new Vector3(0, -.024f, 0), new Vector3(.019f, .094f, .019f), brass);
            Piece(heldReceptionKey, "Held key tooth", new Vector3(.015f, -.06f, 0), new Vector3(.021f, .023f, .018f), brass);
            heldReceptionKey.gameObject.SetActive(false);
            Box("Walnut key rack", new Vector3(-9.43f, 1.65f, 8.50f + ReceptionExtension), new Vector3(1.13f, .70f, .15f), walnut);
            for (int room = 0; room < MotelService.RoomCount; room++)
            {
                Vector3 key = ReceptionKey(room);
                Box("Room number plate", key + Vector3.up * .09f, new Vector3(.18f, .072f, .025f), brass);
                LobbyLettering((room + 101).ToString(), key + new Vector3(0, .09f, -.026f), .080f, Color.black);
                Transform hook = Node("Room key " + (room + 1), key);
                Piece(hook, "Hanging brass key", Vector3.down * .044f, new Vector3(.019f, .11f, .021f), brass);
                Piece(hook, "Key bow", Vector3.up * .015f, new Vector3(.053f, .049f, .024f), brass);
                receptionKeys[room] = hook.gameObject;
            }
            Box("Daily checklist frame", new Vector3(-8.56f, 1.86f, 8.53f + ReceptionExtension), new Vector3(.49f, .72f, .08f), walnut);
            Box("Daily checklist paper", new Vector3(-8.56f, 1.86f, 8.48f + ReceptionExtension), new Vector3(.42f, .65f, .02f), cream);
            receptionChecklist = LobbyLettering("Today", new Vector3(-8.56f, 1.86f, 8.46f + ReceptionExtension), .071f, Color.black);
            receptionChecklist.lineSpacing = 4.2f;
            GameObject signFrame = Cylinder("Oval motel sign frame", new Vector3(-9.64f, 2.36f, 8.511f + ReceptionExtension),
                new Vector3(1.64f, .034f, .55f), walnut);
            signFrame.transform.rotation = Quaternion.Euler(90, 0, 0);
            GameObject signFace = Cylinder("Oval motel sign face", new Vector3(-9.64f, 2.36f, 8.471f + ReceptionExtension),
                new Vector3(1.58f, .017f, .50f), honey);
            signFace.transform.rotation = signFrame.transform.rotation;
            LobbyLettering("Desert Lantern", new Vector3(-9.64f, 2.41f, 8.444f + ReceptionExtension), .193f, Color.black).fontStyle = TMPro.FontStyles.Bold;
            LobbyLettering("M O T E L", new Vector3(-9.64f, 2.24f, 8.444f + ReceptionExtension), .089f, Color.black);
            Box("Motel license frame", new Vector3(-8.16f, 2.48f, 8.53f + ReceptionExtension), new Vector3(.46f, .25f, .065f), walnut);
            Box("License paper", new Vector3(-8.16f, 2.48f, 8.49f + ReceptionExtension), new Vector3(.37f, .18f, .021f), cream);
            LobbyLettering("Motel License", new Vector3(-8.16f, 2.49f, 8.473f + ReceptionExtension), .059f, Color.black);
            Box("Reception shelving", new Vector3(-10.97f, 1.75f, 8.50f + ReceptionExtension), new Vector3(.71f, 1.18f, .14f), walnut);
            for (int shelf = 0; shelf < 3; shelf++)
            {
                float y = 1.21f + shelf * .38f;
                Box("Walnut shelf", new Vector3(-10.97f, y, 8.35f + ReceptionExtension), new Vector3(.72f, .045f, .32f), honey);
                for (int binder = 0; binder < 4; binder++)
                    Box("Office binder", new Vector3(-11.21f + binder * .14f, y + .13f, 8.36f + ReceptionExtension),
                        new Vector3(.102f, .22f - .03f * (binder % 2), .21f), binder % 2 == 0 ? dark : cream);
            }
            Material rug = GuestFinish("Linen", new Color32(106, 129, 118, 255), 3.1f, .49f);
            rug.SetFloat("_Textile", 1);
            rug.SetFloat("_Contact", 0);
            FloorRug(-9.76f, 4.90f, teal, rug);
            BuildFurniture(MotelService.ReceptionFurniture);
            Box("Vacancy sign casing", new Vector3(-11.83f, 1.76f, 5.89f), new Vector3(.068f, .21f, .87f), dark);
            receptionVacancy = LobbyLettering("VACANCY", new Vector3(-11.788f, 1.76f, 5.89f), .144f,
                new Color32(255, 102, 54, 255));
            receptionVacancy.transform.rotation = Quaternion.Euler(0, -90, 0);
            BuildLobbyFurniture();
            for (int fixture = 0; fixture < 2; fixture++)
            {
                float lightX = -10.80f + fixture * 2.26f;
                Cylinder("Recessed counter light", new Vector3(lightX, 2.866f, 7.75f + ReceptionExtension / 2), new Vector3(.27f, .026f, .27f), lamp);
                WarmLight(new Vector3(lightX, 2.70f, 7.74f), 2.9f, .40f);
            }
            GameObject clock = Cylinder("Wall clock face", new Vector3(-7.56f, 2.46f, 9.426f),
                new Vector3(.30f, .031f, .30f), cream);
            clock.transform.rotation = Quaternion.Euler(90, 0, 0);
            clockMinuteHand = Node("Clock minute pivot", new Vector3(-7.56f, 2.46f, 9.382f));
            clockHour = Node("Clock hour pivot", new Vector3(-7.56f, 2.46f, 9.370f));
            Piece(clockMinuteHand, "Clock minute hand", new Vector3(0, .079f, 0),
                new Vector3(.021f, .169f, .012f), dark);
            Piece(clockHour, "Clock hour hand", new Vector3(0, .05f, 0),
                new Vector3(.028f, .112f, .012f), dark);
            WarmLight(new Vector3(-9.65f, 2.68f, 6.39f), 5.8f, 1.25f);
            Box("Motel sign lamp", new Vector3(-9.64f, 2.72f, 8.40f), new Vector3(.39f, .075f, .18f), dark);
            WarmLight(new Vector3(-9.64f, 2.67f, 8.31f), 1.2f, .40f);
            Light windowFill = WarmLight(new Vector3(-11.78f, 2.03f, 6.25f), 6.2f, .45f);
            windowFill.type = LightType.Spot;
            windowFill.renderMode = LightRenderMode.ForcePixel;
            windowFill.transform.rotation = Quaternion.LookRotation(new Vector3(.87f, -.38f, .36f));
            windowFill.spotAngle = 105f;
            windowFill.color = new Color(.82f, .90f, 1f);
            receptionWindowFill = windowFill;
            lobbyEastWindow = WarmLight(new Vector3(-7.51f, 1.84f, windowZ), 5.25f, .44f);
            lobbyEastWindow.type = LightType.Spot;
            lobbyEastWindow.transform.rotation = Quaternion.LookRotation(new Vector3(-.93f, -.29f, .24f));
            lobbyEastWindow.spotAngle = 106f;
            lobbyEastWindow.color = new Color(.85f, .90f, 1f);
        }

        private TextMeshPro receptionChecklist;
        private TextMeshPro receptionVacancy;
        private Transform heldReceptionKey;
        private readonly GameObject[] receptionKeys = new GameObject[MotelService.RoomCount];

        public void ShowReceptionKeys(int unavailable, MotelWalker carrier)
        {
            heldReceptionKey.gameObject.SetActive(carrier != null);
            if (carrier != null)
                heldReceptionKey.SetPositionAndRotation(carrier.CarryPosition, carrier.Orientation);
            for (int room = 0; room < receptionKeys.Length; room++)
                if (receptionKeys[room] != null)
                    receptionKeys[room].SetActive((unavailable & (1 << room)) == 0);
        }

        public static Vector3 ReceptionKey(int room) =>
            new Vector3(-9.84f + room % 4 * .27f, 1.85f - room / 4 * .205f, 8.392f + ReceptionExtension);

        public void ShowReceptionChecklist(int arrivals, int departures, int requests, int deliveries)
        {
            if (receptionChecklist == null)
                return;
            string text = $"Today\nCheck-ins  {arrivals}\nCheck-outs  {departures}\nRequests  {requests}\nDeliveries  {deliveries}";
            if (receptionChecklist.text != text)
                receptionChecklist.text = text;
        }

        private void FloorRug(float x, float z, Material border, Material inset)
        {
            Box("Lobby rug border", new Vector3(x, .015f, z), new Vector3(2.12f, .014f, 1.38f), border);
            Box("Lobby rug field", new Vector3(x, .024f, z), new Vector3(1.98f, .008f, 1.24f), inset);
        }

        private void BuildReceptionComputer()
        {
            ReceptionComputer = Node("Motel Manager computer", new Vector3(-10.23f, 1.10f, 7.33f));
            Transform model = ImportedLobbyModel("RetroWorkstation", "Wired CRT workstation",
                ReceptionComputer.localPosition, new Vector3(.93f, .91f, .78f));
            model.SetParent(ReceptionComputer, true);
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] finishes = renderer.sharedMaterials;
                int screen = System.Array.FindIndex(finishes, finish => finish != null && finish.name == "Screen");
                if (screen < 0)
                    continue;

                receptionScreenMaterial = new Material(Resources.Load<Shader>("Lobby/ReceptionCRT"))
                {
                    name = "Reception CRT glass"
                };
                materials.Add(receptionScreenMaterial);
                finishes[screen] = receptionScreenMaterial;
                renderer.sharedMaterials = finishes;

                Mesh glass = renderer.GetComponent<MeshFilter>().sharedMesh;
                Vector3[] sourceVertices = glass.vertices;
                Vector2[] sourceUvs = glass.uv;
                int[] triangles = glass.GetTriangles(screen);
                var vertexMap = new Dictionary<int, int>();
                var vertices = new List<Vector3>();
                var uvs = new List<Vector2>();
                for (int index = 0; index < triangles.Length; index++)
                {
                    int source = triangles[index];
                    if (!vertexMap.TryGetValue(source, out int vertex))
                    {
                        vertex = vertices.Count;
                        vertexMap.Add(source, vertex);
                        vertices.Add(sourceVertices[source]);
                        uvs.Add(sourceUvs[source]);
                    }
                    triangles[index] = vertex;
                }
                var surface = new Mesh { name = "CRT pointer surface" };
                surface.SetVertices(vertices);
                surface.SetUVs(0, uvs);
                surface.SetTriangles(triangles, 0);
                meshes.Add(surface);
                var pointerSurface = new GameObject("CRT pointer surface") { layer = 2 };
                pointerSurface.transform.SetParent(renderer.transform, false);
                ReceptionScreen = pointerSurface.AddComponent<MeshCollider>();
                ReceptionScreen.sharedMesh = surface;
                break;
            }
            Transform hitbox = Node("Reception computer interaction", ReceptionComputer.localPosition + new Vector3(0f, .235f, .01f));
            hitbox.SetParent(ReceptionComputer, true);
            hitbox.gameObject.layer = SolidLayer;
            hitbox.gameObject.AddComponent<BoxCollider>().size = new Vector3(.60f, .51f, .56f);
            ReceptionComputer.localScale = new Vector3(1.35f, 1.35f, 1f);
        }

        private void GableRoof(string name, float x, float y, float z, float width, float depth, float rise, bool acrossFront, bool standingSeam = false)
        {
            float run = (acrossFront ? width : depth) / 2;
            float ridge = acrossFront ? depth : width;
            float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            float length = Mathf.Sqrt(run * run + rise * rise) + .25f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 center = acrossFront ? new Vector3(x + side * run / 2, y + rise / 2, z)
                    : new Vector3(x, y + rise / 2, z + side * run / 2);
                Vector3 size = acrossFront ? new Vector3(length, .18f, ridge) : new Vector3(ridge, .18f, length);
                if (standingSeam)
                {
                    float heading = acrossFront ? -side * 90f : side > 0 ? 180f : 0f;
                    StandingSeamRoof(name, center, ridge, length, Quaternion.Euler(0, heading, 0) * Quaternion.Euler(-slope, 0, 0));
                }
                else
                {
                    var roofHalf = Box(name + " roof slope", center, size, roof);
                    roofHalf.transform.localRotation = acrossFront ? Quaternion.Euler(0, 0, -side * slope)
                        : Quaternion.Euler(side * slope, 0, 0);
                }
                Vector3 fasciaPosition = acrossFront ? new Vector3(x + side * run, y - .023f, z)
                    : new Vector3(x, y - .023f, z + side * run);
                Box(name + " profiled fascia", fasciaPosition,
                    acrossFront ? new Vector3(.17f, .22f, ridge + .12f) : new Vector3(ridge + .12f, .22f, .17f), standingSeam ? fasciaPaint : siding);
                Vector3 ridgePosition = new Vector3(x, y + rise + .11f, z);
                if (side == 1)
                    Box(name + " ridge cap", ridgePosition,
                        acrossFront ? new Vector3(.32f, .115f, ridge + .12f) : new Vector3(ridge + .12f, .115f, .32f), standingSeam ? galvanized : roof);
                float face = side * (ridge / 2 - .09f);
                var vertices = acrossFront
                    ? new[] { new Vector3(x - run, y, z + face), new Vector3(x, y + rise, z + face), new Vector3(x + run, y, z + face) }
                    : new[] { new Vector3(x + face, y, z - run), new Vector3(x + face, y + rise, z), new Vector3(x + face, y, z + run) };
                ShapeTwoSided(name + " timber gable", vertices, new[] { 0, 1, 2 }, standingSeam ? roofSoffit : siding);
            }
        }

        private void Glazing(float x, float y, float z, float width, float height)
        {
            Box("Window casing", new Vector3(x, y, z), new Vector3(width, height, .13f), trim);
            Box("Tinted window panes", new Vector3(x, y, z - .075f), new Vector3(width - .13f, height - .13f, .049f), shadowGlass);
            for (int slat = 0; slat < 6; slat++)
                Box("Window blind slat", new Vector3(x, y + height * (.30f - .105f * slat), z - .102f),
                    new Vector3(width - .17f, .014f, .013f), dark);
            Box("Vertical window mullion", new Vector3(x, y, z - .106f), new Vector3(.044f, height - .1f, .049f), trim);
            Box("Horizontal window mullion", new Vector3(x, y, z - .106f), new Vector3(width - .1f, .043f, .048f), trim);
            Box("Window sill", new Vector3(x, y - height / 2, z - .08f), new Vector3(width + .10f, .065f, .23f), trim);
        }

        private void BuildBalconyRails(float start, float length, float z, int sections)
        {
            Box("Balcony guard collision", new Vector3(start + length * .5f, 4.12f, z),
                new Vector3(length, .105f, .13f), railPaint, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            for (int section = 0; section < sections; section++)
                ExteriorModel("BalconyRail", new Vector3(start + length * (section + .5f) / sections, UpperFloor, z),
                    new Vector3(length / (sections * 2.54f), .95f, .85f), 0f,
                    new Color32(82, 107, 102, 255), "Galvanized");
        }

        private void RoofGutter(float x, float y, float z, float length)
        {
            Material metal = Surface(new Color32(130, 120, 105, 255), .44f, 14, .37f, .30f);
            // Folded K-style section, open at the top with an exterior roll and interior back flange.
            Vector2[] profile = { new(0, .10f), new(0, -.05f), new(-.10f, -.05f), new(-.16f, -.013f),
                new(-.18f, .072f), new(-.166f, .087f), new(-.152f, .076f), new(-.131f, .002f),
                new(-.095f, -.034f), new(-.016f, -.034f), new(-.016f, .10f) };
            var vertices = new Vector3[profile.Length * 2];
            var indices = new int[(profile.Length - 1) * 6];
            for (int i = 0; i < profile.Length; i++)
            {
                vertices[i * 2] = new Vector3(x - length / 2, y + profile[i].y, z + profile[i].x);
                vertices[i * 2 + 1] = new Vector3(x + length / 2, y + profile[i].y, z + profile[i].x);
                if (i == profile.Length - 1)
                    continue;
                int start = i * 2, slot = i * 6;
                indices[slot] = start;
                indices[slot + 1] = start + 1;
                indices[slot + 2] = start + 2;
                indices[slot + 3] = start + 1;
                indices[slot + 4] = start + 3;
                indices[slot + 5] = start + 2;
            }
            ShapeTwoSided("Folded roof gutter", vertices, indices, metal);
        }

        private Light WarmLight(Vector3 p, float range, float intensity)
        {
            Light light = Node("Warm interior light", p).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .79f, .51f);
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
            return light;
        }

        private Transform Node(string name, Vector3 p)
        {
            var node = new GameObject(name).transform;
            node.SetParent(root, false);
            node.localPosition = p + roomBuildOffset;
            return node;
        }

        private GameObject Piece(Transform parent, string name, Vector3 local, Vector3 size, Material material, int layer = 0)
        {
            GameObject piece = Box(name, Vector3.zero, size, material, layer);
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = local;
            return piece;
        }

        private GameObject Cylinder(string name, Vector3 position, Vector3 size, Material material, int layer = 0)
            => Primitive(PrimitiveType.Cylinder, name, position, size, material, layer);

        private GameObject Primitive(PrimitiveType type, string name, Vector3 position, Vector3 size,
            Material material, int layer = 0)
        {
            GameObject obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            obj.layer = layer;
            obj.transform.SetParent(root, false);
            obj.transform.localPosition = position + roomBuildOffset;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            // Refer to the collider types explicitly so Web builds keep the
            // components used by Unity's runtime primitive factory.
            if (type == PrimitiveType.Cylinder && obj.TryGetComponent(out CapsuleCollider capsule))
                capsule.enabled = layer != 0;
            if (type == PrimitiveType.Sphere && obj.TryGetComponent(out SphereCollider sphere))
                sphere.enabled = layer != 0;
            return obj;
        }

        private void Shape(string name, Vector3[] vertices, int[] indices, Material material)
        {
            var mesh = new Mesh { name = name };
            mesh.vertices = vertices;
            mesh.triangles = indices;
            mesh.RecalculateNormals();
            meshes.Add(mesh);
            GameObject obj = Node(name, Vector3.zero).gameObject;
            obj.AddComponent<MeshFilter>().sharedMesh = mesh;
            obj.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
