using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Material exteriorConcrete, chippedPaint, oilResidue, potholePatch, neonHalo;
        private Mesh exteriorQuad;
        private readonly Dictionary<Material, List<CombineInstance>> forecourtMarkings = new();
        private Light roadsideGlow;
        private TextMeshPro neonLetters, roadsideOpen, roadsideFull;
        private readonly List<TextMeshPro> exteriorRoomNumbers = new();
        private bool signShowsVacancy;

        private void PrepareExteriorFinishes()
        {
            exteriorConcrete = ExteriorFinish("Concrete", new Color(.90f, .87f, .81f), Vector2.one * .66f, .53f);
            if (nativeEnvironment == null)
            {
                asphalt.SetFloat("_Asphalt", 1);
                asphalt.SetTexture("_DamageTex", Resources.Load<Texture2D>("Exterior/Finishes/Cracked/Albedo"));
            }
            chippedPaint = new Material(Resources.Load<Shader>("Exterior/ForecourtMark"));
            chippedPaint.SetColor("_Tint", new Color32(211, 189, 136, 205));
            chippedPaint.SetTexture("_WearTex", Resources.Load<Texture2D>("Exterior/Finishes/Asphalt/Albedo"));
            chippedPaint.name = "Faded parking striping";
            oilResidue = new Material(chippedPaint) { name = "Oil and tire residue" };
            oilResidue.SetColor("_Tint", new Color32(58, 51, 44, 70));
            oilResidue.SetFloat("_Stain", 1);
            potholePatch = new Material(chippedPaint) { name = "Repaired asphalt" };
            potholePatch.SetColor("_Tint", new Color(.77f, .75f, .71f, .68f));
            potholePatch.SetTexture("_DamageTex", Resources.Load<Texture2D>("Exterior/Finishes/Cracked/Albedo"));
            potholePatch.SetFloat("_Stain", 2);
            materials.Add(chippedPaint);
            materials.Add(oilResidue);
            materials.Add(potholePatch);

            exteriorQuad = new Mesh
            {
                name = "Shared forecourt decal",
                vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f),
                    new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) },
                uv = new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right },
                triangles = new[] { 0, 1, 2, 0, 2, 3 }
            };
            exteriorQuad.RecalculateBounds();
            meshes.Add(exteriorQuad);
        }

        private void ForecourtMark(Vector3 position, Vector2 size, float heading, Material material)
        {
            if (!forecourtMarkings.TryGetValue(material, out var marks))
            {
                marks = new List<CombineInstance>();
                forecourtMarkings.Add(material, marks);
            }
            marks.Add(new CombineInstance
            {
                mesh = exteriorQuad,
                transform = Matrix4x4.TRS(position, Quaternion.Euler(0, heading, 0), new Vector3(size.x, 1, size.y))
            });
        }

        private void FlushForecourtMarkings()
        {
            foreach (var entry in forecourtMarkings)
            {
                var mesh = new Mesh { name = "Batched " + entry.Key.name };
                mesh.CombineMeshes(entry.Value.ToArray());
                meshes.Add(mesh);
                Transform batch = Node(mesh.name, Vector3.zero);
                batch.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = batch.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = entry.Key;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            forecourtMarkings.Clear();
        }

        private void BuildExteriorForecourt()
        {
            var random = new System.Random(2139);
            for (int stall = 0; stall < 8; stall++)
            {
                float x = -6.55f + stall * 2.48f;
                ForecourtMark(new Vector3(x, .010f, .48f), new Vector2(.085f, 3.85f), 0, chippedPaint);
                ForecourtMark(new Vector3(x + 1.10f, .011f, .16f),
                    new Vector2(.45f + .5f * (float)random.NextDouble(), 2.3f), random.Next(-22, 22), oilResidue);
                ExteriorModel("Curb", new Vector3(x + 1.17f, .01f, 2.48f), new Vector3(1.46f, .66f, 1.26f));
            }
            for (int index = 0; index < 10; index++)
            {
                float x = -6.20f + index * 2.02f;
                ExteriorModel("Curb", new Vector3(x, -.015f, 4.43f), new Vector3(2.025f, .51f, 1.12f));
            }

            // Keep the arrival lane open and define the path from parking to the office.
            for (int stripe = 0; stripe < 5; stripe++)
                ForecourtMark(new Vector3(-10.63f + stripe * .39f, .012f, 1.69f), new Vector2(.20f, 1.65f), 0, chippedPaint);
            MarkForecourtRepairs();
            for (int patch = 0; patch < 8; patch++)
            {
                var damage = new Vector3(-14.2f + patch * 3.8f, .012f, -1.9f - 1.6f * (float)random.NextDouble());
                ForecourtMark(damage, new Vector2(1.2f + .9f * (float)random.NextDouble(), .44f + .8f * (float)random.NextDouble()),
                    random.Next(0, 180), potholePatch);
            }

            ExteriorModel("StormDrain", new Vector3(12.3f, -.060f, 3.97f), new Vector3(.62f, .38f, .59f));
            ScannedProp("PorchBench", new Vector3(-11.12f, .015f, 3.57f), new Vector3(.88f, .90f, .89f), 180);
            ExteriorModel("TrashCans", new Vector3(-15.45f, .005f, 3.98f), Vector3.one * .65f, 180);
            ExteriorModel("Meter", new Vector3(-16.1f, 1.11f, 4.0f), Vector3.one * .83f, 180);
            ExteriorModel("Disconnect", new Vector3(-15.65f, .98f, 4.012f), Vector3.one * .67f, 180);
            Tube("Galvanized conduit", new[] { new Vector3(-16.1f, 1.71f, 3.96f), new Vector3(-16.1f, 2.28f, 3.96f),
                new Vector3(-16.06f, 2.32f, 3.96f), new Vector3(-15.67f, 2.32f, 3.96f),
                new Vector3(-15.64f, 2.27f, 3.96f), new Vector3(-15.64f, 1.38f, 3.96f) }, .032f, iron);

            BuildDisplayVehicles();
        }

        private void BuildDesertProps(bool overview)
        {
            ExteriorModel("Saguaro", new Vector3(-14.82f, .242f, -10.71f), new Vector3(.59f, .71f, .59f), 40,
                new Color32(156, 154, 120, 255), "Cactus");
            ExteriorModel("Saguaro", new Vector3(-12.51f, .239f, -9.24f), Vector3.one * .49f, 164, new Color32(156, 154, 120, 255), "Cactus");
            ExteriorModel("Rocks", new Vector3(-12.17f, .25f, -10.25f), Vector3.one * .88f, 72);
            ExteriorModel("Shrub", new Vector3(-12.32f, .25f, -10.56f), Vector3.one * .36f, 15, cull: .024f);
            ExteriorModel("Saguaro", new Vector3(17.7f, 0, -9.0f), Vector3.one * .82f, 28, new Color32(156, 154, 120, 255), "Cactus");
            ExteriorModel("Rocks", new Vector3(19.25f, 0, -9.7f), Vector3.one * 1.3f, 36);
            ExteriorModel("Shrub", new Vector3(18f, 0, -10.1f), Vector3.one * .53f, 91, cull: .024f);
            if (!overview)
            {
                Vector2[] verge =
                {
                    new(-19.2f, -13.4f), new(-22.5f, -10.5f), new(-18.2f, -5.0f), new(-19.7f, 1.5f),
                    new(-21.8f, 8.2f), new(-18.7f, 13.6f), new(-12.9f, 15.0f), new(-5.3f, 15.9f),
                    new(1.6f, 18.1f), new(8.1f, 15.7f), new(16.1f, 13.7f), new(18.7f, -11.8f),
                    new(21.9f, -13.3f), new(23.4f, -3.9f), new(27.5f, -18.7f)
                };
                for (int i = 0; i < verge.Length; i++)
                {
                    Vector2 point = verge[i];
                    Vector3 position = new Vector3(point.x, -.02f, point.y);
                    ExteriorModel("Shrub", position, Vector3.one * (.31f + i % 4 * .13f), i * 37, cull: .018f);
                    if (i % 2 == 0)
                        ExteriorModel("Rocks", position + new Vector3(.54f, 0f, .38f),
                            Vector3.one * (.42f + i % 3 * .22f), i * 51);
                }
            }
            for (int i = 0; i < 4; i++)
            {
                float x = -31f + i * 27f;
                ExteriorModel("PowerPole", new Vector3(x, -.02f, 17.65f), Vector3.one * .83f);
                if (i == 3)
                    continue;
                for (int wire = -1; wire <= 1; wire++)
                {
                    Vector3 start = new Vector3(x + wire * 1.05f, 11.47f, 17.67f);
                    var span = new Vector3[10];
                    for (int step = 0; step < span.Length; step++)
                    {
                        float t = step / (float)(span.Length - 1);
                        span[step] = start + new Vector3(t * 27f, -5.8f * t * (1 - t), 0);
                    }
                    Tube("Sagging utility conductor", span, .055f, dark);
                }
            }
        }

        private LineRenderer Tube(string name, Vector3[] path, float diameter, Material material)
        {
            var line = Node(name, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.positionCount = path.Length;
            line.SetPositions(path);
            line.startWidth = line.endWidth = diameter;
            line.numCapVertices = 3;
            line.numCornerVertices = 3;
            line.sharedMaterial = material;
            line.shadowCastingMode = ShadowCastingMode.Off;
            return line;
        }

        private void BuildRoadsideNeon()
        {
            const float signX = -14.0f, signZ = -2.25f;
            var back = Surface(new Color32(51, 85, 81, 255), .27f, 15f, .36f);
            var edge = Surface(new Color32(195, 153, 103, 255), .39f, 11, .35f, .18f);
            for (int post = -1; post <= 1; post += 2)
            {
                float x = signX + post * .58f;
                Box("Porcelain sign steel standard", new Vector3(x, 2.20f, signZ),
                    new Vector3(.135f, 4.4f, .14f), iron, SolidLayer);
                Box("Neon sign concrete plinth", new Vector3(x, .13f, signZ), new Vector3(.42f, .26f, .42f), exteriorConcrete, SolidLayer);
            }

            Vector2[] shape = { new(-2.11f, -.32f), new(-1.84f, -.74f), new(1.50f, -.74f),
                new(2.07f, -.28f), new(1.73f, .57f), new(.90f, .84f), new(-1.72f, .70f) };
            Vector3 center = new Vector3(signX, 4.75f, signZ);
            BuildSignCabinet(center, shape, back, edge);
            var neonTube = new Material(Resources.Load<Shader>("Exterior/Neon"));
            neonTube.SetColor("_Tint", new Color(1f, .51f, .23f, .98f));
            materials.Add(neonTube);
            neonHalo = new Material(neonTube);
            neonHalo.SetColor("_Tint", new Color(1f, .22f, .09f, .32f));
            materials.Add(neonHalo);
            var loop = new Vector3[shape.Length + 1];
            for (int i = 0; i < loop.Length; i++)
                loop[i] = center + new Vector3(shape[i % shape.Length].x * .93f, shape[i % shape.Length].y * .88f, -.185f);
            Tube("Soft neon glow", loop, .23f, neonHalo);
            Tube("Glass neon outline", loop, .042f, neonTube);
            Vector3 arrow = center + new Vector3(1.14f, -.98f, -.205f);
            Vector3[] arrowStroke = { arrow, arrow + new Vector3(1.20f, 0f, 0f),
                arrow + new Vector3(.91f, .20f, 0f), arrow + new Vector3(1.20f, 0f, 0f),
                arrow + new Vector3(.91f, -.20f, 0f) };
            Tube("Reception arrow neon halo", arrowStroke, .134f, neonHalo);
            Tube("Reception arrow glass", arrowStroke, .04f, neonTube);
            Vector3 star = center + new Vector3(1.78f, .72f, -.188f);
            Tube("Lantern star vertical glass", new[] { star + Vector3.down * .33f, star + Vector3.up * .37f }, .044f, neonTube);
            Tube("Lantern star horizontal glass", new[] { star + Vector3.left * .32f, star + Vector3.right * .32f }, .044f, neonTube);
            LobbyLettering("D E S E R T   L A N T E R N", center + new Vector3(-.15f, .39f, -.20f), .20f,
                new Color32(246, 215, 157, 255)).fontStyle = FontStyles.Bold;
            neonLetters = LobbyLettering("M O T E L", center + new Vector3(-.10f, -.13f, -.21f),
                .52f, new Color32(255, 219, 159, 255));
            neonLetters.fontStyle = FontStyles.Bold;
            Box("Vacancy cabinet", center + new Vector3(0, -1.03f, -.047f), new Vector3(2.01f, .41f, .23f), dark);
            roadsideOpen = LobbyLettering("VACANCY", center + new Vector3(0, -1.02f, -.178f), .23f,
                new Color32(165, 255, 178, 255));
            roadsideFull = LobbyLettering("NO VACANCY", center + new Vector3(0, -1.02f, -.181f), .23f,
                new Color32(255, 108, 76, 255));
            roadsideOpen.gameObject.SetActive(false);
            roadsideGlow = WarmLight(center + new Vector3(0, -.10f, -.60f), 6.0f, .12f);
            roadsideGlow.color = new Color(1f, .46f, .22f);
        }

        private void BuildSignCabinet(Vector3 center, Vector2[] outline, Material face, Material edge)
        {
            var front = new Vector3[outline.Length];
            for (int index = 0; index < outline.Length; index++)
            {
                front[index] = center + new Vector3(outline[index].x, outline[index].y, -.15f);
                Vector2 next = outline[(index + 1) % outline.Length];
                Vector3 a = center + new Vector3(outline[index].x, outline[index].y, 0);
                Vector3 b = center + new Vector3(next.x, next.y, 0);
                GameObject trimPiece = Box("Rolled metal sign edge", (a + b) / 2, new Vector3(Vector3.Distance(a, b), .058f, .30f), edge);
                trimPiece.transform.localRotation = Quaternion.Euler(0, 0,
                    Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }

            int[] triangles = new int[(outline.Length - 2) * 3];
            for (int corner = 1; corner < outline.Length - 1; corner++)
            {
                int start = (corner - 1) * 3;
                triangles[start] = 0;
                triangles[start + 1] = corner + 1;
                triangles[start + 2] = corner;
            }
            ShapeTwoSided("Porcelain motel sign face", front, triangles, face);
            for (int i = 0; i < front.Length; i++)
                front[i].z += .30f;
            ShapeTwoSided("Rear sign face", front, triangles, face);
        }

        private void ShowRoadsideVacancy(MotelService service)
        {
            if (roadsideOpen == null)
                return;
            bool canSell = false;
            if (service.OpenForBusiness)
                for (int room = 0; room < RoomX.Length && !canSell; room++)
                    canSell = service.RoomReadyForGuest(room) && service.RoomAvailable(room, service.ClockMinute, service.ClockMinute + 60);
            if (signShowsVacancy == canSell)
                return;
            signShowsVacancy = canSell;
            roadsideOpen.gameObject.SetActive(canSell);
            roadsideFull.gameObject.SetActive(!canSell);
        }
    }
}
