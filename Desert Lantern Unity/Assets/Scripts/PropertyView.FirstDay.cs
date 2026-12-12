using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte OpeningDayAction = 36;
        private Rect tutorialGuidePanel;
        private bool tutorialDetailsExpanded;
        private GUIStyle tutorialTitleStyle, tutorialBodyStyle, tutorialMetaStyle, tutorialButtonStyle;

        private void DrawFirstDayGuide(Rect screen, float margin, float scale)
        {
            tutorialGuidePanel = default;
            MotelService service = Service;
            if (!service.GuidedFirstDay || lan != null || isMap || Modal || AtBudgetHotel || AtEvergreen || AtUpscaleHotel)
                return;

            float width = Mathf.Min(316 * scale, screen.width - margin * 2);
            float height = (tutorialDetailsExpanded ? 165 : 142) * scale;
            tutorialGuidePanel = new Rect(screen.xMax - margin - width, margin + 39 * scale, width, height);
            DrawPanelFill(tutorialGuidePanel, new Color32(22, 31, 28, 242));
            DrawPanelFill(new Rect(tutorialGuidePanel.x, tutorialGuidePanel.y, tutorialGuidePanel.width, 2.2f * scale),
                new Color32(204, 171, 108, 255));
            DrawPanelFill(new Rect(tutorialGuidePanel.x, tutorialGuidePanel.yMax - 1, tutorialGuidePanel.width, 1),
                new Color32(80, 106, 88, 235));
            Rect body = new(tutorialGuidePanel.x + 12 * scale, tutorialGuidePanel.y + 8 * scale,
                tutorialGuidePanel.width - 24 * scale, tutorialGuidePanel.height - 16 * scale);
            PrepareTutorialStyles(scale);

            int stage = FirstDayStage(service.FirstDayStep);
            GUI.Label(new Rect(body.x, body.y, body.width - 46 * scale, 15 * scale),
                $"FIRST DAY     {stage:00} / 14", tutorialMetaStyle);
            if (GUI.Button(new Rect(body.xMax - 39 * scale, body.y - 2 * scale, 39 * scale, 18 * scale),
                tutorialDetailsExpanded ? "Less" : "Details", tutorialButtonStyle))
                tutorialDetailsExpanded = !tutorialDetailsExpanded;
            DrawFittedText(new Rect(body.x, body.y + 17 * scale, body.width, 23 * scale),
                FirstDayObjective(service.FirstDayStep), tutorialTitleStyle);
            DrawPanelFill(new Rect(body.x, body.y + 43 * scale, body.width, 3 * scale),
                new Color32(57, 70, 61, 255));
            DrawPanelFill(new Rect(body.x, body.y + 43 * scale, body.width * (stage / 14f), 3 * scale),
                new Color32(207, 174, 108, 255));

            if (tutorialDetailsExpanded)
                DrawFittedText(new Rect(body.x, body.y + 51 * scale, body.width, 31 * scale),
                    FirstDayInstruction(service), tutorialBodyStyle);

            int eventRate = TutorialEventRate(service);
            string status = tutorialTimeAccelerating ? $"TIME SKIP  ×{eventRate}" : MotelService.DisplayTime(service.ClockMinute);
            DrawFittedText(new Rect(body.x, body.y + (tutorialDetailsExpanded ? 83 : 53) * scale,
                body.width * .52f, 18 * scale), status, tutorialMetaStyle);

            float buttonY = body.y + (tutorialDetailsExpanded ? 102 : 72) * scale;
            float gap = 5 * scale;
            float firstWidth = body.width * .33f;
            float secondWidth = body.width * .39f;
            float thirdWidth = body.width - firstWidth - secondWidth - gap * 2;
            RegionalCrimeCase tutorialCrime = Campaign.ActiveCrime;
            string navigationAction = service.FirstDayStep == FirstDay.PrepareRoom && !service.CartInUse &&
                AtHousekeepingCart(caretaker.Position) ? "Load cart" :
                service.FirstDayStep == FirstDay.SecurityIncident && tutorialCrime == null ? "Await incident" :
                service.FirstDayStep == FirstDay.ExploreExpansion ? "Explore county map" : "Navigate";
            if (TutorialButton(new Rect(body.x, buttonY, firstWidth, 27 * scale), navigationAction, scale))
            {
                if (service.FirstDayStep == FirstDay.SecurityIncident && tutorialCrime == null)
                    SkipToTutorialEvent();
                else
                    FollowFirstDay(service.FirstDayStep, service);
            }

            Rect timeButton = new Rect(body.x + firstWidth + gap, buttonY, secondWidth, 30 * scale);
            if (TutorialWaitingForEvent(service))
            {
                if (TutorialButton(timeButton, "Skip to event", scale, true))
                    SkipToTutorialEvent();
            }
            else if (tutorialAutoAdvancePaused && eventRate > 1)
            {
                if (TutorialButton(timeButton, "Resume", scale))
                    tutorialAutoAdvancePaused = false;
            }
            else if (tutorialTimeAccelerating)
            {
                if (TutorialButton(timeButton, "Pause", scale))
                    tutorialAutoAdvancePaused = true;
            }
            else
                DrawFittedText(timeButton, "Time normal", tutorialMetaStyle);

            string finalAction = service.FirstDayStep == FirstDay.ExploreExpansion ? "Skip to free play" : "Skip tutorial";
            if (TutorialButton(new Rect(timeButton.xMax + gap, buttonY, thirdWidth, 27 * scale), finalAction, scale))
            {
                if (service.FirstDayStep == FirstDay.ExploreExpansion)
                {
                    service.CompleteFirstDayTutorial();
                    Service = service;
                    Campaign.Save();
                }
                else
                    SkipFirstDayTutorial();
            }
        }

        private void PrepareTutorialStyles(float scale)
        {
            tutorialTitleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            tutorialBodyStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperLeft, wordWrap = true };
            tutorialMetaStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            tutorialButtonStyle ??= new GUIStyle(GUI.skin.button) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            tutorialTitleStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(15 * scale));
            tutorialTitleStyle.normal.textColor = new Color32(245, 244, 237, 255);
            tutorialBodyStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(11 * scale));
            tutorialBodyStyle.normal.textColor = new Color32(194, 204, 194, 255);
            tutorialMetaStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9 * scale));
            tutorialMetaStyle.normal.textColor = new Color32(220, 193, 135, 255);
            tutorialButtonStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9 * scale));
            tutorialButtonStyle.normal.background = null;
            tutorialButtonStyle.hover.background = null;
            tutorialButtonStyle.active.background = null;
            tutorialButtonStyle.focused.background = null;
            tutorialButtonStyle.normal.textColor = new Color32(239, 237, 225, 255);
            tutorialButtonStyle.hover.textColor = Color.white;
        }

        private bool TutorialButton(Rect rect, string caption, float scale, bool active = false)
        {
            DrawPanelFill(rect, active ? new Color32(77, 88, 68, 255) : new Color32(43, 58, 49, 255));
            DrawPanelFill(new Rect(rect.x, rect.y, rect.width, 1.1f * scale),
                active ? new Color32(221, 190, 126, 255) : new Color32(96, 121, 102, 230));
            return GUI.Button(rect, caption, tutorialButtonStyle);
        }

        private static int FirstDayStage(FirstDay step) => step switch
        {
            FirstDay.FindReception => 1,
            FirstDay.PrepareRoom => 2,
            FirstDay.HireBellhop => 3,
            FirstDay.OpenBusiness => 4,
            FirstDay.CheckIn => 5,
            FirstDay.ObserveBellhop => 6,
            FirstDay.ServeGuest => 7,
            FirstDay.ReviewInventory => 8,
            FirstDay.SecurityIncident => 9,
            FirstDay.CheckOut => 10,
            FirstDay.ReviewPerformance => 11,
            FirstDay.HireHousekeeper => 12,
            FirstDay.TurnOver => 13,
            FirstDay.ExploreExpansion or FirstDay.Complete => 14,
            _ => 1
        };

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
            FirstDay.FindReception => "Arrive at the motel",
            FirstDay.OpenComputer => "Open the reception computer",
            FirstDay.OrderSupplies => "Order your first supplies",
            FirstDay.ReceiveDelivery => "Receive your first delivery",
            FirstDay.PrepareRoom => "Prepare the first guest rooms",
            FirstDay.HireBellhop => "Hire the bellhop before guests arrive",
            FirstDay.OpenBusiness => "Open for morning guests · 9:00 AM",
            FirstDay.CheckIn => "Welcome the morning guests",
            FirstDay.ObserveBellhop => "Watch the bellhop deliver guest luggage",
            FirstDay.ServeGuest => "Respond to a guest request · Noon",
            FirstDay.ReviewInventory => "Review inventory and restock supplies",
            FirstDay.SecurityIncident => "Address a security incident · 3:00 PM",
            FirstDay.CheckOut => "Process evening checkout · 6:00 PM",
            FirstDay.HireHousekeeper => "Hire your first employee · 7:00 PM",
            FirstDay.TurnOver => "Observe automated housekeeping · 8:00 PM",
            FirstDay.ReviewPerformance => "Review today’s business performance",
            FirstDay.ExploreExpansion => "Explore business expansion",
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
                FirstDay.ReceiveDelivery => service.TutorialUsesRevisedFlow ?
                    "Your tutorial order is being delivered and will be stocked automatically." :
                    service.CarriedSupplyOrder(LocalWorker) != 0 ?
                    "Carry the crate to the shelves and press E." : "Collect the delivery crate at the bay with E.",
                FirstDay.PrepareRoom => !service.CartInUse ?
                    "Take the stocked cart from Housekeeping and prepare Rooms 101 and 102." :
                    $"In Room {service.FirstDayRoomToPrepare + 101}, finish the room checklist using the cart.",
                FirstDay.HireBellhop => "Open Staff at reception and hire the bellhop for $55. They will meet the guests and carry their bags to the room.",
                FirstDay.OpenBusiness => "Use Open for Business on the reception computer.",
                FirstDay.CheckIn => deskCheckInApproved ?
                    "Pick up the key behind the desk and hand it to the guest." :
                    "Confirm check-in in Bookings once the guest reaches reception.",
                FirstDay.ObserveBellhop => service.Bag == LuggageStatus.InCar
                    ? "The bellhop is collecting the guests’ luggage from the vehicle." :
                    "Follow the bellhop into Room 101 and watch the luggage handoff.",
                FirstDay.ServeGuest => service.RequestDue(0) ? "Speak with your guest and resolve the towel request." :
                    "The guest will need an extra towel at noon. You can review operations while you wait.",
                FirstDay.ReviewInventory => "Review the shelves, then place the single required towel and toiletries restock order.",
                FirstDay.SecurityIncident => Campaign.ActiveCrime == null ?
                    "A practice shoplifting incident is scheduled for 3:00 PM. No tutorial crime can reduce your funds or reputation." :
                    Campaign.ActiveCrime.status == (int)RegionalCrimeStatus.PoliceEnRoute ?
                    "County officers are driving to the motel. Stay at normal time while the response is active." :
                    Campaign.ActiveCrime.status == (int)RegionalCrimeStatus.ResponseInProgress ?
                    "The officer is approaching the suspect. The objective completes after the report is resolved." :
                    "Approach the shoplifting suspect and ask them to return the practice item, report it, or dismiss the incident.",
                FirstDay.CheckOut => service.CheckoutWaiting() >= 0 ?
                    "Open Bookings and settle the guest’s bill at reception." : "Your guest checks out this evening.",
                FirstDay.HireHousekeeper => "At 7:00 PM, open Staff and hire the housekeeper. Hiring costs $55; wages begin after the tutorial day.",
                FirstDay.TurnOver => "Watch your housekeeper prepare Room 101. Auto-time can be paused if you want to observe each task.",
                FirstDay.ReviewPerformance => "Open Accounting on the reception computer to review revenue, expenses, and profit. Loan options are available if needed.",
                FirstDay.ExploreExpansion => "Open the county map to explore nearby business opportunities. Choose Begin Managing when ready.",
                FirstDay.Upgrade => "Reports has selectable loan offers if you need working capital.",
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
                    int roomToPrepare = service.FirstDayRoomToPrepare;
                    if (roomToPrepare < 0) break;
                    if (!service.CartInUse)
                    {
                        if (AtHousekeepingCart(caretaker.Position))
                            RequestPropertyCare(7);
                        else
                            SetDestination(HousekeepingCartTarget(service));
                    }
                    else if (MotelWorld.InteriorRoom(caretaker.Position) != NoRoom)
                    {
                        if ((service.OpenDoors & (1 << roomToPrepare)) != 0)
                            SetDestination(MotelWorld.CleaningPoint(roomToPrepare, CleaningTask.MakeBeds));
                        else
                            SelectDoor(roomToPrepare);
                    }
                    else if (NearRoom() == roomToPrepare)
                    {
                        if ((service.OpenDoors & (1 << roomToPrepare)) != 0)
                            SetDestination(MotelWorld.CleaningPoint(roomToPrepare, CleaningTask.MakeBeds));
                        else
                            RequestDoor(roomToPrepare);
                    }
                    else
                        SetDestination(MotelWorld.RoomApproach(roomToPrepare));
                    break;
                case FirstDay.HireBellhop:
                    GoToComputer(StaffTab);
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
                case FirstDay.ObserveBellhop:
                    SetDestination(MotelWorld.CarApproach(0) + Vector3.right * 1.4f);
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
                case FirstDay.TurnOver:
                    SetDestination(MotelWorld.RoomApproach(0));
                    break;
                case FirstDay.ReviewInventory:
                    GoToComputer(SuppliesTab);
                    break;
                case FirstDay.ReviewPerformance:
                    GoToComputer(ReportsTab);
                    break;
                case FirstDay.SecurityIncident:
                    if (Campaign.ActiveCrime is RegionalCrimeCase crime)
                        SetDestination(crime.position + Vector3.back * 1.8f);
                    break;
                case FirstDay.ExploreExpansion:
                    PropertyTravelManager.ReturnToCounty();
                    break;
            }
        }
    }
}
