using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private static readonly float[] ParkingX = { -9.20f, -4.60f, 4.40f, 10.50f, -9.20f, -4.60f, 4.40f, 10.50f, 19.5f, 24.5f, 19.5f, 24.5f };
        private static readonly float[] ParkingLanes = { -11.4f, -6.9f, 0, 7.35f, 12.5f, 17f, 22f, 27f };
        private static float ParkingRow(int room) => FloorHeight(room) > 0 ? -5.60f : 0f;
        public static Vector3 CarApproach(int room) => new Vector3(ParkingX[room], 0, -7.25f + ParkingRow(room));
        public static Vector3 TrunkBagPosition(int room) => new Vector3(ParkingX[room], .76f, -6.45f + ParkingRow(room));
        private readonly Rigidbody[] bags = new Rigidbody[MotelService.RoomCount];
        private readonly bool[] bagDropped = new bool[MotelService.RoomCount];
        private readonly BoxCollider[] carColliders = new BoxCollider[MotelService.RoomCount];
        private readonly Transform[] guestCars = new Transform[MotelService.RoomCount];
        private readonly float[] doorHingeSpeed = new float[MotelService.RoomCount];
        public static readonly Vector3 DeliveryBay = new Vector3(-13.80f, 0, 1.20f);
        public static readonly Vector3 SupplyStorage = new Vector3(-14.32f, 0, 7.22f);
        private static readonly Vector3 CrateAtBay = new Vector3(-13.80f, .55f, 2.03f);
        private Transform supplyCrate;
        private readonly GameObject[] waitingParcels = new GameObject[8];
        private BoxCollider supplyCollider;
        private readonly Transform[] carriedCrates = new Transform[LanSession.Capacity];

        private readonly List<Light> outdoorLights = new List<Light>();
        private readonly GameObject[,] stockProps = new GameObject[3, 4];

        private readonly GameObject[] tvIndicator = new GameObject[MotelService.RoomCount];
        private readonly GameObject[] roomServiceTray = new GameObject[MotelService.RoomCount];

        public void ShowPurchasedServices(MotelService service)
        {
            string sign = service.OpenForBusiness ? "VACANCY" : "CLOSED";
            if (receptionVacancy.text != sign)
                receptionVacancy.text = sign;
            for (int room = 0; room < tvIndicator.Length; room++)
            {
                int bit = 1 << room;
                tvIndicator[room].SetActive((service.ActiveRooms & service.TvPackages & bit) != 0 &&
                    !service.IsBroken(room, Fixture.Television));
                bool lightsWorking = !service.IsBroken(room, Fixture.Lights);
                roomLighting[room].enabled = lightsWorking;
                guestBathLights[room].enabled = lightsWorking;
                guestReadingLights[room].enabled = lightsWorking;
                roomServiceTray[room].SetActive((service.ActiveRooms & service.MealOrders & bit) != 0);
            }
        }

        private void BuildOutdoorLights()
        {
            OutdoorLantern(new Vector3(-10.36f, 1.89f, 3.99f), 6.1f);
            OutdoorLantern(new Vector3(-15.33f, 1.88f, 3.99f), 4.1f);
            foreach (float x in new[] { -12.15f, 13.10f })
            {
                var foot = new Vector3(x, 0f, -.85f);
                ExteriorModel("ParkingLight", foot, new Vector3(.67f, .60f, .66f), 180);
                Box("Parking pole foot collision", foot + Vector3.up * 2.18f,
                    new Vector3(.19f, 4.36f, .19f), iron, SolidLayer).GetComponent<MeshRenderer>().enabled = false;
                OutdoorLamp(foot + new Vector3(0, 5.20f, -1.62f), 11f);
            }
        }

        private void OutdoorLantern(Vector3 basePosition, float range)
        {
            ExteriorModel("Lantern", basePosition, Vector3.one * .72f, 180);
            OutdoorLamp(basePosition + new Vector3(0, .37f, -.42f), range);
        }

        private void OutdoorLamp(Vector3 position, float range)
        {
            Light light = Node("Outdoor light", position).gameObject.AddComponent<Light>();
            light.type = range >= 8f ? LightType.Spot : LightType.Point;
            if (light.type == LightType.Spot)
            {
                light.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                light.spotAngle = 115f;
                light.renderMode = LightRenderMode.ForcePixel;
            }
            light.color = new Color(1f, .78f, .50f);
            light.range = range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            outdoorLights.Add(light);
        }

        private void BuildSupplyDelivery()
        {
            Material carton = Surface(new Color32(170, 121, 71, 255), .75f, 14);
            Box("Delivery bay marking", new Vector3(-13.80f, .018f, 1.95f),
                new Vector3(2.65f, .026f, 2.40f), cream);
            Box("Delivery pallet", new Vector3(-13.80f, .16f, 2.03f),
                new Vector3(1.45f, .29f, .98f), oak, SolidLayer);
            Sign("DELIVERIES", new Vector3(-13.80f, .31f, 1.51f), .15f, Color.white);
            const float shelfX = -14.32f;
            Material steel = Surface(new Color32(77, 78, 73, 255), .43f, 29, .27f, .21f);
            Box("Rack rear liner", new Vector3(shelfX, 1.06f, 8.18f),
                new Vector3(2.18f, 2.06f, .045f), steel, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
                for (int edge = 0; edge < 2; edge++)
                    Box("Powder-coated rack upright", new Vector3(shelfX + side * 1.08f, 1.05f, 7.64f + edge * .51f),
                        new Vector3(.054f, 2.10f, .052f), steel);
            string[] labels = { "KITS", "TOWELS", "LINENS" };
            for (int level = 0; level < 4; level++)
            {
                float height = .26f + level * .50f;
                Box("Supply rack shelf", new Vector3(shelfX, height, 7.91f),
                    new Vector3(2.15f, .058f, .55f), oak, SolidLayer);
                Box("Supply shelf steel lip", new Vector3(shelfX, height, 7.616f),
                    new Vector3(2.19f, .064f, .044f), steel);
                if (level == 3)
                    continue;
                for (int unit = 0; unit < 4; unit++)
                {
                    Transform stack = Node("Stock " + labels[level], new Vector3(shelfX - .79f + unit * .48f, height + .035f, 7.94f));
                    if (level == 0)
                    {
                        for (int bottle = 0; bottle < 2; bottle++)
                        {
                            float offset = -.09f + bottle * .17f;
                            Piece(stack, "Cleaning bottle", new Vector3(offset, .106f, 0),
                                new Vector3(.108f, .207f, .105f), bottle == 0 ? teal : cream);
                            Piece(stack, "Sprayer neck", new Vector3(offset, .231f, 0),
                                new Vector3(.062f, .06f, .064f), linen);
                            Piece(stack, "Trigger nozzle", new Vector3(offset, .268f, -.019f),
                                new Vector3(.08f, .053f, .12f), trim);
                        }
                    }
                    else
                    {
                        for (int fold = 0; fold < 3; fold++)
                            Piece(stack, "Folded fabric", new Vector3((fold % 2) * .012f, .028f + fold * .051f, 0),
                                new Vector3(.34f - fold * .012f, .048f, level == 1 ? .27f : .34f), linen);
                    }
                    stockProps[level, unit] = stack.gameObject;
                    stack.gameObject.SetActive(false);
                }
            }
            for (int parcel = 0; parcel < 3; parcel++)
            {
                Vector3 box = new Vector3(shelfX - .72f + parcel * .67f, 1.93f, 8.01f);
                Box("Reusable storage bin", box, new Vector3(.44f, .22f, .35f), parcel == 1 ? teal : carton);
                Box("Bin pull", box + new Vector3(0, .047f, -.181f), new Vector3(.13f, .034f, .012f), steel);
            }
            Box("Storage sign board", new Vector3(shelfX, 2.25f, 8.11f),
                new Vector3(1.22f, .24f, .07f), siding);
            Sign("SUPPLIES", new Vector3(shelfX, 2.25f, 8.067f), .18f, new Color32(250, 212, 152, 255));
            supplyCrate = Node("Supply crate", CrateAtBay);
            Piece(supplyCrate, "Cardboard parcel", Vector3.zero, new Vector3(.68f, .49f, .48f), carton);
            Piece(supplyCrate, "Packing tape", new Vector3(0, .247f, 0),
                new Vector3(.078f, .009f, .484f), cream);
            Piece(supplyCrate, "Shipping label", new Vector3(.15f, .248f, -.07f),
                new Vector3(.18f, .010f, .13f), linen);
            for (int index = 0; index < carriedCrates.Length; index++)
            {
                carriedCrates[index] = Object.Instantiate(supplyCrate, root);
                carriedCrates[index].name = "Carried supply crate";
                carriedCrates[index].gameObject.SetActive(false);
            }
            supplyCollider = supplyCrate.gameObject.AddComponent<BoxCollider>();
            supplyCollider.size = new Vector3(.68f, .49f, .48f);
            supplyCrate.gameObject.SetActive(false);
            for (int index = 0; index < waitingParcels.Length; index++)
            {
                Vector3 offset = new Vector3((index % 2 == 0 ? 1 : -1) * .49f, -.09f + index / 2 * .19f, .15f);
                waitingParcels[index] = Box("Waiting delivery parcel", CrateAtBay + offset,
                    new Vector3(.31f, .19f, .40f), carton);
                waitingParcels[index].SetActive(false);
            }
        }

        public void ShowSupplyDelivery(MotelService service, System.Func<ulong, MotelWalker> findCarrier)
        {
            for (int kind = 0; kind < stockProps.GetLength(0); kind++)
            {
                int count = service.Stock(kind);
                for (int unit = 0; unit < 4; unit++)
                    stockProps[kind, unit].SetActive(unit < count);
            }
            int ready = service.ReadyOrderCount;
            for (int index = 0; index < waitingParcels.Length; index++)
                waitingParcels[index].SetActive(index < ready - 1);
            supplyCrate.gameObject.SetActive(ready > 0);
            supplyCollider.enabled = ready > 0;

            int shown = 0;
            for (int index = 0; index < service.PendingOrderCount && shown < carriedCrates.Length; index++)
            {
                SupplyOrder order = service.SupplyOrderAt(index);
                if (order.Status != SupplyDelivery.Carried)
                    continue;
                MotelWalker carrier = findCarrier(order.Carrier);
                if (carrier == null)
                    continue;
                Transform crate = carriedCrates[shown++];
                crate.SetPositionAndRotation(carrier.CarryPosition, carrier.Orientation);
                crate.gameObject.SetActive(true);
            }
            for (int index = shown; index < carriedCrates.Length; index++)
                carriedCrates[index].gameObject.SetActive(false);
        }

        private Material bark;

        private void BuildRoadsideFeatures()
        {
            BuildRoadsideNeon();
            Box("Roadside planter curb", new Vector3(-13.35f, .11f, -9.9f),
                new Vector3(3.71f, .22f, 2.65f), stone, SolidLayer);
            Box("Planter topsoil", new Vector3(-13.35f, .205f, -9.9f),
                new Vector3(3.52f, .10f, 2.47f), gravel != null ? gravel : sand);
            Box("Driveway shoulder", new Vector3(9.28f, -.05f, -12.91f), new Vector3(7.78f, .12f, 4.05f), asphalt);
        }

        private void BuildPlanting()
        {
            bark = Surface(new Color32(106, 93, 73, 255), .71f, 14);
            Palm(new Vector3(-15.6f, 0, -1.23f), 5.72f);
            Palm(new Vector3(19.2f, 0, 2.80f), 5.41f);
            Palm(new Vector3(15.34f, 0, -6.90f), 4.68f);
            var rng = new System.Random(167);
            Mesh[] crowns = { BuildCanopyMesh(rng), BuildCanopyMesh(rng), BuildCanopyMesh(rng) };
            Material shadedLeaves = Surface(new Color32(75, 87, 56, 255), .65f, 24, .14f);
            Material sunlitLeaves = Surface(new Color32(101, 110, 67, 255), .53f, 18, .16f);
            for (int i = 0; i < 20; i++)
            {
                var foot = new Vector3(-34f + i * 3.8f + (float)rng.NextDouble() * 2.4f,
                    0, 17.5f + (float)rng.NextDouble() * 10f);
                float height = 2.7f + (float)rng.NextDouble() * 3.3f;
                Vector3 fork = foot + new Vector3(.21f, height * .55f, -.11f);
                BuildTreeLimb(foot, fork, height * .032f);

                for (int branch = 0; branch < 4; branch++)
                {
                    float angle = (i * .78f + branch * 1.81f);
                    var lateral = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    float spread = height * (.20f + .13f * (float)rng.NextDouble());
                    Vector3 tip = foot + lateral * spread + Vector3.up * (height * (.75f + .22f * (float)rng.NextDouble()));
                    BuildTreeLimb(fork, tip, height * .016f);
                    Transform cluster = Node("Mesquite foliage", tip + Vector3.up * .21f);
                    cluster.localRotation = Quaternion.Euler(6f * (branch - 1), angle * Mathf.Rad2Deg, 0);
                    cluster.localScale = new Vector3(height * .54f, height * (.34f + .04f * branch), height * .47f);
                    cluster.gameObject.AddComponent<MeshFilter>().sharedMesh = crowns[branch % crowns.Length];
                    cluster.gameObject.AddComponent<MeshRenderer>().sharedMaterial = branch < 2 ? shadedLeaves : sunlitLeaves;
                }
            }

        }

        private void BuildTreeLimb(Vector3 start, Vector3 end, float radius)
        {
            Vector3 axis = end - start;
            GameObject limb = Cylinder("Mesquite branch", (start + end) * .5f,
                new Vector3(radius * 2, axis.magnitude * .5f, radius * 2), bark);
            limb.transform.rotation = Quaternion.FromToRotation(Vector3.up, axis);
        }

        private Mesh BuildCanopyMesh(System.Random random)
        {
            const int ringCount = 7, sides = 15;
            var vertices = new List<Vector3>(ringCount * sides + 2) { Vector3.down * .5f };
            var triangles = new List<int>();
            for (int ring = 0; ring < ringCount; ring++)
            {
                float phi = (ring + 1f) / (ringCount + 1f) * Mathf.PI;
                float y = -.5f * Mathf.Cos(phi);
                for (int side = 0; side < sides; side++)
                {
                    float angle = side * Mathf.PI * 2 / sides;
                    float waviness = 1f + .13f * Mathf.Sin(angle * 5 + phi * 2) + .10f * (float)random.NextDouble();
                    float radius = .5f * Mathf.Sin(phi) * waviness;
                    vertices.Add(new Vector3(radius * Mathf.Cos(angle), y, radius * Mathf.Sin(angle)));
                }
            }
            int top = vertices.Count;
            vertices.Add(Vector3.up * .5f);
            for (int side = 0; side < sides; side++)
            {
                int next = (side + 1) % sides;
                triangles.AddRange(new[] { 0, 1 + side, 1 + next });
                for (int ring = 0; ring < ringCount - 1; ring++)
                {
                    int start = 1 + ring * sides;
                    int a = start + side, b = start + next;
                    triangles.AddRange(new[] { a, a + sides, b, b, a + sides, b + sides });
                }
                int last = 1 + (ringCount - 1) * sides;
                triangles.AddRange(new[] { last + side, top, last + next });
            }
            var mesh = new Mesh { name = "Irregular mesquite canopy" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            meshes.Add(mesh);
            return mesh;
        }

        private void Palm(Vector3 foot, float height)
        {
            const int sections = 11;
            for (int i = 0; i < sections; i++)
            {
                float t = (i + .5f) / sections;
                float radius = Mathf.Lerp(.20f, .12f, t);
                var trunkPiece = Cylinder("Palm ring", foot + new Vector3(t * t * .38f, height * t, 0),
                    new Vector3(radius, height / (sections * 2f) + .018f, radius), bark);
                trunkPiece.transform.rotation = Quaternion.Euler(0, 0, -t * 6);
            }
            Vector3 crown = foot + new Vector3(.38f, height, 0);
            for (int leafIndex = 0; leafIndex < 9; leafIndex++)
            {
                float angle = (leafIndex * 40f + 7f) * Mathf.Deg2Rad;
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                Vector3 sideways = Vector3.Cross(direction, Vector3.up);
                var vertices = new List<Vector3>();
                var faces = new List<int>();
                const int steps = 7;
                for (int step = 0; step <= steps; step++)
                {
                    float t = (float)step / steps;
                    float extent = (2.11f + (leafIndex % 3) * .20f) * t;
                    float curve = Mathf.Sin(t * Mathf.PI) * .52f - t * t * .88f;
                    float width = .038f + Mathf.Sin(Mathf.PI * t) * .28f;
                    Vector3 stem = crown + direction * extent + Vector3.up * curve;
                    vertices.Add(stem - sideways * width - Vector3.up * .06f);
                    vertices.Add(stem + Vector3.up * .055f);
                    vertices.Add(stem + sideways * width - Vector3.up * .06f);
                    if (step == 0)
                        continue;
                    int a = (step - 1) * 3;
                    faces.AddRange(new[] {a,a+3,a+1, a+1,a+3,a+4, a+1,a+4,a+2, a+2,a+4,a+5});
                }
                ShapeTwoSided("Curved palm frond", vertices.ToArray(), faces.ToArray(), leaf);
            }
        }

        private void ShapeTwoSided(string name, Vector3[] vertices, int[] indices, Material material)
        {
            var doubled = new Vector3[vertices.Length * 2];
            vertices.CopyTo(doubled, 0);
            vertices.CopyTo(doubled, vertices.Length);
            var triangles = new int[indices.Length * 2];
            indices.CopyTo(triangles, 0);
            for (int i = 0; i < indices.Length; i += 3)
            {
                triangles[indices.Length + i] = indices[i + 2] + vertices.Length;
                triangles[indices.Length + i + 1] = indices[i + 1] + vertices.Length;
                triangles[indices.Length + i + 2] = indices[i] + vertices.Length;
            }
            Shape(name, doubled, triangles, material);
        }

        private void BuildParking(bool overview)
        {
            Color32[] finishes = { new(76, 112, 123, 255), new(170, 146, 112, 255),
                new(132, 64, 51, 255), new(86, 102, 75, 255) };
            for (int room = 0; room < (overview ? MotelService.BaseRoomCount : ParkingX.Length); room++)
            {
                Vector3 position = new Vector3(ParkingX[room], 0, -4.63f + ParkingRow(room));
                Transform car = Node("Guest vehicle for room " + (room + 101), position);
                const float scale = .886f;
                guestCars[room] = car;
                guestCarVisuals[room] = new MotelSedanVisual(car, finishes[room % finishes.Length], scale);
                if (!overview)
                {
                    Transform collision = Node("Guest vehicle chassis collision", position + Vector3.up * .52f);
                    collision.SetParent(car, true);
                    collision.gameObject.layer = SolidLayer;
                    carColliders[room] = collision.gameObject.AddComponent<BoxCollider>();
                    carColliders[room].size = new Vector3(1.69f, .46f, 4.19f);
                    car.gameObject.SetActive(false);
                }
            }
            if (overview)
                return;

            for (int room = 0; room < bags.Length; room++)
            {
                Vector3 luggage = TrunkBagPosition(room);
                Transform shell = Node("Room " + (room + 1) + " suitcase", luggage);
                Transform visual = ScannedProp("Suitcase", luggage + Vector3.down * .237f,
                    new Vector3(.87f, .83f, 1.20f), 90, .017f);
                visual.SetParent(shell, true);
                BoxCollider collision = shell.gameObject.AddComponent<BoxCollider>();
                collision.size = new Vector3(.31f, .48f, .61f);
                Rigidbody body = shell.gameObject.AddComponent<Rigidbody>();
                body.isKinematic = true;
                body.detectCollisions = false;
                body.mass = 9;
                body.interpolation = RigidbodyInterpolation.Interpolate;
                bags[room] = body;
                shell.gameObject.SetActive(false);
            }
        }

        public PlayerCar GuestVehicle(int room) => guestCars[room].GetComponent<PlayerCar>();

        public void RegisterGuestVehicles(System.Collections.Generic.List<PlayerCar> fleet)
        {
            for (int room = 0; room < guestCars.Length; room++)
            {
                var car = guestCars[room].gameObject.AddComponent<PlayerCar>();
                car.Initialize(guestCarVisuals[room], nativeEnvironment, VehicleProfile.Sedan(.886f), $"Guest vehicle · {room + 101}");
                carColliders[room].enabled = false;
                fleet.Add(car);
            }
        }

        public PlayerCar CreatePlayerCar()
        {
            Vector3 position = new Vector3(1.1f, 0f, -9.4f);
            Transform car = Node("Caretaker's sedan", position);
            car.rotation = Quaternion.Euler(0f, 126f, 0f);
            var visual = new MotelSedanVisual(car, new Color32(89, 142, 151, 255), .91f);
            var vehicle = car.gameObject.AddComponent<PlayerCar>();
            vehicle.Initialize(visual, nativeEnvironment, VehicleProfile.Sedan(.91f), "Caretaker sedan");
            return vehicle;
        }

        public static void RouteAcrossParking(Queue<Vector3> route, Vector3 from, Vector3 to)
        {
            int fromZone = ParkingZone(from.z);
            int toZone = ParkingZone(to.z);
            if (fromZone == toZone)
                return;

            float lane = 0;
            float cost = float.PositiveInfinity;
            foreach (float candidate in ParkingLanes)
            {
                float distance = Mathf.Abs(from.x - candidate) + Mathf.Abs(to.x - candidate) +
                    Mathf.Abs((from.x + to.x) / 2 - candidate) * .08f;
                if (distance < cost)
                {
                    lane = candidate;
                    cost = distance;
                }
            }

            route.Enqueue(new Vector3(lane, 0, ParkingCorridor(fromZone)));
            route.Enqueue(new Vector3(lane, 0, ParkingCorridor(toZone)));
        }

        private static int ParkingZone(float z) => z > -2.2f ? 0 : z >= -8.12f ? 1 : 2;

        private static float ParkingCorridor(int zone) => zone == 0 ? -2.12f : zone == 1 ? -7.19f : -12.84f;

        internal static LanPose GuestCarPose(int room, float progress)
        {
            Vector3 parked = new Vector3(ParkingX[room], 0, -4.63f + ParkingRow(room));
            progress = Mathf.Clamp01(progress);
            if (progress >= 1)
                return new LanPose { Position = parked, Rotation = Quaternion.identity };

            const float turnStart = .72f;
            Vector3 corner = parked + new Vector3(-2.5f, 0, -3.15f);
            Vector3 entrance = new Vector3(-17f, 0, corner.z);
            if (progress < turnStart)
            {
                return new LanPose
                {
                    Position = Vector3.Lerp(entrance, corner, progress / turnStart),
                    Rotation = Quaternion.LookRotation(Vector3.right)
                };
            }

            float turn = (progress - turnStart) / (1 - turnStart);
            Vector3 bend = new Vector3(parked.x, 0, corner.z);
            Vector3 first = Vector3.Lerp(corner, bend, turn);
            Vector3 second = Vector3.Lerp(bend, parked, turn);
            return new LanPose
            {
                Position = Vector3.Lerp(first, second, turn),
                Rotation = Quaternion.LookRotation(second - first)
            };
        }

        public void ShowGuestCars(MotelService service, int arrivingRoom, float progress)
        {
            ShowRoadsideVacancy(service);
            if (guestCars[0].GetComponent<PlayerCar>() != null)
                return;
            for (int room = 0; room < guestCars.Length; room++)
            {
                Transform sedan = guestCars[room];
                bool arriving = room == arrivingRoom;
                bool visible = arriving || (service.ActiveRooms & (1 << room)) != 0;
                if (sedan.gameObject.activeSelf != visible)
                    sedan.gameObject.SetActive(visible);
                if (!visible)
                    continue;

                float carProgress = arriving ? progress : 1;
                LanPose pose = GuestCarPose(room, carProgress);
                float distance = Vector3.Distance(sedan.position, pose.Position);
                if (arriving && carProgress < 1f && distance < 4f)
                    guestWheelTravel[room] += distance;
                guestCarVisuals[room].SetWheels(guestWheelTravel[room] / .30f * Mathf.Rad2Deg, 0);
                sedan.SetPositionAndRotation(pose.Position, pose.Rotation);
                carColliders[room].enabled = carProgress >= 1;
            }
        }

        private readonly MotelSedanVisual[] guestCarVisuals = new MotelSedanVisual[MotelService.RoomCount];
        private readonly float[] guestWheelTravel = new float[MotelService.RoomCount];

        public static Vector3 GuestDriverSeat(int room)
        {
            LanPose parked = GuestCarPose(room, 1f);
            Vector3 origin = MotelSedanVisual.CabinFloor;
            origin.y = 0; // Passenger clips already retain the authored foot-to-seat elevation.
            return parked.Position + parked.Rotation * (origin * .886f);
        }

        public static Vector3 GuestDriverExit(int room) =>
            GuestCarPose(room, 1f).Position + MotelSedanVisual.LeftDoorway * .886f;

        public Vector3 DoorHandle(int room, Vector3 actor)
        {
            Transform hinge = roomDoors[room];
            Vector3 handle = hinge.TransformPoint(new Vector3(.97f, 1.06f, -.06f));
            return handle + (actor - handle).normalized * .04f;
        }

        public void AnimateService(MotelService service, MotelWalker carrier, float delta,
            int arrivalDoorRoom = -1, float arrivalDoorAngle = 0f)
        {
            foreach (Transform fan in fans)
                fan.Rotate(0, delta * 126, 0, Space.Self);
            for (int index = 0; index < roomDoors.Length; index++)
            {
                float degrees = (service.OpenDoors & (1 << index)) != 0 ? -99 : 0;
                Transform hinge = roomDoors[index];
                float angle = Mathf.SmoothDampAngle(hinge.localEulerAngles.y, degrees, ref doorHingeSpeed[index],
                    .145f, 228f, delta);
                hinge.localRotation = Quaternion.Euler(0, angle, 0);
            }
            for (int room = 0; room < guestCars.Length; room++)
            {
                if (!guestCars[room].gameObject.activeSelf)
                    continue;
                bool open = service.Bag == LuggageStatus.InCar && service.BagRoom == room;
                float entry = room == arrivalDoorRoom ? arrivalDoorAngle : 0;
                PlayerCar driven = GuestVehicle(room);
                if (driven != null)
                    driven.SetTrunk(open && !driven.Occupied && !driven.Reserved && Mathf.Abs(driven.Speed) < .15f);
                else
                    guestCarVisuals[room].SetPanels(open, entry, 0, delta);
            }

            for (int room = 0; room < bags.Length; room++)
            {
                Rigidbody body = bags[room];
                int bit = 1 << room;
                bool delivered = (service.DeliveredBags & service.ActiveRooms & bit) != 0;
                if (!delivered)
                    bagDropped[room] = false;
                bool active = service.Bag != LuggageStatus.None && service.BagRoom == room;
                body.gameObject.SetActive(delivered || active);
                if (delivered)
                {
                    if (bagDropped[room])
                        continue;
                    body.position = RackPosition(room) + Vector3.up * .32f;
                    body.rotation = Quaternion.Euler(0, 4, 0);
                    body.detectCollisions = true;
                    body.isKinematic = false;
                    body.linearVelocity = Vector3.zero;
                    bagDropped[room] = true;
                }
                else if (active)
                {
                    body.isKinematic = true;
                    body.detectCollisions = false;
                    if (service.Bag == LuggageStatus.Carried && carrier != null)
                    {
                        body.position = carrier.CarryPosition;
                        body.rotation = carrier.Orientation;
                    }
                    else if (service.Bag == LuggageStatus.InCar)
                    {
                        body.position = GuestVehicle(room) is PlayerCar activeCar ? activeCar.Trunk : TrunkBagPosition(room);
                        body.rotation = Quaternion.Euler(0, 90, 90);
                    }
                }
            }
        }
    }
}
