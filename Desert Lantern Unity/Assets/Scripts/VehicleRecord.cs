using System;
using UnityEngine;

namespace DesertLantern
{
    internal enum ParkingStatus { Free, Arriving, DropOff, Parked, RetrievalRequested, AtPickup, Departing }

    [Serializable]
    internal sealed class VehicleRecord
    {
        public string id, guest;
        public PropertyId property;
        public int room = -1, visit, fee, requestedAt, bay = -1;
        public ParkingStatus status;
        public bool positioned, headlights, wantsValet, charged, late, uncovered, checkedIn;
        public Vector3 position;
        public Quaternion heading = Quaternion.identity;

        public void Capture(PlayerCar car)
        {
            positioned = true;
            position = car.Position;
            heading = car.Heading;
            headlights = car.Headlights;
        }
    }

    internal sealed partial class CountyPortfolio
    {
        public VehicleRecord Vehicle(string id, PropertyId property, int room = -1)
        {
            save.vehicles ??= new();
            foreach (var item in save.vehicles)
                if (item.id == id)
                    return item;
            var record = new VehicleRecord { id = id, property = property, room = room };
            save.vehicles.Add(record);
            return record;
        }

        public int ValetPrice(PropertyId property) => Business(property).valetPrice;
        public void SetValetPrice(PropertyId property, int price)
        {
            Business(property).valetPrice = Math.Clamp(price, 0, 25);
            Save();
        }

        public int ValetStaff(PropertyId property)
        {
            var hotel = Business(property);
            int count = HasEmployee(MapSlot(property), (int)StaffRole.Valet) ? 1 : 0;
            return count == 0 ? 0 : 1 + hotel.extraValets;
        }

        public bool AddValet(PropertyId property)
        {
            int slot = MapSlot(property);
            if (slot < 0 || !Owned(slot)) return false;
            if (!HasEmployee(slot, (int)StaffRole.Valet)) return ToggleEmployee(slot, (int)StaffRole.Valet);
            var hotel = Business(property);
            if (property == PropertyId.RoadsideMotel || hotel.extraValets >= 2 ||
                !Spend(hotel, Account.Payroll, HireCost, "Additional valet hired"))
                return false;
            hotel.extraValets++;
            Save();
            return true;
        }

        public void DismissValet(PropertyId property)
        {
            var hotel = Business(property);
            if (hotel.extraValets > 0)
            {
                hotel.extraValets--;
                Save();
            }
            else if (HasEmployee(MapSlot(property), (int)StaffRole.Valet))
                ToggleEmployee(MapSlot(property), (int)StaffRole.Valet);
        }

        public void RecordValetService(VehicleRecord record, bool parked)
        {
            var hotel = Business(record.property);
            record.late |= ClockMinute - record.requestedAt >= 90;
            hotel.valetJobs++;
            if (record.late) hotel.valetLate++;
            if (parked && !record.charged)
            {
                record.charged = true;
                if (record.property == PropertyId.RoadsideMotel)
                    Motel.RecordValetFee(record.fee, record.room, record.late);
                else
                    PostHotel(hotel, Account.ServiceRevenue, record.fee, "Valet parking");
            }
            if (!parked && record.late)
            {
                if (record.property == PropertyId.RoadsideMotel)
                    Motel.RecordValetDelay();
                else
                    hotel.reputation = Math.Max(0, hotel.reputation - 1);
            }
            Save();
        }
    }

    internal partial struct MotelService
    {
        internal void RecordValetFee(int fee, int room, bool late)
        {
            if (fee > 0) Post(Account.ServiceRevenue, fee);
            ApplyValetQuality(room, late);
            if (late) RecordValetDelay();
        }

        internal void ApplyValetQuality(int room, bool late)
        {
            if (room >= 0 && room < RoomCapacity && (ActiveRooms & (1 << room)) != 0)
                stayQuality[room] = (byte)Math.Clamp(stayQuality[room] + (late ? -7 : 4), 0, 100);
        }

        internal void RecordValetDelay() => reputation = Math.Max(0, reputation - 1);
    }
}
