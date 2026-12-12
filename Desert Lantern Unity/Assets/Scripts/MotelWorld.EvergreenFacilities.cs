using UnityEngine;
using static DesertLantern.EvergreenLayout;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private void BuildLodgePublicFloor(Transform site, Material stone, Material green, Material siding, Material water)
        {
            const float lobbyFront = -13;
            Cube(site, "Ground floor foundation", 0, -.29f, .5f, 62, .56f, 27f, stone);
            foreach (float x in new[] { -24f, -19.5f, -15f, -10.5f, -6f, 6f, 10.5f, 15f, 19.5f, 24f })
            {
                Cube(site, "Stone glazing base", x, .35f, lobbyFront, 4.52f, .7f, .24f, stone, SolidLayer);
                HotelWindow(site, x, .70f, lobbyFront, 4.24f, 2.24f, false);
                Cube(site, "Timber curtain wall mullion", x - 2.18f, 1.7f, lobbyFront, .19f, 2.68f, .24f, green, SolidLayer);
                Cube(site, "Glazing barrier", x, 1.75f, lobbyFront, 4.35f, 2.12f, .11f, green, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            }
            foreach (float side in new[] { -1f, 1f })
            {
                Cube(site, "Entrance stone infill", side * 2.50f, 1.55f, lobbyFront, 2.78f, 3.10f, .25f, stone, SolidLayer);
                var slide = HotelNode(site, side < 0 ? "Evergreen left slider" : "Evergreen right slider",
                    new Vector3(side * .64f, 0, lobbyFront));
                HotelWindow(slide, 0, .035f, 0, 1.29f, 2.52f, false);
                Cube(slide, "Sliding door collision", 0, 1.23f, 0, 1.25f, 2.40f, .09f, green, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
            }
            Cube(site, "Entrance head beam", 0, 2.77f, lobbyFront, 8.2f, .48f, .30f, riversideTimber, SolidLayer);
            Cube(site, "Warm lobby ceiling", 0, 3.13f, -5.4f, 54.5f, .13f, 15.2f, riversideCeiling);
            for (int i = 0; i < 8; i++)
                Cube(site, "Lobby timber ceiling beams", -24 + 6.8f * i, 2.93f, -5.4f, .22f, .24f, 14.9f, riversideWalnut);
            Cube(site, "Lodge reception desk", 4.85f, .53f, -4.55f, 6.9f, 1.06f, .86f, riversideWalnut, SolidLayer);
            Cube(site, "Stone desk worktop", 4.85f, 1.087f, -4.55f, 7.02f, .09f, 1.02f, stone);
            for (int desk = 0; desk < 3; desk++)
                Monitor(site, new Vector3(2.65f + desk * 2.24f, 1.38f, -4.56f));
            Cube(site, "Reception timber backdrop", 4.85f, 1.39f, -2.24f, 7.15f, 2.77f, .23f, green, SolidLayer);
            RiversideSign(site, "EVERGREEN", new Vector3(4.85f, 2.27f, -2.39f), 4.30f, .48f);
            RiversideSign(site, "LODGE  &  SUITES", new Vector3(4.85f, 1.74f, -2.39f), 3.0f, .29f);
            AddRiversideLight(site, "Reception key light", new Vector3(4.70f, 2.78f, -6.45f), 12f, 2.6f, true);
            AddRiversideLight(site, "Lounge key light", new Vector3(-8.4f, 2.78f, -7.92f), 12, 2.5f, true);

            Cube(site, "Fireplace ashlar chimney", -10.3f, 1.56f, -4.65f, 3.2f, 3.13f, .5f, stone, SolidLayer);
            Cube(site, "Black fireplace inset", -10.3f, .67f, -4.94f, 1.94f, .97f, .12f, riversideDark);
            Cube(site, "Timber mantel", -10.3f, 1.29f, -4.98f, 2.75f, .19f, .23f, riversideTimber);
            var glow = Surface(new Color(1, .39f, .115f), .1f, 15, .55f);
            for (int i = 0; i < 7; i++)
                Cube(site, "Firebox ember glass", -11.02f + i * .24f, .51f + (i % 3) * .095f, -5.01f,
                    .16f, .25f + (i % 3) * .12f, .025f, glow);
            AddRiversideLight(site, "Firelight", new Vector3(-10.3f, .78f, -5.33f), 4.6f, 1.65f, true);
            for (int group = 0; group < 2; group++)
            {
                var center = new Vector3(-10.3f + group * 6.1f, 0, -9.1f);
                Cube(site, "Lounge wool area rug", center.x, .018f, center.z, 5.15f, .023f, 3.8f, green);
                RiversideModel(site, LobbyAsset("coffee_table_round_01", "Lounge coffee table", center, Vector3.one * .75f));
                for (int side = -1; side <= 1; side += 2)
                    RiversideModel(site, LobbyAsset("mid_century_lounge_chair", "Fireside seat",
                        center + Vector3.right * (1.51f * side), Vector3.one * .93f, side * 90));
            }

            Cube(site, "Recreation divider", -16.15f, 1.53f, -9.7f, .18f, 3.05f, 6.58f, stone, SolidLayer);
            Cube(site, "Recreation divider return", -16.15f, 1.53f, 1.0f, .18f, 3.05f, 2.5f, stone, SolidLayer);
            Cube(site, "Pool deck", -22.4f, .022f, -9.20f, 8.6f, .05f, 5.72f, riversideStone);
            Cube(site, "Pool water surface", -22.45f, .13f, -9.07f, 6.9f, .07f, 3.33f, water);
            foreach (float side in new[] { -1f, 1f })
            {
                Cube(site, "Pool coping long edge", -22.45f, .12f, -9.07f + side * 1.78f, 7.2f, .24f, .25f, stone, GroundLayer);
                Cube(site, "Pool coping short edge", -22.45f + side * 3.55f, .12f, -9.07f, .25f, .24f, 3.82f, stone, GroundLayer);
                RiversideModel(site, ExteriorModel("Bench", new Vector3(-22.45f + side * 2f, 0, -11.72f), Vector3.one * .82f));
            }
            HotelBuffet(site, new Vector3(-24.2f, 0, -6.35f), 2.3f, .60f);
            for (int i = 0; i < 5; ++i)
                Cube(site, "Folded pool towels", -24.85f + i * .30f, 1.09f, -6.35f, .26f, .12f, .38f, riversideLinen);
            RiversideSign(site, "POOL  /  TOWELS", new Vector3(-22.2f, 2.52f, -5.92f), 3.72f, .40f);
            AddRiversideLight(site, "Pool warm wall wash", new Vector3(-21.4f, 2.72f, -9.46f), 9.6f, 2.85f, true);

            for (int i = 0; i < 3; i++)
            {
                float x = -24.78f + i * 2.25f;
                Cube(site, "Treadmill running belt", x, .18f, .79f, .78f, .22f, 1.72f, riversideDark, SolidLayer);
                Cube(site, "Treadmill console pedestal", x, .72f, 1.48f, .12f, .93f, .12f, riversideTimber);
                Monitor(site, new Vector3(x, 1.19f, 1.53f));
            }
            Cube(site, "Fitness wall mirror", -22.5f, 1.68f, 2.05f, 7.3f, 1.47f, .10f, riversideGlass);
            RiversideSign(site, "FITNESS", new Vector3(-22.5f, 2.70f, 2.0f), 2.44f, .36f);

            Cube(site, "Stone breakfast worktop wall", 19.85f, 1.52f, -3.70f, 14.2f, 3.05f, .16f, green, SolidLayer);
            HotelBuffet(site, new Vector3(20.85f, 0, -4.49f), 10.45f, .94f);
            for (int i = 0; i < 6; i++)
            {
                float x = 17.2f + i * 1.33f;
                Cube(site, "Buffet serving tray", x, 1.12f, -4.48f, .78f, .20f, .52f, riversideLinen);
                Cube(site, "Warm buffet food pan", x, 1.24f, -4.48f, .65f, .04f, .39f, riversideYellow);
            }
            RiversideSign(site, "BREAKFAST & DINING", new Vector3(20.6f, 2.53f, -3.81f), 5.1f, .43f);
            for (int row = 0; row < 2; row++)
            for (int column = 0; column < 3; column++)
            {
                Vector3 at = new(13.9f + column * 4.4f, 0, -10.85f + row * 3.0f);
                Cube(site, "Dining table", at.x, .74f, at.z, 1.25f, .11f, .79f, riversideWalnut, SolidLayer);
                HotelChair(site, at - Vector3.right *.97f, 90, green);
                HotelChair(site, at + Vector3.right *.97f, -90, green);
            }
            AddRiversideLight(site, "Breakfast chandelier", new Vector3(19.1f, 2.71f, -8.34f), 11.7f, 2.45f, true);

            ServiceZone("MEETING ROOM", -8.4f, -.28f, 7.4f);
            Cube(site, "Conference walnut table", -8.2f, .74f, .89f, 4.70f, .095f, 1.27f, riversideWalnut, SolidLayer);
            for (int chair = 0; chair < 4; chair++)
                HotelChair(site, new Vector3(-10 + chair * 1.16f, 0, 1.97f), 180, green);
            ServiceZone("BUSINESS CENTER", .7f, -.28f, 5f);
            for (int unit = 0; unit < 2; unit++)
            {
                float x = -.49f + unit * 2.3f;
                Cube(site, "Business workstation", x, .71f, .75f, 1.45f, .11f, .75f, riversideWalnut);
                Monitor(site, new Vector3(x, 1.025f, .78f));
            }
            ServiceZone("MANAGEMENT", 9.77f, -.28f, 3.3f);
            HotelBuffet(site, new Vector3(9.78f, 0, .79f), 2.12f, .64f);
            Monitor(site, new Vector3(9.78f, 1.24f, .81f));
            HotelChair(site, new Vector3(9.78f, 0, 1.62f), 180, green);
            ServiceZone("STAFF BREAK ROOM", 13.1f, -.28f, 2.72f);
            RiversideModel(site, ExteriorModel("Bench", new Vector3(13.1f, .04f, .84f), Vector3.one * .82f));
            Cube(site, "Staff locker divider", 14.55f, 1.19f, .75f, .10f, 2.38f, 2.65f, green, SolidLayer);
            for (int locker = 0; locker < 3; locker++)
                Cube(site, "Staff locker doors", 13.45f + locker * .35f, 1.04f, 1.24f,
                    .33f, 1.81f, .39f, riversideWalnut);
            ServiceZone("FOOD PREPARATION", 19.42f, -2.34f, 6.60f);
            HotelBuffet(site, new Vector3(19.35f, 0, -3.12f), 5.8f, .67f);
            for (int tray = 0; tray < 3; tray++)
                Cube(site, "Covered food preparation trays", 18.15f + tray * 1.2f, 1.09f, -3.10f,
                    .64f, .17f, .42f, riversideLinen);
            ServiceZone("SUPPLIES  +  LINEN", 20.5f, .4f, 9.2f);
            for (int x = 17; x <= 23; x += 2)
            {
                Cube(site, "Commercial washer", x, .48f, .45f, .78f, .94f, .77f, riversideLinen, SolidLayer);
                Cube(site, "Washer observation glass", x, .57f, -.01f, .47f, .46f, .12f, riversideGlass);
            }
            Cube(site, "Service equipment cupboard", 24.78f, 1.10f, .65f, 1.0f, 2.10f, .67f, riversideWalnut, SolidLayer);
            HotelBuffet(site, new Vector3(18.42f, 0, .55f), .62f, .66f);
            for (int pack = 0; pack < 3; pack++)
                Cube(site, "Housekeeping linen packs", 18.42f, 1.07f + pack * .105f, .54f,
                    .45f, .091f, .46f, riversideLinen);
            ServiceZone("RESTROOMS", 25.7f, -1.9f, 2.40f);
            Cube(site, "Restroom privacy screen", 25.55f, 1.23f, -1.6f, .12f, 2.45f, 1.65f, green, SolidLayer);
            RiversideModel(site, GuestModel("Vanity", new Vector3(26.85f, 0, -2.26f), Vector3.one, -90));
            RiversideModel(site, GuestModel("Toilet", new Vector3(26.50f, 0, -1.3f), Vector3.one, -90));
            Cube(site, "Refreshment cabinet", 24.5f, .90f, -2.46f, .83f, 1.8f, .75f, green, SolidLayer);
            Monitor(site, new Vector3(24.5f, 1.30f, -2.87f));
            return;

            void ServiceZone(string label, float x, float z, float width)
            {
                Cube(site, label + " high privacy header", x, 2.78f, z, width, .49f, .24f, siding);
                RiversideSign(site, label, new Vector3(x, 2.79f, z - .15f), width * .85f, .29f);
            }

            void Monitor(Transform parent, Vector3 at)
            {
                Cube(parent, "Workstation frame", at.x, at.y, at.z, .63f, .36f, .068f, riversideDark);
                Cube(parent, "Lit workstation display", at.x, at.y, at.z - .039f, .54f, .27f, .017f, riversideGlass);
            }
        }
    }
}
