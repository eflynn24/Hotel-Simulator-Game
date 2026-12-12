using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte OpeningDayAction = 36;
        private Rect tutorialGuidePanel;

        private void DrawFirstDayGuide(Rect screen, float margin, float scale)
        {
            tutorialGuidePanel = default;
            MotelService service = Service;
            if (!service.GuidedFirstDay || lan != null || isMap || Modal || AtBudgetHotel || AtEvergreen || AtUpscaleHotel)
                return;

            float width = Mathf.Min(328 * scale, screen.width - margin * 2);
            float height = 150 * scale;
            tutorialGuidePanel = new Rect(screen.xMax - margin - width,
                screen.height - margin - height - 41 * scale, width, height);
            DeskFrame(tutorialGuidePanel, DeskShell, DeskTrim, 7 * scale, 1);
            Rect body = InsetDesk(tutorialGuidePanel, 9 * scale);
            DrawFittedText(new Rect(body.x, body.y, body.width, 21 * scale),
                $"FIRST DAY  ·  {FirstDayObjective(service.FirstDayStep)}", detail);
            DrawFittedText(new Rect(body.x, body.y + 23 * scale, body.width, 34 * scale),
                FirstDayInstruction(service), label);

            int eventRate = TutorialEventRate(service);
            string status = tutorialAutoAdvancePaused && eventRate > 1 ? "Auto-time paused · normal time continues" :
                tutorialTimeAccelerating ? $"Time accelerating ×{eventRate} · waiting for the next event" :
                "Normal time · movement and interaction stay unhurried";
            DrawFittedText(new Rect(body.x, body.y + 57 * scale, body.width, 19 * scale), status, label);

            float buttonY = body.y + 83 * scale;
            float gap = 4 * scale;
            float firstWidth = body.width * .27f;
            float secondWidth = body.width * .37f;
            float thirdWidth = body.width - firstWidth - secondWidth - gap * 2;
            string navigationAction = service.FirstDayStep == FirstDay.PrepareRoom && !service.CartInUse &&
                AtHousekeepingCart(caretaker.Position) ? "Load cart" : "Navigate";
            if (BookingButton(new Rect(body.x, buttonY, firstWidth, 30 * scale), navigationAction, DeskSurface))
                FollowFirstDay(service.FirstDayStep, service);

            Rect timeButton = new Rect(body.x + firstWidth + gap, buttonY, secondWidth, 30 * scale);
            if (TutorialWaitingForEvent(service))
            {
                if (BookingButton(timeButton, "Skip to event", DeskPriority))
                    SkipToTutorialEvent();
            }
            else if (tutorialAutoAdvancePaused && eventRate > 1)
            {
                if (BookingButton(timeButton, "Resume auto-time", DeskSurface))
                    tutorialAutoAdvancePaused = false;
            }
            else if (tutorialTimeAccelerating)
            {
                if (BookingButton(timeButton, "Pause auto-time", DeskSurface))
                    tutorialAutoAdvancePaused = true;
            }
            else
                DrawFittedText(timeButton, "Time normal", label);

            if (BookingButton(new Rect(timeButton.xMax + gap, buttonY, thirdWidth, 30 * scale),
                "Skip tutorial", DeskSurface))
                SkipFirstDayTutorial();
        }

        private void SkipFirstDayTutorial()
        {
            MotelService service = Service;
            service.SkipTutorial();
            Service = service;
            Campaign.Save();
            tutorialAutoAdvancePaused = false;
        }

        private void DrawTutorialGuideIfActive(Rect screen, float margin, float scale)
        {
            DrawFirstDayGuide(screen, margin, scale);
        }

        private static string FirstDayObjective(FirstDay step) => step switch
        {
            FirstDay.FindReception => "Welcome to Desert Lantern Motel",
            FirstDay.OpenComputer => "Open the reception computer",
            FirstDay.OrderSupplies => "Order your first supplies",
            FirstDay.ReceiveDelivery => "Receive your first delivery",
            FirstDay.PrepareRoom => "Prepare Room 101",
            FirstDay.OpenBusiness => "Open the motel for business",
            FirstDay.CheckIn => "Welcome your first guest",
            FirstDay.ServeGuest => "Deliver an extra towel to Room 101",
            FirstDay.CheckOut => "Check out your first guest",
            FirstDay.HireHousekeeper => "Hire a housekeeper",
            FirstDay.TurnOver => "Prepare Room 101 for its next guest",
            FirstDay.Upgrade => "Upgrade your motel",
            _ => ""
        };

        private void UpdateFirstDay()
        {
            if (caretaker == null || Service.FirstDayStep != FirstDay.FindReception || !InsideOffice(caretaker.Position))
                return;
            if (lan == null || lan.IsHost)
                HandleOpeningDay(0, caretaker.Position);
        }

        private void RequestOpeningDay(int action)
        {
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(OpeningDayAction, new Vector3(action, 0, 0));
            else
                HandleOpeningDay(action, caretaker.Position);
        }

        private void HandleOpeningDay(float action, Vector3 position)
        {
            MotelService service = Service;
            if (action == 0 && InsideOffice(position))
                service.ReachReception();
            else if (AtComputer(position))
            {
                if (action == 1)
                    service.UseReceptionComputer();
                else if (action == 2 || action == 3)
                    service.SetBusinessOpen(action == 2);
                else if (action == 4)
                    service.PurchaseFirstUpgrade();
            }
            if (!service.Equals(Service))
                Service = service;
        }

        private void DrawBusinessControls(Rect area, float scale)
        {
            MotelService service = Service;
            if (!service.GuidedFirstDay || service.FirstDayStep == FirstDay.OpenBusiness)
            {
                string caption = service.OpenForBusiness ? "Close for Business" : "Open for Business";
                if (BookingButton(area, caption, service.OpenForBusiness ? DeskSurface : DeskPriority))
                    RequestOpeningDay(service.OpenForBusiness ? 3 : 2);
            }
            else if (service.FirstDayStep == FirstDay.Upgrade)
            {
                int price = MotelService.FurnitureCatalog[0].Price;
                GUI.enabled = service.Cash >= price;
                if (BookingButton(area, $"Upgrade Room 101 bedding · ${price}", DeskPriority))
                    RequestOpeningDay(4);
                GUI.enabled = true;
            }
            else
                DrawFittedText(area, service.OpenForBusiness ? "Open for Business" : "Closed · Complete room preparation", label);
        }

        private string FirstDayInstruction(MotelService service)
        {
            return service.FirstDayStep switch
            {
                FirstDay.FindReception => "WASD or click to move. Head to reception.",
                FirstDay.OpenComputer => "Go behind the counter and press E to view your funds.",
                FirstDay.OrderSupplies => "Use the recommended starter order in Supplies.",
                FirstDay.ReceiveDelivery => service.CarriedSupplyOrder(LocalWorker) != 0 ?
                    "Carry the crate to the shelves and press E." : "Collect the delivery crate at the bay with E.",
                FirstDay.PrepareRoom => !service.CartInUse ?
                    "Take the stocked cart from Housekeeping, then use it in Room 101." :
                    "In Room 101, finish the starter clean from the cart panel.",
                FirstDay.OpenBusiness => "Use Open for Business on the reception computer.",
                FirstDay.CheckIn => deskCheckInApproved ?
                    "Pick up the key behind the desk and hand it to the guest." :
                    "Confirm check-in in Bookings once the guest reaches reception.",
                FirstDay.ServeGuest => "Speak with your guest and resolve their request from the conversation panel.",
                FirstDay.CheckOut => service.CheckoutWaiting() >= 0 ?
                    "Open Bookings and settle the guest’s bill at reception." : "Your guest checks out this evening.",
                FirstDay.HireHousekeeper => "Open Staff on the reception computer and hire a housekeeper. The candidate costs $55; wages are $25 per day.",
                FirstDay.TurnOver => "Your housekeeper is preparing Room 101. Follow the room progress, or review the motel’s finances in Reports.",
                FirstDay.Upgrade => "Buy the bedding upgrade from the reception computer. Reports also has selectable loans if you need working capital.",
                _ => ""
            };
        }

        private void FollowFirstDay(FirstDay step, MotelService service)
        {
            switch (step)
            {
                case FirstDay.FindReception:
                    SetDestination(MotelWorld.GuestSpawn);
                    break;
                case FirstDay.OpenComputer:
                case FirstDay.OpenBusiness:
                case FirstDay.Upgrade:
                    GoToComputer(OverviewTab);
                    break;
                case FirstDay.OrderSupplies:
                    GoToComputer(SuppliesTab);
                    break;
                case FirstDay.ReceiveDelivery:
                    if (!RequestSupplyDelivery())
                        SetDestination(service.CarriedSupplyOrder(LocalWorker) != 0 ? MotelWorld.SupplyStorage : MotelWorld.DeliveryBay);
                    break;
                case FirstDay.PrepareRoom:
                    if (!service.CartInUse)
                    {
                        if (AtHousekeepingCart(caretaker.Position))
                            RequestPropertyCare(7);
                        else
                            SetDestination(HousekeepingCartTarget(service));
                    }
                    else if (MotelWorld.InteriorRoom(caretaker.Position) != NoRoom)
                    {
                        if ((service.OpenDoors & 1) != 0)
                            SetDestination(MotelWorld.CleaningPoint(0, CleaningTask.MakeBeds));
                        else
                            SelectDoor(0);
                    }
                    else
                        SetDestination(MotelWorld.RoomApproach(0));
                    break;
                case FirstDay.CheckIn:
                    if (deskCheckInApproved && GuestWaiting)
                    {
                        if (selectedKeys.ContainsKey(LocalWorker))
                        {
                            if (MotelWalker.Distance(caretaker.Position, guest.Position) < 1.4f)
                                RequestReception();
                            else
                                SetDestination(guest.Position + Vector3.left * .7f);
                        }
                        else if (AtKeyCounter(caretaker.Position))
                            SetReceptionPanel(ReceptionPanel.Keys);
                        else
                            SetDestination(KeyPickupPoint);
                    }
                    else
                        GoToComputer(ReservationsTab, ReservationView.Arrivals);
                    break;
                case FirstDay.ServeGuest:
                    if (CanReachGuestTask(0, caretaker.Position))
                        OpenGuestMenu(0);
                    else if (service.OwnsGuestTask(0, LocalWorker) && !service.RequestItemCollected(0))
                        TaskDestination(MotelWorld.SupplyStorage);
                    else
                        TaskDestination(GuestTaskDestination(0));
                    break;
                case FirstDay.CheckOut:
                    GoToComputer(ReservationsTab, ReservationView.Departures);
                    break;
                case FirstDay.HireHousekeeper:
                    GoToComputer(StaffTab);
                    break;
            }
        }
    }
}
