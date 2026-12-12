using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte PropertyCareAction = 22;
        private int inspectionRoom;
        private Fixture inspectedFixture;
        private int reportPeriod;
        private int loanOfferSelection;
        private static readonly string[] AccountNames =
            { "Room revenue", "Guest service & tips", "Payroll", "Supplies", "Maintenance & insurance", "Electricity", "Water", "Internet", "Guest adjustments", "Financing cash flow" };

        private static string FixtureName(Fixture fixture) => fixture switch
        {
            Fixture.AirConditioner => "Air conditioner",
            Fixture.DoorLock => "Door lock",
            _ => fixture.ToString()
        };

        private static string FixtureProblem(Fixture fixture) => fixture switch
        {
            Fixture.Toilet => "Clogged toilet",
            Fixture.Sink => "Leaking supply line",
            Fixture.Shower => "No hot water",
            Fixture.AirConditioner => "Insufficient cooling",
            Fixture.Television => "Broken display",
            Fixture.Lights => "Burned-out bulb",
            Fixture.DoorLock => "Jammed lock",
            Fixture.Fridge => "Stopped cooling",
            Fixture.Washer => "Mechanical failure",
            _ => "Internet connection failure"
        };

        private static Vector3 InspectionPoint(int room, Fixture fixture)
        {
            if (fixture == Fixture.Washer)
                return MotelWorld.LaundryApproach;
            if (fixture == Fixture.Router)
                return MotelWorld.ComputerApproach;
            float x = MotelWorld.RoomX[room];
            float level = MotelWorld.FloorHeight(room);
            return fixture switch
            {
                Fixture.Toilet => new Vector3(x + .04f, level, 12.26f),
                Fixture.Sink => new Vector3(x + .78f, level, 12.39f),
                Fixture.Shower => new Vector3(x + 1.71f, level, 11.97f),
                Fixture.AirConditioner => new Vector3(x + 1.43f, level, 7.02f),
                Fixture.Television => new Vector3(x + 1.38f, level, 9.42f),
                Fixture.Lights => new Vector3(x, level, 9.90f),
                Fixture.Fridge => new Vector3(x + 1.40f, level, 9.62f),
                _ => MotelWorld.RoomApproach(room)
            };
        }

        private static bool AtFixture(int room, Fixture fixture, Vector3 position)
        {
            Vector3 target = InspectionPoint(room, fixture);
            return MotelWorld.NearFloor(position, target) && MotelWalker.Distance(position, target) < 1.12f &&
                (fixture is Fixture.Washer or Fixture.Router or Fixture.DoorLock ||
                    MotelWorld.SameGuestRoomSection(room, position, target));
        }

        private void RequestPropertyCare(int operation, int room = 0, Fixture fixture = Fixture.Toilet)
        {
            Vector3 data = new Vector3(operation, room, (int)fixture);
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(PropertyCareAction, data);
            else
                HandlePropertyCare(LocalWorker, data, caretaker.Position);
        }

        private void HandlePropertyCare(ulong worker, Vector3 data, Vector3 position)
        {
            if (!(data.x >= 0 && data.x <= 11 && data.y >= 0 && data.y < Guests.Length &&
                data.z >= 0 && data.z <= (int)Fixture.Router) ||
                data.x != Mathf.Floor(data.x) || data.y != Mathf.Floor(data.y) || data.z != Mathf.Floor(data.z))
                return;
            int operation = (int)data.x;
            int room = (int)data.y;
            Fixture fixture = (Fixture)(int)data.z;
            MotelService service = Service;
            if (operation <= 1 && AtFixture(room, fixture, position) &&
                service.CanWorkOperation(OperationKind.Maintenance, (fixture is Fixture.Washer or Fixture.Router ? 0 : room) +
                    (int)fixture * MotelService.RoomCount, 0, worker))
                service.Repair(room, fixture, operation == 1);
            else if (operation == 2 && AtFixture(room, Fixture.DoorLock, position))
                service.ToggleRoomClosure(room);
            else if (AtComputer(position) && (operation == 3 || operation == 4))
                service.BuyMaintenanceStock(operation == 4);
            else if (AtComputer(position) && operation == 5)
                service.ManageFinances(room switch { 0 => 0, 1 => 2, 2 => 3, _ => 4 });
            else if (AtComputer(position) && operation == 6)
                service.ManageFinances(1);
            else if (operation == 7 && (service.CartInUse ? AtCartStation(position) : AtHousekeepingCart(position)))
                service.ToggleHousekeepingCart(worker);
            else if (operation == 10)
                service.ParkHousekeepingCart(worker, position);
            else if (operation == 8 && NearActiveGuest(room, position))
                service.ResolveGuestIssue(room, (GuestIssue)(int)data.z);
            else if (operation == 9 && AtRack(room, position))
                service.CollectForgottenItem(room);
            else if (operation == 11 && MotelWorld.InteriorRoom(position) == room &&
                service.CompleteStarterRoomPreparation(room, worker))
            {
                service.ParkHousekeepingCart(worker, position);
                caretaker.ReachFor(MotelWorld.CleaningPoint(room, CleaningTask.MakeBeds) + Vector3.up * .9f,
                    .8f, .05f, HandPose.Reach);
                lastCleanedRoom = room;
                checklistVisibleUntil = Time.unscaledTime + 6f;
            }
            Service = service;
        }

        private bool NearActiveGuest(int room, Vector3 position)
        {
            MotelWalker actor = visitorRoom == room ? serviceVisitor : backgroundGuests[room];
            return actor != null && MotelWorld.NearFloor(position, actor.Position) &&
                MotelWalker.Distance(position, actor.Position) < 1.4f;
        }

        private static string ActivityLabel(GuestActivity activity) => activity switch
        {
            GuestActivity.AtAttractions => "Visiting local attractions",
            GuestActivity.AtVending => "At vending",
            GuestActivity.HostingVisitor => "Hosting a visitor",
            GuestActivity.Walking => "Walking around the property",
            GuestActivity.Socializing => "Talking with other guests",
            GuestActivity.Showering => "Using the shower",
            GuestActivity.WatchingTelevision => "Watching television",
            GuestActivity.SeekingHelp => "Looking for assistance",
            _ => "On property"
        };

        private static string IssueLabel(GuestIssue issue) => issue switch
        {
            GuestIssue.ExtraNight => "Guest requests an additional night",
            GuestIssue.LostKey => "Guest lost their room key",
            GuestIssue.Equipment => "Guest is reporting broken equipment",
            GuestIssue.Charges => "Guest disputes a charge",
            GuestIssue.Noise => "Guest reports late-night noise",
            _ => "Guest is refusing to leave"
        };

        private static string IssueActionLabel(GuestIssue issue) => issue switch
        {
            GuestIssue.ExtraNight => "Approve another night if available",
            GuestIssue.LostKey => "Issue a replacement key",
            GuestIssue.Equipment => "Refund $15",
            GuestIssue.Charges => "Refund $12",
            GuestIssue.Noise => "Resolve noise complaint",
            _ => "Ask the guest to check out"
        };

        private void InspectFixture(int room, Fixture fixture)
        {
            inspectionRoom = room;
            inspectedFixture = fixture;
            SetReceptionPanel(ReceptionPanel.Maintenance);
        }

        private void DrawMaintenanceMarkers(float scale)
        {
            Vector3 point = caretaker.Position;
            if (MotelWorld.InsideUtility(point))
            {
                if (Service.WasherBroken && DrawWorldButton(MotelWorld.LaundryApproach + Vector3.up * 1.65f,
                    "Inspect washer", 128 * scale, scale))
                {
                    if (AtFixture(0, Fixture.Washer, point))
                        InspectFixture(0, Fixture.Washer);
                    else
                        SetDestination(InspectionPoint(0, Fixture.Washer));
                }
                return;
            }

            int room = MotelWorld.InteriorRoom(point);
            if (room == NoRoom)
                return;
            if (Service.ForgottenItem(room) && DrawWorldButton(MotelWorld.BagDrop(room) + Vector3.up * .82f,
                "Collect lost property", 152 * scale, scale))
            {
                if (AtRack(room, point))
                    RequestPropertyCare(9, room);
                else
                    SetDestination(MotelWorld.BagDrop(room));
            }

            Fixture closest = Fixture.DoorLock;
            float distance = 1.15f;
            for (int index = 0; index < MotelService.RoomFixtureCount; index++)
            {
                var fixture = (Fixture)index;
                Vector3 target = InspectionPoint(room, fixture);
                if (fixture != Fixture.DoorLock && !MotelWorld.SameGuestRoomSection(room, point, target))
                    continue;
                float candidate = MotelWalker.Distance(point, target);
                if (candidate < distance)
                {
                    distance = candidate;
                    closest = fixture;
                }
            }
            if (closest != Fixture.DoorLock && DrawWorldButton(InspectionPoint(room, closest) + Vector3.up * 1.27f,
                $"Inspect {FixtureName(closest).ToLowerInvariant()}", 150 * scale, scale))
                InspectFixture(room, closest);
        }

        private void DrawMaintenance(Rect area, float scale)
        {
            MotelService service = Service;
            int condition = service.Condition(inspectionRoom, inspectedFixture);
            bool broken = service.IsBroken(inspectionRoom, inspectedFixture);
            GUI.Label(new Rect(area.x, area.y, area.width, 32 * scale),
                $"{FixtureName(inspectedFixture)} · {condition}% condition", detail);
            GUI.Label(new Rect(area.x, area.y + 34 * scale, area.width, 30 * scale),
                broken ? FixtureProblem(inspectedFixture) : condition < 60 ? "Worn from use" : "Operational", label);
            GUI.enabled = condition < 100 && service.RepairParts > 0;
            if (DrawButton(new Rect(area.x, area.y + 76 * scale, area.width, 32 * scale),
                $"Repair with toolkit · {service.RepairParts} parts"))
                RequestPropertyCare(0, inspectionRoom, inspectedFixture);
            GUI.enabled = condition < 100;
            if (DrawButton(new Rect(area.x, area.y + 118 * scale, area.width, 32 * scale),
                $"Replace equipment · ${(service.Insured && broken ? 24 : 65)}"))
                RequestPropertyCare(1, inspectionRoom, inspectedFixture);
            GUI.enabled = true;
            if (inspectedFixture == Fixture.DoorLock && DrawButton(
                new Rect(area.x, area.y + 165 * scale, area.width, 32 * scale),
                service.RoomClosed(inspectionRoom) ? "Reopen room" : "Take room out of service"))
                RequestPropertyCare(2, inspectionRoom);
        }

        private static readonly string[] ReportPeriods = { "Today", "This week", "This month" };

        private void DrawFinancialReport(Rect panel, float x, float width, float scale)
        {
            MotelService service = Service;
            float y = panel.y + 105 * scale;
            float periodWidth = 88 * scale;
            for (int period = 0; period < ReportPeriods.Length; period++)
                if (BookingButton(new Rect(x + period * periodWidth, y, periodWidth - 4 * scale, 28 * scale),
                    ReportPeriods[period], reportPeriod == period ? DeskPriority : DeskSurface))
                    reportPeriod = period;
            DrawDeskSummary(new Rect(x + 3 * periodWidth + 4 * scale, y, width - 3 * periodWidth - 4 * scale, 28 * scale), scale,
                $"Cash ${service.Cash} · Loan ${service.LoanBalance} · Daily ${service.LoanDailyPayment}");
            int profit = 0;
            int rows = (AccountNames.Length + 1) / 2;
            float column = (width - 10 * scale) / 2;
            for (int account = 0; account < AccountNames.Length; account++)
            {
                int value = service.ReportAmount(reportPeriod, (Account)account);
                if (account != (int)Account.Financing)
                    profit += value;
                float left = x + (account / rows) * (column + 10 * scale);
                var row = new Rect(left, y + (34 + account % rows * 27) * scale, column, 25 * scale);
                if (account % rows % 2 == 0)
                    Fill(row, DesktopPaper);
                DrawFittedText(new Rect(row.x + 7 * scale, row.y, column - 82 * scale, row.height), AccountNames[account], detail);
                DrawFittedText(new Rect(row.xMax - 72 * scale, row.y, 68 * scale, row.height),
                    value.ToString("+$0;-$0;$0"), label);
            }
            DrawDeskSummary(new Rect(x, y + 180 * scale, width, 27 * scale), scale,
                $"Profit / loss   {profit:+$0;-$0;$0}");
            float half = width / 2;
            GUI.enabled = !service.GuidedFirstDay;
            if (DrawButton(new Rect(x, y + 211 * scale, half - 3 * scale, 29 * scale),
                service.GuidedFirstDay ? "Unavailable During Tutorial" : "Parts ×3 · $18"))
                RequestPropertyCare(3);
            if (DrawButton(new Rect(x + half, y + 211 * scale, half, 29 * scale),
                service.GuidedFirstDay ? "Unavailable During Tutorial" : "Disinfectant ×4 · $12"))
                RequestPropertyCare(4);
            GUI.enabled = true;
            float loanWidth = width / MotelService.LoanOffers.Length;
            for (int offer = 0; offer < MotelService.LoanOffers.Length; offer++)
            {
                if (BookingButton(new Rect(x + offer * loanWidth, y + 245 * scale, loanWidth - 3 * scale, 28 * scale),
                    $"${MotelService.LoanOffers[offer]}", loanOfferSelection == offer ? DeskPriority : DeskSurface))
                    loanOfferSelection = offer;
            }
            GUI.enabled = service.LoanBalance == 0;
            if (BookingButton(new Rect(x, y + 276 * scale, half - 3 * scale, 29 * scale),
                service.LoanBalance > 0 ? "Loan active" : $"Borrow ${MotelService.LoanOffers[loanOfferSelection]}", DeskPriority))
                RequestPropertyCare(5, loanOfferSelection);
            GUI.enabled = !service.GuidedFirstDay && service.LoanBalance > 0 && service.Cash > 0;
            if (DrawButton(new Rect(x + half, y + 276 * scale, half, 29 * scale),
                service.GuidedFirstDay ? "Repayment after tutorial" :
                    service.LoanBalance > 0 ? $"Repay ${Mathf.Min(service.Cash, service.LoanBalance)}" : "No loan to repay"))
                RequestPropertyCare(5, 3);
            GUI.enabled = !service.GuidedFirstDay;
            if (DrawButton(new Rect(x, y + 307 * scale, half - 3 * scale, 29 * scale),
                service.GuidedFirstDay ? "Unavailable During Tutorial" :
                    service.Insured ? "Cancel insurance" : "Insure · $6/day"))
                RequestPropertyCare(6);
            GUI.enabled = true;
            if (DrawButton(new Rect(x + half, y + 307 * scale, half, 29 * scale), "Inspect router"))
            {
                SetComputerVisible(false);
                InspectFixture(0, Fixture.Router);
            }
            if (lan == null && DrawButton(new Rect(x, y + 338 * scale, width, 29 * scale), "County statements"))
            {
                SetComputerVisible(false);
                SetReceptionPanel(ReceptionPanel.Portfolio);
            }
        }
    }
}
