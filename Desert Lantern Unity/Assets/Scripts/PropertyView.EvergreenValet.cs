using UnityEngine;
using static DesertLantern.EvergreenLayout;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private readonly PlayerCar[] lodgeVehicles = new PlayerCar[8];
        private PlayerCar lodgeArrival;
        private ParkingPilot lodgeArrivalPlanner;
        private PlayerCar lodgeWalkingVehicle;
        private float lodgeArrivalRetry;

        private void InitializeEvergreenFleet()
        {
            if (evergreenValet != null) return;
            evergreenValet = new ValetLot(PropertyId.BusinessHotel);
            world.BuildValetLot(evergreenValet);
            AddFleetVehicle("evergreen-company", world.CreateRegionalVehicle(Origin + new Vector3(21, 0, -19.8f),
                Quaternion.Euler(0, 180, 0), "Evergreen company sedan", new Color32(68, 92, 86, 255)), PropertyId.BusinessHotel);
            Color32[] colors = { new(89, 116, 124, 255), new(133, 73, 60, 255), new(173, 158, 125, 255) };
            for (int i = 0; i < lodgeVehicles.Length; i++)
            {
                PlayerCar car = world.CreateRegionalVehicle(evergreenValet.Approach, evergreenValet.CurbHeading,
                    $"Evergreen guest vehicle {i + 1}", colors[i % colors.Length]);
                lodgeVehicles[i] = car;
                AddFleetVehicle($"evergreen-guest-{i}", car, PropertyId.BusinessHotel, i);
                car.gameObject.SetActive(car.Record.status != ParkingStatus.Free);
            }
        }

        private PlayerCar FindLodgeGuestCar()
        {
            foreach (PlayerCar car in lodgeVehicles)
            {
                if (car == null || !car.gameObject.activeSelf || car.Record.checkedIn || car == lodgeWalkingVehicle)
                    continue;
                if (car.Record.status is ParkingStatus.DropOff or ParkingStatus.Parked)
                {
                    lodgeWalkingVehicle = car;
                    return car;
                }
            }
            return null;
        }

        private void UpdateEvergreenArrivals()
        {
            var lot = evergreenValet;
            if (lot == null || !lot.InRange(caretaker.Position) || !Campaign.Owned(EvergreenSlot)) return;
            if (lodgeArrival == null)
            {
                var hotel = Campaign.Evergreen();
                if (hotel.arriving <= 0) return;
                int count = Mathf.Min(lodgeVehicles.Length, Mathf.CeilToInt((hotel.arriving + hotel.occupied) / 4f));
                for (int i = 0; i < count; i++)
                {
                    PlayerCar car = lodgeVehicles[i];
                    var record = car.Record;
                    if (record.status == ParkingStatus.Arriving)
                    {
                        lodgeArrival = car;
                        car.Reserved = true;
                        break;
                    }
                    if (record.status != ParkingStatus.Free || record.visit == Campaign.Day + 1 ||
                        !car.ClearHull(lot.Approach, lot.CurbHeading) || !car.ClearHull(lot.DropOff, lot.CurbHeading)) continue;
                    record.visit = Campaign.Day + 1;
                    record.status = ParkingStatus.Arriving;
                    record.checkedIn = record.charged = record.late = false;
                    record.wantsValet = true;
                    record.fee = Campaign.ValetPrice(record.property);
                    record.bay = -1;
                    record.guest = $"Evergreen arrival {i + 1}";
                    int party = 0;
                    foreach (var booking in Campaign.HotelReservations(PropertyId.BusinessHotel))
                    {
                        if (booking.arrivalDay != Campaign.Day || party++ != i) continue;
                        record.guest = booking.guest;
                        break;
                    }
                    car.gameObject.SetActive(true);
                    car.Relocate(lot.Approach, lot.CurbHeading);
                    record.Capture(car);
                    car.Reserved = true;
                    lodgeArrival = car;
                    Physics.SyncTransforms();
                    break;
                }
                if (lodgeArrival == null) return;
                lodgeArrivalPlanner = null;
                lodgeArrivalRetry = 0;
            }
            if (lodgeArrival.PilotDriving || Time.time < lodgeArrivalRetry) return;
            if (ValetLot.AtPose(lodgeArrival, lot.DropOff, lot.CurbHeading, .84f))
            {
                lodgeArrival.Record.status = ParkingStatus.DropOff;
                lodgeArrival.Record.requestedAt = Campaign.ClockMinute;
                lodgeArrival.Record.Capture(lodgeArrival);
                lodgeArrival.Reserved = false;
                lodgeArrival = null;
                lodgeArrivalPlanner = null;
                return;
            }
            if (!lodgeArrival.ClearHull(lot.DropOff, lot.CurbHeading)) return;
            lodgeArrivalPlanner ??= new ParkingPilot(lodgeArrival, lot.DropOff, lot.CurbHeading);
            lodgeArrivalPlanner.Search();
            if (lodgeArrivalPlanner.Route != null)
            {
                lodgeArrival.BeginPilot(lodgeArrivalPlanner.Route);
                lodgeArrivalPlanner = null;
            }
            else if (lodgeArrivalPlanner.Failed)
            {
                lodgeArrivalPlanner = null;
                lodgeArrivalRetry = Time.time + 1.5f;
            }
        }
    }
}
