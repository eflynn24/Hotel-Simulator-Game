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

        internal static bool HasPhysicalRooms(PropertyId property) =>
            property is PropertyId.BudgetHotel or PropertyId.BusinessHotel or PropertyId.LuxuryHotel;
        internal static int RoomCategoryCount(PropertyId property) =>
            property is PropertyId.BusinessHotel or PropertyId.LuxuryHotel ? 4 : 3;
        internal static int PhysicalRoomCount(PropertyId property) =>
            property == PropertyId.BusinessHotel ? EvergreenLayout.RoomCount : property == PropertyId.LuxuryHotel ? UpscaleHotelLayout.RoomCount : RiversideHotelLayout.RoomCount;
        internal static int RoomTier(PropertyId property, int room) =>
            property == PropertyId.BusinessHotel ? EvergreenLayout.Tier(room) : property == PropertyId.LuxuryHotel ? UpscaleHotelLayout.Tier(room) : RiversideHotelLayout.Tier(room);
        internal static int RoomRate(PropertyId property, int room) =>
            property == PropertyId.BusinessHotel ? EvergreenLayout.Rate(room) : property == PropertyId.LuxuryHotel ? UpscaleHotelLayout.Rate(room) : RiversideHotelLayout.NightlyRate(room);
        internal static string RoomCategoryName(PropertyId property, int category) =>
            property == PropertyId.BusinessHotel ? EvergreenLayout.Category(category) : property == PropertyId.LuxuryHotel ? UpscaleHotelLayout.Category(category) : RiversideHotelLayout.CategoryName(category);

        internal static int RoomCategoryCapacity(PropertyId property, int category)
        {
            int count = PhysicalRoomCount(property);
            if (category == 0) return count;
            int capacity = 0;
            for (int room = 0; room < count; room++)
                if (RoomTier(property, room) + 1 == category) capacity++;
            return capacity;
        }

        // Older saves only store room totals. Assign those totals to physical rooms once.
        private static HotelRoom[] RoomLedger(Hotel hotel)
        {
            if (!HasPhysicalRooms(hotel.propertyId))
                return null;
            if (hotel.rooms?.Length == PhysicalRoomCount(hotel.propertyId))
                return hotel.rooms;
            hotel.rooms = new HotelRoom[PhysicalRoomCount(hotel.propertyId)];
            int occupied = hotel.occupied, prepared = hotel.prepared;
            foreach (int room in PhysicalRoomOrder(hotel.propertyId))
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

        private static readonly int[] RiversideRoomOrder = BuildRoomOrder(PropertyId.BudgetHotel);
        private static readonly int[] EvergreenRoomOrder = BuildRoomOrder(PropertyId.BusinessHotel);
        private static readonly int[] UpscaleRoomOrder = BuildRoomOrder(PropertyId.LuxuryHotel);

        private static int[] PhysicalRoomOrder(PropertyId property) =>
            property == PropertyId.BusinessHotel ? EvergreenRoomOrder : property == PropertyId.LuxuryHotel ? UpscaleRoomOrder : RiversideRoomOrder;

        private static int[] BuildRoomOrder(PropertyId property)
        {
            var rooms = new int[PhysicalRoomCount(property)];
            for (int room = 0; room < rooms.Length; room++) rooms[room] = room;
            Array.Sort(rooms, (a, b) =>
            {
                int tier = RoomTier(property, a).CompareTo(RoomTier(property, b));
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

        public HotelRoom RiversideRoom(int room) => PhysicalRoom(PropertyId.BudgetHotel, room);
        public HotelRoom PhysicalRoom(PropertyId property, int room) => RoomLedger(Business(property))[room];
        public bool PreparePhysicalRoom(PropertyId property, int room) =>
            Owned(MapSlot(property)) && PrepareRooms(MapSlot(property), room);

        public bool PrepareRiversideRoom(int room)
        {
            int property = MapSlot(PropertyId.BudgetHotel);
            return Owned(property) && PrepareRooms(property, room);
        }

        public bool CheckOutRiversideRoom(int room) => CheckOutPhysicalRoom(PropertyId.BudgetHotel, room);

        public bool CheckOutPhysicalRoom(PropertyId property, int room)
        {
            var hotel = Business(property);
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
                RequestHotelPickup(hotel, guest);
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

        private void RequestHotelPickup(Hotel hotel, string guest)
        {
            foreach (var room in hotel.rooms)
                if (room.state == RoomState.Occupied && room.guest == guest)
                    return;
            foreach (var vehicle in save.vehicles)
            {
                if (vehicle.property != hotel.propertyId || vehicle.guest != guest ||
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
            if (ledger == null || room < 0 || room >= ledger.Length || !ledger[room].requested || hotel.stock <= 0) return false;
            ledger[room].requested = false;
            hotel.stock--;
            hotel.serviceRequests = Math.Max(0, hotel.serviceRequests - 1);
            hotel.servedRequests++;
            return true;
        }

        private int CheckInPhysicalHotel(Hotel hotel, out int revenue)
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
                for (int requested = RoomCategoryCount(hotel.propertyId); requested >= 0; requested--)
                    foreach (var booking in hotel.reservations)
                    {
                        if (booking.arrivalDay != Day || booking.category != requested)
                            continue;
                        while (booking.checkedIn < booking.rooms && admitted < hotel.arriving)
                        {
                            int rate = AssignPhysicalRoom(hotel.propertyId, rooms, booking.guest, booking.category, hotel.suiteLevel, (admitted & 1) == 0);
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
                int rate = AssignPhysicalRoom(hotel.propertyId, rooms, guest, 0, hotel.suiteLevel, (admitted & 1) == 0);
                if (rate == 0)
                    break;
                revenue += rate;
                admitted++;
            }
            return admitted;
        }

        private static int AssignPhysicalRoom(PropertyId property, HotelRoom[] rooms, string guest, int category, int suiteLevel, bool requested)
        {
            foreach (int room in PhysicalRoomOrder(property))
            {
                if (rooms[room].state != RoomState.Ready || category != 0 && category != RoomTier(property, room) + 1)
                    continue;
                rooms[room].state = RoomState.Occupied;
                rooms[room].guest = guest;
                rooms[room].requested = requested;
                return RoomRate(property, room) + suiteLevel * 12;
            }
            return 0;
        }
    }
}
