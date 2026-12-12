using UnityEngine;
using static DesertLantern.RiversideHotelLayout;
using HotelLayout = DesertLantern.RiversideHotelLayout;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Material riversideBrick, riversideStone, riversideWall, riversideTimber, riversideGreen,
            riversideDark, riversideGlass, riversideCarpet, riversideLinen, riversideLamp,
            riversideRed, riversideYellow, riversideRoof, riversideWalnut, riversideCeiling, riversideLounge;
        private static readonly Color HotelBrand = new Color32(42, 70, 64, 255);
        private static readonly Color HotelLettering = new Color32(249, 232, 194, 255);
        private Material RegionalSignBoard => riversideGreen ??= Surface(HotelBrand, .17f, 14);

        public Renderer BuildRiversideHotel(Transform site, Material pavement, Transform[] doors, GameObject[] furnishings)
        {
            PrepareRiversideFinishes();
            BuildHotelExterior(site, pavement);
            BuildHotelFloor(site, 0);
            BuildHotelFloor(site, HotelLayout.UpperFloor);
            BuildHotelStair(site);
            BuildHotelLobby(site);
            BuildHotelBreakfast(site);
            BuildHotelServices(site);
            for (int room = 0; room < doors.Length; room++)
            {
                Transform suite = HotelNode(site, $"Room {Number(room)} · {Category(room)}", Door(room));
                suite.localRotation = RoomHeading(room);
                doors[room] = BuildRiversideSuite(suite, room, out furnishings[room]);
            }
            var accent = RiversideBox(site, "Refinishable entrance fascia", 0, 2.77f, -7.86f,
                4.65f, .26f, .16f, riversideGreen);
            return accent.GetComponent<Renderer>();
        }

        private void PrepareRiversideFinishes()
        {
            if (riversideBrick != null) return;
            _ = RegionalSignBoard;
            riversideBrick = new Material(Resources.Load<Shader>("Exterior/BudgetBrick"))
            {
                name = "Riverside buff facing brick",
                color = new Color32(205, 177, 152, 255)
            };
            materials.Add(riversideBrick);
            riversideStone = GuestFinish("Porcelain", new Color32(242, 219, 189, 255), .14f, .14f);
            riversideStone.SetVector("_Scale", new Vector4(.16f, .11f, 0, 0));
            riversideStone.SetFloat("_Variation", .5f);
            riversideCeiling = Surface(new Color32(251, 245, 231, 255), .03f, 23);
            riversideLounge = Surface(new Color32(156, 106, 87, 255), .29f, 20);
            riversideWalnut = LobbySurface("Wood", new Color32(187, 138, 93, 255), new Vector2(.55f, .55f), .36f, .34f);
            riversideWall = Surface(new Color32(230, 207, 167, 255), .17f, 16);
            riversideTimber = Surface(new Color32(99, 60, 41, 255), .37f, 12);
            riversideDark = Surface(new Color32(48, 47, 43, 255), .14f, 14, .3f);
            riversideLinen = Surface(new Color32(241, 234, 214, 255), .1f, 23, .35f);
            riversideLamp = Surface(new Color32(249, 225, 166, 255), 0, 13, .42f);
            riversideCarpet = Surface(new Color32(101, 94, 75, 255), .42f, 23);
            riversideRed = Surface(new Color32(155, 38, 37, 255), .30f, 20);
            riversideYellow = Surface(new Color32(196, 167, 66, 255), .29f, 22);
            riversideRoof = ExteriorFinish("Roof", new Color32(133, 122, 104, 255), new Vector2(.65f, .65f), .4f);
            riversideGlass = new Material(Resources.Load<Shader>("Lobby/Glazing")) { name = "Riverside glazing" };
            riversideGlass.SetFloat("_Window", 1);
            riversideGlass.SetTexture("_Sky", Resources.Load<Texture2D>("Exterior/DaySky"));
            materials.Add(riversideGlass);
        }

        private void BuildHotelExterior(Transform site, Material pavement)
        {
            RiversideBox(site, "Arrival court and parking", 0, -.09f, -21.15f, 54, .21f, 26.3f, pavement, GroundLayer);
            RiversideBox(site, "Concrete reception walk", 0, -.052f, -7.8f, 39, .17f, 2.8f, riversideStone, GroundLayer);
            RiversideBox(site, "Safety yellow drop-off curb", 0, .047f, -9.17f, 32, .09f, .13f, riversideYellow, GroundLayer);
            RiversideBox(site, "Brick pavers beneath arrival canopy", 0, -.013f, -11.55f, 12.8f, .06f, 4.65f, riversideRed, GroundLayer);
            RiversideBox(site, "Canopy cream soffit", 0, 3.72f, -11.1f, 14.1f, .21f, 8.7f, riversideLinen, SolidLayer);
            HotelRoof(site, 0, -11.1f, 14.7f, 4.48f, 3.88f, .68f, "Canopy");
            HotelRoof(site, 0, (Front + Rear) * .5f, 39.35f, (Rear - Front) * .5f + .45f, 6.58f, 1.72f, "Main shingle");
            for (int side = -1; side <= 1; side += 2)
            {
                foreach (float z in new[] { -14.76f, -7.65f })
                {
                    RiversideBox(site, "Buff brick portico column", side * 6.45f, 1.88f, z, .69f, 3.73f, .74f, riversideBrick, SolidLayer);
                    RiversideBox(site, "Cast concrete column base", side * 6.45f, .17f, z, .79f, .34f, .82f, riversideStone);
                    RiversideBox(site, "White rainwater downpipe", side * 6.85f, 1.83f, z - .43f, .085f, 3.65f, .08f, riversideLinen);
                }
                for (int stall = 0; stall < 5; stall++)
                    RiversideBox(site, "Guest parking divider", side * 22.1f, .023f, -15.1f - stall * 3.5f,
                        5.35f, .006f, .09f, riversideLinen);
                CivicBox(site, "Garden stone bed", new Vector3(side * 15.25f, .16f, -8.1f),
                    new Vector3(5.6f, .31f, .9f), riversideStone, GroundLayer);
                for (int plant = -1; plant <= 1; plant++)
                    RiversideModel(site, LobbyAsset("potted_plant_04", "Entrance planter",
                        new Vector3(side * 6.3f + plant * .7f, .035f, -13.9f), Vector3.one * 1.25f));
                RiversideModel(site, ExteriorModel("Bench", new Vector3(side * 15.2f, .035f, -7.7f), Vector3.one, 180));
                RiversideModel(site, ExteriorModel("Shrub", new Vector3(side * 17.6f, .3f, -8.1f), Vector3.one * .74f));
            }
            HotelVestibule(site);
            RiversideSign(site, "RIVERSIDE HOTEL", new Vector3(0, 4.1f, -15.61f), 5.7f, .51f);
            RiversideSign(site, "GUEST DROP-OFF", new Vector3(0, 3.67f, -15.5f), 3.3f, .33f);
        }

        private void HotelRoof(Transform site, float x, float centerZ, float width, float run,
            float eave, float rise, string name, Material lodgeGable = null, System.Collections.Generic.List<Mesh> roofMeshes = null)
        {
            float slope = Mathf.Atan2(rise, run) * Mathf.Rad2Deg;
            for (int side = -1; side <= 1; side += 2)
            {
                var panel = RiversideBox(site, name + " roof slope", x, eave + rise * .5f,
                    centerZ + side * run * .5f, width, .18f, Mathf.Sqrt(run * run + rise * rise),
                    riversideRoof, SolidLayer);
                panel.transform.localRotation = Quaternion.Euler(side * slope, 0, 0);
                RiversideBox(site, name + " white gutter", x, eave - .02f, centerZ + side * run, width + .14f, .17f, .16f, riversideLinen);
                // End triangles use the same material and local space as the exterior wall modules.
                if (name == "Main shingle" || lodgeGable != null)
                {
                    float edge = x + side * (lodgeGable != null ? width * .5f - .08f : East - .02f);
                    var gable = new Mesh { name = "Roof gable" };
                    gable.vertices = new[] { new Vector3(edge, eave - .16f, centerZ - run),
                        new Vector3(edge, eave + rise, centerZ), new Vector3(edge, eave - .16f, centerZ + run) };
                    gable.triangles = side > 0 ? new[] { 0, 1, 2 } : new[] { 2, 1, 0 };
                    gable.uv = new[] { Vector2.zero, new Vector2(run * .35f, rise * .85f), new Vector2(run * .7f, 0) };
                    gable.RecalculateNormals();
                    gable.RecalculateTangents();
                    var piece = HotelNode(site, "Buff brick end gable", Vector3.zero);
                    piece.gameObject.AddComponent<MeshFilter>().sharedMesh = gable;
                    piece.gameObject.AddComponent<MeshRenderer>().sharedMaterial = lodgeGable ?? riversideBrick;
                    meshes.Add(gable);
                    roofMeshes?.Add(gable);
                }
            }
        }

        private void HotelVestibule(Transform site)
        {
            RiversideBox(site, "Vestibule threshold", 0, -.047f, -7.03f, 4.55f, .15f, 1.38f, riversideStone, GroundLayer);
            RiversideBox(site, "Vestibule front header", 0, 2.58f, -7.74f, 4.55f, .29f, .14f, riversideLinen, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
            {
                RiversideBox(site, "Vestibule brick side pier", side * 2.22f, 1.27f, -6.96f,
                    .35f, 2.55f, 1.6f, riversideBrick, SolidLayer);
                HotelWindow(site, side * 1.71f, .28f, -7.74f, .86f, 2.17f, false);
                var slider = HotelNode(site, side < 0 ? "Left entry slider" : "Right entry slider",
                    new Vector3(side * .625f, 0, -7.76f));
                HotelWindow(slider, 0, .05f, 0, 1.23f, 2.39f, false);
            }
            HotelRoof(site, 0, -7.23f, 4.75f, .8f, 2.69f, .30f, "Vestibule");
        }

        private void BuildHotelFloor(Transform site, float floor)
        {
            bool upper = floor > 0;
            float width = East - West;
            HotelSlab(site, "Guest corridor deck", floor, West, East, SouthHall, Rear);
            if (upper)
            {
                HotelSlab(site, "West upper guest deck", floor, West, -1.34f, Front, SouthHall);
                HotelSlab(site, "East upper guest deck", floor, 1.34f, East, Front, SouthHall);
                HotelSlab(site, "Closed stair landing return", floor, -1.34f, 1.34f, Front, -.04f);
                RiversideBox(site, "Upper stairwell infill wall", 0, floor + 1.65f, Front,
                    5.50f, 3.30f, .24f, riversideBrick, SolidLayer);
                for (int side = -1; side <= 1; side += 2)
                    RiversideBox(site, "Stair core partition upstairs", side * 2.75f, floor + 1.6f,
                        (Front + SouthHall) * .5f, .17f, 3.2f, SouthHall - Front, riversideWall, SolidLayer);
            }
            else
                HotelSlab(site, "Ground hospitality deck", floor, West, East, Front, SouthHall);
            for (int side = -1; side <= 1; side += 2)
                RiversideBox(site, "Buff brick end wall", side * East, floor + 1.66f, (Front + Rear) * .5f,
                    .24f, 3.32f, Rear - Front, riversideBrick, SolidLayer);
            RiversideBox(site, "Guest hallway carpet", 0, floor + .073f, Hall, width - .25f, .021f, 2.30f, riversideCarpet);
            RiversideBox(site, "Guest hallway ceiling", 0, floor + 3.02f, Hall, width, .18f, NorthHall - SouthHall,
                riversideCeiling, SolidLayer);
            for (int i = -3; i <= 3; i++)
            {
                RiversideBox(site, "Flush hallway luminaire", i * 5.2f, floor + 2.915f, Hall,
                    .60f, .06f, .30f, riversideLamp);
                if (i % 2 == 0)
                    AddRiversideLight(site, "Hall lighting", new Vector3(i * 5.2f, floor + 2.51f, Hall), 7.2f, 1.10f);
            }
        }

        private void HotelSlab(Transform parent, string label, float y, float left, float right, float front, float rear) =>
            RiversideBox(parent, label, (left + right) * .5f, y - .058f, (front + rear) * .5f,
                right - left, .23f, rear - front, riversideStone, GroundLayer);

        private void BuildHotelStair(Transform site)
        {
            Vector3 foot = HotelLayout.StairFoot;
            Vector3 head = HotelLayout.StairHead;
            Vector3 span = head - foot;
            Quaternion slope = Quaternion.Euler(-Mathf.Atan2(span.y, span.z) * Mathf.Rad2Deg, 0, 0);
            const int steps = 19;
            for (int step = 0; step < steps; step++)
            {
                float height = span.y * (step + 1) / steps;
                float z = foot.z + span.z * (step + .5f) / steps;
                RiversideBox(site, "Stair tread walking surface", 0, height * .5f, z, 2.41f, height,
                    span.z / steps + .007f, riversideCarpet, GroundLayer);
                RiversideBox(site, "Hardwearing tread nosing", 0, height - .012f, z - .151f, 2.41f, .027f, .05f, riversideTimber);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                var rail = CivicBox(site, "Sloped graspable stair rail",
                    (foot + head) * .5f + new Vector3(side * 1.24f, .94f, 0),
                    new Vector3(.10f, .11f, span.magnitude + .15f), riversideTimber, SolidLayer);
                rail.transform.localRotation = slope;
                RiversideBox(site, "Upper stair guard", side * 1.30f, 3.80f, 3.01f,
                    .10f, 1.10f, 6.10f, riversideTimber, SolidLayer);
                for (int stud = 0; stud < 4; stud++)
                    RiversideBox(site, "Stair baluster", side * 1.25f, .49f + stud * .87f, .52f + stud * 1.73f,
                        .10f, .98f, .11f, riversideDark);
            }
            RiversideSign(site, "GUEST ROOMS  /  STAIRS", new Vector3(0, 2.53f, .04f), 3.6f, .42f);
        }

        private void HotelWindow(Transform parent, float x, float bottom, float z, float width, float height, bool sillUnit)
        {
            RiversideBox(parent, "Insulated glazing", x, bottom + height * .5f, z,
                width, height, .08f, riversideGlass, SolidLayer);
            foreach (float vertical in new[] { -.5f, 0, .5f })
                RiversideBox(parent, "Window frame", x + vertical * width, bottom + height * .5f, z,
                    .06f, height, .13f, riversideDark);
            foreach (float end in new[] { 0f, 1f })
                RiversideBox(parent, "Window trim", x, bottom + end * height, z, width, .08f, .15f, riversideLinen);
            if (sillUnit)
            {
                RiversideBox(parent, "Through-wall room air conditioner", x, bottom - .22f, z + .13f,
                    width * .7f, .30f, .35f, riversideLinen);
                RiversideBox(parent, "Air conditioner grille", x, bottom - .215f, z + .312f,
                    width * .61f, .18f, .014f, riversideDark);
            }
        }

        private GameObject CivicBox(Transform parent, string label, Vector3 position, Vector3 size, Material finish, int layer = 0) =>
            RiversideBox(parent, label, position.x, position.y, position.z, size.x, size.y, size.z, finish, layer);

        private static Transform HotelNode(Transform parent, string label, Vector3 position)
        {
            var child = new GameObject(label).transform;
            child.SetParent(parent, false);
            child.localPosition = position;
            return child;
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

        private static void AddRiversideLight(Transform parent, string name, Vector3 position, float range, float intensity,
            bool keyLight = false)
        {
            var node = new GameObject(name);
            node.transform.SetParent(parent, false);
            node.transform.localPosition = position;
            var light = node.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, .91f, .74f);
            light.range = range;
            light.intensity = intensity;
            light.renderMode = keyLight ? LightRenderMode.ForcePixel : LightRenderMode.ForceVertex;
        }
    }
}
