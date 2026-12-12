using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private readonly List<PlayerCar> fleet = new();
        private readonly List<ValetWorker> valets = new();
        private readonly Dictionary<PlayerCar, ParkingPilot> trafficPlans = new();
        private ValetLot motelValet, riversideValet, evergreenValet, selectedValetLot;
        private PlayerCar arrivalVehicle, companyCar;
        private readonly PlayerCar[] riversideGuests = new PlayerCar[6];
        private ParkingPilot arrivalPlan;
        private bool valetPanel;
        private float nextFleetCapture, arrivalRetry;
        private string valetFeedback;
        private Vector2 valetScroll;

        private sealed class ValetWorker
        {
            public MotelWalker Walker;
            public ValetLot Lot;
            public PlayerCar Vehicle;
            public ParkingPilot Plan;
            public int Phase, RejectedBays;
            public float At, RetryAt, RepathAt;
            public readonly Queue<Vector3> Walk = new();
        }

        private void InitializeFleet()
        {
            companyCar = world.CreatePlayerCar();
            playerCar = companyCar;
            AddFleetVehicle("caretaker", companyCar, PropertyId.RoadsideMotel);
            AddFleetVehicle("company-wagon", world.CompanyWagon, PropertyId.RoadsideMotel);
            AddFleetVehicle("company-covered", world.CoveredSedan, PropertyId.RoadsideMotel);
            int firstGuest = fleet.Count;
            world.RegisterGuestVehicles(fleet);
            for (int room = 0; firstGuest + room < fleet.Count; room++)
            {
                PlayerCar car = fleet[firstGuest + room];
                AttachVehicle(car, $"motel-guest-{room}", PropertyId.RoadsideMotel, room);
                if (!car.Record.positioned && (Service.ActiveRooms & (1 << room)) != 0)
                {
                    car.Record.visit = Service.GuestId(room);
                    car.Record.guest = $"{Service.StayGuest(room)} · {room + 101}";
                    car.Record.status = ParkingStatus.Parked;
                    car.Record.checkedIn = true;
                    car.Record.Capture(car);
                }
                car.gameObject.SetActive(car.Record.status != ParkingStatus.Free);
            }
            motelValet = new ValetLot(PropertyId.RoadsideMotel);
            world.BuildValetLot(motelValet);
            Physics.SyncTransforms();
        }

        private void InitializeRiversideFleet()
        {
            if (riversideValet != null) return;
            riversideValet = new ValetLot(PropertyId.BudgetHotel);
            world.BuildValetLot(riversideValet);
            var lot = riversideValet;
            AddFleetVehicle("riverside-company", world.CreateRegionalVehicle(ForestRegion.Hotel + new Vector3(-11, 0, -15),
                Quaternion.Euler(0, 180, 0), "Riverside company sedan", new Color32(73, 101, 85, 255)), lot.Property);
            Color32[] colors = { new(129, 70, 63, 255), new(89, 120, 125, 255), new(174, 152, 108, 255) };
            for (int i = 0; i < riversideGuests.Length; i++)
            {
                var car = world.CreateRegionalVehicle(lot.DropOff, lot.CurbHeading,
                    $"Riverside guest vehicle {i + 1}", colors[i % colors.Length]);
                riversideGuests[i] = car;
                AddFleetVehicle($"riverside-guest-{i}", car, lot.Property, i);
                car.gameObject.SetActive(car.Record.status != ParkingStatus.Free);
            }
        }

        private void AddFleetVehicle(string id, PlayerCar car, PropertyId property, int room = -1)
        {
            if (car == null) return;
            fleet.Add(car);
            AttachVehicle(car, id, property, room);
        }

        private static void AttachVehicle(PlayerCar car, string id, PropertyId property, int room)
        {
            car.Record = Campaign.Vehicle(id, property, room);
            if (car.Record.positioned)
                car.Relocate(car.Record.position, car.Record.heading);
            car.Headlights = car.Record.headlights;
            if (car.Record.uncovered) car.Uncover();
        }

        private void CheckpointFleet()
        {
            if (lan != null) return;
            foreach (PlayerCar car in fleet)
                if (car != null && car.gameObject.activeSelf)
                    car.Record.Capture(car);
        }

        private ValetLot LotFor(PlayerCar car) => car.Record.property switch
        {
            PropertyId.BudgetHotel => riversideValet,
            PropertyId.BusinessHotel => evergreenValet,
            _ => motelValet
        };

        private bool TickVehicleArrival(int room)
        {
            PlayerCar car = world.GuestVehicle(room);
            var record = car.Record;
            if (arrivalVehicle != car)
            {
                if (record.status != ParkingStatus.Free && record.visit != guestArrivalMinute)
                    return false;
                arrivalVehicle = car;
                if (record.status != ParkingStatus.Arriving)
                {
                    record.visit = guestArrivalMinute;
                    int booking = FindArrivalBooking(Service);
                    record.guest = booking >= 0 ? $"{Service.ReservationGuest(booking)} · {room + 101}" : $"Room {room + 101}";
                    record.wantsValet = Campaign.ValetPrice(motelValet.Property) == 0 || (room + Campaign.Day) % 3 != 2;
                    record.fee = Campaign.ValetPrice(motelValet.Property);
                    record.charged = record.checkedIn = record.late = false;
                    record.bay = -1;
                    record.status = ParkingStatus.Arriving;
                    car.gameObject.SetActive(true);
                    car.Relocate(motelValet.Approach, motelValet.CurbHeading);
                    record.Capture(car);
                    Physics.SyncTransforms();
                }
                car.Reserved = true;
                arrivalPlan = null;
                arrivalRetry = Time.time;
            }

            var parked = MotelWorld.GuestCarPose(room, 1);
            bool curbFree = car.ClearHull(motelValet.DropOff, motelValet.CurbHeading);
            Vector3 target = record.wantsValet && curbFree ? motelValet.DropOff : parked.Position;
            Quaternion heading = record.wantsValet && curbFree ? motelValet.CurbHeading : parked.Rotation;
            if (car.PilotDriving) return false;
            if (ValetLot.AtPose(car, motelValet.DropOff, motelValet.CurbHeading, .85f) ||
                ValetLot.AtPose(car, parked.Position, parked.Rotation, .85f))
            {
                record.wantsValet &= MotelWalker.Distance(car.Position, motelValet.DropOff) < 1f;
                record.status = record.wantsValet ? ParkingStatus.DropOff : ParkingStatus.Parked;
                record.requestedAt = Campaign.ClockMinute;
                record.Capture(car);
                car.Reserved = false;
                arrivalVehicle = null;
                arrivalPlan = null;
                return true;
            }

            if (Time.time < arrivalRetry) return false;
            arrivalPlan ??= new ParkingPilot(car, target, heading);
            arrivalPlan.Search();
            if (arrivalPlan.Route != null)
            {
                car.BeginPilot(arrivalPlan.Route);
                arrivalPlan = null;
            }
            else if (arrivalPlan.Failed)
            {
                arrivalPlan = null;
                arrivalRetry = Time.time + 2;
            }
            return false;
        }

        private void CancelVehicleArrival()
        {
            if (arrivalVehicle == null) return;
            arrivalVehicle.CancelPilot();
            arrivalVehicle.Reserved = false;
            arrivalVehicle.Record.status = ParkingStatus.Free;
            arrivalVehicle.gameObject.SetActive(false);
            arrivalVehicle = null;
            arrivalPlan = null;
        }

        private void UpdateFleet(float delta)
        {
            if (fleet.Count == 0 || caretaker == null) return;
            foreach (PlayerCar car in fleet)
                if (car != null)
                    car.Paused = showPause;
            if (showPause) return;
            if (Time.unscaledTime >= nextFleetCapture)
            {
                CheckpointFleet();
                nextFleetCapture = Time.unscaledTime + 1;
            }

            UpdateRiversideGuest();
            UpdateEvergreenArrivals();
            MotelService service = Service;
            foreach (PlayerCar car in fleet)
            {
                if (!car.gameObject.activeSelf || car.Record.room < 0) continue;
                VehicleRecord record = car.Record;
                if (record.property == PropertyId.RoadsideMotel)
                {
                    bool active = (service.ActiveRooms & (1 << record.room)) != 0;
                    if (active && !record.checkedIn)
                    {
                        record.checkedIn = true;
                        if (record.charged) Campaign.Motel.ApplyValetQuality(record.room, record.late);
                    }
                    if (!active && (record.status == ParkingStatus.Parked || record.status == ParkingStatus.DropOff))
                    {
                        if (record.checkedIn && record.wantsValet)
                            RequestRetrieval(record);
                        else if (record.checkedIn || record.visit > 0 &&
                            !service.HasDeskBooking(record.room, record.visit))
                        {
                            record.status = ParkingStatus.Departing;
                            record.requestedAt = Campaign.ClockMinute;
                        }
                    }
                    if (!active && record.checkedIn && record.status == ParkingStatus.RetrievalRequested &&
                        !car.Reserved && !car.Occupied && Campaign.ClockMinute - record.requestedAt >= 240)
                    {
                        Campaign.Motel.RecordValetDelay();
                        record.status = ParkingStatus.Departing;
                    }
                }
                else if (record.visit <= Campaign.Day && (record.status == ParkingStatus.DropOff || record.status == ParkingStatus.Parked))
                    RequestRetrieval(record);

                if (record.status == ParkingStatus.AtPickup && !car.Occupied && !car.Reserved &&
                    Campaign.ClockMinute - record.requestedAt > 22 &&
                    (record.property != PropertyId.RoadsideMotel || !record.checkedIn || (service.ActiveRooms & (1 << record.room)) == 0))
                {
                    record.status = ParkingStatus.Departing;
                    car.Reserved = true;
                }
                if (record.status == ParkingStatus.Departing && !car.Occupied && LotFor(car) is ValetLot departureLot)
                    TickDeparture(car, departureLot);
            }
            TickValetLot(motelValet, delta);
            TickValetLot(riversideValet, delta);
            TickValetLot(evergreenValet, delta);
        }

        private void TickDeparture(PlayerCar car, ValetLot lot)
        {
            Vector3 exit = lot.Approach + Vector3.back * 12f;
            Quaternion heading = Quaternion.Euler(0, 180, 0);
            if (car.PilotDriving) return;
            if (ValetLot.AtPose(car, exit, heading, .95f))
            {
                car.Record.status = ParkingStatus.Free;
                car.Record.positioned = false;
                car.Record.bay = -1;
                car.Reserved = false;
                car.gameObject.SetActive(false);
                trafficPlans.Remove(car);
                Campaign.Save();
                return;
            }
            car.Reserved = true;
            if (!trafficPlans.TryGetValue(car, out ParkingPilot plan))
                trafficPlans.Add(car, plan = new ParkingPilot(car, exit, heading));
            plan.Search(70);
            if (plan.Route != null)
            {
                car.BeginPilot(plan.Route);
                trafficPlans.Remove(car);
            }
            else if (plan.Failed)
            {
                car.Reserved = false;
                car.Record.status = ParkingStatus.AtPickup;
                car.Record.requestedAt = Campaign.ClockMinute;
                trafficPlans.Remove(car);
            }
        }

        private void UpdateRiversideGuest()
        {
            if (riversideValet == null || !riversideValet.InRange(caretaker.Position) || !Campaign.Owned(BudgetSlot)) return;
            var hotel = Campaign.Business(BudgetSlot);
            int carCount = Mathf.Min(riversideGuests.Length, Mathf.CeilToInt((hotel.arriving + hotel.occupied) / 3f));
            for (int i = 0; i < carCount; i++)
            {
                var car = riversideGuests[i];
                var record = car.Record;
                if (record.status != ParkingStatus.Free || record.visit == Campaign.Day + 1)
                    continue;
                if (!car.ClearHull(riversideValet.DropOff, riversideValet.CurbHeading))
                    return;

                record.visit = Campaign.Day + 1;
                record.guest = $"Riverside arriving party {i + 1}";
                int party = 0;
                foreach (var booking in Campaign.HotelReservations(PropertyId.BudgetHotel))
                {
                    if (booking.arrivalDay != Campaign.Day) continue;
                    if (party++ != i) continue;
                    record.guest = booking.guest;
                    break;
                }
                record.status = ParkingStatus.DropOff;
                record.wantsValet = true;
                record.fee = Campaign.ValetPrice(record.property);
                record.charged = record.late = false;
                record.bay = -1;
                record.requestedAt = Campaign.ClockMinute;
                car.gameObject.SetActive(true);
                car.Relocate(riversideValet.DropOff, riversideValet.CurbHeading);
                record.Capture(car);
                return;
            }
        }

        private static void RequestRetrieval(VehicleRecord record)
        {
            record.status = ParkingStatus.RetrievalRequested;
            record.requestedAt = Campaign.ClockMinute;
            record.late = false;
        }

        private void TickValetLot(ValetLot lot, float delta)
        {
            if (lot == null || !Campaign.Owned(CountyPortfolio.MapSlot(lot.Property))) return;
            int count = 0;
            bool onDuty = lot.Property == PropertyId.RoadsideMotel ||
                Campaign.HotelEmployeeOnDuty(CountyPortfolio.MapSlot(lot.Property), (int)StaffRole.Valet);
            int desired = onDuty && lot.InRange(caretaker.Position) ? Campaign.ValetStaff(lot.Property) : 0;
            bool shift = Campaign.ClockMinute % 1440 >= 6 * 60 && Campaign.ClockMinute % 1440 < 22 * 60;
            for (int i = valets.Count - 1; i >= 0; i--)
            {
                ValetWorker worker = valets[i];
                if (worker.Lot != lot) continue;
                if (count >= desired && worker.Vehicle == null && worker.Walker.Capsule.enabled)
                {
                    worker.Walker.Dispose();
                    valets.RemoveAt(i);
                    continue;
                }
                count++;
                TickValet(worker, shift && count <= desired, delta);
            }
            if (count < desired)
            {
                var walker = CreateServiceWalker("Bellhop", lot.Station + Vector3.right * (count * .65f));
                IgnoreActorCollision(caretaker, walker);
                foreach (ValetWorker worker in valets) IgnoreActorCollision(worker.Walker, walker);
                valets.Add(new ValetWorker { Walker = walker, Lot = lot });
            }
        }

        private void TickValet(ValetWorker worker, bool onShift, float delta)
        {
            var lot = worker.Lot;
            PlayerCar car = worker.Vehicle;
            if (car == null)
            {
                if (onShift && worker.Walker.Capsule.enabled && Time.time > worker.RetryAt)
                    car = FindValetJob(lot);
                if (car == null)
                {
                    if (worker.Walk.Count == 0 && Time.time > worker.RepathAt &&
                        MotelWalker.Distance(worker.Walker.Position, lot.Station) > .6f)
                    {
                        QueueValetWalk(worker, lot.Station);
                        worker.RepathAt = Time.time + 2f;
                    }
                    Drive(worker.Walker, worker.Walk, Vector3.zero, false, delta);
                    return;
                }
                if (car.Record.status == ParkingStatus.DropOff && !ReserveBay(car, lot)) return;
                car.Reserved = true;
                worker.Vehicle = car;
                worker.Phase = 0;
                worker.RejectedBays = 0;
                worker.RepathAt = 0;
                worker.At = Time.time;
                QueueValetWalk(worker, car.Doorway);
            }

            if (worker.Phase == 0)
            {
                Drive(worker.Walker, worker.Walk, Vector3.zero, true, delta);
                if (MotelWalker.Distance(worker.Walker.Position, car.Doorway) < .82f)
                {
                    worker.Walker.BeginBoarding();
                    car.OpenDoor(true);
                    worker.Phase = 1;
                    worker.At = Time.time;
                    worker.RepathAt = 0;
                }
                else if (Time.time - worker.At > 23)
                    ReleaseValet(worker, false);
                else if (worker.Walk.Count == 0 && Time.time > worker.RepathAt)
                {
                    QueueValetWalk(worker, car.Doorway);
                    worker.RepathAt = Time.time + 2f;
                }
                return;
            }

            worker.Walker.SetVehiclePose(car, delta);
            if (worker.Walker.SeatBlend < .99f) return;
            bool parking = car.Record.status == ParkingStatus.DropOff;
            Vector3 target = parking ? lot.Bays[car.Record.bay] : lot.Pickup;
            Quaternion facing = parking ? lot.BayHeading : lot.PickupHeading;
            if (worker.Phase == 2)
            {
                if (car.PilotDriving) return;
                if (ValetLot.AtPose(car, target, facing, .90f))
                    ReleaseValet(worker, true);
                else if (Time.time - worker.At > 45)
                    ReleaseValet(worker, false);
                else
                {
                    worker.Phase = 1;
                    worker.RepathAt = Time.time + .75f;
                }
                return;
            }

            if (Time.time - worker.At > 44)
            {
                ReleaseValet(worker, false);
                return;
            }
            if (Time.time < worker.RepathAt || !car.ClearHull(target, facing)) return;
            worker.Plan ??= new ParkingPilot(car, target, facing);
            worker.Plan.Search();
            if (worker.Plan.Route != null)
            {
                car.BeginPilot(worker.Plan.Route);
                worker.Phase = 2;
                worker.Plan = null;
            }
            else if (worker.Plan.Failed)
            {
                worker.Plan = null;
                if (parking)
                {
                    worker.RejectedBays |= 1 << car.Record.bay;
                    if (ReserveBay(car, lot, worker.RejectedBays)) return;
                }
                ReleaseValet(worker, false);
            }
        }

        private void QueueValetWalk(ValetWorker worker, Vector3 to)
        {
            ValetWalkRoute.Build(worker.Walk, worker.Walker.Position, to);
        }

        private PlayerCar FindValetJob(ValetLot lot)
        {
            PlayerCar selected = null;
            foreach (PlayerCar candidate in fleet)
            {
                if (candidate.Record.property != lot.Property || !candidate.Ready || !lot.InRange(candidate.Position)) continue;
                var status = candidate.Record.status;
                if (status != ParkingStatus.DropOff && status != ParkingStatus.RetrievalRequested) continue;
                if (status == ParkingStatus.RetrievalRequested && candidate.ClearHull(lot.Pickup, lot.PickupHeading))
                    return candidate;
                if (status == ParkingStatus.DropOff && selected == null)
                    selected = candidate;
            }
            return selected;
        }

        private bool ReserveBay(PlayerCar car, ValetLot lot, int excluded = 0)
        {
            for (int bay = 0; bay < lot.Bays.Length; bay++)
            {
                if ((excluded & (1 << bay)) != 0) continue;
                bool occupied = false;
                foreach (PlayerCar other in fleet)
                    if (other != car && other.gameObject.activeSelf && other.Record.property == lot.Property && other.Record.bay == bay)
                        occupied = true;
                if (occupied || !car.ClearHull(lot.Bays[bay], lot.BayHeading)) continue;
                car.Record.bay = bay;
                return true;
            }
            return false;
        }

        private void ReleaseValet(ValetWorker worker, bool success)
        {
            var car = worker.Vehicle;
            car.CancelPilot();
            if (worker.Phase != 0)
            {
                bool driverSide = car.ClearExit(car.ExitPoint(true));
                Vector3 exit = car.ExitPoint(driverSide);
                if (!driverSide && !car.ClearExit(exit)) return;
                car.OpenDoor(driverSide);
                worker.Walker.LeaveVehicle(exit, Quaternion.LookRotation(Vector3.ProjectOnPlane(exit - car.Position, Vector3.up)));
            }
            if (success)
                CompleteValetDrop(car, worker.Lot, car.Record.status == ParkingStatus.DropOff);
            else if (car.Record.status == ParkingStatus.DropOff)
                car.Record.bay = -1;
            car.Reserved = false;
            worker.Vehicle = null;
            worker.Plan = null;
            worker.Walk.Clear();
            worker.RetryAt = Time.time + (success ? 1 : 8);
        }

        private void CompleteValetDrop(PlayerCar car, ValetLot lot, bool parking)
        {
            var record = car.Record;
            record.Capture(car);
            record.status = parking ? ParkingStatus.Parked : ParkingStatus.AtPickup;
            Campaign.RecordValetService(record, parking);
            if (!parking)
            {
                record.requestedAt = Campaign.ClockMinute;
                record.bay = -1;
                Campaign.Save();
            }
            ShowVehicleHint(parking ? $"Valet parking complete · P{record.bay + 1:00}" : "Vehicle delivered to pickup.");
        }

        private void FinishManualValet(PlayerCar car)
        {
            if (car.Record == null || LotFor(car) is not ValetLot lot) return;
            if (car.Record.status == ParkingStatus.RetrievalRequested && ValetLot.AtPose(car, lot.Pickup, lot.PickupHeading, 1.1f))
                CompleteValetDrop(car, lot, false);
            if (car.Record.status != ParkingStatus.DropOff) return;
            for (int bay = 0; bay < lot.Bays.Length; bay++)
                if (lot.AtBay(car, bay))
                {
                    foreach (PlayerCar other in fleet)
                        if (other != car && other.gameObject.activeSelf && other.Record.property == lot.Property && other.Record.bay == bay)
                            return;
                    car.Record.bay = bay;
                    CompleteValetDrop(car, lot, true);
                    return;
                }
        }
        private ValetLot NearbyValetLot()
        {
            if (caretaker == null || Driving) return null;
            if (motelValet != null && MotelWalker.Distance(caretaker.Position, motelValet.Station) < 2.2f) return motelValet;
            if (riversideValet != null && MotelWalker.Distance(caretaker.Position, riversideValet.Station) < 2.2f) return riversideValet;
            if (evergreenValet != null && MotelWalker.Distance(caretaker.Position, evergreenValet.Station) < 2.2f) return evergreenValet;
            return null;
        }

        private bool TryValetStation()
        {
            ValetLot lot = NearbyValetLot();
            if (lot == null) return false;
            SetValetPanel(lot);
            return true;
        }

        private void SetValetPanel(ValetLot lot)
        {
            selectedValetLot = lot;
            valetPanel = lot != null;
            valetFeedback = null;
            valetScroll = Vector2.zero;
            walkRoute.Clear();
        }

        private void DrawValetWorldMarker(float scale)
        {
            ValetLot lot = NearbyValetLot();
            if (lot != null && DrawWorldButton(lot.Station + Vector3.up * 1.83f,
                $"{Binding(Control.Interact)} · Valet station", 144 * scale, scale))
                SetValetPanel(lot);
        }

        private void DrawValetPanel(Rect screen, float scale)
        {
            ValetLot lot = selectedValetLot;
            if (lot == null) return;
            Rect panel = DrawOverlay(screen, 397 * scale, scale, 540);
            float x = panel.x + 17 * scale, width = panel.width - 34 * scale, y = panel.y + 10 * scale;
            GUI.Label(new Rect(x, y, width, 40 * scale), "Valet service", title);
            int staff = Campaign.ValetStaff(lot.Property);
            var hotel = Campaign.Business(lot.Property);
            y += 42 * scale;
            GUI.Label(new Rect(x, y, width, 24 * scale),
                $"{staff} staff · 06:00–22:00 · {hotel.valetJobs} jobs · {hotel.valetLate} late", detail);
            y += 28 * scale;
            float half = (width - 6 * scale) * .5f;
            if (staff < (lot.Property == PropertyId.RoadsideMotel ? 1 : 3) &&
                DrawButton(new Rect(x, y, half, 29 * scale), "Hire valet · $55"))
                valetFeedback = Campaign.AddValet(lot.Property) ? "Valet hired · $25 per day." : "Check ownership and operating cash.";
            if (staff > 0 && DrawButton(new Rect(x + half + 6 * scale, y, half, 29 * scale), "Dismiss valet"))
            {
                Campaign.DismissValet(lot.Property);
                valetFeedback = "The valet will finish the current vehicle.";
            }
            y += 35 * scale;
            int price = Campaign.ValetPrice(lot.Property);
            GUI.Label(new Rect(x, y, width * .45f, 27 * scale), price == 0 ? "Complimentary parking" : $"Parking fee · ${price}", label);
            if (DrawButton(new Rect(x + width * .48f, y, 48 * scale, 26 * scale), "− $5"))
                Campaign.SetValetPrice(lot.Property, price - 5);
            if (DrawButton(new Rect(x + width * .48f + 54 * scale, y, 48 * scale, 26 * scale), "+ $5"))
                Campaign.SetValetPrice(lot.Property, price + 5);
            y += 31 * scale;
            GUI.Label(new Rect(x, y, width, 31 * scale), valetFeedback ??
                "Drive drop-offs into a numbered bay. Return requested cars to pickup.", label);
            y += 33 * scale;
            int count = 0;
            foreach (PlayerCar car in fleet)
                if (car.Record.property == lot.Property && car.gameObject.activeSelf && car.Record.room >= 0) count++;
            var area = new Rect(x, y, width, 138 * scale);
            valetScroll = GUI.BeginScrollView(area, valetScroll,
                new Rect(0, 0, width - 18 * scale, Mathf.Max(area.height, count * 32 * scale)));
            float row = 0;
            foreach (PlayerCar car in fleet)
            {
                VehicleRecord record = car.Record;
                if (record.property != lot.Property || record.room < 0 || !car.gameObject.activeSelf) continue;
                string status = record.status switch
                {
                    ParkingStatus.DropOff => "Waiting for parking",
                    ParkingStatus.Parked => record.bay >= 0 ? $"Parked · P{record.bay + 1:00}" : "Parked",
                    ParkingStatus.RetrievalRequested => "Pickup requested",
                    ParkingStatus.AtPickup => "Ready at pickup",
                    _ => "Arriving"
                };
                GUI.Label(new Rect(0, row, width - 126 * scale, 29 * scale), $"{record.guest} · {status}", detail);
                if (record.status == ParkingStatus.Parked && car.Ready &&
                    DrawButton(new Rect(width - 122 * scale, row + 1 * scale, 102 * scale, 27 * scale), "Request car"))
                {
                    RequestRetrieval(record);
                    Campaign.Save();
                }
                row += 32 * scale;
            }
            GUI.EndScrollView();
            if (DrawButton(new Rect(x, panel.yMax - 39 * scale, width, 28 * scale), "Close"))
                SetValetPanel(null);
        }
    }
}
