using System;

namespace DesertLantern
{
    internal sealed partial class CountyPortfolio
    {
        internal enum RoomState { Dirty, Ready, Occupied }

        [Serializable]
        internal sealed class HotelRoom
        {
            public RoomState state;
            public string guest;
            public bool requested;
        }

        // Older saves only store room totals. Assign those totals to physical rooms once.
        private static HotelRoom[] RoomLedger(Hotel hotel)
        {
            if (hotel.propertyId != PropertyId.BudgetHotel)
                return null;
            if (hotel.rooms?.Length == RiversideHotelLayout.RoomCount)
                return hotel.rooms;
            hotel.rooms = new HotelRoom[RiversideHotelLayout.RoomCount];
            int occupied = hotel.occupied, prepared = hotel.prepared;
            foreach (int room in RiversideRoomOrder)
            {
                RoomState state = RoomState.Dirty;
                if (occupied > 0)
                {
                    state = RoomState.Occupied;
                    occupied--;
                }
                else if (prepared > 0)
                {
                    state = RoomState.Ready;
                    prepared--;
                }
                hotel.rooms[room] = new HotelRoom { state = state };
            }
            return hotel.rooms;
        }

        private static readonly int[] RiversideRoomOrder = BuildRiversideRoomOrder();

        private static int[] BuildRiversideRoomOrder()
        {
            var rooms = new int[RiversideHotelLayout.RoomCount];
            for (int room = 0; room < rooms.Length; room++)
                rooms[room] = room;
            Array.Sort(rooms, (a, b) =>
            {
                int tier = RiversideHotelLayout.Tier(a).CompareTo(RiversideHotelLayout.Tier(b));
                return tier != 0 ? tier : a.CompareTo(b);
            });
            return rooms;
        }

        private void RelocateRiversideVehicleRecords()
        {
            if (save.riversideSiteRelocated)
                return;
            save.riversideSiteRelocated = true;
            if (save.vehicles == null)
                return;
            var oldSite = new UnityEngine.Vector3(1740, 1.15f, -32);
            foreach (VehicleRecord vehicle in save.vehicles)
            {
                if (vehicle.property != PropertyId.BudgetHotel || !vehicle.positioned)
                    continue;
                var local = vehicle.position - oldSite;
                if (Math.Abs(local.x) <= 19 && local.z >= -32 && local.z <= -5)
                    vehicle.position = ForestRegion.Hotel + local;
            }
        }

        public HotelRoom RiversideRoom(int room) => RoomLedger(Business(PropertyId.BudgetHotel))[room];

        public bool PrepareRiversideRoom(int room)
        {
            int property = MapSlot(PropertyId.BudgetHotel);
            return Owned(property) && PrepareRooms(property, room);
        }

        public bool CheckOutRiversideRoom(int room)
        {
            var hotel = Business(PropertyId.BudgetHotel);
            if (!hotel.owned)
                return false;
            var occupant = RoomLedger(hotel)[room];
            if (occupant.state != RoomState.Occupied)
                return false;

            string guest = occupant.guest;
            occupant.state = RoomState.Dirty;
            occupant.guest = null;
            if (occupant.requested) hotel.serviceRequests = Math.Max(0, hotel.serviceRequests - 1);
            occupant.requested = false;
            hotel.occupied--;
            hotel.completed++;
            hotel.dirtyLinen++;
            hotel.condition = Math.Max(0, hotel.condition - 1);
            if (!string.IsNullOrEmpty(guest))
                RequestRiversidePickup(hotel, guest);
            return true;
        }

        private static void ReleaseHotelRooms(Hotel hotel)
        {
            var rooms = RoomLedger(hotel);
            if (rooms == null)
                return;
            foreach (HotelRoom room in rooms)
            {
                if (room.state != RoomState.Occupied)
                    continue;
                room.state = RoomState.Dirty;
                room.guest = null;
                room.requested = false;
            }
        }

        private void RequestRiversidePickup(Hotel hotel, string guest)
        {
            foreach (var room in hotel.rooms)
                if (room.state == RoomState.Occupied && room.guest == guest)
                    return;
            foreach (var vehicle in save.vehicles)
            {
                if (vehicle.property != PropertyId.BudgetHotel || vehicle.guest != guest ||
                    (vehicle.status != ParkingStatus.Parked && vehicle.status != ParkingStatus.DropOff))
                    continue;
                vehicle.status = ParkingStatus.RetrievalRequested;
                vehicle.requestedAt = ClockMinute;
                vehicle.late = false;
            }
        }

        public bool ServeHotelRoomRequest(int property, int room)
        {
            if (!Owned(property)) return false;
            var hotel = Business(property);
            var ledger = RoomLedger(hotel);
            if (ledger == null || !ledger[room].requested || hotel.stock <= 0) return false;
            ledger[room].requested = false;
            hotel.stock--;
            hotel.serviceRequests = Math.Max(0, hotel.serviceRequests - 1);
            hotel.servedRequests++;
            return true;
        }

        private int CheckInRiverside(Hotel hotel, out int revenue)
        {
            var rooms = RoomLedger(hotel);
            revenue = 0;
            int admitted = 0, reserved = 0;
            if (hotel.reservations != null)
            {
                foreach (var booking in hotel.reservations)
                    if (booking.arrivalDay == Day)
                        reserved += booking.rooms - booking.checkedIn;

                // Fill specific categories before flexible bookings and walk-ins.
                for (int requested = 3; requested >= 0; requested--)
                    foreach (var booking in hotel.reservations)
                    {
                        if (booking.arrivalDay != Day || booking.category != requested)
                            continue;
                        while (booking.checkedIn < booking.rooms && admitted < hotel.arriving)
                        {
                            int rate = AssignRiversideRoom(rooms, booking.guest, booking.category, hotel.suiteLevel, (admitted & 1) == 0);
                            if (rate == 0)
                                break;
                            revenue += rate;
                            booking.checkedIn++;
                            admitted++;
                        }
                    }
            }
            int walkIns = Math.Max(0, hotel.arriving - reserved);
            for (int i = 0; i < walkIns; i++)
            {
                string guest = $"Walk-in · D{Day + 1} · {hotel.completed + hotel.occupied + admitted + 1:00}";
                int rate = AssignRiversideRoom(rooms, guest, 0, hotel.suiteLevel, (admitted & 1) == 0);
                if (rate == 0)
                    break;
                revenue += rate;
                admitted++;
            }
            return admitted;
        }

        private static int AssignRiversideRoom(HotelRoom[] rooms, string guest, int category, int suiteLevel, bool requested)
        {
            foreach (int room in RiversideRoomOrder)
            {
                if (rooms[room].state != RoomState.Ready || category != 0 && category != RiversideHotelLayout.Tier(room) + 1)
                    continue;
                rooms[room].state = RoomState.Occupied;
                rooms[room].guest = guest;
                rooms[room].requested = requested;
                return RiversideHotelLayout.NightlyRate(room) + suiteLevel * 12;
            }
            return 0;
        }
    }
}
