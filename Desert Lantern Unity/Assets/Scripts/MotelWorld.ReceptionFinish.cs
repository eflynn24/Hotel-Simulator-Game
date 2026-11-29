using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Transform receptionFan;

        private Material ReceptionFloor()
        {
            Material floor = Surface(new Color32(169, 106, 62, 255), .34f, 36, .29f);
            floor.SetFloat("_Terracotta", 1);
            return floor;
        }

        private void BuildReceptionFinish(Material walnut, Material honey, Material stone, Material brass)
        {
            Vector3 counter = new Vector3(-9.37f, 0, 7.43f);
            RoundedCounter("Walnut cabinet", counter + Vector3.up * .50f, new Vector3(2.91f, .96f, .77f), .15f, walnut);
            RoundedCounter("Walnut skirting", counter + Vector3.up * .10f, new Vector3(2.95f, .11f, .81f), .15f, dark);
            RoundedCounter("Honey oak counter lip", counter + Vector3.up * 1.027f, new Vector3(3.13f, .112f, .94f), .21f, honey);
            RoundedCounter("Cream polished worktop", counter + Vector3.up * 1.088f, new Vector3(3.08f, .028f, .89f), .19f, stone);
            for (int rail = 0; rail < 2; rail++)
                RoundedCounter("Curved cabinet trim", counter + Vector3.up * (.29f + rail * .40f),
                    new Vector3(2.96f, .062f, .81f), .16f, honey);
            for (int inset = 0; inset < 4; inset++)
            {
                float x = -10.36f + inset * .65f;
                Box("Painted counter inset", new Vector3(x, .52f, 7.029f), new Vector3(.57f, .35f, .035f), stone);
                Box("Cabinet divider", new Vector3(x - .319f, .52f, 7.007f), new Vector3(.044f, .38f, .022f), walnut);
            }

            for (int side = 0; side < 2; side++)
                Box("Lobby baseboard", new Vector3(side == 0 ? -11.887f : -7.423f, .09f, 6.40f + ReceptionExtension / 2),
                    new Vector3(.054f, .16f, 4.52f + ReceptionExtension), walnut);
            for (int board = 0; board < 28; board++)
            {
                float along = 4.2f + board * (4.49f + ReceptionExtension) / 28;
                Box("Oak wainscot panel", new Vector3(-7.424f, .57f, along), new Vector3(.024f, .96f, .168f),
                    board % 4 == 0 ? honey : walnut);
            }
            Box("Wainscot cap rail", new Vector3(-7.425f, 1.065f, 6.4f + ReceptionExtension / 2),
                new Vector3(.087f, .054f, 4.49f + ReceptionExtension), honey);

            var signPosition = new Vector3(-10.72f, 2.48f, 8.54f + ReceptionExtension);
            Material amber = Surface(new Color32(247, 137, 69, 255), 0, 0);
            amber.SetColor("_EmissionColor", new Color(.85f, .22f, .065f));
            Box("Welcome sign housing", signPosition, new Vector3(1.14f, .32f, .083f), dark);
            Box("Welcome sign face", signPosition + new Vector3(0, 0, -.046f), new Vector3(1.078f, .264f, .014f), amber);
            Sign("WELCOME", signPosition + new Vector3(0, 0, -.058f), .162f, new Color32(255, 244, 220, 255));
            Light signBounce = WarmLight(signPosition + new Vector3(0, -.07f, -.31f), 2.5f, .52f);
            signBounce.color = new Color(1f, .51f, .28f);

            Vector3 ceiling = new Vector3(-9.57f, 2.83f, 5.93f);
            Cylinder("Ceiling fan mounting plate", ceiling + Vector3.up * .04f,
                new Vector3(.22f, .065f, .22f), brass);
            receptionFan = Node("Lobby ceiling fan", ceiling + Vector3.down * .145f);
            Piece(receptionFan, "Ceiling fan motor", Vector3.zero, new Vector3(.21f, .12f, .21f), brass);
            for (int blade = 0; blade < 4; blade++)
            {
                Quaternion rotation = Quaternion.Euler(0, blade * 90, 0);
                Transform arm = Node("Ceiling fan blade assembly", receptionFan.position);
                arm.SetParent(receptionFan, false);
                arm.SetLocalPositionAndRotation(Vector3.zero, rotation);
                Piece(arm, "Honey oak fan blade", new Vector3(.40f, .012f, 0),
                    new Vector3(.53f, .029f, .139f), honey);
            }
            Primitive(PrimitiveType.Sphere, "Frosted fan globe", ceiling + Vector3.down * .224f,
                new Vector3(.22f, .105f, .22f), lamp);

            Vector3 strip = new Vector3(-9.79f, 2.862f, 7.66f);
            Box("Ceiling strip housing", strip, new Vector3(1.11f, .07f, .22f), dark);
            for (int tube = -1; tube <= 1; tube += 2)
                Box("Fluorescent diffuser", strip + new Vector3(0, -.048f, tube * .056f),
                    new Vector3(.99f, .035f, .07f), lamp);
            Light taskLight = WarmLight(strip + Vector3.down * .30f, 5f, 1.05f);
            taskLight.type = LightType.Spot;
            taskLight.spotAngle = 115f;
            taskLight.transform.rotation = Quaternion.Euler(90, 0, 0);
            taskLight.color = new Color(1f, .95f, .83f);

            Box("Reception writing pad", new Vector3(-9.97f, 1.109f, 7.40f),
                new Vector3(.39f, .014f, .27f), linen).transform.Rotate(0, -9f, 0);
            Box("Pen on pad", new Vector3(-10.08f, 1.126f, 7.42f),
                new Vector3(.017f, .017f, .18f), dark).transform.Rotate(0, -24f, 0);
            Cylinder("Ceramic coffee mug", new Vector3(-8.64f, 1.155f, 7.51f),
                new Vector3(.088f, .095f, .088f), linen);
            Cylinder("Coffee in mug", new Vector3(-8.64f, 1.202f, 7.51f),
                new Vector3(.067f, .006f, .067f), walnut);
        }

        private void RoundedCounter(string name, Vector3 center, Vector3 size, float radius, Material material)
        {
            const int segments = 6;
            const int points = 4 * (segments + 1);
            var vertices = new Vector3[4 * points + 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new List<int>(points * 24);
            for (int ring = 0; ring < 4; ring++)
            {
                float bevel = Mathf.Min(.017f, size.y * .23f);
                float inset = ring == 0 || ring == 3 ? bevel : 0f;
                float y = (ring < 2 ? -.5f : .5f) * size.y + (ring == 1 ? bevel : ring == 2 ? -bevel : 0);
                for (int corner = 0; corner < 4; corner++)
                {
                    float middle = (corner + .5f) * Mathf.PI * .5f;
                    Vector2 cornerCenter = new Vector2(Mathf.Sign(Mathf.Cos(middle)) * (size.x * .5f - radius),
                        Mathf.Sign(Mathf.Sin(middle)) * (size.z * .5f - radius));
                    for (int segment = 0; segment <= segments; segment++)
                    {
                        float angle = (corner + segment / (float)segments) * Mathf.PI * .5f;
                        Vector2 point = cornerCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius - inset);
                        int index = ring * points + corner * (segments + 1) + segment;
                        vertices[index] = new Vector3(point.x, y, point.y);
                        uv[index] = point;
                    }
                }
            }
            vertices[4 * points] = Vector3.down * (size.y * .5f);
            vertices[4 * points + 1] = Vector3.up * (size.y * .5f);
            for (int i = 0; i < points; i++)
            {
                int next = (i + 1) % points;
                triangles.AddRange(new[] { 4 * points, i, next, 4 * points + 1, 3 * points + next, 3 * points + i });
                for (int ring = 0; ring < 3; ring++)
                {
                    int a = ring * points + i;
                    int b = ring * points + next;
                    triangles.AddRange(new[] { a, a + points, b + points, a, b + points, b });
                }
            }

            var mesh = new Mesh { name = name, vertices = vertices, uv = uv };
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            meshes.Add(mesh);
            Transform part = Node(name, center);
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
