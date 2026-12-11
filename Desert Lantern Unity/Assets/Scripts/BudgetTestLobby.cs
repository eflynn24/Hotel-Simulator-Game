using UnityEngine;

namespace DesertLantern
{
    // The test lobby is the playable operations area for the Budget Hotel.
    // Its twenty guest rooms use the existing hotel inventory and desk simulation.
    internal static class BudgetTestLobby
    {
        public static readonly Vector3 Spawn = new Vector3(0, 0, -3.0f);
        public static readonly Vector3 Computer = new Vector3(.65f, 1.40f, 2f);
        public static readonly Vector3 DeskApproach = new Vector3(.65f, 0, 1.0f);
        public static readonly Vector3 HousekeepingStation = new Vector3(-3.1f, 0, .35f);
        public static readonly Vector3 DeliveryStation = new Vector3(3.15f, 0, .10f);

        public static void Build(Transform parent, Material asphalt)
        {
            Color walls = new Color32(173, 179, 174, 255);
            Color timber = new Color32(117, 77, 52, 255);
            Color blue = new Color32(41, 76, 112, 255);
            Color cream = new Color32(232, 226, 208, 255);
            Color metal = new Color32(74, 82, 90, 255);
            Box(parent, "Lobby floor", new Vector3(0, -.10f, -.1f), new Vector3(8.6f, .20f, 8),
                new Color32(116, 125, 130, 255), MotelWorld.GroundLayer);
            Box(parent, "Reception wall", new Vector3(0, 1.35f, 3.75f), new Vector3(8.6f, 2.7f, .2f), walls, MotelWorld.SolidLayer);
            BuildExterior(parent, asphalt, walls, cream, blue);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(parent, "Side wall", new Vector3(side * 4.24f, 1.35f, -.1f), new Vector3(.18f, 2.7f, 8),
                    walls, MotelWorld.SolidLayer);
                Box(parent, "Lobby bench", new Vector3(side * 2.65f, .25f, -2.35f), new Vector3(1.45f, .50f, .53f), blue, MotelWorld.SolidLayer);
                Box(parent, "Bench back", new Vector3(side * 2.65f, .62f, -2.61f), new Vector3(1.45f, .70f, .12f), blue);
            }
            Box(parent, "Desk base", new Vector3(0, .50f, 2.1f), new Vector3(3.3f, 1.0f, .74f), timber, MotelWorld.SolidLayer);
            Box(parent, "Desk top", new Vector3(0, 1.05f, 2.1f), new Vector3(3.46f, .14f, .88f), cream);
            Box(parent, "Computer", Computer, new Vector3(.57f, .37f, .16f), metal);
            Box(parent, "Monitor screen", Computer + Vector3.back * .085f, new Vector3(.49f, .29f, .015f), blue);
            Box(parent, "Desk panel", new Vector3(0, .51f, 1.72f), new Vector3(2.9f, .55f, .022f), blue);
            Box(parent, "Housekeeping cart", HousekeepingStation + new Vector3(-.51f, .34f, .15f),
                new Vector3(.62f, .68f, .64f), metal, MotelWorld.SolidLayer);
            Box(parent, "Clean linen stack", HousekeepingStation + new Vector3(-.51f, .78f, .15f),
                new Vector3(.52f, .20f, .44f), cream);
            for (int box = 0; box < 3; box++)
                Box(parent, "Inventory carton", DeliveryStation + new Vector3(.55f, .22f + box * .42f, 0),
                    new Vector3(.54f, .42f, .52f), timber);
            Box(parent, "Lobby runner", new Vector3(0, .012f, -.61f), new Vector3(1.65f, .02f, 4.72f), blue);
            Box(parent, "Hotel sign board", new Vector3(0, 2.15f, 3.61f), new Vector3(3.50f, .56f, .09f), blue);
            var sign = new GameObject("Budget Hotel sign");
            sign.transform.SetParent(parent, false);
            sign.transform.localPosition = new Vector3(0, 2.15f, 3.53f);
            TextMesh text = sign.AddComponent<TextMesh>();
            text.text = "BUDGET HOTEL";
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = .084f;
            text.fontSize = 53;
            text.color = cream;

        }

        private static void BuildExterior(Transform parent, Material asphalt, Color walls, Color cream, Color blue)
        {
            var parking = Box(parent, "Hotel parking", new Vector3(0, -.074f, -17),
                new Vector3(28, .16f, 25.8f), walls, MotelWorld.GroundLayer);
            parking.GetComponent<Renderer>().sharedMaterial = asphalt;
            Box(parent, "Stone entry terrace", new Vector3(0, -.07f, -5.26f), new Vector3(8.6f, .17f, 3.2f),
                cream, MotelWorld.GroundLayer);
            Box(parent, "Overhang", new Vector3(0, 2.76f, -4.72f), new Vector3(10.2f, .23f, 3.2f),
                blue, MotelWorld.SolidLayer);
            Box(parent, "Entry transom", new Vector3(0, 2.42f, -4.03f), new Vector3(8.6f, .55f, .18f),
                walls, MotelWorld.SolidLayer);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(parent, "Lobby front masonry", new Vector3(side * 2.76f, 1.08f, -4.03f),
                    new Vector3(3.10f, 2.16f, .18f), walls, MotelWorld.SolidLayer);
                Box(parent, "Lobby front window", new Vector3(side * 2.76f, 1.45f, -4.135f),
                    new Vector3(2.75f, 1.15f, .07f), blue);
                Box(parent, "Entry canopy support", new Vector3(side * 4.48f, 1.31f, -5.86f),
                    new Vector3(.24f, 2.62f, .24f), walls, MotelWorld.SolidLayer);
                for (int stall = 0; stall < 5; stall++)
                    Box(parent, "Parking stall divider", new Vector3(side * (2.5f + 2.1f * stall), .014f, -11.7f),
                        new Vector3(.07f, .004f, 4.7f), cream);
            }

            Box(parent, "Guest wing", new Vector3(0, 2.81f, 8.34f), new Vector3(25.3f, 5.62f, 9.24f),
                walls, MotelWorld.SolidLayer);
            Box(parent, "Guest wing parapet", new Vector3(0, 5.58f, 8.32f), new Vector3(25.8f, .28f, 9.7f), blue);
            Box(parent, "Lobby roof", new Vector3(0, 2.8f, .03f), new Vector3(9.05f, .24f, 8.3f), blue, MotelWorld.SolidLayer);
            for (int floor = 0; floor < 2; floor++)
            for (int bay = -5; bay <= 5; bay++)
            {
                float x = bay * 2.18f;
                if (floor == 0 && Mathf.Abs(x) < 4.45f)
                    continue;
                var point = new Vector3(x, 1.8f + floor * 2.57f, 3.69f);
                Box(parent, "Guest window surround", point, new Vector3(1.57f, 1.23f, .09f), cream);
                Box(parent, "Guest window", point + Vector3.back * .055f, new Vector3(1.37f, 1.02f, .05f), blue);
            }
            Sign(parent, "RIVERSIDE BUDGET HOTEL", new Vector3(0, 3.08f, -4.15f), 5.7f, .55f, blue, cream);
        }

        public static void Sign(Transform parent, string caption, Vector3 point, float width, float height, Color board, Color ink)
        {
            Box(parent, caption + " board", point, new Vector3(width, height, .12f), board);
            var node = new GameObject(caption).transform;
            node.SetParent(parent, false);
            node.localPosition = point + Vector3.back * .072f;
            var text = node.gameObject.AddComponent<TextMesh>();
            text.text = caption;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.characterSize = height * .133f;
            text.fontSize = 64;
            text.color = ink;
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Color color, int layer = 0)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.layer = layer;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            Renderer renderer = box.GetComponent<Renderer>();
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            renderer.SetPropertyBlock(properties);
            box.GetComponent<BoxCollider>().enabled = layer != 0;
            return box;
        }
    }
}
