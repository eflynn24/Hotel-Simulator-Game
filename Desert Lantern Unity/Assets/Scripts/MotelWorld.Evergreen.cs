using UnityEngine;
using static DesertLantern.EvergreenLayout;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Material lodgeSiding, lodgeStone, lodgeGreen, lodgeWater;
        private readonly System.Collections.Generic.List<Mesh> lodgeRoofMeshes = new();

        internal void ReleaseLodgeRoof()
        {
            foreach (Mesh mesh in lodgeRoofMeshes)
            {
                meshes.Remove(mesh);
                Object.Destroy(mesh);
            }
            lodgeRoofMeshes.Clear();
        }

        internal Transform BuildEvergreen(Transform site, Material asphaltMaterial, Transform[] doors, GameObject[] furniture)
        {
            PrepareRiversideFinishes();
            var siding = lodgeSiding ??= LobbySurface("Wood", new Color32(191, 178, 152, 255), new Vector2(.92f, .34f), .28f, .41f);
            var stone = lodgeStone ??= ExteriorFinish("LedgerStone", new Color32(181, 173, 154, 255), new Vector2(.49f, .49f), .52f);
            var evergreen = lodgeGreen ??= Surface(new Color32(38, 59, 52, 255), .39f, 20);
            var poolWater = lodgeWater ??= Surface(new Color32(49, 137, 157, 255), .29f, 23, .23f);
            Cube(site, "Guest arrival court", 0, -.12f, -25.4f, 70, .26f, 17.5f, asphaltMaterial, GroundLayer);
            Cube(site, "Covered entrance walkway", 0, -.055f, -14.3f, 53, .14f, 4.3f, riversideStone, GroundLayer);
            Cube(site, "Terrace pavement connection", 29.92f, -.055f, -14.3f, 9.0f, .14f, 4.3f, riversideStone, GroundLayer);
            Cube(site, "Terrace flagstones", 31.3f, -.056f, -5.3f, 7.2f, .14f, 14.5f, riversideStone, GroundLayer);
            Cube(site, "Portico timber soffit", 0, 4.01f, -18.0f, 17.5f, .23f, 10.1f, riversideWalnut, SolidLayer);
            HotelRoof(site, 0, -18, 18.2f, 5.23f, 4.18f, 1.91f, "Evergreen portico");
            HotelRoof(site, 0, .15f, 63.5f, 14.3f, 10.11f, 1.45f, "Evergreen lodge", siding, lodgeRoofMeshes);
            foreach (float side in new[] { -1f, 1f })
            {
                var wing = HotelNode(site, "Projecting cross gable", new Vector3(side * 19, 0, -8.7f));
                wing.localRotation = Quaternion.Euler(0, 90, 0);
                HotelRoof(wing, 0, 0, 10.4f, 6.5f, 10.19f, 2.9f, "Cross gable", siding, lodgeRoofMeshes);
                Cube(wing, "Timber gable cap", -5.19f, 10.15f, 0, .28f, .25f, 13.0f, evergreen);
                for (int column = 0; column < 2; ++column)
                {
                    float x = side * 7.9f, z = -22.35f + column * 7.1f;
                    Cube(site, "Stone portico plinth", x, .91f, z, .93f, 1.82f, .93f, stone, SolidLayer);
                    Cube(site, "Portico timber column", x, 2.79f, z, .54f, 2.45f, .54f, riversideTimber, SolidLayer);
                    for (int brace = -1; brace <= 1; brace += 2)
                    {
                        var member = Cube(site, "Timber knee brace", x + brace * .55f, 3.60f, z,
                            .23f, 1.48f, .30f, riversideTimber);
                        member.transform.localRotation = Quaternion.Euler(0, 0, -brace * 48);
                    }
                }
                for (int i = 0; i < 8; i++)
                    Cube(site, "Overflow stall stripe", side * (15.8f + 2.53f * i), .022f, -20,
                        .078f, .014f, 4.9f, riversideLinen);
                RiversideModel(site, LobbyAsset("potted_plant_04", "Portico planter",
                    new Vector3(side * 5.7f, .02f, -13.9f), Vector3.one * 1.38f));
                RiversideModel(site, ExteriorModel("Shrub", new Vector3(side * 24.3f, .24f, -13.9f), Vector3.one));
            }
            for (int i = 0; i < 3; i++)
            {
                RiversideModel(site, ExteriorModel("Bench", new Vector3(32.2f, .02f, -9 + i * 4), Vector3.one, -90));
                RiversideModel(site, ExteriorModel("Shrub", new Vector3(34.3f, .2f, -9 + i * 4), Vector3.one * .8f));
            }
            RiversideSign(site, "EVERGREEN LODGE & SUITES", new Vector3(0, 4.24f, -23.21f), 11.3f, .67f);
            RiversideSign(site, "GUEST ARRIVAL", new Vector3(0, 3.81f, -23.13f), 3.7f, .33f);
            AddRiversideLight(site, "Portico warm downlight", new Vector3(0, 3.77f, -18.3f), 13.5f, 2.8f, true);

            for (int floor = 0; floor < 3; floor++)
            {
                float y = floor * EvergreenLayout.FloorHeight;
                float deckTop = floor == 0 ? .035f : 0;
                Cube(site, "Main floor slab", .275f, y + deckTop - .11f, .5f, 54.55f, .22f, 27, riversideCarpet, GroundLayer);
                Cube(site, "West stair gallery", -31.75f, y - .10f, -.5f, 1.45f, .20f, 25, riversideCarpet, GroundLayer);
                Cube(site, "West stair south landing", -29, y - .10f, -10.38f, 4.0f, .20f, 5.25f, riversideStone, GroundLayer);
                Cube(site, "West stair north landing", -29, y - .10f, 7.2f, 4.0f, .20f, 12.9f, riversideStone, GroundLayer);
                Cube(site, "Stone end wall", -32.45f, y + 1.67f, .5f, .21f, 3.35f, 27, floor == 0 ? stone : siding, SolidLayer);
                Cube(site, "East shaft exterior", 31.1f, y + 1.67f, .50f, .22f, 3.35f, 27, floor == 0 ? stone : siding, SolidLayer);
                foreach (float x in new[] { -30f, -19f, -9f, 3f, 16f, 29f })
                {
                    Cube(site, "Corridor ceiling light", x, y + 3.08f, Hall, 1.31f, .047f, .31f, riversideLamp);
                    if (x is -19f or 3f or 16f)
                        AddRiversideLight(site, "Corridor warm fill", new Vector3(x, y + 2.89f, Hall), 10, 1.4f);
                }
                RiversideSign(site, $"FLOOR {floor + 1}  |  GUEST ROOMS", new Vector3(-25.55f, y + 2.45f, 4.97f), 2.45f, .27f);
                for (int face = -1; face <= 1; face += 2)
                {
                    float z = face < 0 ? Front - .182f : Rear + .182f;
                    if (floor == 0 && face < 0)
                    {
                        foreach (int side in new[] { -1, 1 })
                            Cube(site, "Stone facade belt", side * 16.5f, .34f, z, 30.3f, .68f, .22f, stone);
                    }
                    else
                        Cube(site, "Horizontal facade belt", -.6f, y + .34f, z, 63, .68f, .22f, floor == 0 ? stone : siding);
                    Cube(site, "Timber floor band", -.6f, y + 3.12f, z, 63, .28f, .28f, riversideTimber);
                    for (int i = 0; i <= 9; i++)
                        Cube(site, "Facade timber battens", -27 + i * 6, y + 1.75f, z, .24f, 2.49f, .26f, riversideTimber);
                }
                if (floor < 2)
                {
                    float stairX = StairCenter(floor);
                    for (int step = 0; step < 20; step++)
                    {
                        float height = y + (step + 1) * EvergreenLayout.FloorHeight / 20;
                        float z = floor == 0 ? -7.78f + step * .44f : .78f - step * .44f;
                        Cube(site, "Stair tread walking surface", stairX, height - .075f, z,
                            1.88f, .15f, .455f, riversideWalnut, GroundLayer);
                    }
                    foreach (float side in new[] { -1f, 1f })
                    {
                        var rail = Cube(site, "Slope handrail", stairX + side * .93f, y + 2.55f, -3.50f, .10f, .10f, 9.50f, riversideTimber);
                        rail.transform.localRotation = Quaternion.Euler(floor == 0 ? -20.8f : 20.8f, 0, 0);
                    }
                }
            }

            for (int room = 0; room < doors.Length; room++)
            {
                Transform suite = HotelNode(site, $"Room {Number(room)}", Door(room));
                suite.localRotation = Heading(room);
                doors[room] = BuildHotelGuestRoom(suite, Width(room), Depth(room), Number(room), Tier(room), true, out furniture[room]);
            }
            for (int floor = 0; floor < 3; floor++)
            {
                float y = floor * EvergreenLayout.FloorHeight;
                Cube(site, "West stair façade front", -29.73f, y + 1.64f, Front, 5.25f, 3.27f, .18f, floor == 0 ? stone : siding, SolidLayer);
                Cube(site, "West stair façade rear", -29.73f, y + 1.64f, Rear, 5.25f, 3.27f, .18f, floor == 0 ? stone : siding, SolidLayer);
                Cube(site, "Elevator wing façade front", 29.12f, y + 1.64f, Front, 3.95f, 3.27f, .18f, siding, SolidLayer);
                Cube(site, "Elevator wing façade rear", 29.12f, y + 1.64f, Rear, 3.95f, 3.27f, .18f, siding, SolidLayer);
            }
            BuildLodgePublicFloor(site, stone, evergreen, siding, poolWater);
            var cabin = HotelNode(site, "Lodge elevator platform", Lift);
            Cube(cabin, "Lift deck", 0, -.085f, 0, 2.78f, .17f, 2.55f, riversideStone, GroundLayer);
            Cube(cabin, "Lift back panel", 1.40f, 1.29f, 0, .14f, 2.62f, 2.56f, riversideWalnut, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
                Cube(site, "Lift shaft side walls", 29, 5.06f, Hall + side * 1.39f, 3.2f, 10.15f, .19f, riversideTimber, SolidLayer);
            for (int floor = 0; floor < 3; floor++)
            {
                float y = floor * EvergreenLayout.FloorHeight;
                Cube(site, $"Lift landing door {floor + 1}", 27.58f, y + 1.25f, Hall, .14f, 2.50f, 2.61f, riversideWalnut, SolidLayer);
                Cube(site, "Lift approach indicator", 27.45f, y + 2.73f, Hall, .11f, .20f, .46f, riversideLamp);
            }
            return cabin;
        }

        private GameObject Cube(Transform parent, string label, float x, float y, float z,
            float width, float height, float length, Material surface, int layer = 0) =>
            RiversideBox(parent, label, x, y, z, width, height, length, surface, layer);
    }
}
