using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static int BudgetSlot => CountyPortfolio.MapSlot(PropertyId.BudgetHotel);
        private bool IsAtRiversideSite => regionalTerrain != null && caretaker != null && RiversideHotelLayout.Contains(caretaker.Position);
        private bool AtBudgetHotel => IsAtRiversideSite && !Driving;
        private enum HotelDeskTab { Operations, Reservations, Rooms, Employees, Finances }
        private static readonly HotelDeskTab[] HotelDeskTabs =
            (HotelDeskTab[])System.Enum.GetValues(typeof(HotelDeskTab));
        private bool budgetComputer, budgetAcquisition;
        private HotelDeskTab hotelDeskTab;
        private PropertyId deskHotel = PropertyId.BudgetHotel;
        private string reservationName = "", reservationStatus;
        private int reservationLead = 1, reservationRooms = 1, reservationCategory;
        private string budgetFeedback;

        private bool InteractWithBudgetHotel()
        {
            if (!AtBudgetHotel)
                return false;
            if (!Campaign.Owned(BudgetSlot))
            {
                if (NearBudgetStation(RiversideHotelLayout.DeskApproach))
                    SetBudgetAcquisition(true);
                else
                    budgetFeedback = "Visit reception to review this property.";
                return true;
            }
            if (NearBudgetStation(RiversideHotelLayout.DeskApproach))
                SetBudgetComputer(true);
            else if (NearBudgetStation(RiversideHotelLayout.Housekeeping))
                RunBudgetStation(1);
            else if (NearBudgetStation(RiversideHotelLayout.Inventory))
                RunBudgetStation(0);
            else if (NearBudgetStation(RiversideHotelLayout.Laundry))
                RunBudgetStation(24);
            else if (NearBudgetStation(RiversideHotelLayout.Maintenance))
                RunBudgetStation(21);
            else if (NearBudgetStation(RiversideHotelLayout.Breakfast))
                RunBudgetStation((int)HotelFacilityAction.Breakfast);
            else if (NearBudgetStation(RiversideHotelLayout.Dining))
                RunBudgetStation((int)HotelFacilityAction.CleanPublicAreas);
            else if (NearBudgetStation(RiversideHotelLayout.Vending))
                RunBudgetStation((int)HotelFacilityAction.Vending);
            else if (RiversideHotelLayout.TryRoom(caretaker.Position, out int room))
                ServiceRiversideRoom(room);
            return true;
        }

        private void SetBudgetAcquisition(bool open)
        {
            if (open && !AtEvergreen) deskHotel = PropertyId.BudgetHotel;
            budgetAcquisition = open;
            walkRoute.Clear();
            SetActorPause(open);
        }

        private void DrawBudgetAcquisition(Rect screen, float scale)
        {
            Rect panel = DrawOverlay(screen, 236 * scale, scale);
            float x = panel.x + 16 * scale, width = panel.width - 32 * scale;
            int slot = CountyPortfolio.MapSlot(deskHotel);
            var offer = CountyPortfolio.Offers[slot];
            GUI.Label(new Rect(x, panel.y + 9 * scale, width, 43 * scale), offer.Name, title);
            GUI.Label(new Rect(x, panel.y + 59 * scale, width, 28 * scale),
                $"{offer.Rooms} rooms  ·  Asking price ${offer.Price:N0}", detail);
            bool available = Campaign.Available(slot);
            GUI.Label(new Rect(x, panel.y + 91 * scale, width, 29 * scale),
                Campaign.TutorialInProgress ? "Unavailable During Tutorial · tour the property freely." :
                    available ? $"Group funds ${Campaign.Funds:N0}" : $"Staff {CountyPortfolio.PropertyName(offer.Requires)} to unlock.", label);
            GUI.enabled = available && Campaign.Funds >= offer.Price;
            if (DrawButton(new Rect(x, panel.y + 127 * scale, width, 34 * scale),
                Campaign.TutorialInProgress ? "Unavailable During Tutorial" : "Purchase property") &&
                Campaign.BuyProperty(slot))
            {
                Campaign.Visit(slot);
                SetBudgetAcquisition(false);
                budgetFeedback = "Acquired. You can now use the reception computer.";
            }
            GUI.enabled = true;
            if (DrawButton(new Rect(x, panel.y + 176 * scale, width, 34 * scale), "Close"))
                SetBudgetAcquisition(false);
        }

        private bool NearBudgetStation(Vector3 station) => Vector3.Distance(caretaker.Position, station + ForestRegion.Hotel) < 1.40f;

        private void SetBudgetComputer(bool open) => SetHotelComputer(open, open ? PropertyId.BudgetHotel : deskHotel);

        private void SetHotelComputer(bool open, PropertyId property)
        {
            int slot = CountyPortfolio.MapSlot(property);
            if (open && !Campaign.Owned(slot)) return;
            deskHotel = property;
            countyProperty = slot;
            budgetComputer = open;
            hotelDeskTab = HotelDeskTab.Operations;
            reservationCategory = Mathf.Min(reservationCategory, CountyPortfolio.RoomCategoryCount(property));
            countyScroll = Vector2.zero;
            if (open)
                ledgerProperty = property;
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
                21 => "Equipment serviced.",
                24 => "Linen washed and moved to clean stock.",
                (int)HotelFacilityAction.Breakfast => "Continental breakfast stocked and ready.",
                (int)HotelFacilityAction.CleanPublicAreas => "Breakfast room and public areas cleaned.",
                (int)HotelFacilityAction.Vending => "Vending stock and dispenser serviced.",
                _ => "Available rooms prepared."
            } : action == 0 ? "Check operating cash and current orders." : "No available task at this station.";
            if (worked)
                Campaign.Save();
        }

        private void DrawBudgetLobby(Rect screen, float margin, float scale)
        {
            DrawForestMinimap(screen, margin, scale);
            DrawVehiclePrompt(screen, margin, scale);
            if (!Campaign.Owned(BudgetSlot))
            {
                GUI.Label(new Rect(margin, screen.yMax - margin - 30 * scale, screen.width - 2 * margin, 30 * scale),
                    budgetFeedback ?? $"{RiversideHotelLayout.Name} · Press {Binding(Control.Interact)} at reception to review purchase", detail);
                if (MotelWalker.Distance(caretaker.Position, ForestRegion.Hotel + RiversideHotelLayout.DeskApproach) < 20 &&
                    DrawWorldButton(ForestRegion.Hotel + RiversideHotelLayout.Computer + Vector3.up * .35f,
                    "Property information", 150 * scale, scale))
                {
                    if (NearBudgetStation(RiversideHotelLayout.DeskApproach)) SetBudgetAcquisition(true);
                    else WalkToRiversideStation(RiversideHotelLayout.DeskApproach);
                }
                return;
            }

            if (MotelWalker.Distance(caretaker.Position, ForestRegion.Hotel + RiversideHotelLayout.DeskApproach) < 20 &&
                DrawWorldButton(ForestRegion.Hotel + RiversideHotelLayout.Computer + Vector3.up * .35f, "Reception computer", 150 * scale, scale))
            {
                if (NearBudgetStation(RiversideHotelLayout.DeskApproach))
                    SetBudgetComputer(true);
                else
                    WalkToRiversideStation(RiversideHotelLayout.DeskApproach);
            }
            DrawBudgetStation(RiversideHotelLayout.Housekeeping, "Housekeeping", 1, scale);
            DrawBudgetStation(RiversideHotelLayout.Inventory, "Inventory", 0, scale);
            DrawBudgetStation(RiversideHotelLayout.Laundry, "Laundry", 24, scale);
            DrawBudgetStation(RiversideHotelLayout.Maintenance, "Maintenance", 21, scale);
            DrawBudgetStation(RiversideHotelLayout.Breakfast, "Breakfast buffet", (int)HotelFacilityAction.Breakfast, scale);
            DrawBudgetStation(RiversideHotelLayout.Dining, "Clean public areas", (int)HotelFacilityAction.CleanPublicAreas, scale);
            DrawBudgetStation(RiversideHotelLayout.Vending, "Service vending", (int)HotelFacilityAction.Vending, scale);

            var state = Campaign.Business(PropertyId.BudgetHotel);
            Rect hud = new Rect(margin, screen.yMax - margin - 57 * scale, Mathf.Min(570 * scale, screen.width - 2 * margin), 57 * scale);
            Fill(hud, Ink);
            GUI.Label(new Rect(hud.x + 9 * scale, hud.y + 2 * scale, hud.width - 18 * scale, 26 * scale),
                $"{RiversideHotelLayout.Name} · {state.occupied}/{RiversideHotelLayout.RoomCount} occupied · {state.prepared} ready · ${state.cash:N0}", detail);
            GUI.Label(new Rect(hud.x + 9 * scale, hud.y + 28 * scale, hud.width - 18 * scale, 26 * scale),
                budgetFeedback ?? $"Press {Binding(Control.Interact)} at a station, {Binding(Control.Door)} at a guest room door.", label);
            if (RiversideHotelLayout.TryRoom(caretaker.Position, out int room))
                DrawRiversideRoomHint(hud, room, scale);
        }

        private void DrawBudgetStation(Vector3 station, string title, int action, float scale)
        {
            if (Mathf.Abs((caretaker.Position - ForestRegion.Hotel).y - station.y) > 1.5f ||
                MotelWalker.Distance(ForestRegion.Hotel + station, caretaker.Position) > 8 ||
                !DrawWorldButton(ForestRegion.Hotel + station + Vector3.up * 1.25f, title, 126 * scale, scale))
                return;
            if (NearBudgetStation(station))
                RunBudgetStation(action);
            else
                WalkToRiversideStation(station);
        }

        private void DrawBudgetComputer(Rect screen, float scale)
        {
            PrepareCountyStyles(scale);
            PrepareSettingsStyles(scale);
            Rect panel = DrawOverlay(screen, 400 * scale, scale);
            float x = panel.x + 15 * scale, width = panel.width - 30 * scale;
            GUI.Label(new Rect(x, panel.y + 9 * scale, width, 49 * scale), deskHotel == PropertyId.BusinessHotel ? "Evergreen reception" : "Riverside reception", title);
            float tabWidth = (width - 4 * (HotelDeskTabs.Length - 1) * scale) / HotelDeskTabs.Length;
            for (int i = 0; i < HotelDeskTabs.Length; i++)
            {
                HotelDeskTab tab = HotelDeskTabs[i];
                var button = new Rect(x + i * (tabWidth + 4 * scale), panel.y + 59 * scale, tabWidth, 30 * scale);
                if (SettingsButton(button, tab == HotelDeskTab.Reservations ? "Bookings" : tab.ToString(), hotelDeskTab == tab))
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
            else if (hotelDeskTab == HotelDeskTab.Rooms)
            {
                if (deskHotel == PropertyId.BusinessHotel) DrawEvergreenRooms(area, scale);
                else DrawRiversideRooms(area, scale);
            }
            else if (hotelDeskTab == HotelDeskTab.Finances)
                DrawPortfolioFinances(area, scale);
            else
                DrawHotelOperations(area, scale);
            if (DrawButton(new Rect(x, panel.y + 351 * scale, width, 35 * scale), "Close computer"))
                SetBudgetComputer(false);
        }
        private void DrawBudgetReservations(Rect area, float scale)
        {
            var bookings = Campaign.HotelReservations(deskHotel);
            countyScroll = GUI.BeginScrollView(area, countyScroll,
                new Rect(0, 0, area.width - 18 * scale, Mathf.Max(area.height, (191 + bookings.Count * 34) * scale)));
            float width = area.width - 20 * scale;
            GUI.Label(new Rect(0, 0, 75 * scale, 29 * scale), "Guest name", settingsLabelStyle);
            reservationName = GUI.TextField(new Rect(76 * scale, 2 * scale, width - 76 * scale, 25 * scale), reservationName, 48);
            var row = new Rect(0, 31 * scale, width, 40 * scale);
            float days = reservationLead;
            SettingSlider(ref row, "Days until arrival", "reservation.lead", ref days, 1, 30, scale, " d", false);
            reservationLead = Mathf.RoundToInt(days);
            int categories = CountyPortfolio.RoomCategoryCount(deskHotel) + 1;
            float categoryWidth = width / categories;
            for (int category = 0; category < categories; category++)
            {
                if (SettingsButton(new Rect(categoryWidth * category, row.y, categoryWidth - 3 * scale, 29 * scale),
                    CountyPortfolio.RoomCategoryName(deskHotel, category), reservationCategory == category))
                    reservationCategory = category;
            }
            row.y += 35 * scale;
            int availableRooms = CountyPortfolio.RoomCategoryCapacity(deskHotel, reservationCategory);
            float rooms = Mathf.Min(reservationRooms, availableRooms);
            SettingSlider(ref row, "Rooms", "reservation.rooms", ref rooms, 1, availableRooms, scale, " room", false);
            reservationRooms = Mathf.RoundToInt(rooms);
            row.y += 4 * scale;
            if (SettingsButton(new Rect(0, row.y, 130 * scale, 30 * scale), "Book one night", primary: true))
            {
                bool saved = Campaign.ReserveHotelRooms(deskHotel, reservationName,
                    Campaign.Day + reservationLead, reservationRooms, reservationCategory);
                reservationStatus = saved ? "Reservation saved" : "Enter a name and check room availability.";
                if (saved) reservationName = "";
            }
            GUI.Label(new Rect(137 * scale, row.y, width - 137 * scale, 30 * scale), reservationStatus ?? "", settingsLabelStyle);
            row.y += 35 * scale;
            for (int i = 0; i < bookings.Count; i++)
            {
                var booking = bookings[i];
                GUI.Label(new Rect(0, row.y, width - 81 * scale, 30 * scale),
                    $"{booking.guest} · Day {booking.arrivalDay + 1} · {booking.rooms} · {CountyPortfolio.RoomCategoryName(deskHotel, booking.category)}" +
                    (booking.arrivalDay == Campaign.Day ? $" · {booking.checkedIn} checked in" : ""), settingsLabelStyle);
                if (booking.arrivalDay > Campaign.Day &&
                    SettingsButton(new Rect(width - 75 * scale, row.y, 75 * scale, 28 * scale), "Cancel") &&
                    Campaign.CancelHotelReservation(deskHotel, booking))
                    break;
                row.y += 34 * scale;
            }
            GUI.EndScrollView();
        }
    }
}
