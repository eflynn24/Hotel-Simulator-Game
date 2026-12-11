using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static int BudgetSlot => CountyPortfolio.MapSlot(PropertyId.BudgetHotel);
        private bool AtBudgetHotel => regionalTerrain != null && caretaker != null && !Driving &&
            Mathf.Abs(caretaker.Position.x - ForestRegion.Hotel.x) < 4.4f &&
            Mathf.Abs(caretaker.Position.z - ForestRegion.Hotel.z) < 4.3f;
        private enum HotelDeskTab { Operations, Reservations, Employees }
        private bool budgetComputer, budgetAcquisition;
        private HotelDeskTab hotelDeskTab;
        private string reservationName = "", reservationStatus;
        private int reservationLead = 1, reservationRooms = 1;
        private string budgetFeedback;

        private bool InteractWithBudgetHotel()
        {
            if (!AtBudgetHotel)
                return false;
            if (!Campaign.Owned(BudgetSlot))
            {
                if (NearBudgetStation(BudgetTestLobby.DeskApproach))
                    SetBudgetAcquisition(true);
                else
                    budgetFeedback = "Visit reception to review this property.";
                return true;
            }
            if (NearBudgetStation(BudgetTestLobby.DeskApproach))
                SetBudgetComputer(true);
            else if (NearBudgetStation(BudgetTestLobby.HousekeepingStation))
                RunBudgetStation(1);
            else if (NearBudgetStation(BudgetTestLobby.DeliveryStation))
                RunBudgetStation(0);
            return true;
        }

        private void SetBudgetAcquisition(bool open)
        {
            budgetAcquisition = open;
            walkRoute.Clear();
            SetActorPause(open);
        }

        private void DrawBudgetAcquisition(Rect screen, float scale)
        {
            Rect panel = DrawOverlay(screen, 236 * scale, scale);
            float x = panel.x + 16 * scale, width = panel.width - 32 * scale;
            var offer = CountyPortfolio.Offers[BudgetSlot];
            GUI.Label(new Rect(x, panel.y + 9 * scale, width, 43 * scale), "Riverside Budget Hotel", title);
            GUI.Label(new Rect(x, panel.y + 59 * scale, width, 28 * scale),
                $"{offer.Rooms} rooms  ·  Asking price ${offer.Price:N0}", detail);
            bool available = Campaign.Available(BudgetSlot);
            GUI.Label(new Rect(x, panel.y + 91 * scale, width, 29 * scale),
                available ? $"Group funds ${Campaign.Funds:N0}" : "Staff all roles at Desert Lantern Motel to unlock.", label);
            GUI.enabled = available && Campaign.Funds >= offer.Price;
            if (DrawButton(new Rect(x, panel.y + 127 * scale, width, 34 * scale), "Purchase property") &&
                Campaign.BuyProperty(BudgetSlot))
            {
                Campaign.Visit(BudgetSlot);
                SetBudgetAcquisition(false);
                budgetFeedback = "Acquired. You can now use the reception computer.";
            }
            GUI.enabled = true;
            if (DrawButton(new Rect(x, panel.y + 176 * scale, width, 34 * scale), "Close"))
                SetBudgetAcquisition(false);
        }

        private bool NearBudgetStation(Vector3 station) => MotelWalker.Distance(caretaker.Position, station + ForestRegion.Hotel) < 1.28f;

        private void SetBudgetComputer(bool open)
        {
            if (open && !Campaign.Owned(BudgetSlot))
                return;
            countyProperty = BudgetSlot;
            budgetComputer = open;
            hotelDeskTab = HotelDeskTab.Operations;
            countyScroll = Vector2.zero;
            walkRoute.Clear();
            SetActorPause(open);
        }

        private void RunBudgetStation(int action)
        {
            if (action == 0 && Campaign.HotelDeliveryReady(PropertyId.BudgetHotel))
                action = 6;
            bool worked = Campaign.RunHotelAction(PropertyId.BudgetHotel, action);
            budgetFeedback = worked ? action switch
            {
                0 => "Bulk stock ordered.",
                6 => "Delivery unpacked.",
                _ => "Available rooms prepared."
            } : action == 0 ? "Check operating cash and current orders." : "No available task at this station.";
            if (worked)
                Campaign.Save();
        }

        private void DrawBudgetLobby(Rect screen, float margin, float scale)
        {
            DrawForestMinimap(screen, margin, scale);
            if (!Campaign.Owned(BudgetSlot))
            {
                GUI.Label(new Rect(margin, screen.yMax - margin - 30 * scale, screen.width - 2 * margin, 30 * scale),
                    budgetFeedback ?? $"Riverside Budget Hotel · Press {Binding(Control.Interact)} at reception to review purchase", detail);
                if (DrawWorldButton(ForestRegion.Hotel + BudgetTestLobby.Computer + Vector3.up * .35f,
                    "Property information", 150 * scale, scale))
                {
                    if (NearBudgetStation(BudgetTestLobby.DeskApproach)) SetBudgetAcquisition(true);
                    else SetDestination(ForestRegion.Hotel + BudgetTestLobby.DeskApproach);
                }
                return;
            }

            if (DrawWorldButton(ForestRegion.Hotel + BudgetTestLobby.Computer + Vector3.up * .35f, "Reception computer", 150 * scale, scale))
            {
                if (NearBudgetStation(BudgetTestLobby.DeskApproach))
                    SetBudgetComputer(true);
                else
                    SetDestination(ForestRegion.Hotel + BudgetTestLobby.DeskApproach);
            }
            DrawBudgetStation(BudgetTestLobby.HousekeepingStation, "Housekeeping", 1, scale);
            DrawBudgetStation(BudgetTestLobby.DeliveryStation, "Bulk inventory", 0, scale);

            var state = Campaign.Business(PropertyId.BudgetHotel);
            Rect hud = new Rect(margin, screen.yMax - margin - 57 * scale, Mathf.Min(570 * scale, screen.width - 2 * margin), 57 * scale);
            Fill(hud, Ink);
            GUI.Label(new Rect(hud.x + 9 * scale, hud.y + 2 * scale, hud.width - 18 * scale, 26 * scale),
                $"Budget Hotel · {state.occupied}/20 occupied · {state.prepared} ready · ${state.cash:N0}", detail);
            GUI.Label(new Rect(hud.x + 9 * scale, hud.y + 28 * scale, hud.width - 18 * scale, 26 * scale),
                budgetFeedback ?? $"Approach a station and press {Binding(Control.Interact)}, or select its marker.", label);
        }

        private void DrawBudgetStation(Vector3 station, string title, int action, float scale)
        {
            if (!DrawWorldButton(ForestRegion.Hotel + station + Vector3.up * 1.25f, title, 126 * scale, scale))
                return;
            if (NearBudgetStation(station))
                RunBudgetStation(action);
            else
                SetDestination(ForestRegion.Hotel + station);
        }

        private void DrawBudgetComputer(Rect screen, float scale)
        {
            PrepareCountyStyles(scale);
            PrepareSettingsStyles(scale);
            Rect panel = DrawOverlay(screen, 400 * scale, scale);
            float x = panel.x + 15 * scale, width = panel.width - 30 * scale;
            GUI.Label(new Rect(x, panel.y + 9 * scale, width, 49 * scale), "Budget Hotel desk", title);
            float tabWidth = (width - 12 * scale) / 3;
            for (int i = 0; i < 3; i++)
            {
                HotelDeskTab tab = (HotelDeskTab)i;
                var button = new Rect(x + i * (tabWidth + 6 * scale), panel.y + 59 * scale, tabWidth, 30 * scale);
                if (SettingsButton(button, tab.ToString(), hotelDeskTab == tab))
                {
                    hotelDeskTab = tab;
                    countyScroll = Vector2.zero;
                }
            }
            var area = new Rect(x, panel.y + 100 * scale, width, 236 * scale);
            if (hotelDeskTab == HotelDeskTab.Employees)
                DrawCountyStaff(area, scale);
            else if (hotelDeskTab == HotelDeskTab.Reservations)
                DrawBudgetReservations(area, scale);
            else
                DrawHotelOperations(area, scale);
            if (DrawButton(new Rect(x, panel.y + 351 * scale, width, 35 * scale), "Close computer"))
                SetBudgetComputer(false);
        }
        private void DrawBudgetReservations(Rect area, float scale)
        {
            var bookings = Campaign.HotelReservations(PropertyId.BudgetHotel);
            countyScroll = GUI.BeginScrollView(area, countyScroll,
                new Rect(0, 0, area.width - 18 * scale, Mathf.Max(area.height, (156 + bookings.Count * 34) * scale)));
            float width = area.width - 20 * scale;
            GUI.Label(new Rect(0, 0, 75 * scale, 29 * scale), "Guest name", settingsLabelStyle);
            reservationName = GUI.TextField(new Rect(76 * scale, 2 * scale, width - 76 * scale, 25 * scale), reservationName, 48);
            var row = new Rect(0, 31 * scale, width, 40 * scale);
            float days = reservationLead;
            SettingSlider(ref row, "Days until arrival", "reservation.lead", ref days, 1, 30, scale, " d", false);
            reservationLead = Mathf.RoundToInt(days);
            float rooms = reservationRooms;
            SettingSlider(ref row, "Rooms", "reservation.rooms", ref rooms, 1, 20, scale, " room", false);
            reservationRooms = Mathf.RoundToInt(rooms);
            row.y += 4 * scale;
            if (SettingsButton(new Rect(0, row.y, 130 * scale, 30 * scale), "Book one night", primary: true))
            {
                bool saved = Campaign.ReserveHotelRooms(PropertyId.BudgetHotel, reservationName,
                    Campaign.Day + reservationLead, reservationRooms);
                reservationStatus = saved ? "Reservation saved" : "Enter a name and check room availability.";
                if (saved) reservationName = "";
            }
            GUI.Label(new Rect(137 * scale, row.y, width - 137 * scale, 30 * scale), reservationStatus ?? "", settingsLabelStyle);
            row.y += 35 * scale;
            for (int i = 0; i < bookings.Count; i++)
            {
                var booking = bookings[i];
                GUI.Label(new Rect(0, row.y, width - 81 * scale, 30 * scale),
                    $"{booking.guest} · Day {booking.arrivalDay + 1} · {booking.rooms} rooms" +
                    (booking.arrivalDay == Campaign.Day ? $" · {booking.checkedIn} checked in" : ""), settingsLabelStyle);
                if (booking.arrivalDay > Campaign.Day &&
                    SettingsButton(new Rect(width - 75 * scale, row.y, 75 * scale, 28 * scale), "Cancel") &&
                    Campaign.CancelHotelReservation(PropertyId.BudgetHotel, booking))
                    break;
                row.y += 34 * scale;
            }
            GUI.EndScrollView();
        }
    }
}
