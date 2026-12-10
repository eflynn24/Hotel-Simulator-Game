using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private readonly Dictionary<string, Material> reconstructionFinishes = new();
        private Material gravel, benchmarkClay, contactShadow, asphaltSeams;
        private ReflectionProbe guestRoomProbe;

        private readonly Renderer[][] roomInteriorRenderers = new Renderer[MotelService.RoomCount][];
        private readonly bool[] roomInteriorVisible = new bool[MotelService.RoomCount];

        private void CacheRoomPresentation(int room, int firstObject)
        {
            var renderers = new List<Renderer>();
            for (int index = firstObject; index < root.childCount; index++)
            {
                Transform child = root.GetChild(index);
                // Curtains and the window AC are visible from across the forecourt.
                if (child.name is "Curtains" or "Condenser")
                    continue;
                renderers.AddRange(child.GetComponentsInChildren<Renderer>(true));
            }
            roomInteriorRenderers[room] = renderers.ToArray();
            roomInteriorVisible[room] = true;
        }

        public void PresentRoomInteriors(Vector3 lens, Vector3 player)
        {
            int occupied = InteriorRoom(player);
            for (int room = 0; room < roomInteriorRenderers.Length; room++)
            {
                Renderer[] renderers = roomInteriorRenderers[room];
                if (renderers == null)
                    continue;
                float margin = roomInteriorVisible[room] ? 1f : 0f;
                float depth = lens.z - 6.43f;
                bool visible = occupied == room || depth > -8.5f - margin && depth < 7.55f &&
                    Mathf.Abs(lens.x - RoomX[room]) < 4.9f + margin &&
                    Mathf.Abs(lens.y - FloorHeight(room) - 1.5f) < 2.55f + margin * .30f;
                if (visible == roomInteriorVisible[room])
                    continue;
                roomInteriorVisible[room] = visible;
                foreach (Renderer renderer in renderers)
                    renderer.forceRenderingOff = !visible;
                roomLighting[room].gameObject.SetActive(visible);
                guestDaylight[room].gameObject.SetActive(visible);
                guestReadingLights[room].gameObject.SetActive(visible);
                guestBathLights[room].gameObject.SetActive(visible);
            }
        }

        private void PrepareReconstructionFinishes()
        {
            gravel = ExteriorFinish("Gravel", new Color(.91f, .82f, .70f), Vector2.one * .48f, .69f);
            contactShadow = new Material(Resources.Load<Shader>("Exterior/ContactShadow")) { name = "Soft contact shadows" };
            materials.Add(contactShadow);
            asphaltSeams = new Material(Resources.Load<Shader>("Exterior/CrackSeal")) { name = "Feathered tar seams" };
            asphaltSeams.SetTexture("_RoadTex", Resources.Load<Texture2D>("Exterior/Finishes/Cracked/Albedo"));
            materials.Add(asphaltSeams);
            reconstructionFinishes.Add("Stone", ledgerStone);
            reconstructionFinishes.Add("Mortar", stone);
            reconstructionFinishes.Add("Concrete", exteriorConcrete);
            reconstructionFinishes.Add("TealEnamel", railPaint);
            reconstructionFinishes.Add("Primer", Surface(new Color32(47, 49, 42, 255), .24f, 13, .30f));
            reconstructionFinishes.Add("Walnut", LobbySurface("Wood", new Color32(154, 119, 86, 255),
                new Vector2(.89f, .71f), .49f, .08f, .83f));
            reconstructionFinishes.Add("Worktop", LobbySurface("Tile", new Color32(175, 166, 139, 255),
                Vector2.one * .59f, .34f, 0f, .67f));
            reconstructionFinishes.Add("Brass", Surface(new Color32(154, 122, 69, 255), .42f, 19, .49f, .61f));
            reconstructionFinishes.Add("TruckPaint", Surface(new Color32(129, 70, 49, 255), .61f, 15, .43f, .24f));
            reconstructionFinishes.Add("TruckGlass", Surface(new Color32(53, 72, 72, 255), .11f, 9, .85f, .20f));
            reconstructionFinishes.Add("Chrome", Surface(new Color32(145, 143, 131, 255), .51f, 13, .62f, .50f));
            reconstructionFinishes.Add("Rubber", Surface(new Color32(44, 41, 37, 255), .58f, 35, .23f));
            reconstructionFinishes.Add("TruckBed", Surface(new Color32(87, 64, 48, 255), .64f, 18, .28f));
            reconstructionFinishes.Add("RedLens", Surface(new Color32(154, 51, 25, 255), .12f, 27, .48f));
            reconstructionFinishes.Add("IvoryLens", Surface(new Color32(199, 183, 151, 255), .15f, 26, .49f));
        }

        private Transform AuthoredModel(string asset, Vector3 position, Vector3 scale, float heading = 0)
        {
            Transform placement = Node(asset, position);
            placement.localRotation = Quaternion.Euler(0, heading, 0);
            placement.localScale = scale;
            var source = Resources.Load<GameObject>("Reconstruction/Models/" + asset);
            var model = Object.Instantiate(source, placement);
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                Material[] slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                    if (reconstructionFinishes.TryGetValue(slots[i].name, out Material finish))
                        slots[i] = finish;
                renderer.sharedMaterials = slots;
            }
            return placement;
        }

        private Transform ScannedProp(string asset, Vector3 at, Vector3 scale, float heading = 0, float cull = .016f) =>
            BoundModel("Reconstruction", asset, at, scale, heading, null, null, cull);

        private void BuildDesertVerge()
        {
            ScannedProp("WeatheredBoulder", new Vector3(-14.53f, .245f, -10.21f), Vector3.one * .41f, 18, .009f);
            ScannedProp("DryBrush", new Vector3(-13.01f, .245f, -9.9f), Vector3.one * .33f, 154, .012f);
            ScannedProp("DesertShrub", new Vector3(-14.39f, .245f, -9.15f), Vector3.one * .15f, 74);
            ScannedProp("DryBrush", new Vector3(-18.9f, -.025f, -11.3f), Vector3.one * .68f, 24, .010f);
            ScannedProp("WeatheredBoulder", new Vector3(-18.12f, -.025f, -12.65f), Vector3.one * .77f, -15, .009f);
            ScannedProp("DesertShrub", new Vector3(-17.42f, -.025f, -11.93f), Vector3.one * .29f, 31);
            ScannedProp("DryBrush", new Vector3(-16.5f, .002f, -6.12f), Vector3.one * .32f, 91);
            ScannedProp("DryBrush", new Vector3(-18.45f, -.025f, .68f), Vector3.one * .53f, 84);
            ScannedProp("DesertShrub", new Vector3(-18.1f, -.025f, -6.30f), Vector3.one * .35f, 32);
            ScannedProp("WeatheredBoulder", new Vector3(18.59f, .002f, -9.20f), Vector3.one * .80f, -26, .009f);
            ScannedProp("DryBrush", new Vector3(18.68f, -.025f, -7.90f), Vector3.one * .44f, -45);
            ScannedProp("DesertShrub", new Vector3(23.57f, -.025f, -12.2f), Vector3.one * .32f, 120);
            ScannedProp("DryBrush", new Vector3(30.32f, -.025f, -19.3f), Vector3.one * .46f, 171);
            ScannedProp("Broom", new Vector3(-15.06f, .043f, 3.87f), Vector3.one * .69f, -28);
            ScannedProp("Crate", new Vector3(-16.36f, .012f, 3.05f), Vector3.one * .50f, 90);
        }

        private void MarkForecourtRepairs()
        {
            ForecourtMark(new Vector3(-7.80f, .013f, -5.74f), new Vector2(.30f, 13.5f), 77, asphaltSeams);
            ForecourtMark(new Vector3(6.95f, .013f, -6.81f), new Vector2(.39f, 12.8f), 105, asphaltSeams);
            ForecourtMark(new Vector3(-6.55f, .013f, -1.20f), new Vector2(.18f, 6.4f), -13, asphaltSeams);
            ForecourtMark(new Vector3(11.65f, .013f, -8.62f), new Vector2(.33f, 7.5f), 12, asphaltSeams);
        }

        private void BuildDisplayVehicles()
        {
            Vector3 wagon = new Vector3(-2.75f, 0f, .52f);
            Vector3 covered = new Vector3(8.42f, 0f, .60f);
            var wagonSource = Resources.Load<GameObject>("Exterior/Vehicles/MotelWagon");
            Transform wagonVisual = Object.Instantiate(wagonSource, root).transform;
            wagonVisual.SetLocalPositionAndRotation(wagon + Vector3.up * .646f, Quaternion.Euler(0, -6, 0));
            wagonVisual.localScale = new Vector3(2.29f, 2.14f, 2.08f);
            ScannedProp("CoveredCar", covered, Vector3.one * .92f, 10, .010f);
            VehicleFootprint(wagon, new Vector3(1.67f, 1.28f, 3.97f), -6);
            VehicleFootprint(covered, new Vector3(1.68f, 1.34f, 4.02f), 10);
        }

        private void VehicleFootprint(Vector3 at, Vector3 size, float heading)
        {
            GameObject collision = Box("Reserved stall vehicle collision", at + Vector3.up * size.y * .5f,
                size, dark, SolidLayer);
            collision.transform.localRotation = Quaternion.Euler(0, heading, 0);
            collision.GetComponent<MeshRenderer>().enabled = false;
            ForecourtMark(at + Vector3.up * .016f, new Vector2(size.x * 1.17f, size.z * 1.13f), heading, contactShadow);
        }

        private void BuildReceptionReconstruction()
        {
            AuthoredModel("CounterFront", new Vector3(-9.37f, .007f, 6.986f), Vector3.one);
            ScannedProp("RegistrationBook", new Vector3(-8.60f, 1.081f, 7.27f), Vector3.one * .80f, -13);
        }

        private void PrepareReconstructionRoom()
        {
            benchmarkClay = GuestFinish("Clay", new Color32(218, 186, 154, 255), .82f, .64f);
            benchmarkClay.SetVector("_ContactBounds", new Vector4(-6.41f, 6.6f, -1.59f, 13.19f));
            benchmarkClay.SetFloat("_Contact", .92f);
            Material benchmarkVinyl = GuestFinish("Vinyl", new Color32(108, 138, 112, 255), 2.2f, .64f);
            benchmarkVinyl.SetFloat("_Contact", 0f);
            reconstructionFinishes.Add("Vinyl", benchmarkVinyl);
        }

        private void BuildReconstructedGuestRoom(float x)
        {
            AuthoredModel("GuestHeadwall", new Vector3(x - 2.295f, .012f, 9.14f), Vector3.one, -90);
            ScannedProp("ClockRadio", new Vector3(x - 1.97f, .626f, 8.89f), Vector3.one * .94f, 73);
            // This chair is tucked against the desk, away from the housekeeping aisle.
            ScannedProp("WritingChair", new Vector3(x + 1.63f, .011f, 7.82f), Vector3.one * .66f, -90);
            GuestCollision("Writing chair footprint", new Vector3(x + 1.61f, .16f, 7.82f), new Vector3(.38f, .31f, .39f));
            Box("Guest writing table wall protector", new Vector3(x + 2.336f, 1.023f, 7.70f),
                new Vector3(.041f, .18f, 1.02f), reconstructionFinishes["Walnut"]);
            guestRoomProbe = Node("Room 101 reflection probe", new Vector3(x, 1.49f, 9.57f)).gameObject.AddComponent<ReflectionProbe>();
            guestRoomProbe.mode = ReflectionProbeMode.Custom;
            guestRoomProbe.size = new Vector3(4.77f, 2.86f, 6.73f);
            guestRoomProbe.blendDistance = .58f;
            guestRoomProbe.boxProjection = true;
            guestRoomProbe.customBakedTexture = lobbyDayReflection;
            guestRoomProbe.intensity = .57f;
        }
    }
}
