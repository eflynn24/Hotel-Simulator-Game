using System;
using Unity.Netcode;

namespace DesertLantern
{
    internal enum FirstDay : byte
    {
        None, FindReception, OpenComputer, OrderSupplies, ReceiveDelivery, PrepareRoom,
        OpenBusiness, CheckIn, ServeGuest, CheckOut, TurnOver, Upgrade, Complete, HireHousekeeper,
        ReviewInventory, SecurityIncident, ReviewPerformance, ExploreExpansion, HireBellhop, ObserveBellhop
    }

    internal partial struct MotelService
    {
        public const int StarterDeliveryMinutes = 12;
        private const ushort TutorialTwoRoomFlag = 1 << 15;
        private const ushort TutorialPoliceEnRouteFlag = 1 << 14;
        public const int TutorialRestockCart = (1 << 4) | (1 << 28);
        private FirstDay firstDay;
        private bool closedForBusiness;
        private bool tutorialBookingRequest;
        public FirstDay FirstDayStep => firstDay;
        public bool GuidedFirstDay => firstDay > FirstDay.None && firstDay != FirstDay.Complete;
        public bool OpenForBusiness => !closedForBusiness;
        private bool UsesStarterWorkflow => GuidedFirstDay;
        public bool TutorialUsesRevisedFlow => (VisitedRooms & TutorialTwoRoomFlag) != 0;
        public int FirstDayRoomToPrepare => RoomDirty(0) ? 0 : TutorialUsesRevisedFlow && RoomDirty(1) ? 1 : -1;

        private void StartFirstDay()
        {
            firstDay = FirstDay.FindReception;
            closedForBusiness = true;
            ClockMinute = 7 * 60;
            Cash = 2500;
            Vacuums = 1;
            CleaningKits = 2;
            Disinfectant = 4;
            Toiletries = 6;
            Towels = 6;
            LinenSets = 8;
            TrashBags = 4;
            MarkRoomDirty(0);
            MarkRoomDirty(1);
            cleaningTasks[0] = (byte)(TaskBit(CleaningTask.MakeBeds) | TaskBit(CleaningTask.Bathroom));
            cleaningTasks[1] = (byte)(TaskBit(CleaningTask.MakeBeds) | TaskBit(CleaningTask.Bathroom));
            VisitedRooms |= TutorialTwoRoomFlag;
            UnlockedDoors |= 3;
        }

        private void MigrateStarterSupplies()
        {
            firstDay = FirstDay.Complete;
            Vacuums = Math.Max(Vacuums, 1);
        }

        public void ReachReception()
        {
            if (firstDay == FirstDay.FindReception)
                firstDay = FirstDay.PrepareRoom;
        }

        public void UseReceptionComputer()
        {
            ReachReception();
            if (firstDay == FirstDay.OpenComputer)
                firstDay = FirstDay.PrepareRoom;
        }

        public bool SetBusinessOpen(bool open)
        {
            if (open == OpenForBusiness || GuidedFirstDay && firstDay != FirstDay.OpenBusiness)
                return false;
            if (firstDay == FirstDay.OpenBusiness)
            {
                int dayStart = ClockMinute / MinutesPerDay * MinutesPerDay;
                int arrival = Math.Max(ClockMinute, dayStart + 9 * 60);
                int departure = Math.Max(dayStart + 18 * 60, arrival + 60);
                tutorialBookingRequest = true;
                bool booked = RoomReadyForGuest(0) && BookAtRate(0, arrival,
                    departure, BookingChannel.WalkIn, BookingPreference.None, NightlyRate(0), pending: true);
                tutorialBookingRequest = false;
                if (!booked)
                    return false;
                nextWalkInMinute = arrival;
                firstDay = FirstDay.CheckIn;
            }
            closedForBusiness = !open;
            if (open)
                nextWalkInMinute = ClockMinute + 90;
            return true;
        }

        private int FirstDayClockLimit(int now)
        {
            int clock = ClockMinute;
            int dayStart = clock / MinutesPerDay * MinutesPerDay;
            int at(int hour) => Math.Max(clock, Math.Min(now, dayStart + hour * 60));
            return firstDay switch
            {
                FirstDay.PrepareRoom or FirstDay.OpenBusiness => at(9),
                FirstDay.ReceiveDelivery when PendingOrderCount > 0 => Math.Min(now, LatestTutorialDelivery()),
                FirstDay.CheckIn when NextBooking(0) >= 0 => Math.Max(ClockMinute, Math.Min(now, ReservationStart(NextBooking(0)))),
                FirstDay.ServeGuest when requestMinutes[0] > ClockMinute => Math.Max(ClockMinute, Math.Min(now, requestMinutes[0])),
                FirstDay.ReviewInventory => ClockMinute,
                FirstDay.SecurityIncident when !TutorialPoliceEnRoute => at(15),
                // The ETA is advisory; don't freeze the tutorial clock if traffic or loading delays the cruiser.
                FirstDay.SecurityIncident => now,
                FirstDay.CheckOut => at(18),
                FirstDay.HireHousekeeper => at(19),
                FirstDay.TurnOver => at(20),
                FirstDay.ReviewPerformance or FirstDay.ExploreExpansion => ClockMinute,
                _ => now
            };
        }

        public int FirstDayNextEventMinute
        {
            get
            {
                if (firstDay == FirstDay.CheckIn && NextBooking(0) >= 0)
                    return Math.Max(ClockMinute, ReservationStart(NextBooking(0)));
                if (firstDay == FirstDay.CheckOut && checkoutMinutes[0] > ClockMinute)
                    return checkoutMinutes[0];
                int dayStart = ClockMinute / MinutesPerDay * MinutesPerDay;
                if (firstDay is FirstDay.PrepareRoom or FirstDay.OpenBusiness)
                    return Math.Max(ClockMinute, dayStart + 9 * 60);
                if (firstDay == FirstDay.ServeGuest && requestMinutes[0] > ClockMinute)
                    return requestMinutes[0];
                if (firstDay == FirstDay.SecurityIncident)
                    return TutorialPoliceEnRoute ? Math.Max(ClockMinute, requestMinutes[1]) :
                        Math.Max(ClockMinute, dayStart + 15 * 60);
                if (firstDay == FirstDay.CheckOut)
                    return Math.Max(ClockMinute, dayStart + 18 * 60);
                if (firstDay == FirstDay.HireHousekeeper)
                    return Math.Max(ClockMinute, dayStart + 19 * 60);
                if (firstDay == FirstDay.TurnOver && RoomDirty(0))
                    return ClockMinute + ServiceShiftMinutes;
                if (firstDay == FirstDay.TurnOver)
                    return Math.Max(ClockMinute, dayStart + 20 * 60);
                if (firstDay == FirstDay.ReceiveDelivery && PendingOrderCount > 0)
                    return LatestTutorialDelivery();
                return ClockMinute;
            }
        }

        private int LatestTutorialDelivery()
        {
            int limit = ClockMinute;
            for (int index = 0; index < PendingOrderCount; index++)
            {
                SupplyOrder order = SupplyOrderAt(index);
                if (order.Status == SupplyDelivery.InTransit)
                    limit = Math.Max(limit, order.Due);
            }
            return limit;
        }

        private bool CanHandleNewBooking()
        {
            if (ActiveRoomCount >= 3 || NextDeskArrival() >= 0 || CheckoutWaiting() >= 0)
                return false;
            int dirty = 0;
            for (int room = 0; room < RoomCapacity; room++)
            {
                if (RequestDue(room))
                    return false;
                if (RoomDirty(room) && (ActiveRooms & (1 << room)) == 0)
                    dirty++;
            }
            return dirty < 2;
        }

        private void FirstDayRoomReady(int room)
        {
            if (firstDay == FirstDay.PrepareRoom && FirstDayRoomToPrepare < 0)
                firstDay = TutorialUsesRevisedFlow ? FirstDay.HireBellhop : FirstDay.OpenBusiness;
            else if (firstDay == FirstDay.TurnOver && TutorialUsesRevisedFlow && !RoomDirty(0))
                firstDay = FirstDay.ExploreExpansion;
            else if (firstDay == FirstDay.TurnOver && !TutorialUsesRevisedFlow)
                firstDay = FirstDay.ReviewPerformance;
        }

        public void FirstDayBellhopHired()
        {
            if (firstDay == FirstDay.HireBellhop && StaffHired(StaffRole.Bellhop))
                firstDay = FirstDay.OpenBusiness;
        }

        private void FirstDayGuestService(int room)
        {
            if (room != 0 || firstDay != FirstDay.ServeGuest)
                return;
            firstDay = TutorialUsesRevisedFlow ? FirstDay.ReviewInventory : FirstDay.CheckOut;
        }

        public bool CanCompleteStarterRoomPreparation(int room, ulong worker) =>
            room == FirstDayRoomToPrepare && firstDay == FirstDay.PrepareRoom &&
            CartInUse && CartCarrier == worker && CartLinen >= 2 && CartDisinfectant > 0 &&
            cartTowels > 0 && cartToiletries > 0 && CartBags > 0 &&
            (cleaningTasks[room] & (TaskBit(CleaningTask.MakeBeds) | TaskBit(CleaningTask.Bathroom))) != 0;

        public bool CompleteStarterRoomPreparation(int room, ulong worker)
        {
            if (room != FirstDayRoomToPrepare || firstDay != FirstDay.PrepareRoom || !CartInUse || CartCarrier != worker ||
                CartLinen < 2 || CartDisinfectant <= 0 || cartTowels <= 0 || cartToiletries <= 0 || CartBags <= 0)
                return false;

            CartLinen -= 2;
            CartDisinfectant--;
            cartTowels--;
            cartToiletries--;
            CartBags--;
            cleaningTasks[room] = 0;
            completedCleaning[room] = FullCleaningMask;
            restockRooms &= (ushort)~(1 << room);
            restockedRooms |= (ushort)(1 << room);
            housekeepingRequests &= (ushort)~(1 << room);
            UnlockedDoors &= (ushort)~(1 << room);
            FirstDayRoomReady(room);
            FinishOperation(OperationKind.Cleaning, room, GuestId(room));
            return true;
        }

        public void FirstDayHousekeeperHired()
        {
            if (firstDay == FirstDay.HireHousekeeper && StaffHired(StaffRole.Housekeeper))
                firstDay = FirstDay.TurnOver;
        }

        public bool TutorialPoliceEnRoute => (VisitedRooms & TutorialPoliceEnRouteFlag) != 0;

        public void TutorialCrimeReported(int arrivalMinute)
        {
            if (firstDay != FirstDay.SecurityIncident)
                return;
            requestMinutes[1] = Math.Max(ClockMinute, arrivalMinute);
            VisitedRooms |= TutorialPoliceEnRouteFlag;
        }

        public void FirstDayCrimeAddressed()
        {
            if (firstDay == FirstDay.SecurityIncident)
                firstDay = FirstDay.CheckOut;
        }

        public void TutorialReviewedPerformance()
        {
            if (firstDay == FirstDay.ReviewPerformance)
                firstDay = TutorialUsesRevisedFlow ? FirstDay.HireHousekeeper : FirstDay.ExploreExpansion;
        }

        public bool CompleteFirstDayTutorial()
        {
            if (firstDay != FirstDay.ExploreExpansion)
                return false;
            firstDay = FirstDay.Complete;
            closedForBusiness = false;
            nextWalkInMinute = ClockMinute + 120;
            VisitedRooms &= 0x3fff;
            return true;
        }

        private void AdvanceFirstDayMilestones()
        {
            if (firstDay == FirstDay.TurnOver && TutorialUsesRevisedFlow && !RoomDirty(0))
                firstDay = FirstDay.ExploreExpansion;
            else if (firstDay == FirstDay.TurnOver && ClockMinute >=
                ClockMinute / MinutesPerDay * MinutesPerDay + 20 * 60 && !RoomDirty(0))
                firstDay = FirstDay.ReviewPerformance;
        }

        public void SkipTutorial()
        {
            if (!GuidedFirstDay)
                return;
            bool revisedTutorial = TutorialUsesRevisedFlow;
            if (CartInUse)
                RecoverHousekeepingCart(CartCarrier);
            else if (CartParked)
            {
                TrashBags += CartBags;
                LinenSets += CartLinen;
                Disinfectant += CartDisinfectant;
                Towels += cartTowels;
                Toiletries += cartToiletries;
                CartBags = CartLinen = CartDisinfectant = cartTowels = cartToiletries = 0;
            }
            firstDay = FirstDay.Complete;
            closedForBusiness = false;
            CartParked = false;
            VisitedRooms &= 0x3fff;
            for (int room = 0; room < (revisedTutorial ? 2 : 1); room++)
            {
                if ((ActiveRooms & (1 << room)) != 0) continue;
                cleaningTasks[room] = 0;
                completedCleaning[room] = FullCleaningMask;
                restockRooms &= (ushort)~(1 << room);
                restockedRooms |= (ushort)(1 << room);
                UnlockedDoors &= (ushort)~(1 << room);
                housekeepingRequests &= (ushort)~(1 << room);
            }
            Vacuums = Math.Max(Vacuums, 1);
            CleaningKits = Math.Max(CleaningKits, 2);
            Disinfectant = Math.Max(Disinfectant, 2);
            Towels = Math.Max(Towels, 2);
            LinenSets = Math.Max(LinenSets, 4);
            Toiletries = Math.Max(Toiletries, 2);
            TrashBags = Math.Max(TrashBags, 2);
        }

        public bool PurchaseFirstUpgrade()
        {
            if (firstDay != FirstDay.Upgrade ||
                !ManageProperty(ManagementAction.PlaceFurniture, 0, 0))
                return false;
            firstDay = FirstDay.Complete;
            nextWalkInMinute = ClockMinute + 120;
            return true;
        }

        private static bool FirstDayTaskVisible(FirstDay step, OperationKind kind) => step switch
        {
            FirstDay.OrderSupplies => kind == OperationKind.Stock,
            FirstDay.ReviewInventory => kind == OperationKind.Stock,
            FirstDay.ReceiveDelivery => kind == OperationKind.Delivery,
            FirstDay.PrepareRoom or FirstDay.TurnOver => kind is OperationKind.Cleaning or OperationKind.Delivery,
            FirstDay.CheckIn => kind == OperationKind.Reception,
            FirstDay.ServeGuest => kind == OperationKind.Guest,
            FirstDay.CheckOut => kind == OperationKind.Checkout,
            _ => false
        };

        private static bool CanStockStarterCart(int cart) => CartQuantity(cart, 0) >= 1 &&
            CartQuantity(cart, 1) >= 1 && CartQuantity(cart, 2) >= 2 &&
            CartQuantity(cart, 3) >= 1 && CartQuantity(cart, 7) >= 1;

        public static bool RetailSupply(int item) => (uint)item < Catalog.Length && item is not 4 and not 6;

        public int RecommendedCart()
        {
            if (GuidedFirstDay && TutorialUsesRevisedFlow)
                return firstDay == FirstDay.ReviewInventory ? TutorialRestockCart : 0;
            int cart = 0;
            for (int item = 0; item < Catalog.Length; item++)
            {
                if (!RetailSupply(item))
                    continue;
                int packs = firstDay == FirstDay.OrderSupplies ? (item == 2 ? 2 : 1) : RecommendedRestockPacks(item);
                cart |= packs << (4 * item);
            }
            return cart;
        }

        private void SerializeFirstDay<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref firstDay);
            serializer.SerializeValue(ref closedForBusiness);
            if (serializer.IsReader && firstDay == FirstDay.Upgrade)
                firstDay = FirstDay.ReviewPerformance;
        }
    }
}
