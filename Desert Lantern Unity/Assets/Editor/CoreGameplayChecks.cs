using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public static partial class CoreGameplayChecks
{
    private static readonly Assembly Game = Assembly.Load("Assembly-CSharp");
    private static readonly Type Motel = Type("MotelService");
    private static readonly Type Portfolio = Type("CountyPortfolio");
    private static int assertions;

    private static Type Type(string name) => Game.GetType("DesertLantern." + name, true);
    private static object EnumValue(string type, string item) => Enum.Parse(Type(type), item);
    private static object NewMotel() => Motel.GetMethod("New").Invoke(null, null);
    private static object Call(object target, string method, params object[] args)
    {
        var signature = args.Select(arg => arg.GetType()).ToArray();
        return target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, signature, null).Invoke(target, args);
    }
    private static object Property(object target, string name) => target.GetType().GetProperty(name).GetValue(target);
    private static FieldInfo Field(object target, string name) => target.GetType().GetField(name,
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    private static int Number(object target, string name) => Convert.ToInt32(Field(target, name).GetValue(target));
    private static void Set(object target, string name, object value) => Field(target, name).SetValue(target, value);
    private static bool Yes(object target, string method, params object[] args) => (bool)Call(target, method, args);
    private static int Report(object service, string account) =>
        (int)Call(service, "ReportAmount", 1, EnumValue("Account", account));
    private static bool Book(object service, int room, int start, int end, string source = "Online") =>
        Yes(service, "Book", room, start, end, EnumValue("BookingChannel", source), EnumValue("BookingPreference", "None"));

    private static bool CheckInReserved(object service, int room, int arrivedAt, int deskMinute, bool staffed = false)
    {
        int start = Number(service, "ClockMinute");
        int end = (start / 1440 + 1) * 1440 + 660;
        return Book(service, room, start, end) && Yes(service, staffed ? "CheckInWithStaff" : "CheckIn", room, arrivedAt, deskMinute);
    }

    private static void Check(bool condition, string name)
    {
        if (!condition)
            throw new InvalidOperationException("Core gameplay check failed: " + name);
        assertions++;
    }

    public static void Run()
    {
        assertions = 0;
        Reservations();
        OnlineApproval();
        WalkIn();
        DeskCheckout();
        NoTelephoneBookings();
        GuidedOpening();
        Requests();
        GuestTaskWorkflow();
        SharedOperations();
        Supplies();
        Housekeeping();
        ParkedCartAndRoomExit();
        StaffingAndFinances();
        Routing();
        ReceptionFraming();
        BookedVehicleArrivals();
        RequestsAndBilling();
        Integration();
        Debug.Log($"Core gameplay checks passed ({assertions} assertions). Physical playthrough and live LAN remain separate.");
    }

    private static void Reservations()
    {
        object service = NewMotel();
        Check((int)Property(service, "ReservationCount") == 0, "new motel has no preloaded reservations");
        Check(Book(service, 0, 960, 3840, "Online"), "online reservation");
        Check(!Book(service, 0, 970, 1550), "reject overlapping dates");
        Check(Book(service, 0, 3840, 4200), "allow adjacent booking");
        Call(service, "ModifyBooking", 1, 0);
        Check(Book(service, 0, 3840, 4200), "cancel makes dates available");
        Call(service, "ModifyBooking", 1, 5);
        Check((int)Call(service, "ReservationRoom", 1) == 1 &&
            (int)Call(service, "ReservationStart", 1) == 3840, "move preserves dates");
        Check(Call(service, "ReservationChannel", 0).ToString() == "Online", "preserve calendar channel");
        object transfer = NewMotel();
        Check(Book(transfer, 0, 1300, 2100) && Book(transfer, 1, 1400, 2000), "transfer fixtures");
        string guest = (string)Call(transfer, "ReservationGuest", 0);
        Check(Yes(transfer, "ModifyBooking", 0, 5) && (int)Call(transfer, "ReservationRoom", 0) == 2 &&
            (string)Call(transfer, "ReservationGuest", 0) == guest, "room transfer skips conflicts and retains the guest");
        Set(service, "ClockMinute", 959);
        Check(!Yes(service, "BookingDue", 0), "arrival held until start");
        Set(service, "ClockMinute", 960);
        Check(Yes(service, "BookingDue", 0), "arrival due at start");
        Check(Yes(service, "CheckIn", 0, 960, 960), "booked guest checks in");
        Check(Report(service, "RoomRevenue") == 130, "two nights billed at booked rate");
        Check(!Yes(service, "CheckInWithStaff", 0, 960, 960) && Report(service, "RoomRevenue") == 130, "same check-in cannot charge twice");
        Check(Book(service, 0, 3850, 5000), "future reservation after departure");
        Call(service, "ExtendStay", 0);
        Check((int)Call(service, "DepartureMinute", 0) == 3840, "extension cannot displace booking");
        Call(service, "AdvanceClock", 3840);
        Check((int)Call(service, "CheckoutWaiting") == 0, "checkout triggers on departure");
        Call(service, "CompleteCheckout", 0, true);
        Check(!Yes(service, "ArrivalReady", 0), "dirty turnover blocks check-in");

        service = NewMotel();
        Check((int)Call(service, "NextArrival") == -1 &&
            !Yes(service, "CheckIn", 0, 720, 720), "unscheduled walk-in cannot spawn or check in");
        Check(CheckInReserved(service, 0, 720, 720), "new reservation enables check-in");
        for (int room = 1; room < 8; room++)
            Call(service, "ToggleRoomClosure", room);
        Check((int)Call(service, "NextArrival") == -1 && !Book(service, 4, 800, 950), "no assignable room");
        service = NewMotel();
        Call(service, "AdvanceClock", 1440);
        Check((int)Property(service, "ReservationCount") > 0, "online booking generated on day turnover");
        service = NewMotel();
        for (int room = 0; room < 8; room++)
            Check(Book(service, room, 3200, 4700), $"room {room + 1} can be booked in the same date block");
        Check(Enumerable.Range(0, 8).All(room => !Book(service, room, 3300, 4500)),
            "fully booked date block rejects all overlapping requests");
    }

    private static void OnlineApproval()
    {
        object service = NewMotel();
        Call(service, "AdvanceClock", 1440);
        Check(!Yes(service, "ReservationPending", 0) && (int)Property(service, "ConfirmedOnlineBookings") > 0,
            "online bookings confirm by default and publish a notification");
        service = NewMotel();
        Call(service, "SetOnlineApproval", true);
        service = RoundTrip(service, "SavedState", true);
        Call(service, "AdvanceClock", 1440);
        int start = (int)Call(service, "ReservationStart", 0);
        int room = (int)Call(service, "ReservationRoom", 0);
        Check(Yes(service, "ReservationPending", 0) && (int)Call(service, "ReservationRate", 0) == 65,
            "incoming online booking awaits approval and preserves its rate");
        Call(service, "AdvanceClock", start);
        Check(!Yes(service, "BookingDue", room), "unapproved reservation cannot spawn a guest");
        Check(Yes(service, "AcceptReservation", 0, start) && Yes(service, "BookingDue", room) &&
            !Yes(service, "AcceptReservation", 0, start), "accepted reservation can spawn once its scheduled time arrives");
    }

    private static void WalkIn()
    {
        object service = NewMotel();
        Call(service, "AdvanceClock", 840);
        int room = (int)Call(service, "NextDeskArrival");
        Check(room >= 0 && (int)Call(service, "NextArrival") == -1 &&
            Call(service, "ReservationChannel", 0).ToString() == "WalkIn", "walk-in reaches reception before approval");
        string guest = (string)Call(service, "ReservationGuest", 0);
        Call(service, "AdvanceClock", 1000);
        Check(Yes(service, "DeskArrivalReady", room) && (int)Call(service, "NextDeskArrival") == room,
            "waiting walk-in stays in the queue beyond the former patience limit");
        Check(Yes(service, "AcceptReservation", 0, 840) && Yes(service, "CheckIn", room, 840, 1000),
            "reception can confirm and admit walk-in after arrival");
        object saved = RoundTrip(service, "SavedState", true);
        Check((string)Call(saved, "StayGuest", room) == guest && (string)Call(saved, "StaySource", room) == "WalkIn",
            "active stay keeps its guest and source after saving");
    }

    private static void DeskCheckout()
    {
        object service = NewMotel();
        Check(CheckInReserved(service, 0, 720, 720), "desk checkout fixture");
        int departure = (int)Call(service, "DepartureMinute", 0);
        int guestId = (int)Call(service, "GuestId", 0);
        Check(!Yes(service, "TryDeskCheckout", 0, (float)departure, (float)guestId),
            "a checkout before the scheduled departure is rejected");
        Set(service, "ClockMinute", departure);
        Check(!Yes(service, "TryDeskCheckout", 0, (float)departure, (float)(guestId + 1)),
            "a checkout for an earlier guest cannot settle the current stay");
        Check(Yes(service, "TryDeskCheckout", 0, (float)departure, (float)guestId) &&
            !Yes(service, "TryDeskCheckout", 0, (float)departure, (float)guestId) &&
            !Yes(service, "RoomReadyForGuest", 0), "desk checkout settles once and creates housekeeping work");
    }

    private static void NoTelephoneBookings()
    {
        object service = NewMotel();
        Call(service, "AdvanceClock", 840);
        Check((int)Call(service, "WaitingRequest") == -1 &&
            !Book(service, 0, 960, 2400, "Telephone"), "an empty motel has no guest requests or telephone reservations");
    }

    private static void GuidedOpening()
    {
        object service = Motel.GetMethod("NewGuided").Invoke(null, null);
        void Step(string expected) =>
            Check(Property(service, "FirstDayStep").ToString() == expected, $"guided opening reaches {expected}");
        void Clean(string task)
        {
            object action = EnumValue("CleaningTask", task);
            Check(Yes(service, "CanCleanFor", 0, action, 0ul), $"guided room can perform {task}");
            Call(service, "CleanFor", 0, action, 0ul);
        }

        Step("FindReception");
        Call(service, "AdvanceClock", 3000);
        Check(Number(service, "ClockMinute") == 720 && (int)Property(service, "ReservationCount") == 0 &&
            !Yes(service, "SetBusinessOpen", true), "clock and new bookings wait for opening");
        Call(service, "ReachReception");
        Step("OpenComputer");
        Call(service, "UseReceptionComputer");
        Step("OrderSupplies");
        int cart = (int)Call(service, "RecommendedCart");
        Check(!Yes(service, "Order", 4) && Yes(service, "OrderCart", cart), "bundled order has the supplies needed to start");
        Step("ReceiveDelivery");
        service = RoundTrip(service, "SavedState", true);
        Step("ReceiveDelivery");
        Call(service, "AdvanceClock", Number(service, "DeliveryDue"));
        Call(service, "CollectSupply", 0ul);
        Call(service, "StoreSupply", 0ul);
        Step("PrepareRoom");
        Call(service, "ToggleHousekeepingCart", 0ul);
        Clean("MakeBeds");
        Clean("Bathroom");
        Clean("Restock");
        Step("OpenBusiness");
        Check(Yes(service, "SetBusinessOpen", true) && (int)Call(service, "NextDeskArrival") == 0, "opening admits a single walk-in to Room 101");
        int arrival = (int)Call(service, "BookingStart", 0);
        Check(Yes(service, "AcceptReservation", 0, arrival) && Yes(service, "CheckIn", 0, arrival, arrival),
            "first guest can check in and pay");
        Step("ServeGuest");
        Call(service, "AdvanceClock", arrival + 2000);
        Check(Number(service, "ClockMinute") == arrival && Yes(service, "RequestOpen", 0) &&
            Call(service, "KindOfRequest", 0).ToString() == "Towel", "first request stays available until served");
        object request = Call(service, "RequestReference", 0);
        Check(Yes(service, "ClaimGuestTask", request, 0ul) && Yes(service, "CollectGuestTask", request, 0ul) &&
            Yes(service, "DeliverGuestTask", request, 0ul), "first towel is delivered through the shared queue");
        Step("CheckOut");
        int departure = (int)Call(service, "DepartureMinute", 0);
        Call(service, "AdvanceClock", departure + 1000);
        Check(Number(service, "ClockMinute") == departure &&
            Yes(service, "TryDeskCheckout", 0, (float)departure, (float)(int)Call(service, "GuestId", 0)),
            "the first checkout waits for the player");
        Step("TurnOver");
        foreach (string task in new[] { "Trash", "Wipe", "Vacuum", "Strip", "MakeBeds", "Mop", "Bathroom", "Towels", "Restock" })
            Clean(task);
        Step("Upgrade");
        Check(Yes(service, "PurchaseFirstUpgrade") && Yes(service, "HasFurniture", 0, 0), "earnings buy the first improvement");
        Step("Complete");
        service = RoundTrip(service, null, false);
        Check(Yes(service, "SetBusinessOpen", false), "a completed tutorial can close to new reservations");
        Call(service, "AdvanceClock", 2460);
        Check((int)Property(service, "ReservationCount") == 0, "closed motel keeps quiet even across days");
    }

    private static void Requests()
    {
        object service = NewMotel();
        Check(CheckInReserved(service, 0, 720, 720), "activate guest for request");
        Call(service, "AdvanceClock", 795);
        int guest = (int)Call(service, "GuestId", 0);
        Check((int)Call(service, "WaitingRequest") == 0, "guest from Room 101 can request service in person");
        Call(service, "AcknowledgeRequest", 0);
        object reference = Call(service, "RequestReference", 0);
        object item = Call(service, "KindOfRequest", 0);
        object wrong = item.ToString() == "Pillow" ? EnumValue("GuestRequestKind", "Towel") : EnumValue("GuestRequestKind", "Pillow");
        Check(!Yes(service, "TryServeRequest", 0, wrong, 1) && !Yes(service, "TryServeRequest", 0, item, 2), "wrong item or quantity rejected");
        int pillows = Number(service, "Pillows");
        Check(Yes(service, "TryServeRequest", 0, item, 1) && Number(service, "Pillows") == pillows - 1, "correct item consumed once");
        Check(!Yes(service, "TryServeRequest", 0, item, 1) &&
            ((string)Call(service, "GuestSatisfaction", 0)).Contains("Satisfied"), "completion is idempotent and affects satisfaction");
        Call(service, "AdvanceClock", 1125);
        Call(service, "AdvanceClock", 1145);
        Check((int)Call(service, "GuestId", 0) == guest && (int)Call(service, "WaitingRequest") == 0, "same guest generates a later request");
        Call(service, "AcknowledgeRequest", 0);
        Check(!Yes(service, "ApplyGuestRequest", reference, false), "previous request reference cannot complete a new request");
        Call(service, "AdvanceClock", 1195);
        Check((int)Call(service, "RequestWait", 0) == 50, "patient wait grows with clock");
        Call(service, "CompleteCheckout", 0, true);
        Check(!Yes(service, "RequestOpen", 0), "checkout removes open request");
    }

    private static void GuestTaskWorkflow()
    {
        object service = NewMotel();
        Set(service, "Towels", 3);
        Check(Yes(service, "Book", 0, 720, 2100, EnumValue("BookingChannel", "Online"),
            EnumValue("BookingPreference", "ExtraTowels")) && Yes(service, "CheckIn", 0, 720, 720),
            "checked-in booking carries its extra-towel request");
        Set(service, "ClockMinute", 730);
        object request = Call(service, "RequestReference", 0);
        Check((int)Call(service, "RequiredRequestUnits", 0) == 2 &&
            Yes(service, "ClaimGuestTask", request, 7ul) && !Yes(service, "ClaimGuestTask", request, 9ul) &&
            !Yes(service, "DeliverGuestTask", request, 7ul), "request requires ownership and stock pickup");
        Check(!Yes(service, "CollectGuestTask", request, 9ul) && Yes(service, "CollectGuestTask", request, 7ul) &&
            !Yes(service, "CollectGuestTask", request, 7ul) && Number(service, "Towels") == 1,
            "two towels come off the shelf exactly once");
        service = RoundTrip(service, "SavedState", true);
        Check(Yes(service, "RequestItemCollected", 0) && Yes(service, "OwnsGuestTask", 0, 7ul) &&
            !Yes(service, "DeliverGuestTask", request, 9ul), "task and pickup survive saving without changing ownership");
        Call(service, "ReleaseGuestTasks", 7ul);
        Check(Number(service, "Towels") == 3 && !Yes(service, "RequestClaimed", 0) &&
            Yes(service, "ClaimGuestTask", request, 9ul), "disconnect restores collected inventory and reopens task");
        Check(Yes(service, "CollectGuestTask", request, 9ul) && Yes(service, "DeliverGuestTask", request, 9ul) &&
            !Yes(service, "DeliverGuestTask", request, 9ul) && Number(service, "Towels") == 1 &&
            Yes(service, "RequestSatisfied", 0), "handoff completes the request once");
    }

    private static void SharedOperations()
    {
        object service = NewMotel();
        Check(CheckInReserved(service, 0, 720, 720), "shared queue fixture check-in");
        Call(service, "CompleteCheckout", 0, true);
        int guest = (int)Call(service, "GuestId", 0);
        IList tasks = (IList)Activator.CreateInstance(typeof(System.Collections.Generic.List<>).MakeGenericType(Type("OperationTask")));
        Call(service, "ReadOperations", tasks, true);
        string[] statuses = tasks.Cast<object>().Select(task => Field(task, "Status").GetValue(task).ToString()).ToArray();
        Check(statuses.Contains("Completed") && tasks.Cast<object>().Any(task => Field(task, "Kind").GetValue(task).ToString() == "Cleaning"),
            "checkout completes reception work and creates turnover work in the same queue");
        object cleaning = tasks.Cast<object>().First(task => Field(task, "Kind").GetValue(task).ToString() == "Cleaning");
        int code = (int)Property(cleaning, "Code");
        Check(Yes(service, "ChangeOperationOwner", code, guest, 7ul, true) &&
            !Yes(service, "ChangeOperationOwner", code, guest, 8ul, true) &&
            !Yes(service, "ChangeOperationOwner", code, guest, 8ul, false),
            "cleanup assignment is exclusive and cannot be removed by another worker");
        service = RoundTrip(service, "SavedState", true);
        Call(service, "ReadOperations", tasks, true);
        cleaning = tasks.Cast<object>().First(task => Field(task, "Kind").GetValue(task).ToString() == "Cleaning");
        Check(Convert.ToUInt64(Field(cleaning, "Worker").GetValue(cleaning)) == 7ul &&
            Yes(service, "ChangeOperationOwner", code, guest, 7ul, false), "saved assignment can be released to the employee queue");
        Set(service, "RepairParts", 0);
        Set(service, "Cash", 0);
        Call(service, "Wear", 1, EnumValue("Fixture", "Toilet"), 100);
        Call(service, "ReadOperations", tasks, false);
        object maintenance = tasks.Cast<object>().First(task => Field(task, "Kind").GetValue(task).ToString() == "Maintenance");
        Check(Field(maintenance, "Status").GetValue(maintenance).ToString() == "Blocked" &&
            Field(maintenance, "Next").GetValue(maintenance).ToString().Contains("repair parts") &&
            !Yes(service, "RoomReadyForGuest", 1), "maintenance names the shortage and blocks room readiness");
        Set(service, "RepairParts", 1);
        Check(Yes(service, "Repair", 1, EnumValue("Fixture", "Toilet"), false) && Yes(service, "RoomReadyForGuest", 1),
            "repair releases a clean room for the next arrival");
    }

    private static void Supplies()
    {
        object service = NewMotel();
        int cart = 2 | 3 << 4;
        Check(Yes(service, "OrderCart", cart) && Number(service, "Cash") == 152, "bulk checkout deducts correct mixed-cart price");
        Check(Yes(service, "Order", 2) && (int)Property(service, "PendingOrderCount") == 2, "simultaneous orders");
        object saved = RoundTrip(service, "SavedState", true);
        Check((int)Property(saved, "PendingOrderCount") == 2, "pending supply orders survive binary save");
        service = saved;
        int due = Number(service, "DeliveryDue");
        Check(due == 750 && (int)Call(service, "IncomingStock", 2) == 2, "standard delivery takes 30 minutes and counts queued stock");
        Set(service, "ClockMinute", due - 1);
        Call(service, "AdvanceDelivery");
        Check(Field(service, "Delivery").GetValue(service).ToString() == "InTransit", "no early supplies");
        Set(service, "ClockMinute", due);
        Call(service, "AdvanceDelivery");
        Check(Field(service, "Delivery").GetValue(service).ToString() == "AtBay", "delivery due at scheduled minute");
        Check(Yes(service, "CollectSupplyOrder", 1, 5ul) && !Yes(service, "CollectSupplyOrder", 1, 6ul) &&
            Yes(service, "CollectSupplyOrder", 2, 6ul) && !Yes(service, "CollectSupplyOrder", 2, 5ul),
            "two workers may carry different orders and may not claim the same crate");
        service = RoundTrip(service, null, false);
        Call(service, "RecoverSupply", 6ul);
        Check((int)Call(service, "CarriedSupplyOrder", 5ul) == 1 &&
            (int)Call(service, "NextSupplyPickup", 9ul) == 2 && Yes(service, "CollectSupplyOrder", 2, 6ul),
            "disconnect releases only that worker’s crate and preserves other deliveries");
        Check(!Yes(service, "StoreSupplyOrder", 1, 6ul) && Yes(service, "StoreSupplyOrder", 2, 6ul) &&
            !Yes(service, "StoreSupplyOrder", 2, 6ul) && Number(service, "LinenSets") == 2 && Number(service, "Towels") == 0,
            "a second order can be stocked first after network replication");
        Check(Yes(service, "StoreSupplyOrder", 1, 5ul) && !Yes(service, "StoreSupplyOrder", 1, 5ul) &&
            Number(service, "CleaningKits") == 8 && Number(service, "Towels") == 12 &&
            (int)Property(service, "PendingOrderCount") == 0 && (int)Property(service, "CompletedOrderCount") == 2,
            "each crate stocks its own inventory once");
        Set(service, "Cash", 0);
        Check(!Yes(service, "Order", 0) && Number(service, "Cash") == 0, "insufficient cash cannot purchase");
        Check(Report(service, "Supplies") == -104, "supplies reconcile with expenses");
    }

    private static object RoundTrip(object service, string nested, bool useSavedState)
    {
        Type payloadType = useSavedState ? Motel.GetNestedType(nested, BindingFlags.NonPublic) : Motel;
        object payload = service;
        if (useSavedState)
        {
            payload = Activator.CreateInstance(payloadType);
            payloadType.GetField("Service").SetValue(payload, service);
        }
        object decoded = typeof(CoreGameplayChecks).GetMethod(nameof(BinaryRoundTrip), BindingFlags.Static | BindingFlags.NonPublic)
            .MakeGenericMethod(payloadType).Invoke(null, new[] { payload });
        return useSavedState ? Call(decoded, "ForProperty", EnumValue("PropertyId", "RoadsideMotel")) : decoded;
    }

    private static T BinaryRoundTrip<T>(T state) where T : INetworkSerializable, new()
    {
        using var writer = new FastBufferWriter(2048, Allocator.Temp);
        writer.WriteNetworkSerializable(state);
        using var reader = new FastBufferReader(writer, Allocator.Temp);
        reader.ReadNetworkSerializable<T>(out T value);
        return value;
    }

    private static void Housekeeping()
    {
        object service = NewMotel();
        Set(service, "TrashBags", 2);
        Set(service, "Vacuums", 1);
        Set(service, "LinenSets", 4);
        Set(service, "CleaningKits", 1);
        Set(service, "Towels", 2);
        Check(CheckInReserved(service, 0, 720, 720), "housekeeping example guest");
        Call(service, "AdvanceClock", 900);
        Check((int)Call(service, "Cleanliness", 0) < 100, "room dirt during stay");
        var trash = EnumValue("CleaningTask", "Trash");
        Set(service, "housekeepingRequests", (ushort)1);
        Set(service, "doNotDisturb", (ushort)1);
        Check(!Yes(service, "CanClean", 0, trash), "do not disturb prevents cleaning");
        Call(service, "CompleteCheckout", 0, true);
        Check((int)Call(service, "Cleanliness", 0) == 0, "checkout puts every cleaning task on the list");
        for (int index = 0; index < 9; index++)
            Call(service, "Clean", 0, Enum.ToObject(Type("CleaningTask"), index));
        Check(Number(service, "TrashBags") == 1 && Number(service, "LinenSets") == 2 &&
            Number(service, "DirtyLinens") == 2, "housekeeping uses bags and clean linen correctly");
        Check((int)Call(service, "Cleanliness", 0) == 100 && Yes(service, "RoomReadyForGuest", 0),
            "ready only after completing the turnover list");
        Check(Number(service, "Towels") == 1 && Yes(service, "CleaningCompleted", 0, EnumValue("CleaningTask", "Restock")),
            "turnover physically restocks a towel and toiletries");
    }

    private static void ParkedCartAndRoomExit()
    {
        object service = NewMotel();
        int linens = Number(service, "LinenSets");
        var parkingSpot = new Vector3(5, 3.2f, 7);
        Call(service, "ToggleHousekeepingCart", 7ul);
        int load = Number(service, "CartLinen");
        Call(service, "ParkHousekeepingCart", 9ul, parkingSpot);
        Check((bool)Field(service, "CartInUse").GetValue(service), "only the carrier can park the cart");
        Call(service, "ParkHousekeepingCart", 7ul, parkingSpot);
        object synced = RoundTrip(service, null, false);
        object saved = RoundTrip(synced, "SavedState", true);
        Check((bool)Field(saved, "CartParked").GetValue(saved) &&
            !(bool)Field(saved, "CartInUse").GetValue(saved) &&
            (Vector3)Field(saved, "ParkedCartPosition").GetValue(saved) == parkingSpot &&
            Number(saved, "CartLinen") == load && Number(saved, "LinenSets") == linens - load,
            "parked cart keeps its position and load through LAN and save serialization");
        Call(saved, "ToggleHousekeepingCart", 9ul);
        Check(!(bool)Field(saved, "CartParked").GetValue(saved) &&
            (ulong)Field(saved, "CartCarrier").GetValue(saved) == 9ul && Number(saved, "CartLinen") == load,
            "picking up a parked cart retains its supplies");
        Call(saved, "RecoverHousekeepingCart", 9ul);
        Check(Number(saved, "LinenSets") == linens, "returning the cart restores unused stock once");

        Call(service, "ToggleDoor", 0);
        Check((Number(service, "OpenDoors") & 1) == 0, "locked room denies the outside toggle");
        Call(service, "OpenDoorFromInside", 0);
        Check((Number(service, "OpenDoors") & 1) != 0 && !Yes(service, "DoorUnlocked", 0),
            "inside release opens a locked room without removing the lock");
        Set(service, "ActiveRooms", (ushort)1);
        Call(service, "TogglePlayerDoor", 0);
        Check((Number(service, "OpenDoors") & 1) == 0, "player can close occupied room");
        Call(service, "TogglePlayerDoor", 0);
        Check((Number(service, "OpenDoors") & 1) != 0 && Number(service, "ActiveRooms") == 1 &&
            !Yes(service, "DoorUnlocked", 0), "player can reopen an occupied room without changing check-in or key status");
    }

    private static void StaffingAndFinances()
    {
        object service = NewMotel();
        Set(service, "Cash", 1500);
        Call(service, "ManageStaff", 0, false);
        Check(Yes(service, "StaffHired", 0), "employee hired");
        Check(CheckInReserved(service, 0, 720, 720) &&
            Yes(service, "PickUp", ulong.MaxValue), "bellhop claims guest luggage");
        Check(!Yes(service, "PickUp", 2ul), "second worker cannot claim same luggage");
        Call(service, "ManageStaff", 0, false);
        Check(!Yes(service, "StaffHired", 0) && Field(service, "Bag").GetValue(service).ToString() == "InCar",
            "dismissal releases unfinished luggage");
        Check(Yes(service, "PickUp", 2ul) && Yes(service, "Deliver", 2ul) && !Yes(service, "Deliver", 2ul), "delivery and tip only once");
        Call(service, "ManageStaff", 2, false);
        object synced = RoundTrip(service, null, false);
        Check(Yes(synced, "StaffHired", 2), "serialized employee assignment");
        VerifyPayrollAndLedger(synced);
    }

    private static void VerifyPayrollAndLedger(object sync)
    {
        int before = Report(sync, "Payroll");
        Call(sync, "AdvanceClock", 1440);
        int payroll = Report(sync, "Payroll");
        Check(payroll == before - 25, "daily wage charged");
        Call(sync, "AdvanceClock", 1440);
        Call(sync, "AdvanceClock", 1439);
        Check(Report(sync, "Payroll") == payroll, "repeated or backward clock cannot duplicate payroll");
        Check(Report(sync, "Electricity") < 0 && Report(sync, "Water") < 0 && Report(sync, "Internet") < 0,
            "utility billing posts to expense accounts");

        object portfolio = Activator.CreateInstance(Portfolio, BindingFlags.NonPublic | BindingFlags.Instance, null,
            new[] { Activator.CreateInstance(Portfolio.GetNestedType("SaveData", BindingFlags.NonPublic), true) }, null);
        object initial = NewMotel();
        Check(CheckInReserved(initial, 0, 720, 720), "ledger guest check-in");
        Call(portfolio, "UpdateMotel", initial);
        var entries = ((IEnumerable)Property(portfolio, "Ledger")).Cast<object>().ToArray();
        Check(entries.Sum(entry => Number(entry, "amount")) == Number(initial, "Cash") - 230 &&
            Number(entries.Last(), "balance") == Number(initial, "Cash"), "ledger reconciles with operating balance");
    }

    private static void SetListItem(object state, string field, int index, object value)
    {
        FieldInfo member = Field(state, field);
        object list = member.GetValue(state);
        list.GetType().GetProperty("Item").SetValue(list, value, new object[] { index });
        member.SetValue(state, list);
    }

    private static void RequestsAndBilling()
    {
        object service = NewMotel();
        Set(service, "Cash", 1200);
        Set(service, "Pillows", 0);
        Call(service, "ManageStaff", 1, false);
        Check(CheckInReserved(service, 0, 720, 720), "first guest for shortage check");
        Call(service, "AdvanceClock", 795);
        Call(service, "AcknowledgeRequest", 0);
        Check(Yes(service, "RequestOpen", 0) && !Yes(service, "RequestSuppliesAvailable", 0), "low stock leaves request open");
        Call(service, "WorkMotelShift", true);
        Check(Yes(service, "RequestOpen", 0) && Number(service, "Pillows") == 0, "worker with no supplies cannot consume inventory");
        Set(service, "Pillows", 1);
        Call(service, "WorkMotelShift", true);
        Check(!Yes(service, "RequestOpen", 0) && Number(service, "Pillows") == 0, "worker completes when stock is restored");
        Set(service, "LateCheckIns", (ushort)1);
        int cash = Number(service, "Cash");
        Call(service, "RefundGuest", 0);
        Call(service, "RefundGuest", 0);
        Check(Number(service, "Cash") == cash - 15 && Report(service, "Adjustments") == -15, "refund charged once to operating finances");

        object priority = NewMotel();
        Check(CheckInReserved(priority, 0, 720, 720), "first request in priority fixture");
        Check(CheckInReserved(priority, 3, 720, 720, true), "second request in priority fixture");
        Call(priority, "AdvanceClock", 820);
        SetListItem(priority, "requestKinds", 3, (byte)3);
        SetListItem(priority, "requestMinutes", 3, 815);
        Call(priority, "AcknowledgeRequest", 0);
        Call(priority, "AcknowledgeRequest", 3);
        Call(priority, "ManageStaff", 1, false);
        Call(priority, "WorkMotelShift", true);
        Check(Yes(priority, "RequestOpen", 0) && !Yes(priority, "RequestOpen", 3), "younger urgent complaint takes priority over routine request");

        object portfolio = Activator.CreateInstance(Portfolio, BindingFlags.NonPublic | BindingFlags.Instance, null,
            new[] { Activator.CreateInstance(Portfolio.GetNestedType("SaveData", BindingFlags.NonPublic), true) }, null);
        object motelId = EnumValue("PropertyId", "RoadsideMotel");
        Set(portfolio, "lastSavedMinute", 1440);
        Call(portfolio, "Advance", 1439, EnumValue("PropertyId", "None"), NewMotel());
        Check(!((IEnumerable)Property(portfolio, "Invoices")).Cast<object>().Any(), "no invoice before day boundary");
        Call(portfolio, "Advance", 1440, EnumValue("PropertyId", "None"), NewMotel());
        Check(((IEnumerable)Property(portfolio, "Invoices")).Cast<object>().Count() == 3, "three recurring utility invoices on schedule");
        Check(Yes(portfolio, "PayInvoices", motelId, false) && !Yes(portfolio, "PayInvoices", motelId, false),
            "recurring bills can be paid only once");
    }

    private static void BookedVehicleArrivals()
    {
        object service = NewMotel();
        Check(Book(service, 0, 770, 2100, "Online"), "online reservation schedules a car arrival");
        Call(service, "AdvanceClock", 769);
        Check((int)Call(service, "NextArrival") == -1 &&
            !Yes(service, "CheckInWithStaff", 0, 769, 769), "early reservation cannot spawn or check in");
        Call(service, "AdvanceClock", 770);
        Check((int)Call(service, "NextArrival") == 0, "arrival selected at the scheduled minute");
        Call(service, "ModifyBooking", 0, 0);
        Check((int)Call(service, "NextArrival") == -1, "cancelled booking cannot produce a guest");

        object remote = NewMotel();
        Set(remote, "Cash", 500);
        Call(remote, "ManageStaff", 5, false);
        Call(remote, "WorkMotelShift", true);
        Check((int)Property(remote, "ActiveRoomCount") == 0, "remote receptionist cannot invent walk-ins");

        var carPose = Type("MotelWorld").GetMethod("GuestCarPose", BindingFlags.Static | BindingFlags.NonPublic);
        object driving = carPose.Invoke(null, new object[] { 0, 0f });
        object parked = carPose.Invoke(null, new object[] { 0, 1f });
        Vector3 start = (Vector3)Field(driving, "Position").GetValue(driving);
        Vector3 stall = (Vector3)Field(parked, "Position").GetValue(parked);
        Check(Vector3.Distance(start, stall) > 5 && Mathf.Abs(stall.z + 4.63f) < .01f,
            "arrival car moves from entrance to its parking stall");
    }

    private static void ReceptionFraming()
    {
        MethodInfo fit = Type("PropertyView").GetMethod("ReceptionCameraDistance",
            BindingFlags.NonPublic | BindingFlags.Static);
        MethodInfo fitDesktop = Type("MotelWorld").GetMethod("FitReceptionDesktop",
            BindingFlags.NonPublic | BindingFlags.Static);
        var glass = new Bounds(new Vector3(-10.23f, 1.44f, 7.44f), new Vector3(.255f, .187f, .007f));
        foreach (float aspect in new[] { 21f / 9, 16f / 9, 4f / 3, 1f, 9f / 16, 1f / 4 })
        {
            object[] arguments = { glass, aspect, 0f };
            float centerDistance = (float)fit.Invoke(null, arguments);
            float halfHeight = (centerDistance - glass.extents.z) *
                Mathf.Tan((float)arguments[2] * .5f * Mathf.Deg2Rad);
            float heightCoverage = glass.extents.y / halfHeight;
            float widthCoverage = glass.extents.x / (halfHeight * aspect);
            Check(Mathf.Abs(Mathf.Max(widthCoverage, heightCoverage) - .96f) < .001f,
                $"CRT fills the limiting axis and stays inside the frame at aspect {aspect:F2}");
        }

        const float desktopAspect = 4f / 3;
        foreach (float glassAspect in new[] { 1f, desktopAspect, 16f / 9 })
        {
            var viewport = (Rect)fitDesktop.Invoke(null, new object[] { glassAspect, desktopAspect });
            Check(Vector2.Distance(viewport.center, Vector2.one / 2) < .001f &&
                viewport.xMin >= .034f && viewport.yMin >= .034f &&
                viewport.xMax <= .966f && viewport.yMax <= .966f &&
                Mathf.Abs(viewport.width * glassAspect / viewport.height - desktopAspect) < .001f,
                $"desktop fits the CRT glass at aspect {glassAspect:F2} with its aspect ratio intact");
        }
    }

    private static void Routing()
    {
        Type view = Type("PropertyView");
        Type world = Type("MotelWorld");
        var routeMethod = view.GetMethod("QueueDestination", BindingFlags.Static | BindingFlags.NonPublic);
        var route = new System.Collections.Generic.Queue<Vector3>();
        Vector3 car = (Vector3)world.GetMethod("CarApproach").Invoke(null, new object[] { 0 });
        Vector3 reception = (Vector3)world.GetField("GuestSpawn").GetValue(null);
        Vector3 assigned = (Vector3)world.GetMethod("RoomApproach").Invoke(null, new object[] { 4 });
        routeMethod.Invoke(null, new object[] { route, car, reception });
        Check(route.Count > 2 && route.Last() == reception, "car route reaches reception through waypoints");
        routeMethod.Invoke(null, new object[] { route, reception, assigned });
        Check(route.Contains((Vector3)world.GetField("StairTop").GetValue(null)) && route.Last() == assigned,
            "reception route reaches assigned upper-floor room using stairs");
        Vector3 computer = (Vector3)world.GetField("ComputerApproach").GetValue(null);
        Vector3 front = (Vector3)world.GetField("DeskFrontCorner").GetValue(null);
        Vector3 back = (Vector3)world.GetField("DeskBackCorner").GetValue(null);
        routeMethod.Invoke(null, new object[] { route, reception, computer });
        Check(route.SequenceEqual(new[] { front, back, computer }), "computer route goes around the desk");
        routeMethod.Invoke(null, new object[] { route, computer, reception });
        Check(route.SequenceEqual(new[] { back, front, reception }), "desk exit follows the clear side aisle");
        var scene = new GameObject("Reception route test");
        int pixelLightCount = QualitySettings.pixelLightCount;
        object walker = null;
        try
        {
            Activator.CreateInstance(world, scene.transform, false);
            Physics.SyncTransforms();
            int solidLayer = (int)world.GetField("SolidLayer").GetRawConstantValue();
            Check(!Physics.CheckCapsule(front + Vector3.up * .29f, front + Vector3.up * 1.50f, .27f,
                1 << solidLayer, QueryTriggerInteraction.Ignore), "the staff-side turn has full player clearance");
            walker = Activator.CreateInstance(Type("MotelWalker"), scene.transform, "Caretaker", reception, null);
            Physics.SyncTransforms();
            routeMethod.Invoke(null, new object[] { route, reception, computer });
            var drive = view.GetMethod("Drive", BindingFlags.Static | BindingFlags.NonPublic);
            for (int step = 0; step < 480 && route.Count > 0; step++)
                drive.Invoke(null, new object[] { walker, route, Vector3.zero, false, 1f / 60f });
            Vector3 position = (Vector3)Property(walker, "Position");
            Check(Vector2.Distance(new Vector2(position.x, position.z), new Vector2(computer.x, computer.z)) < .25f,
                $"reception aisle has physical clearance for the player, reached {position}");
            var rack = (Vector3)view.GetField("KeyPickupPoint", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            routeMethod.Invoke(null, new object[] { route, position, rack });
            for (int step = 0; step < 240 && route.Count > 0; step++)
                drive.Invoke(null, new object[] { walker, route, Vector3.zero, false, 1f / 60f });
            position = (Vector3)Property(walker, "Position");
            Check(Vector3.Distance(position, rack) < .35f, $"key rack can be reached from behind the desk, reached {position}");
            var bay = (Vector3)world.GetField("DeliveryBay").GetValue(null);
            var storage = (Vector3)world.GetField("SupplyStorage").GetValue(null);
            var utility = (Vector3)world.GetField("UtilityThreshold").GetValue(null);
            Call(walker, "Warp", bay);
            Physics.SyncTransforms();
            routeMethod.Invoke(null, new object[] { route, bay, storage });
            Check(route.Contains(utility), "delivery route enters housekeeping through its own door");
            for (int step = 0; step < 540 && route.Count > 0; step++)
                drive.Invoke(null, new object[] { walker, route, Vector3.zero, false, 1f / 60f });
            position = (Vector3)Property(walker, "Position");
            Check(Vector3.Distance(position, storage) < .35f, $"delivery bay can reach the utility shelves, reached {position}");
            routeMethod.Invoke(null, new object[] { route, position, computer });
            for (int step = 0; step < 720 && route.Count > 0; step++)
                drive.Invoke(null, new object[] { walker, route, Vector3.zero, false, 1f / 60f });
            position = (Vector3)Property(walker, "Position");
            Check(Vector3.Distance(position, computer) < .35f, $"utility shelves can reach reception, reached {position}");

            var cleaningPoint = world.GetMethod("CleaningPoint");
            var roomThreshold = world.GetMethod("GuestRoomThreshold");
            var bagDrop = world.GetMethod("BagDrop");
            var atCleaningArea = view.GetMethod("AtCleaningArea", BindingFlags.Static | BindingFlags.NonPublic);
            foreach (int room in new[] { 0, 4 })
            {
                Vector3 entry = (Vector3)roomThreshold.Invoke(null, new object[] { room });
                Vector3 bath = (Vector3)cleaningPoint.Invoke(null, new[] { (object)room, EnumValue("CleaningTask", "Bathroom") });
                Vector3 closet = (Vector3)bagDrop.Invoke(null, new object[] { room });
                Call(walker, "Warp", entry);
                Physics.SyncTransforms();
                Vector3 oppositeWall = new Vector3(bath.x, bath.y, 11.23f);
                Check(!(bool)atCleaningArea.Invoke(null, new object[] { room, oppositeWall, bath }),
                    $"room {room + 101} bathroom cannot be cleaned through the partition");

                position = entry;
                foreach (Vector3 target in new[] { bath, closet, entry })
                {
                    routeMethod.Invoke(null, new object[] { route, position, target });
                    for (int step = 0; step < 540 && route.Count > 0; step++)
                        drive.Invoke(null, new object[] { walker, route, Vector3.zero, false, 1f / 60f });
                    position = (Vector3)Property(walker, "Position");
                    Check(Vector3.Distance(position, target) < .30f,
                        $"room {room + 101} player route reaches {target}, reached {position}");
                }
            }
        }
        finally
        {
            if (walker != null)
            {
                var graph = (UnityEngine.Playables.PlayableGraph)Field(walker, "graph").GetValue(walker);
                if (graph.IsValid())
                    graph.Destroy();
            }
            UnityEngine.Object.DestroyImmediate(scene);
            QualitySettings.pixelLightCount = pixelLightCount;
        }
    }
}
