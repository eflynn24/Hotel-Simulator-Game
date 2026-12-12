using UnityEngine;
using static DesertLantern.RiversideHotelLayout;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private void BuildHotelLobby(Transform site)
        {
            // Reception and café share the daylight-facing frontage, with the public aisle kept clear.
            RiversideBox(site, "White reception ceiling", 0, 2.92f, -3.25f, 38.5f, .20f, 6.5f, riversideCeiling);
            CivicBox(site, "Charcoal ceiling band", new Vector3(-3.05f, 2.78f, -3.3f),
                new Vector3(1.05f, .12f, 6.4f), riversideDark);
            CivicBox(site, "Walnut ceiling band", new Vector3(7.20f, 2.78f, -3.3f),
                new Vector3(1.35f, .12f, 6.4f), riversideWalnut);
            HotelWall(site, "West lobby return", -19.25f, -2.09f, Front, riversideBrick, .84f);
            HotelWall(site, "East lobby return", 2.09f, 19.25f, Front, riversideBrick, .84f);
            for (int i = 0; i < 4; ++i)
                HotelWindow(site, -17.35f + i * 3.82f, .79f, Front, 3.36f, 2.22f, false);
            for (int i = 0; i < 3; ++i)
                HotelWindow(site, 3.7f + i * 2.65f, .80f, Front, 2.25f, 2.16f, false);
            HotelFrontOfficeWindow(site, 10.62f, 15.16f, 13.35f, 1.15f, 1.67f, 1.26f);
            HotelFrontOfficeWindow(site, 15.16f, East, 17.13f, 1.58f, 1.24f, .86f);
            foreach (var strip in new[] { new Vector2(-19.25f, -2.05f), new Vector2(2.05f, 19.25f) })
                RiversideBox(site, "Ground exterior brick head", (strip.x + strip.y) * .5f, 3.12f, Front,
                    strip.y - strip.x, .38f, .26f, riversideBrick, SolidLayer);
            foreach (float x in new[] { -19.12f, -15.55f, -11.75f, -7.9f, -4.25f, 2.35f, 5.04f, 7.68f, 10.5f, 14.95f, 19.02f })
                RiversideBox(site, "Masonry glazing pier", x, 1.95f, Front, .28f, 2.28f, .24f, riversideBrick, SolidLayer);
            RiversideBox(site, "Entrance brick header", 0, 2.83f, Front, 4.18f, .74f, .25f, riversideBrick, SolidLayer);
            HotelWall(site, "Dining rear wall", West, -8.25f, .0f, riversideWall);
            HotelWall(site, "Reception partition west", -8.25f, -1.22f, .0f, riversideDark);
            HotelWall(site, "Walnut reception backdrop", 1.30f, 2.82f, .0f, riversideWalnut);
            HotelWall(site, "Walnut reception backdrop", 4.37f, 10.45f, .0f, riversideWalnut);
            RiversideBox(site, "Cream reception counter", 6.6f, .55f, -1.03f, 5.28f, 1.06f, .74f, riversideLinen, SolidLayer);
            RiversideBox(site, "Worktop", 6.6f, 1.09f, -1.03f, 5.42f, .08f, .84f, riversideLinen);
            RiversideBox(site, "Walnut counter inlay", 6.6f, .74f, -1.413f, 4.72f, .12f, .07f, riversideWalnut);
            for (int i = 0; i < 2; i++)
            {
                float x = 6.1f + i * 1.77f;
                RiversideBox(site, "Guest services workstation", x, 1.36f, -.87f, .47f, .31f, .075f, riversideDark);
                RiversideBox(site, "Desk monitor display", x, 1.36f, -.918f, .41f, .25f, .024f, riversideGlass);
                RiversideBox(site, "Monitor pedestal", x, 1.20f, -.87f, .08f, .19f, .09f, riversideDark);
            }
            for (int line = 0; line < 12; line++)
            {
                float x = 4.70f + line * .38f;
                var divider = RiversideBox(site, "Inset diagonal walnut board seam", x, 1.57f, -.102f, .033f, 2.28f, .012f, riversideTimber);
                divider.transform.localRotation = Quaternion.Euler(0, 0, -29);
            }
            RiversideSign(site, "RIVERSIDE", new Vector3(7.1f, 2.25f, -.15f), 3.85f, .67f);
            RiversideSign(site, "RECEPTION", new Vector3(7.1f, 1.78f, -.15f), 2.45f, .34f);
            for (int seat = 0; seat < 4; seat++)
                HotelChair(site, new Vector3(-6.75f + seat * .81f, 0, -5.92f), 0, riversideRed);
            for (int group = 0; group < 2; group++)
            {
                var at = new Vector3(-5.15f + group * 6.8f, 0, -3.34f);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 foot = at + new Vector3(side * .84f, .018f, .09f);
                    Transform chair = LobbyAsset("mid_century_lounge_chair", "Warm upholstered lobby seat",
                        foot, Vector3.one * .83f, side * 90);
                    RiversideModel(site, chair);
                    foreach (var mesh in chair.GetComponentsInChildren<MeshRenderer>())
                        mesh.sharedMaterial = riversideLounge;
                }
                RiversideModel(site, LobbyAsset("coffee_table_round_01", "Lobby coffee table", at, Vector3.one * .62f));
            }
            for (int i = 0; i < 9; i++)
            {
                float x = -7.62f + i * 1.94f;
                RiversideBox(site, "Recessed lobby downlight", x, 2.803f, -3.6f, .16f, .037f, .16f, riversideLamp);
            }
            AddRiversideLight(site, "Window bounce", new Vector3(-4.9f, 2.45f, -4.48f), 9.7f, 2.40f, true);
            AddRiversideLight(site, "Reception downlights", new Vector3(5.5f, 2.55f, -1.85f), 8.3f, 2.20f, true);
            AddRiversideLight(site, "Stair access", new Vector3(1.98f, 2.70f, 1.12f), 6.9f, 1.0f);
        }

        private void HotelFrontOfficeWindow(Transform site, float left, float right, float x, float bottom, float width, float height)
        {
            foreach (var segment in new[] { new Vector2(left, x - width * .5f), new Vector2(x + width * .5f, right) })
                RiversideBox(site, "Office brick jamb", (segment.x + segment.y) * .5f, 1.90f, Front,
                    segment.y - segment.x, 2.21f, .24f, riversideBrick, SolidLayer);
            RiversideBox(site, "Office brick sill", x, bottom * .5f, Front, width, bottom, .24f, riversideBrick, SolidLayer);
            RiversideBox(site, "Office brick lintel", x, (bottom + height + 3.05f) * .5f, Front, width,
                3.05f - bottom - height, .24f, riversideBrick, SolidLayer);
            HotelWindow(site, x, bottom, Front, width, height, false);
        }

        private void BuildHotelBreakfast(Transform site)
        {
            // Open passage joins the dining tables to the lobby. The serving run wraps the rear-left corner.
            for (int i = 0; i < 3; i++)
            {
                float x = -17.35f + i * 3.8f;
                var curtains = GuestModel("Curtains", new Vector3(x, .78f, Front + .23f),
                    new Vector3(1.30f, 1.39f, .87f), 180);
                RiversideModel(site, curtains);
                foreach (var mesh in curtains.GetComponentsInChildren<MeshRenderer>())
                {
                    var finishes = mesh.sharedMaterials;
                    for (int slot = 0; slot < finishes.Length; slot++)
                        if (finishes[slot] != null && finishes[slot].name == "Velvet_Wine")
                            finishes[slot] = riversideCeiling;
                    mesh.sharedMaterials = finishes;
                }
            }
            HotelBuffet(site, new Vector3(-14.50f, 0, -.51f), 8.2f, .82f);
            HotelBuffet(site, new Vector3(-18.21f, 0, -2.56f), .84f, 3.4f);
            var breakfastSpread = HotelNode(site, "Buffet portions", Vector3.zero);
            for (int i = 0; i < 3; i++)
            {
                float x = -16.95f + i * .55f;
                RiversideBox(site, "Buffet serving tray", x, 1.11f, -.51f, .46f, .12f, .48f, riversideLinen);
                for (int pastry = 0; pastry < 3; pastry++)
                    HotelRoundProp(breakfastSpread, "Breakfast roll", new Vector3(x - .11f + pastry * .10f, 1.179f, -.51f),
                        new Vector3(.115f, .058f, .12f), riversideYellow);
                RiversideBox(site, "Covered pastry display", x, 1.23f, -.51f, .43f, .13f, .45f, riversideGlass);
            }
            foreach (float x in new[] { -14.65f, -14.20f, -13.75f })
            {
                var jar = Cylinder("Cereal dispenser", new Vector3(x, 1.36f, -.49f),
                    new Vector3(.14f, .25f, .14f), riversideYellow);
                RiversideModel(site, jar.transform);
                RiversideBox(site, "Dispenser base", x, 1.06f, -.49f, .32f, .10f, .35f, riversideDark);
            }
            var fruitBowl = Cylinder("Wooden fruit bowl", new Vector3(-17.82f, 1.085f, -1.77f),
                new Vector3(.33f, .051f, .26f), riversideTimber);
            RiversideModel(site, fruitBowl.transform);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2 / 7;
                HotelRoundProp(breakfastSpread, "Fresh buffet fruit",
                    new Vector3(-17.82f + Mathf.Cos(a) * .17f, 1.19f, -1.77f + Mathf.Sin(a) * .14f),
                    new Vector3(.14f, .14f, .14f), i % 2 == 0 ? riversideRed : riversideYellow);
            }
            RiversideBox(site, "Coffee brewer", -12.15f, 1.27f, -.52f, .44f, .50f, .40f, riversideDark);
            RiversideBox(site, "Breakfast microwave", -11.21f, 1.18f, -.52f, .62f, .31f, .49f, riversideLinen);
            RiversideBox(site, "Microwave glazing", -11.24f, 1.18f, -.78f, .49f, .24f, .025f, riversideDark);
            RiversideModel(site, GuestModel("Minibar", new Vector3(-17.81f, .023f, -4.64f),
                new Vector3(.88f, 1.12f, .95f), 90));
            for (int row = 0; row < 2; row++)
            for (int column = 0; column < 2; column++)
            {
                var at = new Vector3(-15.48f + 3.25f * column, 0, -3.21f - 1.99f * row);
                CivicBox(site, "Breakfast table dark edging", at + Vector3.up * .74f,
                    new Vector3(1.10f, .075f, .75f), riversideDark, SolidLayer);
                CivicBox(site, "Café table pale top", at + Vector3.up * .785f,
                    new Vector3(1.05f, .026f, .70f), riversideLinen);
                CivicBox(site, "Café pedestal", at + Vector3.up * .37f, new Vector3(.10f, .73f, .11f), riversideDark);
                for (int side = -1; side <= 1; side += 2)
                    HotelChair(site, at + Vector3.right * (side * .91f), -side * 90, riversideYellow);
                if (row == 0)
                {
                    CivicBox(site, "Hanging pendant cord", at + Vector3.up * 2.63f, new Vector3(.025f, .65f, .025f), riversideDark);
                    CivicBox(site, "Pendant diffuser", at + Vector3.up * 2.26f, new Vector3(.35f, .17f, .35f), riversideLamp);
                }
            }
            RiversideSign(site, "CONTINENTAL BREAKFAST", new Vector3(-14.53f, 2.50f, -.09f), 4.84f, .47f);
            AddRiversideLight(site, "Breakfast daylight", new Vector3(-13.9f, 2.51f, -4.63f), 8.2f, 2.65f, true);
            AddRiversideLight(site, "Breakfast buffet pendant", new Vector3(-15.39f, 2.46f, -1.33f), 6.2f, 1.73f, true);
        }

        private static void HotelRoundProp(Transform parent, string label, Vector3 at, Vector3 size, Material finish)
        {
            var prop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            prop.name = label;
            prop.transform.SetParent(parent, false);
            prop.transform.localPosition = at;
            prop.transform.localScale = size;
            prop.GetComponent<Collider>().enabled = false;
            prop.GetComponent<MeshRenderer>().sharedMaterial = finish;
        }

        private void HotelBuffet(Transform parent, Vector3 center, float width, float depth)
        {
            CivicBox(parent, "Dark walnut buffet cabinet", center + Vector3.up * .50f,
                new Vector3(width, .97f, depth), riversideWalnut, SolidLayer);
            CivicBox(parent, "Pale buffet worktop", center + Vector3.up * 1.01f,
                new Vector3(width + .09f, .095f, depth + .08f), riversideLinen);
        }

        private void HotelChair(Transform parent, Vector3 foot, float heading, Material fabric)
        {
            var chair = HotelNode(parent, "Café seat", foot);
            chair.localRotation = Quaternion.Euler(0, heading, 0);
            CivicBox(chair, "Upholstered seat", new Vector3(0, .455f, 0), new Vector3(.49f, .092f, .45f), fabric, SolidLayer);
            var back = CivicBox(chair, "Curved chair back", new Vector3(0, .72f, -.205f),
                new Vector3(.455f, .37f, .085f), fabric);
            back.transform.localRotation = Quaternion.Euler(-9f, 0, 0);
            foreach (int x in new[] { -1, 1 })
            foreach (int z in new[] { -1, 1 })
                RiversideBox(chair, "Metal chair leg", x * .19f, .21f, z * .17f, .042f, .42f, .044f, riversideDark);
        }

        private void BuildHotelServices(Transform site)
        {
            WestEastPartition(site, "Office and restroom divider", 10.42f, Front, -.08f, -2.85f);
            HotelWall(site, "Office rear wall", 10.48f, East, .0f, riversideWall);
            HotelWall(site, "Public restroom privacy wall", 12.1f, East, -3.33f, riversideWall);
            HotelWall(site, "Restroom front wall", 10.46f, East, Front + .14f, riversideWall, 1.48f);
            RiversideSign(site, "OFFICE  /  RESTROOMS", new Vector3(13.38f, 2.22f, -3.42f), 3.4f, .38f);
            RiversideModel(site, ImportedLobbyModel("WalnutCounter", "Management office desk",
                new Vector3(15.43f, .021f, -1.05f), Vector3.one * .73f));
            RiversideModel(site, ImportedLobbyModel("RetroWorkstation", "Office workstation",
                new Vector3(15.43f, .86f, -1.07f), Vector3.one * .83f));
            HotelChair(site, new Vector3(15.52f, 0, -2.17f), 0, riversideCarpet);
            for (int stall = 0; stall < 2; stall++)
            {
                float x = 14.95f + stall * 2.19f;
                RiversideModel(site, GuestModel("Toilet", new Vector3(x, .023f, -5.83f), Vector3.one));
                RiversideBox(site, "Public restroom cubicle", x + .96f, 1.15f, -5.57f,
                    .11f, 2.10f, 1.39f, riversideDark, SolidLayer);
            }
            RiversideModel(site, GuestModel("Vanity", new Vector3(13.9f, .03f, -3.76f), Vector3.one, 180));
            RiversideModel(site, GuestModel("Mirror", new Vector3(13.9f, 1.23f, -3.48f), Vector3.one, 180));

            WallWithDoor(site, "Laundry corridor partition", 4.8f, 11.1f, SouthHall, 6.75f, riversideWall);
            WallWithDoor(site, "Staff corridor partition", 11.1f, East, SouthHall, 14.0f, riversideWall);
            HotelWall(site, "West stair corridor infill", -8.25f, -1.34f, SouthHall, riversideWall);
            HotelWall(site, "East stair corridor infill", 1.34f, 2.15f, SouthHall, riversideWall);
            RiversideBox(site, "Stair-end lobby partition", -1.48f, 1.60f, 3.1f, .18f, 3.20f, 5.98f, riversideWall, SolidLayer);
            RiversideBox(site, "Services aisle left wall", 2.17f, 1.60f, 3.0f, .16f, 3.20f, 5.98f, riversideWall, SolidLayer);
            RiversideBox(site, "Laundry west wall", 4.80f, 1.6f, 3.02f, .16f, 3.2f, 6.05f, riversideWall, SolidLayer);
            RiversideBox(site, "Laundry and staff divider", 11.10f, 1.60f, 3.01f, .16f, 3.2f, 6.02f, riversideWall, SolidLayer);
            HotelWall(site, "Service spaces rear wall", 4.78f, 19.25f, .0f, riversideWall);
            RiversideSign(site, "LAUNDRY  /  HOUSEKEEPING", new Vector3(7.40f, 2.28f, 5.89f), 3.43f, .38f);
            RiversideSign(site, "SUPPLIES  /  STAFF", new Vector3(14.19f, 2.28f, 5.89f), 3.45f, .38f);
            for (int i = 0; i < 3; i++)
                HotelWasher(site, new Vector3(6.12f + i * 1.32f, .02f, 1.07f));
            HotelBuffet(site, new Vector3(9.92f, 0, 3.11f), .89f, 2.65f);
            for (int i = 0; i < 3; i++)
                RiversideBox(site, "Folded towels on sorting counter", 9.91f, 1.15f + i * .11f, 3.39f,
                    .56f, .11f, .48f, riversideLinen);
            for (int level = 0; level < 3; level++)
            {
                float y = .35f + level * .57f;
                RiversideBox(site, "Warehouse shelf", 17.69f, y, 3.73f, 1.73f, .09f, 1.42f, riversideDark, SolidLayer);
                for (int box = 0; box < 3; box++)
                    RiversideBox(site, "Housekeeping supply pack", 17.2f + box * .44f, y + .20f, 3.78f,
                        .39f, .30f, .49f, riversideWall);
            }
            HotelBuffet(site, new Vector3(13.25f, 0, 1.02f), 2.3f, .70f);
            RiversideBox(site, "Staff microwave", 13.65f, 1.21f, 1.04f, .53f, .34f, .38f, riversideDark);
            RiversideModel(site, GuestModel("Table", new Vector3(16.16f, .022f, 1.80f), Vector3.one));
            HotelChair(site, new Vector3(16.98f, 0, 1.8f), -90, riversideCarpet);
            RiversideModel(site, ExteriorModel("Vending", new Vector3(17.41f, .02f, 8.49f), Vector3.one, 0));
            RiversideBox(site, "Ice dispenser cabinet", 18.23f, .79f, 8.59f, .60f, 1.55f, .62f, riversideLinen, SolidLayer);
            RiversideBox(site, "Ice dispenser recess", 18.23f, .94f, 8.25f, .39f, .36f, .075f, riversideDark);
            RiversideSign(site, "ICE", new Vector3(18.23f, 1.47f, 8.22f), .50f, .21f);
            AddRiversideLight(site, "Service area lighting", new Vector3(8.4f, 2.64f, 3.05f), 6.15f, 1.19f);
            AddRiversideLight(site, "Staff room lighting", new Vector3(14.2f, 2.64f, 2.35f), 5.85f, 1.18f);
        }

        private void HotelWasher(Transform site, Vector3 at)
        {
            CivicBox(site, "Commercial linen washer", at + Vector3.up * .54f,
                new Vector3(.97f, 1.08f, .82f), riversideLinen, SolidLayer);
            var drum = Cylinder("Wash drum", at + new Vector3(0, .47f, .45f),
                new Vector3(.26f, .037f, .26f), riversideDark);
            RiversideModel(site, drum.transform);
            drum.transform.localRotation = Quaternion.Euler(90, 0, 0);
            CivicBox(site, "Washer control panel", at + new Vector3(0, .93f, .418f),
                new Vector3(.81f, .16f, .028f), riversideDark);
        }

        private void HotelWall(Transform parent, string label, float left, float right, float z, Material finish, float height = 3.14f) =>
            RiversideBox(parent, label, (left + right) * .5f, height * .5f, z,
                right - left, height, .19f, finish, SolidLayer);

        private void WallWithDoor(Transform parent, string label, float left, float right, float z, float door, Material finish)
        {
            HotelWall(parent, label, left, door - .87f, z, finish);
            HotelWall(parent, label, door + .87f, right, z, finish);
            RiversideBox(parent, "Service doorway lintel", door, 2.83f, z, 1.74f, .62f, .19f,
                riversideWalnut, SolidLayer);
        }

        private void WestEastPartition(Transform parent, string name, float x, float front, float back, float opening)
        {
            foreach (var part in new[] { new Vector2(front, opening - .72f), new Vector2(opening + .72f, back) })
                RiversideBox(parent, name, x, 1.56f, (part.x + part.y) * .5f, .17f, 3.12f,
                    part.y - part.x, riversideWall, SolidLayer);
        }

        private Transform BuildRiversideSuite(Transform suite, int room, out GameObject furniture)
        {
            Room plan = GetRoom(room);
            return BuildHotelGuestRoom(suite, plan.Width, plan.Depth, Number(room), Tier(room), false, out furniture);
        }

        private Transform BuildHotelGuestRoom(Transform suite, float width, float depth, int number,
            int tier, bool lodge, out GameObject furniture)
        {
            float half = width * .5f;
            foreach (int side in new[] { -1, 1 })
            {
                HotelWall(suite, "Guest entry return", side < 0 ? -half : .68f, side < 0 ? -.68f : half,
                    0, riversideWall);
                RiversideBox(suite, "Guest room partition", side * half, 1.62f, depth * .5f,
                    .13f, 3.24f, depth, riversideWall, SolidLayer);
                RiversideBox(suite, "Brick window pier", side * (half + .975f) * .5f, 1.64f, depth,
                    half - .975f, 3.29f, .23f, riversideBrick, SolidLayer);
            }
            RiversideBox(suite, "Guest room entry lintel", 0, 2.80f, 0, 1.36f, .76f, .18f, riversideTimber, SolidLayer);
            RiversideBox(suite, "Brick window sill wall", 0, .55f, depth, 1.95f, 1.10f, .23f, riversideBrick, SolidLayer);
            RiversideBox(suite, "Brick over window", 0, 2.90f, depth, 1.95f, .78f, .23f, riversideBrick, SolidLayer);
            HotelWindow(suite, 0, 1.10f, depth, 1.93f, 1.43f, true);
            RiversideBox(suite, "Guest room ceiling", 0, 3.10f, depth * .5f,
                width, .17f, depth, riversideCeiling, SolidLayer);
            RiversideSign(suite, number.ToString(), new Vector3(.99f, 1.62f, -.13f), .65f, .39f);
            var hinge = HotelNode(suite, "Guest room door hinge", new Vector3(-.65f, 0, 0));
            RiversideModel(hinge, ExteriorModel("RoomDoor", new Vector3(.65f, .015f, 0), new Vector3(1.37f, 1.07f, 1)));
            RiversideBox(hinge, "Closed door collision", .65f, 1.15f, 0, 1.30f, 2.29f, .10f, riversideTimber, SolidLayer)
                .GetComponent<MeshRenderer>().enabled = false;

            var contents = HotelNode(suite, "Room furnishings", Vector3.zero);
            furniture = contents.gameObject;
            RiversideBox(contents, "Guest room carpet", 0, .073f, depth * .54f, width - .20f, .024f,
                depth * .86f, riversideCarpet);
            float bathX = half - 1.05f;
            RiversideBox(contents, "Bathroom partition", bathX, 1.45f, 2.48f, 2.03f, 2.9f, .11f, riversideWall, SolidLayer);
            RiversideBox(contents, "Bathroom tile", bathX, .076f, 1.34f, 1.92f, .025f, 2.19f, riversideLinen, GroundLayer);
            RiversideModel(contents, GuestModel("Shower", new Vector3(half - .54f, .028f, 1.93f), Vector3.one * .83f, -90));
            RiversideModel(contents, GuestModel("Toilet", new Vector3(half - .50f, .027f, .66f), Vector3.one, -90));
            RiversideModel(contents, GuestModel("Vanity", new Vector3(half - .44f, .025f, 1.30f), Vector3.one * .84f, -90));
            RiversideBox(contents, "Shower spray", half - .45f, 1.50f, 1.88f, .22f, .84f, .21f, riversideGlass)
                .SetActive(false);
            RiversideBox(contents, "Bathroom shower footprint", half - .41f, .40f, 1.89f,
                .73f, .76f, .79f, riversideWall, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            float bedZ = depth - 1.64f;
            float bedX = lodge && tier != 1 ? -.35f : -half * .51f;
            RoomBed(contents, bedX, bedZ, lodge || tier != 1, lodge, lodge && tier != 1);
            if (lodge ? tier == 1 : tier != 0)
                RoomBed(contents, half * .50f, bedZ, lodge, lodge);
            if (lodge && tier >= 2)
            {
                RiversideModel(contents, LobbyAsset("mid_century_lounge_chair", "Lodge lounge seating",
                    new Vector3(half - .83f, .024f, tier == 3 ? depth - 2.55f : depth - 4.55f), Vector3.one * .82f, -90));
                RiversideModel(contents, LobbyAsset("coffee_table_round_01", "Lodge accent table",
                    new Vector3(half - 1.52f, .02f, tier == 3 ? depth - 3.15f : depth - 4.0f), Vector3.one * .54f));
                if (tier == 3)
                {
                    HotelBuffet(contents, new Vector3(half - .62f, 0, 4.0f), 1.04f, 2.25f);
                    RiversideModel(contents, GuestModel("Minibar", new Vector3(half - .62f, .02f, 4.53f), Vector3.one * .9f, 90));
                    RiversideBox(contents, "Kitchenette sink", half - .62f, 1.071f, 3.45f, .52f, .05f, .68f, riversideDark);
                    RiversideBox(contents, "Kitchenette microwave", half - .62f, 1.25f, 4.44f, .52f, .33f, .64f, riversideDark);
                }
            }
            if (lodge)
            {
                RiversideModel(contents, GuestModel("Curtains", new Vector3(0, 1.03f, depth - .20f),
                    Vector3.one * .95f, 180));
                RiversideBox(contents, "Timber headboard wall", 0, 1.45f, depth - .48f, width - .44f,
                    .13f, .12f, riversideWalnut);
                RiversideBox(contents, "Lodge bed runner", bedX, .57f, bedZ - .50f,
                    tier == 1 ? 1.43f : 1.71f, .032f, .48f, riversideGreen);
            }
            float deskX = tier == 0 ? half - .68f : -half + .60f;
            RiversideModel(contents, GuestModel("Table", new Vector3(deskX, .02f, 3.21f), Vector3.one * .89f, 90));
            HotelChair(contents, new Vector3(deskX - Mathf.Sign(deskX) * .64f, 0, 3.22f), Mathf.Sign(deskX) * 90, riversideCarpet);
            if (lodge)
            {
                float facing = -Mathf.Sign(deskX);
                RiversideBox(contents, "Television housing", deskX, 1.17f, 3.21f, .095f, .62f, 1.04f, riversideDark);
                RiversideBox(contents, "Television display", deskX + facing * .052f, 1.17f, 3.21f,
                    .021f, .53f, .94f, riversideGlass).SetActive(false);
                RiversideBox(contents, "Television stand", deskX, .87f, 3.21f, .26f, .105f, .48f, riversideDark);
            }
            else
                RiversideModel(contents, GuestModel("Television", new Vector3(deskX, .83f, 3.21f), Vector3.one * .76f, 90));
            RiversideBox(contents, "Television power indicator", deskX, 1.03f, 3.08f, .18f, .11f, .06f, riversideGlass)
                .SetActive(false);
            RiversideModel(contents, GuestModel("Nightstand", new Vector3(0, .024f, depth - .77f), Vector3.one));
            if (tier > 0)
                RiversideModel(contents, GuestModel(tier == 2 ? "Minibar" : "LuggageRack",
                    new Vector3(-half + .45f, .021f, 1.29f), Vector3.one, 90));
            if (tier == 2 && depth > 8)
                RiversideModel(contents, LobbyAsset("mid_century_lounge_chair", "Family room lounge chair",
                    new Vector3(half - .72f, .02f, depth - 4.1f), Vector3.one * .72f, -90));
            AddRiversideLight(contents, "Guest room lamp", new Vector3(0, 2.61f, depth * .59f), 7.5f, 1.5f);
            contents.gameObject.SetActive(false);
            return hinge;
        }

        private void RoomBed(Transform parent, float x, float z, bool queen, bool lodge = false, bool king = false)
        {
            float width = king ? 1.83f : queen ? 1.54f : 1.08f;
            RiversideModel(parent, GuestModel("TwinBed", new Vector3(x, .021f, z),
                new Vector3(width, 1.05f, 1), 0, lodge ? new Color32(207, 216, 194, 255) : new Color32(162, 131, 92, 255), "Linen_Blue"));
            RiversideBox(parent, "Bed collision", x, .36f, z, width, .68f, 2.03f, riversideTimber, SolidLayer)
                .GetComponent<MeshRenderer>().enabled = false;
        }
    }
}
