using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private const int BenchmarkRoom = 0; // 101, nearest reception.
        private Material ledgerStone, galvanized, fasciaPaint, roofSoffit, roomNumberInsert;
        private Material benchmarkBathTile, benchmarkBedspread;
        private Light entranceWash;

        private void PrepareBenchmarkFinishes()
        {
            ledgerStone = ExteriorFinish("LedgerStone", new Color(.83f, .76f, .64f), Vector2.one * .59f, .72f);
            galvanized = ExteriorFinish("Galvanized", new Color(.67f, .66f, .60f), Vector2.one * .42f, .43f);
            galvanized.SetFloat("_MetalResponse", .65f);
            fasciaPaint = Surface(new Color32(44, 66, 61, 255), .46f, 19, .30f, .16f);
            roofSoffit = LobbySurface("Wood", new Color32(159, 117, 77, 255), new Vector2(.7f, 1.14f), .28f, .38f);
            roofSoffit.SetFloat("_Contact", 0);
            roomNumberInsert = Surface(new Color32(217, 173, 113, 255), .16f, 20, .36f);
        }

        // One sheet per slope, with integral raised lock seams and folded edges.
        private void StandingSeamRoof(string name, Vector3 center, float span, float slopeLength, Quaternion rotation)
        {
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>();
            float left = -span * .5f, right = span * .5f;
            float eave = -slopeLength * .5f, ridge = slopeLength * .5f;
            float previous = left;
            int panels = Mathf.CeilToInt(span / .46f);
            for (int panel = 1; panel < panels; panel++)
            {
                float seam = left + panel * span / panels;
                RoofStrip(previous, .018f, seam - .028f, .018f);
                RoofStrip(seam - .028f, .018f, seam - .013f, .055f);
                RoofStrip(seam - .013f, .055f, seam + .009f, .055f);
                RoofStrip(seam + .009f, .055f, seam + .028f, .018f);
                previous = seam + .028f;
            }
            RoofStrip(previous, .018f, right, .018f);
            RoofStrip(left, -.032f, left, .018f);
            RoofStrip(right, .018f, right, -.032f);

            var mesh = new Mesh { name = name + " folded standing seam sheet" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            meshes.Add(mesh);
            Transform assembly = Node(mesh.name, center);
            assembly.localRotation = rotation;
            assembly.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            assembly.gameObject.AddComponent<MeshRenderer>().sharedMaterial = galvanized;
            Piece(assembly, "Tongue-and-groove roof deck", new Vector3(0, -.066f, 0),
                new Vector3(span, .082f, slopeLength), roofSoffit);
            Piece(assembly, "Folded drip flashing", new Vector3(0, -.002f, eave),
                new Vector3(span + .035f, .092f, .044f), fasciaPaint);

            void RoofStrip(float x0, float y0, float x1, float y1)
            {
                int start = vertices.Count;
                vertices.Add(new Vector3(x0, y0, eave));
                vertices.Add(new Vector3(x0, y0, ridge));
                vertices.Add(new Vector3(x1, y1, ridge));
                vertices.Add(new Vector3(x1, y1, eave));
                uv.Add(new Vector2(x0, eave));
                uv.Add(new Vector2(x0, ridge));
                uv.Add(new Vector2(x1, ridge));
                uv.Add(new Vector2(x1, eave));
                triangles.Add(start);
                triangles.Add(start + 1);
                triangles.Add(start + 2);
                triangles.Add(start);
                triangles.Add(start + 2);
                triangles.Add(start + 3);
            }
        }

        private void BuildReceptionPorchFinish(float x)
        {
            // Original porch supports own collision. This assembly sits inside their footprint.
            for (int side = -1; side <= 1; side += 2)
            {
                float post = x + side * 2.30f;
                Box("Split-face stone porch pier", new Vector3(post, .394f, 2.75f),
                    new Vector3(.423f, .78f, .423f), ledgerStone);
                Box("Precast pier coping", new Vector3(post, .797f, 2.75f),
                    new Vector3(.48f, .064f, .48f), exteriorConcrete);
                Box("Painted post shoe", new Vector3(post, .851f, 2.75f),
                    new Vector3(.24f, .115f, .24f), fasciaPaint);
                for (int braceSide = -1; braceSide <= 1; braceSide += 2)
                {
                    var brace = Box("Porch knee brace", new Vector3(post, 2.40f, 2.75f + braceSide * .19f),
                        new Vector3(.087f, .49f, .095f), roofSoffit);
                    brace.transform.localRotation = Quaternion.Euler(braceSide * 50f, 0f, 0f);
                }
            }
            Box("Reception stone skirt", new Vector3(-11.27f, .246f, 3.993f),
                new Vector3(1.64f, .49f, .045f), ledgerStone);
            Box("Reception stone skirt", new Vector3(-8.14f, .246f, 3.993f),
                new Vector3(1.85f, .49f, .045f), ledgerStone);
            Box("Reception skirt coping", new Vector3(-11.27f, .497f, 3.977f),
                new Vector3(1.65f, .047f, .076f), exteriorConcrete);
            Box("Reception skirt coping", new Vector3(-8.14f, .497f, 3.977f),
                new Vector3(1.86f, .047f, .076f), exteriorConcrete);
            Box("Entrance downlight reflector", new Vector3(x, 2.60f, 3.18f),
                new Vector3(.24f, .06f, .17f), fasciaPaint);
            Box("Entrance downlight diffuser", new Vector3(x, 2.563f, 3.18f),
                new Vector3(.182f, .017f, .129f), lamp);
            entranceWash = WarmLight(new Vector3(x, 2.53f, 3.18f), 4.1f, .48f);
            entranceWash.type = LightType.Spot;
            entranceWash.transform.localRotation = Quaternion.Euler(87f, 0, 0);
            entranceWash.spotAngle = 96f;
            entranceWash.color = new Color(1f, .76f, .49f);
        }

        private void BuildRoomNumberHousing(float x)
        {
            Box("Room 101 cast number housing", new Vector3(x, 2.34f, 6.346f),
                new Vector3(.515f, .277f, .080f), fasciaPaint);
            Box("Room 101 backlit number panel", new Vector3(x, 2.34f, 6.301f),
                new Vector3(.455f, .213f, .033f), roomNumberInsert);
            Box("Room 101 precast window sill", new Vector3(x + 1.54f, 1.057f, 6.411f),
                new Vector3(1.53f, .093f, .177f), exteriorConcrete);
            Box("Room 101 window drip groove", new Vector3(x + 1.54f, 1.008f, 6.361f),
                new Vector3(1.48f, .014f, .018f), fasciaPaint);
        }

        private void PrepareBenchmarkRoomFinishes()
        {
            benchmarkBathTile = GuestFinish("Porcelain", new Color32(220, 228, 216, 255), .73f, .48f);
            benchmarkBathTile.SetFloat("_Variation", .68f);
            benchmarkBathTile.SetFloat("_Contact", 0);
            benchmarkBedspread = GuestFinish("Linen", new Color32(122, 151, 126, 255), 2.7f, .62f);
            benchmarkBedspread.SetFloat("_Textile", 1);
            PrepareReconstructionRoom();
        }

        private void BuildBenchmarkRoomDetails(float x)
        {
            // These props sit on existing surfaces or remain on the wall beside the circulation path.
            BuildReconstructedGuestRoom(x);
            LobbyAsset("potted_plant_04", "Nightstand succulent", new Vector3(x - 2.02f, .633f, 9.22f), Vector3.one * .43f);
            LobbyAsset("vintage_telephone_wall_clock", "Guest telephone at writing desk",
                new Vector3(x + 2.29f, 1.11f, 7.43f), Vector3.one * .47f, -90);
            Box("Glazed tile cap behind vanity", new Vector3(x + .95f, 1.98f, 13.157f),
                new Vector3(2.81f, .047f, .043f), railPaint);
            Box("Door-side guest information frame", new Vector3(x - .92f, 1.67f, 6.648f),
                new Vector3(.31f, .38f, .04f), guestWood);
            Box("Room evacuation plan", new Vector3(x - .92f, 1.67f, 6.677f),
                new Vector3(.263f, .33f, .02f), trim);
            var info = LobbyLettering("ROOM 101\n\nEXIT TO WALKWAY", new Vector3(x - .92f, 1.68f, 6.692f),
                .033f, new Color32(53, 72, 61, 255));
            info.transform.localRotation = Quaternion.Euler(0, 180, 0);
        }

        private void BuildSurveyTerrain()
        {
            var source = Resources.Load<GameObject>("Exterior/Models/DesertBasin");
            var terrain = Object.Instantiate(source, root);
            terrain.name = "Monument Valley sandstone basin";
            var material = new Material(Resources.Load<Shader>("Exterior/DesertTerrain")) { name = "Sandstone basin" };
            material.SetTexture("_Ground", Resources.Load<Texture2D>("Exterior/Finishes/Ground/Albedo"));
            material.SetTexture("_Rock", Resources.Load<Texture2D>("Exterior/Finishes/ErodedRock/Albedo"));
            material.SetTexture("_Gravel", Resources.Load<Texture2D>("Exterior/Finishes/Gravel/Albedo"));
            materials.Add(material);
            foreach (var renderer in terrain.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private void UpdateBenchmarkLights(float daylight)
        {
            Color panelEmission = new Color(.34f, .18f, .065f) * (1f - daylight);
            roomNumberInsert.SetColor("_EmissionColor", panelEmission);
            if (entranceWash != null)
                entranceWash.intensity = Mathf.Lerp(2.3f, .40f, daylight);
        }
    }
}
