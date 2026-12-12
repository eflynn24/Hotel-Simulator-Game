using System;

namespace DesertLantern
{
    internal enum HotelFacilityAction { Breakfast = 25, CleanPublicAreas, Vending, Pool, Fitness, Meeting, PrepareMeeting = 31, UpgradeLodge = 32 }

    internal sealed partial class CountyPortfolio
    {
        internal enum HotelShift { AllDay, Morning, Evening }

        // Facility operations work against the property's saved business record. Future properties
        // opt in to the same service plan without creating a second inventory or payroll.
        private sealed class HotelFacilities
        {
            public static readonly HotelFacilities Continental = new();
            public const int BreakfastOpen = 6 * 60, BreakfastClose = 11 * 60;
            public const int PortionsPerPack = 4, BuffetCapacity = 32, VendingCapacity = 12;
        }

        private static HotelFacilities Facilities(int property) =>
            HasPhysicalRooms(Offers[property].Id) ? HotelFacilities.Continental : null;

        public bool SupportsHotelFacilities(int property) => property >= 0 && Facilities(property) != null;

        public bool RoleAvailable(int property, int role) =>
            role != (int)StaffRole.BreakfastAttendant || SupportsHotelFacilities(property);

        public int RoleCount(int property) => StaffRoles.Length + (SupportsHotelFacilities(property) ? 1 : 0);
        public static string RoleName(int role) => role == (int)StaffRole.BreakfastAttendant ? "Breakfast attendant" : StaffRoles[role];
        public static string RoleName(int role, int property) => Offers[property].Id == PropertyId.BusinessHotel && role == (int)StaffRole.Manager
            ? "General manager" : RoleName(role);
        public static string RoleDuty(int role) => role == (int)StaffRole.BreakfastAttendant
            ? "Prepares and restocks the continental buffet" : Duties[role];

        public HotelShift Shift(int property, int role)
        {
            if (!SupportsHotelFacilities(property)) return HotelShift.AllDay;
            var shifts = Business(property).hotelShifts;
            return shifts != null && role < shifts.Length ? shifts[role] : HotelShift.AllDay;
        }

        public void ChangeShift(int property, int role)
        {
            if (TutorialInProgress)
                return;
            if (!SupportsHotelFacilities(property) || !RoleAvailable(property, role) || !HasEmployee(property, role))
                return;
            Hotel hotel = Business(property);
            HotelShift current = Shift(property, role);
            int roleCount = RoleCount(property);
            if (hotel.hotelShifts?.Length != roleCount)
                Array.Resize(ref hotel.hotelShifts, roleCount);
            hotel.hotelShifts[role] = (HotelShift)(((int)current + 1) % 3);
            Save();
        }

        public bool HotelEmployeeOnDuty(int property, int role)
        {
            if (!HasEmployee(property, role)) return false;
            int minute = ClockMinute % MotelService.MinutesPerDay;
            return Shift(property, role) switch
            {
                HotelShift.Morning => minute >= 6 * 60 && minute < 14 * 60,
                HotelShift.Evening => minute >= 14 * 60 && minute < 22 * 60,
                _ => true
            };
        }

        private bool RunFacility(int property, HotelFacilityAction action)
        {
            if (!Owned(property) || Facilities(property) == null) return false;
            Hotel hotel = Business(property);
            return action switch
            {
                HotelFacilityAction.Breakfast => StockBreakfast(hotel),
                HotelFacilityAction.CleanPublicAreas => CleanPublicRooms(hotel),
                HotelFacilityAction.Vending => ServiceVending(hotel),
                _ => false
            };
        }

        private bool StockBreakfast(Hotel hotel)
        {
            int capacity = hotel.propertyId == PropertyId.BusinessHotel ? 56 : HotelFacilities.BuffetCapacity;
            int minute = ClockMinute % MotelService.MinutesPerDay;
            if (minute < HotelFacilities.BreakfastOpen || minute >= HotelFacilities.BreakfastClose ||
                hotel.stock < 1 || hotel.breakfast >= capacity)
                return false;
            int packs = Math.Min(hotel.stock,
                (capacity - hotel.breakfast + HotelFacilities.PortionsPerPack - 1)
                / HotelFacilities.PortionsPerPack);
            int wanted = Math.Max(1, hotel.breakfastDemand - hotel.breakfastServed - hotel.breakfast);
            int targetPacks = Math.Max(2, (wanted + HotelFacilities.PortionsPerPack - 1) / HotelFacilities.PortionsPerPack);
            packs = Math.Min(packs, targetPacks);
            if (packs == 0) return false;
            hotel.stock -= packs;
            hotel.breakfast = Math.Min(capacity,
                hotel.breakfast + packs * HotelFacilities.PortionsPerPack);
            return true;
        }

        private static bool CleanPublicRooms(Hotel hotel)
        {
            if (hotel.publicSoil <= 0 || hotel.stock <= 0) return false;
            hotel.publicSoil = 0;
            hotel.stock--;
            return true;
        }

        private bool ServiceVending(Hotel hotel)
        {
            bool repaired = hotel.vendingWear >= 3 && Spend(hotel, Account.Maintenance, 14, "Vending and ice dispenser service");
            if (repaired) hotel.vendingWear = 0;
            int packs = Math.Min(hotel.stock, (HotelFacilities.VendingCapacity - hotel.vendingStock + 3) / 4);
            if (packs <= 0) return repaired;
            hotel.stock -= packs;
            hotel.vendingStock = Math.Min(HotelFacilities.VendingCapacity, hotel.vendingStock + packs * 4);
            return true;
        }

        private void SettleHotelFacilities(int property)
        {
            if (Facilities(property) == null) return;
            Hotel hotel = Business(property);
            int experience = (hotel.breakfastDemand > 0 && hotel.breakfastServed < (hotel.breakfastDemand + 1) / 2 ? -1 : 0)
                + (hotel.publicSoil >= 5 ? -1 : 0)
                + (hotel.breakfastServed > 0 && hotel.breakfastServed == hotel.breakfastDemand ? 1 : 0);
            hotel.reputation = Math.Clamp(hotel.reputation + experience, 0, 100);
            hotel.breakfastDemand = hotel.occupied;
            hotel.breakfastServed = hotel.breakfast = 0;
            hotel.publicSoil = Math.Min(8, hotel.publicSoil + 1 + hotel.occupied / 5);
        }

        private void AdvanceHotelFacilities(int property)
        {
            if (Facilities(property) == null) return;
            Hotel hotel = Business(property);
            int minute = ClockMinute % MotelService.MinutesPerDay;
            if (minute >= HotelFacilities.BreakfastOpen && minute < HotelFacilities.BreakfastClose)
            {
                if (hotel.breakfast < 4 && hotel.breakfastDemand > hotel.breakfastServed &&
                    HotelEmployeeOnDuty(property, (int)StaffRole.BreakfastAttendant))
                    StockBreakfast(hotel);
                int served = Math.Min(6, Math.Min(hotel.breakfast, hotel.breakfastDemand - hotel.breakfastServed));
                if (served > 0)
                {
                    hotel.breakfast -= served;
                    hotel.breakfastServed += served;
                    hotel.publicSoil = Math.Min(8, hotel.publicSoil + 1);
                }
            }
            if (hotel.publicSoil >= 3 && HotelEmployeeOnDuty(property, (int)StaffRole.Housekeeper))
                CleanPublicRooms(hotel);
            if (hotel.vendingStock <= 3 || hotel.vendingWear >= 3)
                if (HotelEmployeeOnDuty(property, (int)StaffRole.Technician))
                    ServiceVending(hotel);
            if (hotel.vendingStock > 0 && hotel.vendingWear < 6 && hotel.occupied > 0 && minute % 120 == 0)
            {
                int sold = Math.Min(hotel.vendingStock, Math.Max(1, hotel.occupied / 6));
                hotel.vendingStock -= sold;
                hotel.vendingWear++;
                PostHotel(hotel, Account.ServiceRevenue, sold * 3, "Vending sales");
            }
        }
    }
}
