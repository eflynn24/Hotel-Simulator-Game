using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private int queuedComputerTab = -1;
        private ReservationView queuedBookingView;
        private Vector2 overviewRoomScroll;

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
            float gap = 6 * scale;
            float commandWidth = (area.width - 3 * gap) / 4;
            var command = new Rect(area.x, area.y, commandWidth, 33 * scale);
            if (DesktopButton(command, "Check In", DeskSurface, 5))
                OpenOverviewBookings(ReservationView.Arrivals);
            command.x += commandWidth + gap;
            if (DesktopButton(command, "Check Out", DeskSurface, 4))
                OpenOverviewBookings(ReservationView.Departures);
            command.x += commandWidth + gap;
            GUI.enabled = service.PendingReservationCount > 0 || WaitingWalkIn(service);
            if (DesktopButton(command, "New Booking", DeskSurface, 1))
                OpenBookingRequests();
            GUI.enabled = true;
            command.x += commandWidth + gap;
            if (DesktopButton(command, "Find Guest", DeskSurface, 2))
                OpenOverviewBookings(ReservationView.All);

            var headline = new Rect(area.x + 2, command.yMax + 14, area.width - 4, 30);
            DrawFittedText(headline, "Room Availability", detail);
            DrawFittedText(new Rect(headline.xMax - 195, headline.y, 195, headline.height),
                MotelService.DisplayTime(service.ClockMinute), label);
            const float rowHeight = 63;
            int columns = area.width >= 720 * scale ? 4 : 3;
            float roomHeight = ((service.RoomCapacity + columns - 1) / columns) * rowHeight;
            float gridHeight = Mathf.Min(roomHeight, area.yMax - headline.yMax - 161 * scale);
            var grid = new Rect(area.x, headline.yMax, area.width, gridHeight);
            float gridWidth = grid.width - (roomHeight > grid.height ? DesktopScrollbarWidth : 0);
            float roomWidth = (gridWidth - (columns - 1) * gap) / columns;
            overviewRoomScroll = BeginDesktopScroll(grid, overviewRoomScroll, new Rect(0, 0, gridWidth, roomHeight));
            for (int room = 0; room < service.RoomCapacity; room++)
            {
                bool occupied = (service.ActiveRooms & (1 << room)) != 0;
                bool reserved = service.UpcomingReservation(room);
                int state = occupied ? 3 : service.RoomUnusable(room) ? 4 : service.RoomDirty(room) ? 5 :
                    reserved ? 2 : 1;
                string status = state switch
                {
                    1 => "Available", 2 => "Reserved", 3 => "Occupied", 4 => "Unavailable", _ => "Dirty"
                };
                Color color = DeskStates[state];
                var cell = new Rect(room % columns * (roomWidth + gap), room / columns * rowHeight, roomWidth, 58);
                Fill(cell, Color.Lerp(DesktopPaper, color, .14f));
                Fill(new Rect(cell.x + 1, cell.y + 1, cell.width - 2, 24), Color.Lerp(DesktopFace, color, .26f));
                DesktopEdge(cell, true);
                DrawFittedText(new Rect(cell.x + 8, cell.y + 2, cell.width - 16, 22), $"Room {room + 101}", detail);
                Fill(new Rect(cell.x + 11, cell.y + 37, 7, 7), color);
                DrawFittedText(new Rect(cell.x + 23, cell.y + 26, cell.width - 30, 29), status, label);
                if (DesktopHit(cell))
                {
                    OpenOverviewBookings(ReservationView.Calendar);
                    SelectStay(room);
                    for (int booking = 0; !occupied && booking < service.ReservationCount; booking++)
                        if (service.ReservationRoom(booking) == room)
                        {
                            SelectBooking(service, booking);
                            break;
                        }
                }
            }
            EndDesktopScroll();
            float noticeTop = grid.yMax + 9;
            var notices = new Rect(area.x, noticeTop, area.width, area.yMax - noticeTop);
            Fill(notices, DesktopPaper);
            DesktopEdge(notices, true);
            DrawFittedText(new Rect(notices.x + 10, notices.y + 5, notices.width - 20, 25), "Front Desk Notices", detail);
            int low = 0;
            for (int item = 0; item < MotelService.Catalog.Length; item++)
                if (service.LowStock(item))
                    low++;
            int arrivals = CountArrivals(service);
            int departures = CountDepartures(service);
            var line = new Rect(notices.x + 10, notices.y + 31, notices.width - 20, 25);
            DrawFittedText(line, GuestWaiting ? $"Guest waiting at reception for Room {Occupied + 101}." :
                arrivals == 0 && departures == 0 ? "No scheduled arrivals or departures." :
                $"Scheduled today: {arrivals} arrivals, {departures} departures.", label);
            line.y += 25;
            if (low > 0 || service.PendingOrderCount > 0)
            {
                DrawFittedText(line, $"{low} low-stock items. {service.PendingOrderCount} open supply orders.", label);
                if (DesktopButton(new Rect(line.xMax - 154, line.y, 154, 24), "Supply Orders", DeskSurface, 0))
                    OpenComputer(SuppliesTab, trackOrders: service.PendingOrderCount > 0);
                line.y += 28;
            }
            if (service.GuidedFirstDay)
            {
                DrawFittedText(line, FirstDayObjective(service.FirstDayStep), detail);
                line.y += 26;
            }
            DrawBusinessControls(new Rect(line.x, line.y + 3, 315, 28), scale);
        }

        private bool WaitingWalkIn(MotelService service)
        {
            int booking = FindArrivalBooking(service);
            return booking >= 0 && service.ReservationChannel(booking) == BookingChannel.WalkIn;
        }

        private void OpenBookingRequests()
        {
            OpenOverviewBookings(WaitingWalkIn(Service) ? ReservationView.Arrivals : ReservationView.Requests);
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
