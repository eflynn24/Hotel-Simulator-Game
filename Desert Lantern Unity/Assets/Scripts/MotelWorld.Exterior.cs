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
        private Light roadsideGlow;
        private TextMeshPro neonLetters, roadsideOpen, roadsideFull;
        private readonly List<TextMeshPro> exteriorRoomNumbers = new();
        private bool signShowsVacancy;

        private void PrepareExteriorFinishes()
        {
            exteriorConcrete = ExteriorFinish("Concrete", new Color(.90f, .87f, .81f), Vector2.one * .66f, .53f);
            chippedPaint = new Material(Resources.Load<Shader>("Exterior/ForecourtMark"));
            chippedPaint.SetColor("_Tint", new Color32(211, 189, 136, 205));
            chippedPaint.SetTexture("_WearTex", Resources.Load<Texture2D>("Exterior/Finishes/Asphalt/Albedo"));
            oilResidue = new Material(chippedPaint);
            oilResidue.SetColor("_Tint", new Color32(26, 22, 20, 145));
            oilResidue.SetFloat("_Stain", 1);
            potholePatch = new Material(chippedPaint);
            potholePatch.SetColor("_Tint", new Color(.45f, .40f, .34f, .93f));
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

        private void ForecourtMark(string name, Vector3 position, Vector2 size, float rotation, Material material)
        {
            Transform mark = Node(name, position);
            mark.localScale = new Vector3(size.x, 1f, size.y);
            mark.localRotation = Quaternion.Euler(0, rotation, 0);
            mark.gameObject.AddComponent<MeshFilter>().sharedMesh = exteriorQuad;
            var renderer = mark.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = true;
        }

        private void BuildExteriorForecourt()
        {
            var random = new System.Random(2139);
            for (int stall = 0; stall < 8; stall++)
            {
                float x = -6.55f + stall * 2.48f;
                ForecourtMark("Faded parking divider", new Vector3(x, .010f, .48f), new Vector2(.085f, 3.85f), 0, chippedPaint);
                ForecourtMark("Oil and tire residue", new Vector3(x + 1.10f, .011f, .16f),
                    new Vector2(.55f + .6f * (float)random.NextDouble(), 1.7f), random.Next(-22, 22), oilResidue);
                ExteriorModel("Curb", new Vector3(x + 1.17f, .01f, 2.48f), new Vector3(1.46f, .66f, 1.26f));
            }
            for (int index = 0; index < 10; index++)
            {
                float x = -6.20f + index * 2.02f;
                ExteriorModel("Curb", new Vector3(x, -.015f, 4.43f), new Vector3(2.025f, .51f, 1.12f));
            }

            for (int patch = 0; patch < 5; patch++)
            {
                var damage = new Vector3(-9.3f + patch * 4.5f, .012f, -1.9f - 1.6f * (float)random.NextDouble());
                ForecourtMark("Feathered pothole wear patch", damage, new Vector2(1.46f, .86f),
                    random.Next(0, 180), potholePatch);
            }

            ExteriorModel("StormDrain", new Vector3(12.3f, -.060f, 3.97f), new Vector3(.62f, .38f, .59f));
            ExteriorModel("Bench", new Vector3(-11.04f, .015f, 3.51f), new Vector3(.64f, 1f, .91f), 180);
            ExteriorModel("TrashCans", new Vector3(-15.45f, .005f, 3.98f), Vector3.one * .65f, 180);
            ExteriorModel("Meter", new Vector3(-16.1f, 1.11f, 4.0f), Vector3.one * .83f, 180);
            ExteriorModel("Disconnect", new Vector3(-15.65f, .98f, 4.012f), Vector3.one * .67f, 180);
            Tube("Galvanized conduit", new[] { new Vector3(-16.1f, 1.71f, 3.96f), new Vector3(-16.1f, 2.28f, 3.96f),
                new Vector3(-16.06f, 2.32f, 3.96f), new Vector3(-15.67f, 2.32f, 3.96f),
                new Vector3(-15.64f, 2.27f, 3.96f), new Vector3(-15.64f, 1.38f, 3.96f) }, .032f, iron);

            // The display vehicles occupy reserved stalls. Keep active guest parking and approach lanes clear.
            PlaceDisplayVehicle("Pickup", new Vector3(-2.75f, 0, .52f), new Color32(151, 73, 53, 255), .80f);
            PlaceDisplayVehicle("Suv", new Vector3(3.30f, 0, .60f), new Color32(62, 97, 93, 255), .83f);
            PlaceDisplayVehicle("Van", new Vector3(-16.10f, 0, -3.2f), new Color32(207, 188, 151, 255), .76f);
            PlaceDisplayVehicle("Sedan", new Vector3(10.55f, 0, .56f), new Color32(108, 126, 154, 255), .85f);
        }

        private void PlaceDisplayVehicle(string model, Vector3 position, Color32 color, float scale)
        {
            ExteriorModel(model, position, Vector3.one * scale, 0f, color);
            Box("Reserved stall vehicle collision", position + Vector3.up * .50f,
                new Vector3(1.64f, 1f, model is "Van" or "Pickup" ? 4.25f : 3.94f), dark, SolidLayer)
                .GetComponent<MeshRenderer>().enabled = false;
        }

        private void BuildDesertProps()
        {
            ExteriorModel("Saguaro", new Vector3(-14.45f, .25f, -10.18f), new Vector3(.70f, .88f, .70f), 40);
            ExteriorModel("Saguaro", new Vector3(-13.09f, .25f, -9.46f), Vector3.one * .49f, 164);
            ExteriorModel("Rocks", new Vector3(-12.17f, .25f, -10.25f), Vector3.one * .88f, 72);
            ExteriorModel("Shrub", new Vector3(-12.32f, .25f, -10.56f), Vector3.one * .36f, 15, cull: .024f);
            ExteriorModel("Saguaro", new Vector3(17.7f, 0, -9.0f), Vector3.one * .82f, 28);
            ExteriorModel("Rocks", new Vector3(19.25f, 0, -9.7f), Vector3.one * 1.3f, 36);
            ExteriorModel("Shrub", new Vector3(18f, 0, -10.1f), Vector3.one * .53f, 91, cull: .024f);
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
