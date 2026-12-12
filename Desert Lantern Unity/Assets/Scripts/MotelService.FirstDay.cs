using System;
using Unity.Netcode;

namespace DesertLantern
{
    internal enum FirstDay : byte
    {
        None, FindReception, OpenComputer, OrderSupplies, ReceiveDelivery, PrepareRoom,
        OpenBusiness, CheckIn, ServeGuest, CheckOut, TurnOver, Upgrade, Complete, HireHousekeeper
    }

    internal partial struct MotelService
    {
        public const int StarterDeliveryMinutes = 12;
        private FirstDay firstDay;
        private bool closedForBusiness;
        public FirstDay FirstDayStep => firstDay;
        public bool GuidedFirstDay => firstDay > FirstDay.None && firstDay != FirstDay.Complete;
        public bool OpenForBusiness => !closedForBusiness;
        private bool UsesStarterWorkflow => GuidedFirstDay;

        private void StartFirstDay()
        {
            firstDay = FirstDay.FindReception;
            closedForBusiness = true;
            ClockMinute = 8 * 60;
            Vacuums = 1;
            CleaningKits = 2;
            Disinfectant = 4;
            Toiletries = 6;
            Towels = 6;
            LinenSets = 8;
            TrashBags = 4;
            MarkRoomDirty(0);
            cleaningTasks[0] = (byte)(TaskBit(CleaningTask.MakeBeds) | TaskBit(CleaningTask.Bathroom));
            UnlockedDoors |= 1;
        }

        private void MigrateStarterSupplies()
        {
            firstDay = FirstDay.Complete;
            Vacuums = Math.Max(Vacuums, 1);
        }

        public void ReachReception()
        {
            if (firstDay == FirstDay.FindReception)
                firstDay = FirstDay.OpenComputer;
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
                int arrival = Math.Max(ClockMinute + 30, dayStart + 9 * 60);
                int departure = Math.Max(dayStart + 18 * 60, arrival + 60);
                if (!RoomReadyForGuest(0) || !BookAtRate(0, arrival,
                    departure, BookingChannel.WalkIn, BookingPreference.None,
                    NightlyRate(0), pending: true))
                    return false;
                nextWalkInMinute = arrival;
                firstDay = FirstDay.CheckIn;
            }
            closedForBusiness = !open;
            if (open)
                nextWalkInMinute = ClockMinute + 90;
            return true;
        }

        private int FirstDayClockLimit(int now) => firstDay switch
        {
            FirstDay.ReceiveDelivery
                when PendingOrderCount > 0 => Math.Min(now, LatestTutorialDelivery()),
            FirstDay.CheckIn when NextBooking(0) >= 0 => Math.Max(ClockMinute, Math.Min(now, ReservationStart(NextBooking(0)))),
            FirstDay.ServeGuest when requestMinutes[0] > ClockMinute => Math.Max(ClockMinute, Math.Min(now, requestMinutes[0])),
            FirstDay.CheckOut => Math.Max(ClockMinute, Math.Min(now, checkoutMinutes[0])),
            _ => now
        };

        public int FirstDayNextEventMinute
        {
            get
            {
                if (firstDay == FirstDay.CheckIn && NextBooking(0) >= 0)
                    return Math.Max(ClockMinute, ReservationStart(NextBooking(0)));
                if (firstDay == FirstDay.CheckOut && checkoutMinutes[0] > ClockMinute)
                    return checkoutMinutes[0];
                if (firstDay == FirstDay.TurnOver && StaffHired(StaffRole.Housekeeper) && RoomDirty(0))
                    return ClockMinute + ServiceShiftMinutes;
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
            if (room == 0 && firstDay == FirstDay.PrepareRoom)
                firstDay = FirstDay.OpenBusiness;
            else if (room == 0 && firstDay == FirstDay.TurnOver)
                firstDay = FirstDay.Upgrade;
        }

        private void FirstDayGuestService(int room)
        {
            if (room != 0 || firstDay != FirstDay.ServeGuest)
                return;
            int dayStart = ClockMinute / MinutesPerDay * MinutesPerDay;
            checkoutMinutes[room] = Math.Max(checkoutMinutes[room],
                Math.Max(ClockMinute + 60, dayStart + 18 * 60));
            firstDay = FirstDay.CheckOut;
        }

        public bool CanCompleteStarterRoomPreparation(int room, ulong worker) =>
            room == 0 && firstDay == FirstDay.PrepareRoom &&
            CartInUse && CartCarrier == worker && CartLinen >= 2 && CartDisinfectant > 0 &&
            cartTowels > 0 && cartToiletries > 0 && CartBags > 0 &&
            (cleaningTasks[room] & (TaskBit(CleaningTask.MakeBeds) | TaskBit(CleaningTask.Bathroom))) != 0;

        public bool CompleteStarterRoomPreparation(int room, ulong worker)
        {
            if (room != 0 || firstDay != FirstDay.PrepareRoom || !CartInUse || CartCarrier != worker ||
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

        public void SkipTutorial()
        {
            if (!GuidedFirstDay)
                return;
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
            if ((ActiveRooms & 1) == 0)
            {
                cleaningTasks[0] = 0;
                completedCleaning[0] = FullCleaningMask;
                restockRooms &= 0xfffe;
                restockedRooms |= 1;
                UnlockedDoors &= 0xfffe;
                housekeepingRequests &= 0xfffe;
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
        }
    }
}
