using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private int queuedComputerTab = -1;
        private ReservationView queuedBookingView;

        private void GoToComputer(int tab, ReservationView reservations = ReservationView.Calendar)
        {
            if (receptionPanel != ReceptionPanel.None)
                SetReceptionPanel(ReceptionPanel.None);
            if (AtComputer(caretaker.Position))
            {
                OpenComputer(tab);
                reservationView = reservations;
                return;
            }
            queuedComputerTab = tab;
            queuedBookingView = reservations;
            SetDestination(MotelWorld.ComputerApproach);
        }

        private void CheckComputerDestination()
        {
            if (queuedComputerTab < 0 || caretaker == null || Modal || !AtComputer(caretaker.Position))
                return;
            reservationView = queuedBookingView;
            OpenComputer(queuedComputerTab);
        }

        private void DrawOperationsOverview(Rect area, float scale)
        {
            MotelService service = Service;
            int ready = 0, dirty = 0, low = 0, staff = 0;
            for (int room = 0; room < service.RoomCapacity; room++)
            {
                if (service.RoomReadyForGuest(room)) ready++;
                if (service.RoomDirty(room)) dirty++;
            }
            for (int item = 0; item < MotelService.Catalog.Length; item++)
                if (service.LowStock(item)) low++;
            for (int role = 0; role < StaffNames.Length; role++)
                if (service.StaffHired(role)) staff++;

            int arrivals = CountArrivals(service);
            int departures = CountDepartures(service);
            float gap = 8 * scale;
            float tileWidth = (area.width - 4 * gap) / 5;
            var tile = new Rect(area.x, area.y, tileWidth, 82 * scale);
            OverviewTile(tile, scale, "Today", MotelService.DisplayTime(service.ClockMinute), 5);
            tile.x += tileWidth + gap;
            if (OverviewTile(tile, scale, "Occupied", $"{service.ActiveRoomCount} / {service.RoomCapacity}", 4))
                OpenOverviewBookings(ReservationView.Calendar);
            tile.x += tileWidth + gap;
            if (OverviewTile(tile, scale, "Arrivals", arrivals.ToString(), 1))
                OpenOverviewBookings(ReservationView.Arrivals);
            tile.x += tileWidth + gap;
            if (OverviewTile(tile, scale, "Departures", departures.ToString(), 1))
                OpenOverviewBookings(ReservationView.Departures);
            tile.x += tileWidth + gap;
            if (OverviewTile(tile, scale, "Cash", $"${service.Cash:N0}", 3) && !service.GuidedFirstDay)
                OpenComputer(ReportsTab);

            float panelY = tile.yMax + 12 * scale;
            var left = new Rect(area.x, panelY, area.width * .52f, area.yMax - panelY);
            var right = new Rect(left.xMax + gap, panelY, area.xMax - left.xMax - gap, left.height);
            DrawOverviewPanel(left, scale, service.GuidedFirstDay ? "First day" : "Today’s work");
            DrawOverviewPanel(right, scale, "Motel status");
            Rect row = new Rect(left.x + 12 * scale, left.y + 53 * scale, left.width - 24 * scale, 43 * scale);
            if (service.GuidedFirstDay)
            {
                DrawDeskSummary(row, scale, FirstDayObjective(service.FirstDayStep));
                row.y += 50 * scale;
                if (service.FirstDayStep is FirstDay.OrderSupplies or FirstDay.ReceiveDelivery &&
                    OverviewRow(row, scale, "Supplies", service.PendingOrderCount > 0 ? "Track delivery" : "Order starter bundle"))
                    OpenComputer(SuppliesTab, trackOrders: service.PendingOrderCount > 0);
                else if (service.FirstDayStep is FirstDay.CheckIn or FirstDay.CheckOut &&
                    OverviewRow(row, scale, "Bookings", service.FirstDayStep == FirstDay.CheckIn ? "Check in" : "Check out"))
                    OpenOverviewBookings(service.FirstDayStep == FirstDay.CheckIn ? ReservationView.Arrivals : ReservationView.Departures);
            }
            else
            {
                if (OverviewRow(row, scale, "Prepare rooms", $"{dirty} dirty"))
                    OpenOverviewBookings(ReservationView.Calendar);
                row.y += 48 * scale;
                if (OverviewRow(row, scale, "Supply deliveries", $"{service.ReadyOrderCount} ready / {service.PendingOrderCount} open"))
                    OpenComputer(SuppliesTab, trackOrders: true);
                row.y += 48 * scale;
                if (OverviewRow(row, scale, "Guest arrivals", $"{arrivals} expected"))
                    OpenOverviewBookings(ReservationView.Arrivals);
                row.y += 48 * scale;
                if (OverviewRow(row, scale, "Guest departures", $"{departures} due today"))
                    OpenOverviewBookings(ReservationView.Departures);
            }
            DrawBusinessControls(new Rect(row.x, left.yMax - 57 * scale, row.width, 44 * scale), scale);

            row = new Rect(right.x + 12 * scale, right.y + 53 * scale, right.width - 24 * scale, 43 * scale);
            if (OverviewRow(row, scale, "Rooms", $"{ready} ready · {dirty} dirty") && !service.GuidedFirstDay)
                OpenOverviewBookings(ReservationView.Calendar);
            row.y += 48 * scale;
            if (OverviewRow(row, scale, "Supplies", $"{low} low") &&
                (!service.GuidedFirstDay || service.FirstDayStep >= FirstDay.OrderSupplies))
                OpenComputer(SuppliesTab);
            row.y += 48 * scale;
            if (OverviewRow(row, scale, "Staff", $"{staff} hired") && !service.GuidedFirstDay)
                OpenComputer(StaffTab);
            row.y += 48 * scale;
            if (OverviewRow(row, scale, "Upgrades", service.GuidedFirstDay ? "Available after first stay" : "View improvements") && !service.GuidedFirstDay)
                OpenComputer(ExpansionTab);
        }

        private void DrawOverviewPanel(Rect area, float scale, string caption)
        {
            DeskFrame(area, DeskSurface, DeskGold, 8 * scale, 1);
            DrawFittedText(new Rect(area.x + 14 * scale, area.y, area.width - 28 * scale, 44 * scale),
                caption, detail);
        }

        private bool OverviewRow(Rect row, float scale, string caption, string value)
        {
            DrawDeskSummary(row, scale, caption);
            var status = new Rect(row.x + row.width * .51f, row.y, row.width * .46f, row.height);
            DrawFittedText(status, value, deskPaperText);
            return GUI.Button(row, GUIContent.none, GUIStyle.none);
        }

        private bool OverviewTile(Rect rect, float scale, string caption, string value, int icon)
        {
            DeskFrame(rect, DeskSurface, DeskGold, 7 * scale, 1);
            DrawComputerIcon(new Rect(rect.x + 10 * scale, rect.y + 14 * scale, 15 * scale, 15 * scale), icon, DeskPriority);
            DrawFittedText(new Rect(rect.x + 32 * scale, rect.y + 4 * scale, rect.width - 39 * scale, 32 * scale), caption, label);
            DrawFittedText(new Rect(rect.x + 10 * scale, rect.y + 40 * scale, rect.width - 20 * scale, 32 * scale), value, detail);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void OpenOverviewBookings(ReservationView target)
        {
            OpenComputer(ReservationsTab);
            reservationView = target;
            rosterOffset = 0;
            reservationScroll = Vector2.zero;
            if (target == ReservationView.Arrivals)
                SelectBooking(Service, FindArrivalBooking(Service));
            else if (target == ReservationView.Departures && Service.CheckoutWaiting() != NoRoom)
                SelectStay(Service.CheckoutWaiting());
        }
    }
}
