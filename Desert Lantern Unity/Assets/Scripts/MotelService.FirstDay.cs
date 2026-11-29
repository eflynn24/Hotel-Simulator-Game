using System;
using Unity.Netcode;

namespace DesertLantern
{
    internal enum FirstDay : byte
    {
        None, FindReception, OpenComputer, OrderSupplies, ReceiveDelivery, PrepareRoom,
        OpenBusiness, CheckIn, ServeGuest, CheckOut, TurnOver, Upgrade, Complete
    }

    internal partial struct MotelService
    {
        public const int StarterDeliveryMinutes = 12;
        private FirstDay firstDay;
        private bool closedForBusiness;
        public FirstDay FirstDayStep => firstDay;
        public bool GuidedFirstDay => firstDay is > FirstDay.None and < FirstDay.Complete;
        public bool OpenForBusiness => !closedForBusiness;
        private bool UsesStarterWorkflow => firstDay != FirstDay.None;

        private void StartFirstDay()
        {
            firstDay = FirstDay.FindReception;
            closedForBusiness = true;
            Vacuums = 1;
            Disinfectant = 0;
            Toiletries = 0;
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
                firstDay = FirstDay.OrderSupplies;
        }

        public bool SetBusinessOpen(bool open)
        {
            if (open == OpenForBusiness || GuidedFirstDay && firstDay != FirstDay.OpenBusiness)
                return false;
            if (firstDay == FirstDay.OpenBusiness)
            {
                if (!RoomReadyForGuest(0) || !BookAtRate(0, ClockMinute,
                    DepartureForNights(ClockMinute, 1), BookingChannel.WalkIn, BookingPreference.None,
                    NightlyRate(0), pending: true))
                    return false;
                firstDay = FirstDay.CheckIn;
            }
            closedForBusiness = !open;
            if (open)
                nextWalkInMinute = ClockMinute + 90;
            return true;
        }

        private int FirstDayClockLimit(int now) => firstDay switch
        {
            FirstDay.ReceiveDelivery or FirstDay.PrepareRoom or FirstDay.TurnOver
                when PendingOrderCount > 0 => Math.Min(now, LatestTutorialDelivery()),
            FirstDay.CheckOut => Math.Min(now, checkoutMinutes[0]),
            _ => ClockMinute
        };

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
            checkoutMinutes[room] = ClockMinute + 45;
            firstDay = FirstDay.CheckOut;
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
