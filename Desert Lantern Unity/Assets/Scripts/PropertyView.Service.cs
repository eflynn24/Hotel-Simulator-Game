using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte LuggageAction = 2;
        private const byte DoorAction = 3;
        private const byte SupplyDeliveryAction = 7;
        private const byte ClockSpeedAction = 9;
        private const byte HireBellhopAction = 12;
        private const byte SellUpgradeAction = 13;
        private static readonly Vector3 BellhopStation = new Vector3(-6.8f, 0, 2.5f);
        private static readonly Vector3 ServiceQueue = new Vector3(-8.52f, 0, 5.39f);
        private readonly Queue<Vector3> bellhopRoute = new Queue<Vector3>();
        private readonly Queue<Vector3> visitorRoute = new Queue<Vector3>();
        private readonly MotelWalker[] backgroundGuests = new MotelWalker[MotelService.RoomCount];
        private readonly MotelWalker[] roomVisitors = new MotelWalker[MotelService.RoomCount];
        private MotelWalker bellhop;
        private MotelWalker serviceVisitor;
        private int visitorRoom = NoRoom;
        private Vector3 bellhopTarget, bellhopProgress;
        private float bellhopStall;
        private bool tutorialAutoAdvancePaused;
        private bool tutorialTimeAccelerating;

        private void UpdateServiceActors(float delta)
        {
            MotelService service = Service;
            if (service.BellhopHired)
            {
                if (bellhop == null)
                {
                    bellhop = CreateServiceWalker("Bellhop", BellhopStation);
                    bellhopTarget = bellhopProgress = BellhopStation;
                    bellhopStall = 0;
                }
                bool collecting = service.Bag == LuggageStatus.InCar &&
                    (!service.StaffUrgentOnly(0) || service.CheckoutWaiting() == NoRoom);
                bool bringing = service.Bag == LuggageStatus.Carried && service.Carrier == MotelService.BellhopId;
                Vector3 target = collecting ? CurrentCarApproach(service.BagRoom)
                    : bringing ? MotelWorld.BagDrop(service.BagRoom) : BellhopStation;
                if (target != bellhopTarget)
                {
                    bellhopTarget = target;
                    bellhopProgress = bellhop.Position;
                    bellhopStall = 0;
                    QueueDestination(bellhopRoute, bellhop.Position, target);
                }
                if (bringing && service.DoorUnlocked(service.BagRoom) &&
                    (service.OpenDoors & (1 << service.BagRoom)) == 0 &&
                    MotelWorld.NearFloor(bellhop.Position, MotelWorld.RoomDoor(service.BagRoom)) &&
                    MotelWalker.Distance(bellhop.Position, MotelWorld.RoomDoor(service.BagRoom)) < 1.35f)
                {
                    bellhop.ReachFor(world.DoorHandle(service.BagRoom, bellhop.Position));
                    service.ToggleDoor(service.BagRoom);
                    Service = service;
                }
                Drive(bellhop, bellhopRoute, Vector3.zero, true, delta);
                if ((collecting || bringing) && !TryLuggage(MotelService.BellhopId, bellhop.Position))
                {
                    if (Vector3.Distance(bellhopProgress, bellhop.Position) >= .28f)
                    {
                        bellhopProgress = bellhop.Position;
                        bellhopStall = 0;
                    }
                    else
                        bellhopStall += delta;
                    if (bellhopStall >= 12 && (!bringing || !service.IsBroken(service.BagRoom, Fixture.DoorLock)))
                    {
                        bellhop.Warp(target);
                        bellhopRoute.Clear();
                        bellhopStall = 0;
                        TryLuggage(MotelService.BellhopId, bellhop.Position);
                    }
                }
            }

            if (!service.BellhopHired && bellhop != null)
            {
                bellhop.Dispose();
                bellhop = null;
                bellhopRoute.Clear();
            }

            int nextVisitor = service.CheckoutWaiting();
            if (nextVisitor == NoRoom && visitorRoom != NoRoom && service.RequestOpen(visitorRoom))
                nextVisitor = visitorRoom;
            if (nextVisitor == NoRoom)
                for (int room = 0; room < Guests.Length; room++)
                    if (service.RequestOpen(room))
                    {
                        nextVisitor = room;
                        break;
                    }
            if (nextVisitor == NoRoom)
                nextVisitor = service.WaitingRequest();
            if (nextVisitor != visitorRoom)
            {
                serviceVisitor?.Dispose();
                serviceVisitor = null;
                visitorRoom = nextVisitor;
                if (visitorRoom != NoRoom)
                {
                    string identity = service.StayGuest(visitorRoom);
                    string personaId = "guest:" + service.Property + ":" + identity;
                    serviceVisitor = CreateServiceWalker(GuestModelFor(identity, service.Property),
                        MotelWorld.RoomApproach(visitorRoom), personaId);
                    QueueDestination(visitorRoute, serviceVisitor.Position, ServiceQueue);
                }
            }
            if (serviceVisitor != null)
            {
                Drive(serviceVisitor, visitorRoute, Vector3.zero, false, delta);
                if (visitorRoute.Count == 0)
                {
                    Vector3 desk = new Vector3(-8.6f, 0, 7.48f);
                    serviceVisitor.Face(desk, delta);
                    serviceVisitor.LookAt(desk + Vector3.up * 1.53f);
                }
            }
        }

        private MotelWalker CreateServiceWalker(string model, Vector3 position, string personaId = null)
        {
            var walker = new MotelWalker(transform, model, position, null, personaId);
            IgnoreActorCollision(walker, caretaker);
            IgnoreActorCollision(walker, guest);
            IgnoreActorCollision(walker, bellhop);
            IgnoreActorCollision(walker, serviceVisitor);
            foreach (Peer peer in peers.Values)
                IgnoreActorCollision(walker, peer.Walker);
            return walker;
        }

        private static void IgnoreActorCollision(MotelWalker first, MotelWalker second)
        {
            if (first != null && second != null && first != second)
                Physics.IgnoreCollision(first.Capsule, second.Capsule);
        }

        private void ApplyServiceActors(LanMotel shared, float delta)
        {
            if (shared.Service.BellhopHired)
            {
                if (bellhop == null)
                    bellhop = new MotelWalker(transform, "Bellhop", shared.Bellhop.Position);
                bellhop.ApplyReplica(shared.Bellhop, delta);
            }
            else if (bellhop != null)
            {
                bellhop.Dispose();
                bellhop = null;
            }
            if (shared.VisitorRoom != visitorRoom)
            {
                serviceVisitor?.Dispose();
                serviceVisitor = null;
                visitorRoom = shared.VisitorRoom;
                if (visitorRoom != NoRoom)
                    serviceVisitor = new MotelWalker(transform, Guests[visitorRoom], shared.Visitor.Position);
            }
            serviceVisitor?.ApplyReplica(shared.Visitor, delta);
        }

        private static readonly Vector3 GuestExit = new Vector3(-6.9f, 0, -11.8f);
        private readonly Queue<Vector3>[] residentRoutes = new Queue<Vector3>[MotelService.RoomCount];
        private readonly Vector3[] residentTargets = new Vector3[MotelService.RoomCount];
        private readonly bool[] residentsAway = new bool[MotelService.RoomCount];

        private static Vector3 ResidentPoint(int room, GuestActivity activity)
        {
            float x = MotelWorld.RoomX[room], floor = MotelWorld.FloorHeight(room);
            return activity switch
            {
                GuestActivity.AtAttractions => GuestExit,
                GuestActivity.AtVending => new Vector3(-7.24f + .29f * (room % 4), 0, 3.78f),
                GuestActivity.Walking => new Vector3(-5.6f + (room % 4) * 2.1f, 0, 3.91f),
                GuestActivity.Socializing => new Vector3(-5.8f + .65f * (room % 3), 0, 3.24f + .75f * (room / 3 % 2)),
                GuestActivity.SeekingHelp => ServiceQueue - Vector3.right * .66f,
                GuestActivity.Showering => new Vector3(x + 1.81f, floor, 11.84f),
                GuestActivity.WatchingTelevision => new Vector3(x + .38f, floor, 9.12f),
                GuestActivity.HostingVisitor => new Vector3(x + .63f, floor, 8.51f),
                _ => new Vector3(x + .55f, floor, 8.52f)
            };
        }

        private void WalkResident(int room, Vector3 target, GuestActivity activity, float delta)
        {
            var walker = backgroundGuests[room];
            Queue<Vector3> route = residentRoutes[room] ??= new Queue<Vector3>();
            if (residentTargets[room] != target)
            {
                residentTargets[room] = target;
                QueueDestination(route, walker.Position, target);
            }
            while (route.TryPeek(out Vector3 next) && Vector3.Distance(walker.Position, next) < .20f)
                route.Dequeue();
            if (route.TryPeek(out Vector3 waypoint))
            {
                Vector3 direction = waypoint - walker.Position;
                Vector3 forward = Vector3.ProjectOnPlane(direction, Vector3.up);
                Quaternion rotation = forward.sqrMagnitude > .001f ? Quaternion.LookRotation(forward) : walker.Orientation;
                const float speed = 2.65f;
                walker.ApplyReplica(new LanPose
                {
                    Position = Vector3.MoveTowards(walker.Position, waypoint, speed * delta / Mathf.Max(.001f, 1 - Mathf.Exp(-19f * delta))),
                    Rotation = rotation,
                    Speed = speed
                }, delta);
                return;
            }
            Quaternion idle = activity == GuestActivity.WatchingTelevision ? Quaternion.Euler(0, 90f, 0)
                : activity == GuestActivity.Socializing ? Quaternion.Euler(0, room % 2 == 0 ? 55f : 225f, 0)
                : Quaternion.Euler(0, 180f, 0);
            walker.ApplyReplica(new LanPose { Position = target, Rotation = idle }, delta);
        }

        private void UpdateVisibleGuests(float delta)
        {
            MotelService service = Service;
            for (int room = 0; room < Guests.Length; room++)
            {
                bool hosting = (service.ActiveRooms & (1 << room)) != 0 && service.Activity(room) == GuestActivity.HostingVisitor;
                if (hosting)
                {
                    if (roomVisitors[room] == null)
                    {
                        Vector3 chair = new Vector3(MotelWorld.RoomX[room] + .85f, MotelWorld.FloorHeight(room), 7.91f);
                        string identity = service.StayGuest(room) + "'s visitor";
                        string personaId = $"visitor:{service.Property}:{service.StayGuest(room)}";
                        roomVisitors[room] = CreateServiceWalker(GuestModelFor(identity, service.Property), chair, personaId);
                    }
                }
                else if (roomVisitors[room] != null)
                {
                    roomVisitors[room].Dispose();
                    roomVisitors[room] = null;
                }

                bool staying = (service.ActiveRooms & (1 << room)) != 0 && room != visitorRoom && (!escorting || room != Occupied);
                GuestActivity activity = staying ? service.Activity(room) : GuestActivity.InRoom;
                bool leaving = staying && activity == GuestActivity.AtAttractions;
                if (leaving && (backgroundGuests[room] == null || Vector3.Distance(backgroundGuests[room].Position, GuestExit) < .35f))
                {
                    backgroundGuests[room]?.Dispose();
                    backgroundGuests[room] = null;
                    residentsAway[room] = true;
                    continue;
                }
                if (!staying)
                {
                    backgroundGuests[room]?.Dispose();
                    backgroundGuests[room] = null;
                    residentRoutes[room]?.Clear();
                    residentsAway[room] = false;
                    continue;
                }
                Vector3 point = ResidentPoint(room, activity);
                if (backgroundGuests[room] == null)
                {
                    Vector3 initial = residentsAway[room] ? GuestExit : ResidentPoint(room, GuestActivity.InRoom);
                    string identity = service.StayGuest(room);
                    string personaId = "guest:" + service.Property + ":" + identity;
                    backgroundGuests[room] = new MotelWalker(transform, GuestModelFor(identity, service.Property),
                        initial, null, personaId);
                    backgroundGuests[room].ApplyReplica(new LanPose { Position = initial, Rotation = Quaternion.Euler(0, 55f, 0) }, delta);
                    residentTargets[room] = new Vector3(float.PositiveInfinity, 0, 0);
                    residentsAway[room] = false;
                }
                WalkResident(room, point, activity, delta);
            }
        }

        private bool VisitorAtDesk => serviceVisitor != null &&
            MotelWalker.Distance(serviceVisitor.Position, ServiceQueue) < .55f;

        private bool CheckoutVisitor => visitorRoom != NoRoom && visitorRoom == Service.CheckoutWaiting();

        private int GuestToServe(Vector3 point)
        {
            if (visitorRoom != NoRoom && !CheckoutVisitor && VisitorAtDesk && Service.RequestOpen(visitorRoom) &&
                MotelWalker.Distance(point, ServiceQueue) < 1.30f)
                return visitorRoom;
            int room = MotelWorld.InteriorRoom(point);
            if (room != NoRoom && room != visitorRoom && Service.RequestOpen(room))
                return room;
            return NoRoom;
        }

        private void HandleGuestAction(byte action, int room, Vector3 point, ulong worker)
        {
            MotelService service = Service;
            if (action == HireBellhopAction && AtComputer(point))
                service.HireBellhop();
            else if (action == SellUpgradeAction)
            {
                int target = room % Guests.Length;
                Vector3 door = MotelWorld.RoomDoor(target);
                if (MotelWorld.NearFloor(point, door) && MotelWalker.Distance(point, door) < 1.5f)
                    service.SellUpgrade(target, room >= Guests.Length);
            }
            Service = service;
        }

        private void RequestGuestAction(byte action, int room = 0)
        {
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(action, new Vector3(room, 0, 0));
            else
                HandleGuestAction(action, room, caretaker.Position, LocalWorker);
        }

        private void DrawGuestServiceMarkers(float scale)
        {
            if (VisitorAtDesk && (CheckoutVisitor || (Service.KnownRequests & (1 << visitorRoom)) == 0) &&
                DrawWorldButton(ServiceQueue + Vector3.up * 1.82f,
                    CheckoutVisitor ? $"Room {visitorRoom + 101} · Ready to check out" : "Talk to guest", 150 * scale, scale))
            {
                if (CheckoutVisitor || MotelWalker.Distance(caretaker.Position, ServiceQueue) < 1.30f)
                    RequestReception();
                else
                    SetDestination(ServiceQueue + Vector3.left * .62f);
            }
        }

        private MotelService lanService = MotelService.NewGuided();

        private MotelService Service
        {
            get => lan == null ? Campaign.Motel : lanService;
            set
            {
                if (lan == null) Campaign.UpdateMotel(value);
                else lanService = value;
            }
        }

        private ulong LocalWorker => lan?.LocalId ?? 0;

        private Vector3 CurrentCarApproach(int room) => lan == null && world.GuestVehicle(room) is PlayerCar car &&
            car.gameObject.activeSelf ? car.Trunk : MotelWorld.CarApproach(room);

        private bool AtTrunk(int room, Vector3 position)
        {
            var car = lan == null ? world.GuestVehicle(room) : null;
            return (car == null || !car.Reserved && !car.Occupied && Mathf.Abs(car.Speed) < .15f) &&
                MotelWalker.Distance(position, CurrentCarApproach(room)) < 1.45f;
        }

        private static bool AtRack(int room, Vector3 position) =>
            MotelWorld.InteriorRoom(position) == room &&
            MotelWorld.SameGuestRoomSection(room, position, MotelWorld.BagDrop(room)) &&
            MotelWalker.Distance(position, MotelWorld.BagDrop(room)) < 1.35f;

        private bool TryLuggage(ulong player, Vector3 position)
        {
            MotelService service = Service;
            if (service.Bag == LuggageStatus.InCar && AtTrunk(service.BagRoom, position) && service.PickUp(player))
            {
                FindCarrier(player)?.ReachFor(CurrentCarApproach(service.BagRoom) + Vector3.up * .18f, pose: HandPose.Grip);
                Service = service;
                return true;
            }
            int room = service.BagRoom;
            if (service.Bag == LuggageStatus.Carried && AtRack(room, position) && service.Deliver(player))
            {
                FindCarrier(player)?.ReachFor(MotelWorld.BagDrop(room) + Vector3.up * .80f, pose: HandPose.Grip);
                Service = service;
                nextGuestDelay = Mathf.Lerp(5.5f, 1.12f, service.Demand / 100f);
                return true;
            }
            return false;
        }

        private bool RequestLuggage()
        {
            MotelService service = Service;
            bool eligible = (service.Bag == LuggageStatus.InCar && AtTrunk(service.BagRoom, caretaker.Position)) ||
                (service.Bag == LuggageStatus.Carried && service.Carrier == LocalWorker &&
                 AtRack(service.BagRoom, caretaker.Position));
            if (!eligible)
                return false;

            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(LuggageAction, Vector3.zero);
            else
                TryLuggage(LocalWorker, caretaker.Position);
            return true;
        }

        private static bool CanExitRoom(int room, Vector3 position) =>
            MotelWorld.InteriorRoom(position) == room ||
            position.z > MotelWorld.RoomDoor(room).z &&
            Mathf.Abs(position.x - MotelWorld.RoomDoor(room).x) < .58f;

        private void QueuePlayerDestination(Queue<Vector3> route, Vector3 origin, Vector3 destination)
        {
            int room = MotelWorld.InteriorRoom(origin);
            if (room != NoRoom && MotelWorld.InteriorRoom(destination) != room)
            {
                MotelService service = Service;
                service.OpenDoorFromInside(room);
                Service = service;
            }
            QueueDestination(route, origin, destination);
        }

        private void ToggleDoor(int room, Vector3 position)
        {
            MotelService service = Service;
            if (!service.RoomBuilt(room) || !MotelWorld.NearFloor(position, MotelWorld.RoomDoor(room)) ||
                MotelWalker.Distance(position, MotelWorld.RoomDoor(room)) > 1.5f)
                return;
            service.TogglePlayerDoor(room);
            Service = service;
        }

        private void RequestDoor(int room)
        {
            if (!Service.RoomBuilt(room))
                return;
            Vector3 handle = world.DoorHandle(room, caretaker.Position);
            caretaker.ReachFor(handle, pose: HandPose.Door);
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(DoorAction, new Vector3(room, 0, 0));
            else
                ToggleDoor(room, caretaker.Position);
        }

        private void AdvanceMotelClock(float delta)
        {
            MotelService current = Service;
            int tutorialRate = TutorialAutoAdvanceRate(current);
            tutorialTimeAccelerating = tutorialRate > 1 && !tutorialAutoAdvancePaused;
            clockFraction += delta * (tutorialTimeAccelerating ? tutorialRate : 1f) * Mathf.Max(1, (int)current.ClockSpeed);
            int minutes = (int)clockFraction;
            if (minutes == 0)
                return;
            clockFraction -= minutes;
            MotelService previous = Service;
            MotelService service = previous;
            service.AdvanceClock(service.ClockMinute + minutes, lan == null);
            service.AdvanceDelivery();
            if (lan != null && previous.ClockMinute / 30 != service.ClockMinute / 30)
                service.WorkMotelShift(false);
            Service = service;
            if (lan == null)
                Campaign.Advance(service.ClockMinute, service.Property, previous);
        }

        private int TutorialAutoAdvanceRate(MotelService service)
        {
            return tutorialAutoAdvancePaused ? 1 : TutorialEventRate(service);
        }

        private int TutorialEventRate(MotelService service)
        {
            if (!service.GuidedFirstDay || Modal || Driving || manualWalking ||
                walkRoute.Count > 0 || caretaker == null)
                return 1;
            int today = service.ClockMinute / MotelService.MinutesPerDay * MotelService.MinutesPerDay;
            if (service.FirstDayStep == FirstDay.OpenBusiness && service.ClockMinute < today + 9 * 60)
                return 12;
            if (service.FirstDayStep == FirstDay.CheckIn)
            {
                if (service.UpcomingReservation(0) && !GuestWaiting && service.ClockMinute < service.BookingStart(0))
                    return 12;
            }
            if (service.FirstDayStep == FirstDay.ServeGuest && !service.RequestDue(0) && service.ClockMinute < today + 12 * 60)
                return 12;
            if (service.FirstDayStep == FirstDay.SecurityIncident)
            {
                RegionalCrimeCase crime = Campaign.ActiveCrime;
                if (crime == null && service.ClockMinute < today + 15 * 60)
                    return 12;
                // A pending decision or physical police response is an active event, not idle time.
                // Keep normal clock speed until the officer has resolved the case.
            }
            if (service.FirstDayStep == FirstDay.CheckOut && service.DepartureMinute(0) > service.ClockMinute &&
                service.CheckoutWaiting() < 0 && !CheckoutVisitor)
                return 12;
            if (service.FirstDayStep == FirstDay.ReceiveDelivery && service.PendingOrderCount > 0 &&
                service.Delivery == SupplyDelivery.InTransit)
                return 12;
            if (service.FirstDayStep == FirstDay.HireHousekeeper && service.ClockMinute < today + 19 * 60)
                return 12;
            if (service.FirstDayStep == FirstDay.TurnOver && service.StaffHired(StaffRole.Housekeeper) &&
                service.RoomDirty(0))
                return 4;
            if (service.FirstDayStep == FirstDay.TurnOver && !service.RoomDirty(0) && service.ClockMinute < today + 20 * 60)
                return 12;
            return 1;
        }

        private bool TutorialWaitingForEvent(MotelService service) =>
            lan == null && TutorialEventRate(service) > 1;

        private void SkipToTutorialEvent()
        {
            MotelService previous = Service;
            int target = previous.FirstDayNextEventMinute;
            if (target <= previous.ClockMinute || !TutorialWaitingForEvent(previous))
                return;
            MotelService service = previous;
            service.AdvanceClock(target, true);
            service.AdvanceDelivery();
            Service = service;
            if (lan == null)
                Campaign.Advance(service.ClockMinute, service.Property, previous);
        }

        private void SetClockSpeed(byte speed)
        {
            MotelService service = Service;
            service.ClockSpeed = speed;
            Service = service;
        }

        private void CycleClockSpeed()
        {
            byte speed = Service.ClockSpeed switch
            {
                1 => 2,
                2 => 4,
                4 => 8,
                _ => 1
            };
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(ClockSpeedAction, new Vector3(speed, 0, 0));
            else
                SetClockSpeed(speed);
        }

        private void HandleReception(ulong worker, Vector3 position)
        {
            bool talkingToVisitor = VisitorAtDesk && !CheckoutVisitor && MotelWalker.Distance(position, ServiceQueue) < 1.30f;
            bool handingKey = GuestWaiting && MotelWalker.Distance(position, guest.Position) < 1.4f;
            if (!AtOfficePosition(position) && !talkingToVisitor && !handingKey)
                return;
            MotelService service = Service;
            if (handingKey && deskCheckInApproved && selectedKeys.TryGetValue(worker, out int key) && key == Occupied)
            {
                FindCarrier(worker)?.ReachFor(guest.Position + Vector3.up * 1.08f);
                guest.ReachFor(position + Vector3.up * 1.08f);
                AdmitGuest();
                return;
            }
            if (talkingToVisitor && (service.KnownRequests & (1 << visitorRoom)) == 0)
            {
                service.AcknowledgeRequest(visitorRoom);
                Service = service;
            }
        }

        private static bool AtDeliveryBay(Vector3 position) =>
            MotelWalker.Distance(position, MotelWorld.DeliveryBay) < 1.25f;

        private static bool AtSupplyStorage(Vector3 position) =>
            MotelWorld.InsideUtility(position) && MotelWalker.Distance(position, MotelWorld.SupplyStorage) < 1.10f;

        private void HandleSupplyDelivery(ulong worker, Vector3 position, PropertyDelivery delivery)
        {
            MotelService service = Service;
            if (!service.OwnsDelivery(delivery))
                return;
            bool changed = AtDeliveryBay(position) ? service.CollectSupplyOrder(delivery.Order, worker) :
                AtSupplyStorage(position) && service.StoreSupplyOrder(delivery.Order, worker);
            if (changed)
                Service = service;
        }

        private bool RequestSupplyDelivery(int requestedOrder = 0)
        {
            MotelService service = Service;
            int carrying = service.CarriedSupplyOrder(LocalWorker);
            int order = 0;
            if (AtSupplyStorage(caretaker.Position) && (requestedOrder == 0 || requestedOrder == carrying))
                order = carrying;
            else if (AtDeliveryBay(caretaker.Position) && service.NextSupplyPickup(LocalWorker) is int pickup && pickup > 0)
                order = requestedOrder > 0 ? requestedOrder : pickup;
            if (order <= 0)
                return false;

            var delivery = new PropertyDelivery(service.Property, DeliveryDock.SupplyBay, order);
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(SupplyDeliveryAction, new Vector3((int)delivery.Property, order, (int)delivery.Dock));
            else
                HandleSupplyDelivery(LocalWorker, caretaker.Position, delivery);
            return true;
        }

        private MotelWalker FindCarrier(ulong worker) => worker == MotelService.BellhopId ? bellhop : worker == LocalWorker ? caretaker :
            peers.TryGetValue(worker, out Peer peer) ? peer.Walker : null;

        private void UpdateServicePresentation(float delta)
        {
            MotelService service = Service;
            world.ShowExpansion(service);
            world.ShowGuestCars(service, vehicleArriving || guest != null ? Occupied : NoRoom,
                vehicleArriving ? arrivalCarProgress : 1);
            MotelWalker carrier = service.Bag == LuggageStatus.Carried ? FindCarrier(service.Carrier) : null;
            caretaker?.Carry(carrier == caretaker);
            bellhop?.Carry(carrier == bellhop);
            foreach (Peer peer in peers.Values)
                peer.Walker.Carry(peer.Walker == carrier);
            float arrivalDoor = guest != null && guestArriving && (lan == null || lan.IsHost) &&
                guestExitProgress < 1f ? 65f : 0f;
            world.AnimateService(service, carrier, delta, Occupied, arrivalDoor);
            UpdateStaffPresentation(service, delta);
            UpdateVisibleGuests(delta);
            world.ShowReceptionChecklist(CountArrivals(service), CountDepartures(service), CountRequests(service), service.PendingOrderCount);
            bool hasKey = GuestWaiting && selectedKeys.ContainsKey(LocalWorker);
            int missingKeys = service.ActiveRooms | (escorting ? 1 << Occupied : 0) | ~((1 << service.RoomCapacity) - 1);
            if (hasKey)
                missingKeys |= 1 << selectedKeys[LocalWorker];
            world.ShowReceptionKeys(missingKeys, hasKey ? caretaker : null);
            world.ShowPurchasedServices(service);
            world.ShowHousekeeping(service, service.CartInUse ? FindCarrier(service.CartCarrier) : null);
            bool playerCleaning = Time.unscaledTime < cleaningToolUntil;
            world.ShowCleaningTool(playerCleaning ? heldCleaningTool : staffCleaningTask,
                playerCleaning ? caretaker : housekeeper, playerCleaning || Time.time < staffCleaningToolUntil);
            world.ShowSupplyDelivery(service, FindCarrier);
        }

        private void DrawSupplyDeliveryMarker(float scale)
        {
            MotelService service = Service;
            bool pickup = service.NextSupplyPickup(LocalWorker) > 0;
            bool store = service.CarriedSupplyOrder(LocalWorker) > 0;
            if ((!pickup && !store) || (store ? AtSupplyStorage(caretaker.Position) : AtDeliveryBay(caretaker.Position)))
                return;
            Vector3 destination = pickup ? MotelWorld.DeliveryBay : MotelWorld.SupplyStorage;
            string caption = pickup ? "Collect supply crate" : "Store supply crate";
            if (DrawWorldButton(destination + Vector3.up * 1.12f, caption, 170 * scale, scale) &&
                !RequestSupplyDelivery())
                SetDestination(destination);
        }

        private void DrawServiceAction(Rect screen, float scale)
        {
            hudActionPrompt = default;
            MotelService service = Service;
            bool fetching = service.Bag == LuggageStatus.InCar;
            bool delivering = service.Bag == LuggageStatus.Carried && service.Carrier == LocalWorker;
            bool stocking = service.CarriedSupplyOrder(LocalWorker) != 0;
            bool pickup = service.NextSupplyPickup(LocalWorker) > 0;
            Vector3 target;
            string caption;
            if (stocking || pickup)
            {
                target = stocking ? MotelWorld.SupplyStorage : MotelWorld.DeliveryBay;
                bool near = stocking ? AtSupplyStorage(caretaker.Position) : AtDeliveryBay(caretaker.Position);
                caption = stocking ? near ? "E  ·  Store supply crate" : "Go to supply shelves" :
                    near ? "E  ·  Pick up supply crate" : "Go to delivery bay";
            }
            else if (fetching || delivering)
            {
                target = fetching ? CurrentCarApproach(service.BagRoom) : MotelWorld.BagDrop(service.BagRoom);
                bool near = fetching ? AtTrunk(service.BagRoom, caretaker.Position) : AtRack(service.BagRoom, caretaker.Position);
                caption = fetching ? near ? "E  ·  Pick up suitcase" : "Go to guest’s car" :
                    near ? "E  ·  Set suitcase on rack" : "Go to luggage rack";
            }
            else
                return;

            const float width = 196;
            hudActionPrompt = new Rect(screen.center.x - width * .5f * scale,
                screen.y + screen.height * .76f, width * scale, 31 * scale);
            if (MotelHudButton(hudActionPrompt, caption, scale) &&
                !(stocking || pickup ? RequestSupplyDelivery() : RequestLuggage()))
                SetDestination(target);
        }

        private void DrawLuggageMarker(float scale)
        {
            MotelService service = Service;
            if (service.Bag == LuggageStatus.InCar &&
                DrawWorldButton(CurrentCarApproach(service.BagRoom) + Vector3.up * 1.25f, "Guest luggage", 133 * scale, scale))
            {
                if (!RequestLuggage())
                    SetDestination(CurrentCarApproach(service.BagRoom));
            }
            if (service.Bag == LuggageStatus.Carried && service.Carrier == LocalWorker &&
                DrawWorldButton(MotelWorld.RoomSign(service.BagRoom), "Deliver luggage", 140 * scale, scale))
            {
                if (!RequestLuggage())
                    SetDestination(MotelWorld.BagDrop(service.BagRoom));
            }
        }
    }
}
