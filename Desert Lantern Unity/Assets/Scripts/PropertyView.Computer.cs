using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte PurchaseAction = 4;
        private bool computerOpen;
        private float enteringComputer;
        private const int OverviewTab = 0, ReservationsTab = 1, SuppliesTab = 2,
            StaffTab = 3, ReportsTab = 4, ExpansionTab = 5;

        private static bool AtComputer(Vector3 position) =>
            InsideOffice(position) && position.z >= 7.98f &&
            MotelWalker.Distance(position, MotelWorld.ComputerApproach) < .96f;

        private void SetComputerVisible(bool open)
        {
            if (computerOpen && !open)
            {
                leavingComputer = .48f;
                startMenu = fileMenu = desktopHelp = draggingWindow = false;
                desktopClickTarget = desktopScrollDrag = default;
                nextIdleDesktopRefresh = 0;
                RestoreMonitorCursor();
            }
            if (open && !computerOpen)
                enteringComputer = .48f;
            computerOpen = open;
            if (open)
                walkRoute.Clear();
            SetActorPause(open);
        }

        private void PlaceReceptionCamera(float blend)
        {
            Bounds glass = world.ReceptionScreen.bounds;
            float distance = ReceptionCameraDistance(glass, view.aspect, out float fieldOfView);
            Vector3 destination = glass.center + Vector3.forward * distance;
            Quaternion rotation = Quaternion.LookRotation(Vector3.back);

            enteringComputer = Mathf.Max(0, enteringComputer - Time.unscaledDeltaTime);
            float amount = enteringComputer > 0 ? blend : 1;
            Transform cameraTransform = view.transform;
            cameraTransform.SetPositionAndRotation(Vector3.Lerp(cameraTransform.position, destination, amount),
                Quaternion.Slerp(cameraTransform.rotation, rotation, amount));
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, fieldOfView, amount);
            view.nearClipPlane = .035f;
        }

        private static float ReceptionCameraDistance(Bounds glass, float aspect, out float fieldOfView)
        {
            const float screenCoverage = .96f;
            const float defaultFieldOfView = 39f;
            const float maximumDistanceFromGlass = .85f;
            float halfHeight = Mathf.Max(glass.extents.y, glass.extents.x / Mathf.Max(.01f, aspect)) / screenCoverage;
            float distanceFromGlass = Mathf.Min(maximumDistanceFromGlass,
                halfHeight / Mathf.Tan(defaultFieldOfView * .5f * Mathf.Deg2Rad));
            fieldOfView = 2 * Mathf.Atan2(halfHeight, distanceFromGlass) * Mathf.Rad2Deg;
            return distanceFromGlass + glass.extents.z;
        }

        private void TryPurchase(int offer, Vector3 position)
        {
            MotelService service = Service;
            if (AtComputer(position) && service.Order(offer))
                Service = service;
        }

        private void Purchase(int offer)
        {
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(PurchaseAction, new Vector3(offer, 0, 0));
            else
                TryPurchase(offer, caretaker.Position);
        }

        private bool computerTheme;

        private const byte EditBookingAction = 19;
        private const byte DeskCheckInAction = 28;
        private const byte DeskCheckOutAction = 29;
        private const byte ConfirmReservationAction = 30;
        private const byte OnlineApprovalAction = 31;
        private bool deskCheckInApproved;

        private void OpenComputer(int tab = OverviewTab, bool trackOrders = false)
        {
            queuedComputerTab = -1;
            if (Service.FirstDayStep is FirstDay.FindReception or FirstDay.OpenComputer)
                RequestOpeningDay(1);
            if (!computerOpen)
                PlayMotelSound(interfaceTap, .48f);
            if (!computerOpen)
                ActivateDesktopApp(OverviewTab);
            ActivateDesktopApp(tab);
            orderHistory = trackOrders;
            SetComputerVisible(true);
            MotelService service = Service;
            if (tab == ReportsTab && service.FirstDayStep == FirstDay.ReviewPerformance)
            {
                service.TutorialReviewedPerformance();
                Service = service;
                Campaign.Save();
            }
        }

        private void OpenDeskReservations()
        {
            OpenComputer(ReservationsTab);
            MotelService service = Service;
            if (GuestWaiting && service.DeskArrivalReady(Occupied))
            {
                reservationView = ReservationView.Arrivals;
                SelectBooking(service, FindArrivalBooking(service));
            }
            else if (service.CheckoutWaiting() is int departing && departing != NoRoom)
            {
                reservationView = ReservationView.Departures;
                SelectStay(departing);
            }
            else
                reservationView = ReservationView.Calendar;
        }

        private void HandleDeskAction(byte action, Vector3 data, Vector3 point)
        {
            if (action == OnlineApprovalAction)
            {
                if (AtComputer(point) && (data.x == 0 || data.x == 1))
                {
                    MotelService settings = Service;
                    settings.SetOnlineApproval(data.x == 1);
                    Service = settings;
                }
                return;
            }

            if (!AtComputer(point) || data.x < 0 || data.x >= Service.RoomCapacity ||
                data.x != Mathf.Floor(data.x))
                return;

            int room = (int)data.x;
            MotelService service = Service;
            if (action == DeskCheckInAction)
            {
                if (GuestWaiting && room == Occupied && service.DeskArrivalReady(room) &&
                    service.BookingStart(room) == data.y && service.BookingEnd(room) == data.z &&
                    (service.BookingDue(room) || service.AcceptReservation(FindArrivalBooking(service), (int)data.y)))
                {
                    Service = service;
                    deskCheckInApproved = true;
                    PlayMotelSound(deskBell, .38f);
                    guestDeskMinute = service.ClockMinute;
                }
            }
            else if (action == DeskCheckOutAction && room == visitorRoom && VisitorAtDesk &&
                service.TryDeskCheckout(room, data.y, data.z))
                Service = service;
            else if (action == ConfirmReservationAction)
                for (int index = 0; index < service.ReservationCount; index++)
                    if (service.ReservationChannel(index) != BookingChannel.WalkIn && service.ReservationRoom(index) == room && service.ReservationStart(index) == data.y &&
                        service.ReservationEnd(index) == data.z && service.AcceptReservation(index, (int)data.y))
                    {
                        Service = service;
                        reservationEditFeedback = "Reservation confirmed";
                        break;
                    }
        }

        private string reservationEditFeedback;

        private void ReceiveBookingResult(byte action, bool success, Vector3 selection)
        {
            if (action == EditBookingAction)
            {
                if (success && selection.x >= 0 && selection.y >= 0)
                {
                    selectedRoom = (int)selection.x;
                    selectedArrival = (int)selection.y;
                }
                else if (success && selection.x < 0)
                    SelectStay(NoRoom);
                reservationEditFeedback = success ? "Reservation updated" : "Change could not be made. Check dates and availability.";
            }
        }

        private void SendBookingResult(ulong worker, byte action, bool success, Vector3 selection)
        {
            if (worker == LocalWorker)
                ReceiveBookingResult(action, success, selection);
            else
                lan?.State?.SendBookingResult(worker, action, success, selection);
        }

        private void ChangeBooking(byte action, Vector3 data, Vector3 point, ulong worker)
        {
            if (!Finite(data.x) || !Finite(data.y) || !Finite(data.z) ||
                data.x != Mathf.Floor(data.x) || data.y != Mathf.Floor(data.y) || data.z != Mathf.Floor(data.z) ||
                data.x < 0 || data.x >= 8 * MotelService.RoomCount || data.y < 0 || data.y > int.MaxValue / 2 ||
                data.z < 0 || data.z > int.MaxValue / 2)
                return;

            MotelService service = Service;
            int room = (int)data.x % MotelService.RoomCount;
            int option = (int)data.x / MotelService.RoomCount;
            bool success = false;
            Vector3 selection = new Vector3(room, data.y, data.z);
            if (AtComputer(point))
            {
                if (action == EditBookingAction && option == 6 && service.RoomBuilt(room) &&
                    service.DepartureMinute(room) == data.y && service.GuestId(room) == data.z)
                {
                    selection.y = -1;
                    success = service.ExtendStay(room);
                }
                else if (action == EditBookingAction && option <= 5)
                {
                    for (int index = 0; index < service.ReservationCount; index++)
                    {
                        if (service.ReservationRoom(index) != room || service.ReservationStart(index) != data.y ||
                            service.ReservationEnd(index) != data.z || ((guest != null || vehicleArriving) && room == Occupied))
                            continue;

                        success = service.ChangeReservation(service.ReservationReference(index), option);
                        if (success)
                            selection = option == 0 ? new Vector3(NoRoom, -1, 0) :
                                new Vector3(service.ReservationRoom(index), service.ReservationStart(index), service.ReservationEnd(index));
                        break;
                    }
                }
            }
            if (success)
                Service = service;
            SendBookingResult(worker, action, success, selection);
        }

        private void RequestBookingAction(byte action, Vector3 data)
        {
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(action, data);
            else if (action == DeskCheckInAction || action == DeskCheckOutAction || action == ConfirmReservationAction ||
                action == OnlineApprovalAction)
                HandleDeskAction(action, data, caretaker.Position);
            else
                ChangeBooking(action, data, caretaker.Position, LocalWorker);
        }

        private static readonly string[] StaffNames = CountyPortfolio.StaffRoles;
        private Vector2 staffScroll;
        private readonly System.Collections.Generic.List<OperationTask> employeeTasks = new System.Collections.Generic.List<OperationTask>();

        private static string OperationStatusLabel(OperationStatus status) => status == OperationStatus.InProgress
            ? "In progress" : status.ToString();

        private void DrawStaff(Rect panel, float x, float width, float scale)
        {
            MotelService service = Service;
            service.ReadOperations(employeeTasks);
            DrawDeskSummary(new Rect(x, panel.y + 108 * scale, width, 30 * scale), scale,
                $"Cash ${service.Cash}    ·    ${MotelService.StaffWage}/day per employee");
            if (service.GuidedFirstDay)
                DrawFittedText(new Rect(x, panel.y + 137 * scale, width, 24 * scale),
                    service.FirstDayStep == FirstDay.HireBellhop
                        ? "Tutorial mode · hire the bellhop before opening for guests."
                        : service.FirstDayStep == FirstDay.HireHousekeeper
                            ? "Tutorial mode · housekeeper hiring opens at 7:00 PM."
                            : "Unavailable During Tutorial · the required role unlocks with its objective.", label);
            var viewport = new Rect(x, panel.y + (service.GuidedFirstDay ? 166 : 145) * scale, width,
                (service.GuidedFirstDay ? 249 : 270) * scale);
            float rowWidth = width - 29 * scale;
            staffScroll = BeginDesktopScroll(viewport, staffScroll, new Rect(0, 0, rowWidth, StaffNames.Length * 56 * scale));
            x = 0;
            width = rowWidth;
            for (int role = 0; role < StaffNames.Length; role++)
            {
                float y = role * 56 * scale;
                bool hired = service.StaffHired(role);
                bool tutorialBellhop = service.GuidedFirstDay && role == (int)StaffRole.Bellhop &&
                    service.FirstDayStep == FirstDay.HireBellhop;
                DeskFrame(new Rect(x, y, width, 51 * scale), DeskSurface, DeskTrim, 4 * scale, scale);
                DrawFittedText(new Rect(x + 8 * scale, y, width - 280 * scale, 28 * scale), StaffNames[role], detail);
                string assignment = CountyPortfolio.Duties[role];
                foreach (OperationTask task in employeeTasks)
                    if ((int?)task.Role == role)
                    {
                        assignment = $"{task.Title} · {OperationStatusLabel(task.Status)}";
                        break;
                    }
                assignment += $" · Hire ${MotelService.BellhopCost} · ${MotelService.StaffWage}/day";
                DrawFittedText(new Rect(x + 8 * scale, y + 27 * scale, width - 280 * scale, 20 * scale), assignment, label);
                DrawFittedText(new Rect(x + width - 272 * scale, y, 92 * scale, 34 * scale),
                    service.GuidedFirstDay && !tutorialBellhop &&
                    !(role == (int)StaffRole.Housekeeper && service.FirstDayStep == FirstDay.HireHousekeeper)
                        ? "Unavailable" : hired ? "On staff" : "Vacancy", label);
                bool canConfigure = !service.GuidedFirstDay;
                bool canHireTutorialHousekeeper = service.GuidedFirstDay &&
                    service.FirstDayStep == FirstDay.HireHousekeeper && role == (int)StaffRole.Housekeeper && !hired &&
                    service.ClockMinute >= service.ClockMinute / MotelService.MinutesPerDay * MotelService.MinutesPerDay + 19 * 60;
                bool canHireTutorialBellhop = tutorialBellhop && !hired;
                GUI.enabled = canConfigure && hired;
                if (DrawButton(new Rect(x + width - 174 * scale, y, 84 * scale, 34 * scale),
                    service.StaffUrgentOnly(role) ? "Urgent only" : "All tasks"))
                    RequestOperations(StaffAction, new Vector3(role, 1, 0));
                GUI.enabled = canConfigure && (hired || service.Cash >= MotelService.BellhopCost) ||
                    canHireTutorialHousekeeper || canHireTutorialBellhop;
                if (BookingButton(new Rect(x + width - 84 * scale, y, 81 * scale, 34 * scale),
                    canHireTutorialHousekeeper || canHireTutorialBellhop ? "Hire $55" : service.GuidedFirstDay && service.FirstDayStep == FirstDay.HireHousekeeper && role == (int)StaffRole.Housekeeper
                        ? "Available at 7 PM" : service.GuidedFirstDay ? "Unavailable" :
                        hired ? "Dismiss" : $"Hire ${MotelService.BellhopCost}", hired ? DeskDanger : DeskPriority))
                    RequestOperations(StaffAction, new Vector3(role, 0, 0));
                GUI.enabled = true;
            }
            EndDesktopScroll();
        }

        private const byte CartOrderAction = 17;
        private int supplyCart;
        private bool orderHistory;
        private Vector2 orderScroll;
        private Vector2 supplyScroll;

        private void SubmitCart(int cart, Vector3 point)
        {
            MotelService service = Service;
            if (AtComputer(point) && service.OrderCart(cart))
            {
                Service = service;
            }
        }

        private void DrawSupplyRows(Rect panel, float x, float width, float scale)
        {
            MotelService service = Service;
            int deliveryMinutes = service.GuidedFirstDay ? MotelService.StarterDeliveryMinutes : MotelService.StandardDeliveryMinutes;
            DrawDeskSummary(new Rect(x, panel.y + 105 * scale, width - 130 * scale, 28 * scale), scale,
                $"Cash ${service.Cash}   ·   {service.PendingOrderCount} open orders   ·   {deliveryMinutes}m delivery");
            if (service.GuidedFirstDay)
                DrawFittedText(new Rect(x, panel.y + 78 * scale, width - 2 * scale, 24 * scale),
                    service.FirstDayStep == FirstDay.ReviewInventory
                        ? "Tutorial mode · the required towel and toiletries restock is the only available order."
                        : "Tutorial mode · optional stock purchases are Unavailable During Tutorial.", label);
            if (DrawButton(new Rect(x + width - 122 * scale, panel.y + 105 * scale, 122 * scale, 28 * scale),
                orderHistory ? "Shop" : "Track orders"))
                orderHistory = !orderHistory;

            DrawFittedText(new Rect(x, panel.y + 137 * scale, width, 26 * scale),
                $"Clean: {service.Towels} towels · {service.LinenSets} linen sets   |   Dirty: {service.DirtyTowels} towels · {service.DirtyLinens} linen sets   |   Washing: {service.ExpectedLaundryUnits}", label);
            if (orderHistory)
            {
                int lines = service.PendingOrderCount + service.CompletedOrderCount * 2;
                var viewport = new Rect(x, panel.y + 166 * scale, width, 243 * scale);
                orderScroll = BeginDesktopScroll(viewport, orderScroll,
                    new Rect(0, 0, width - 20 * scale, Mathf.Max(viewport.height, lines * 27 * scale)));
                int line = 0;
                for (int index = 0; index < service.PendingOrderCount; index++)
                {
                    SupplyOrder order = service.SupplyOrderAt(index);
                    string status = order.Status switch
                    {
                        SupplyDelivery.AtBay => "Ready at the bay",
                        SupplyDelivery.Carried => "Being carried to storage",
                        _ => $"Due {MotelService.DisplayTime(order.Due)}"
                    };
                    DrawFittedText(new Rect(0, line++ * 27 * scale, width, 27 * scale),
                        $"#{order.Number} · {status}", label);
                }
                for (int order = service.CompletedOrderCount - 1; order >= 0; order--)
                {
                    int cart = service.CompletedCart(order);
                    DrawFittedText(new Rect(0, line++ * 27 * scale, width, 27 * scale),
                        $"#{service.CompletedOrder(order)} · Stocked", label);
                    int products = 0;
                    int units = 0;
                    for (int item = 0; item < MotelService.Catalog.Length; item++)
                    {
                        int packs = MotelService.CartQuantity(cart, item);
                        if (packs > 0)
                            products++;
                        units += packs * MotelService.Catalog[item].Quantity;
                    }
                    DrawFittedText(new Rect(0, line++ * 27 * scale, width, 27 * scale),
                        $"   {products} products · {units} units", label);
                }
                EndDesktopScroll();
                return;
            }

            var catalogArea = new Rect(x, panel.y + 166 * scale, width, 215 * scale);
            float catalogHeight = 0;
            for (int item = 0; item < MotelService.Catalog.Length; item++)
                if (MotelService.RetailSupply(item))
                    catalogHeight += 33 * scale;
            width -= catalogHeight > catalogArea.height ? DesktopScrollbarWidth + 4 * scale : 4 * scale;
            supplyScroll = BeginDesktopScroll(catalogArea, supplyScroll, new Rect(0, 0, width, catalogHeight));
            x = 0;
            float stockX = width * .34f;
            int row = 0;
            int recommended = service.RecommendedCart();
            for (int item = 0; item < MotelService.Catalog.Length; item++)
            {
                if (!MotelService.RetailSupply(item))
                    continue;
                SupplyOffer offer = MotelService.Catalog[item];
                int quantity = MotelService.CartQuantity(supplyCart, item);
                int step = 1 << (4 * item);
                float y = 33 * row++ * scale;
                DeskFrame(new Rect(x, y, width, 32 * scale), DeskSurface, DeskTrim, 4 * scale, scale);
                DrawFittedText(new Rect(x + 8 * scale, y, stockX - 16 * scale, 32 * scale),
                    $"{offer.Name} ×{offer.Quantity} · ${offer.Price}", detail);
                int stock = service.Stock(item);
                int packs = MotelService.CartQuantity(recommended, item);
                string kind = item is 1 or 2 ? "clean" : "in stock";
                bool tutorialPack = service.TutorialUsesRevisedFlow && service.FirstDayStep == FirstDay.ReviewInventory && item is 1 or 7;
                DrawFittedText(new Rect(x + stockX, y, width - stockX - 152 * scale, 32 * scale),
                    service.GuidedFirstDay && !tutorialPack ? "Unavailable During Tutorial" :
                    $"{stock} {kind} · {service.IncomingStock(item)} incoming" + (packs > 0 ? $" · Order {packs * offer.Quantity} · ${packs * offer.Price}" : ""), label);
                GUI.enabled = !service.GuidedFirstDay && quantity > 0;
                if (DrawButton(new Rect(x + width - 135 * scale, y + 3 * scale, 34 * scale, 29 * scale), "-"))
                    supplyCart -= step;
                GUI.enabled = true;
                DrawFittedText(new Rect(x + width - 89 * scale, y + 3 * scale, 40 * scale, 29 * scale),
                    quantity.ToString(), label);
                GUI.enabled = !service.GuidedFirstDay && quantity < MotelService.MaxCartQuantity;
                if (DrawButton(new Rect(x + width - 35 * scale, y + 3 * scale, 35 * scale, 29 * scale), "+"))
                    supplyCart += step;
                GUI.enabled = true;
            }

            EndDesktopScroll();
            x = catalogArea.x;
            width = catalogArea.width;
            int cost = MotelService.CartCost(supplyCart);
            int recommendedCost = MotelService.CartCost(recommended);
            bool tutorialRestock = service.TutorialUsesRevisedFlow && service.FirstDayStep == FirstDay.ReviewInventory &&
                recommended == MotelService.TutorialRestockCart && service.PendingOrderCount == 0;
            GUI.enabled = service.GuidedFirstDay ? tutorialRestock && recommendedCost <= service.Cash :
                recommendedCost > 0 && recommendedCost <= service.Cash && service.PendingOrderCount < 9;
            if (BookingButton(new Rect(x, panel.y + 385 * scale, width * .59f, 33 * scale),
                tutorialRestock ? $"Order tutorial restock · ${recommendedCost}" :
                    service.GuidedFirstDay ? "Unavailable During Tutorial" : $"Order recommended supplies · ${recommendedCost}", DeskPriority))
                SendSupplyCart(recommended);
            GUI.enabled = !service.GuidedFirstDay && cost > 0 && cost <= service.Cash && service.PendingOrderCount < 9;
            if (BookingButton(new Rect(x + width * .60f, panel.y + 385 * scale, width * .40f, 33 * scale),
                $"Place custom order · ${cost}", DeskSurface) && SendSupplyCart(supplyCart))
                supplyCart = 0;
            GUI.enabled = true;
        }

        private bool SendSupplyCart(int cart)
        {
            if (lan != null && !lan.IsHost)
            {
                lan.State?.ActionRpc(CartOrderAction, new Vector3(cart & 65535, (uint)cart >> 16, 0));
                return true;
            }
            int orders = Service.PendingOrderCount;
            SubmitCart(cart, caretaker.Position);
            return Service.PendingOrderCount > orders;
        }
    }
}
