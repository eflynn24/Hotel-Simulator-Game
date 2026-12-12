using System;

namespace DesertLantern
{
    internal sealed partial class CountyPortfolio
    {
        private const int LodgeMinimumWater = 55, LodgeMinimumFitness = 45;
        private static int LodgeSlot => MapSlot(PropertyId.BusinessHotel);

        internal Hotel Evergreen()
        {
            var hotel = Business(PropertyId.BusinessHotel);
            if (!hotel.lodgeInitialized)
            {
                hotel.lodgeInitialized = true;
                hotel.poolQuality = hotel.fitnessCondition = 90;
                hotel.poolTowels = 18;
            }
            return hotel;
        }

        internal bool LodgeAction(int action)
        {
            var hotel = Evergreen();
            if (!hotel.owned) return false;
            switch (action)
            {
                case 28:
                    if (hotel.stock < 2 || (hotel.poolQuality >= 98 && hotel.poolTowels >= 24)) return false;
                    hotel.stock -= 2;
                    hotel.poolQuality = 100;
                    hotel.poolTowels = 24;
                    return true;
                case 29:
                    if (hotel.fitnessCondition >= 98 || !Spend(hotel, Account.Maintenance, 18, "Fitness equipment inspection"))
                        return false;
                    hotel.fitnessCondition = 100;
                    return true;
                case 30:
                    if (hotel.groupDay > 0 || hotel.meetingPrepared || hotel.meetingAttending > 0) return false;
                    int reservedRooms = 0;
                    if (hotel.reservations != null)
                        foreach (HotelReservation booking in hotel.reservations)
                            if (booking.arrivalDay == Day + 1) reservedRooms += booking.rooms;
                    if (reservedRooms > EvergreenLayout.RoomCount - 8) return false;
                    hotel.groupDay = Day + 1;
                    hotel.groupRooms = 8;
                    AddNote(LodgeSlot, "Conference booked for tomorrow with an eight-room block.");
                    return true;
                case 31:
                    if ((hotel.groupDay <= 0 && hotel.meetingAttending <= 0) || hotel.meetingPrepared || hotel.stock <= 0)
                        return false;
                    hotel.stock--;
                    hotel.meetingPrepared = true;
                    return true;
                case 32:
                    if (hotel.suiteLevel >= BudgetRenovationLevels ||
                        !Spend(hotel, Account.Maintenance, BudgetRenovationCost(hotel.suiteLevel) + 120, "Lodge room and amenity refurbishment"))
                        return false;
                    hotel.suiteLevel++;
                    hotel.condition = Math.Min(100, hotel.condition + 20);
                    hotel.poolQuality = hotel.fitnessCondition = 100;
                    return true;
                case 36:
                    if (hotel.stock <= 0 || hotel.businessSupplies >= 8) return false;
                    hotel.stock--;
                    hotel.businessSupplies = 8;
                    return true;
            }
            return false;
        }

        private void AdvanceLodge()
        {
            var hotel = Evergreen();
            if (HotelEmployeeOnDuty(LodgeSlot, (int)StaffRole.Technician))
            {
                if (hotel.poolQuality < 66 || hotel.poolTowels < 6) LodgeAction(28);
                if (hotel.fitnessCondition < 55) LodgeAction(29);
            }
            if (HotelEmployeeOnDuty(LodgeSlot, (int)StaffRole.Manager) && (hotel.groupDay > 0 || hotel.meetingAttending > 0))
                LodgeAction(31);
            if (HotelEmployeeOnDuty(LodgeSlot, (int)StaffRole.Stocker) && hotel.businessSupplies < 2)
                LodgeAction(36);
            int minute = ClockMinute % MotelService.MinutesPerDay;
            if (hotel.occupied <= 0 || minute < 7 * 60 || minute >= 22 * 60 || minute % 60 != 0)
                return;
            int visitors = Math.Max(1, hotel.occupied / 8);
            if (hotel.poolQuality >= LodgeMinimumWater && hotel.poolTowels > 0)
            {
                int swimmers = Math.Min(visitors, hotel.poolTowels);
                hotel.poolTowels -= swimmers;
                hotel.dirtyLinen += swimmers;
                hotel.poolQuality = Math.Max(0, hotel.poolQuality - swimmers * 2);
                hotel.poolVisits += swimmers;
            }
            if (hotel.fitnessCondition >= LodgeMinimumFitness)
            {
                hotel.fitnessVisits += visitors;
                hotel.fitnessCondition = Math.Max(0, hotel.fitnessCondition - visitors);
            }
            if (hotel.businessSupplies > 0)
            {
                hotel.businessSupplies--;
                PostHotel(hotel, Account.ServiceRevenue, 5, "Business center printing");
            }
            if (hotel.meetingAttending > 0 && hotel.meetingPrepared)
            {
                hotel.eventsHosted++;
                PostHotel(hotel, Account.ServiceRevenue, 85 + 18 * hotel.meetingAttending, "Conference room service");
                hotel.meetingAttending = 0;
                hotel.meetingPrepared = false;
            }
        }

        private void SettleLodge()
        {
            var hotel = Evergreen();
            int score = (hotel.poolVisits > 0 && hotel.fitnessVisits > 0 ? 1 : 0) -
                (hotel.poolQuality < LodgeMinimumWater || hotel.fitnessCondition < LodgeMinimumFitness ? 2 : 0) -
                (hotel.meetingAttending > 0 ? 1 : 0);
            hotel.reputation = Math.Clamp(hotel.reputation + score, 0, 100);
            hotel.poolVisits = hotel.fitnessVisits = hotel.meetingAttending = 0;
            if (hotel.groupDay <= 0) hotel.meetingPrepared = false;
        }
    }
}
