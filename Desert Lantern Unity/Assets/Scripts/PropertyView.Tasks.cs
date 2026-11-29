using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte GuestTaskAction = 33;
        private const int AcceptGuestTask = 0;
        private const int CollectGuestItem = 1;
        private const int DeliverGuestItem = 2;
        private const int ReleaseGuestTask = 3;

        private bool CanReachGuestTask(int room, Vector3 point) => NearActiveGuest(room, point) ||
            room == visitorRoom && VisitorAtDesk && !CheckoutVisitor && MotelWorld.NearFloor(point, ServiceQueue) &&
            MotelWalker.Distance(point, ServiceQueue) < 1.3f;

        private void RequestGuestTask(int room, int operation)
        {
            PropertyRequest request = Service.RequestReference(room);
            var data = new Vector3(room + operation * MotelService.RoomCount, request.Guest, request.ScheduledMinute);
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(GuestTaskAction, data);
            else
                HandleGuestTask(LocalWorker, data, caretaker.Position);
        }

        private void HandleGuestTask(ulong worker, Vector3 data, Vector3 point)
        {
            if (!(data.x >= 0 && data.x < 4 * MotelService.RoomCount) || data.x != Mathf.Floor(data.x) ||
                !Finite(data.y) || !Finite(data.z))
                return;

            MotelService service = Service;
            int room = (int)data.x % MotelService.RoomCount;
            int operation = (int)data.x / MotelService.RoomCount;
            if (!service.RoomBuilt(room) || service.GuestId(room) != data.y ||
                service.RequestReference(room).ScheduledMinute != data.z)
                return;

            PropertyRequest request = service.RequestReference(room);
            bool changed = operation switch
            {
                AcceptGuestTask => service.ClaimGuestTask(request, worker),
                CollectGuestItem when AtSupplyStorage(point) => service.CollectGuestTask(request, worker),
                DeliverGuestItem when CanReachGuestTask(room, point) => service.DeliverGuestTask(request, worker),
                ReleaseGuestTask => service.UnassignGuestTask(request, worker),
                _ => false
            };
            if (changed)
                Service = service;
        }

        private bool InteractWithGuestTask()
        {
            MotelService service = Service;
            for (int room = 0; room < service.RoomCapacity; room++)
            {
                if (!service.RequestDue(room) || !service.OwnsGuestTask(room, LocalWorker))
                    continue;
                bool needsPickup = service.RequestNeedsItem(room) && !service.RequestItemCollected(room);
                if (needsPickup && AtSupplyStorage(caretaker.Position) && service.RequestSuppliesAvailable(room))
                {
                    RequestGuestTask(room, CollectGuestItem);
                    return true;
                }
                if (!needsPickup && CanReachGuestTask(room, caretaker.Position))
                {
                    RequestGuestTask(room, DeliverGuestItem);
                    return true;
                }
            }
            return false;
        }

        private string GuestTaskAssignee(MotelService service, int room) =>
            service.OwnsGuestTask(room, LocalWorker) ? "Player" :
            service.RequestClaimed(room) ? "Coworker" :
            service.RequestSuppliesAvailable(room) && service.EmployeeEligible(StaffRole.GuestServices, service.RequestUrgent(room))
                ? StaffNames[(int)StaffRole.GuestServices] : "Unassigned";

        private void TaskDestination(Vector3 destination)
        {
            SetReceptionPanel(ReceptionPanel.None);
            if (computerOpen)
                SetComputerVisible(false);
            SetDestination(destination);
        }

        private static string GuestTaskTitle(MotelService service, int room) => service.KindOfRequest(room) switch
        {
            GuestRequestKind.Towel => $"Deliver {service.RequiredRequestUnits(room)} clean {(service.RequiredRequestUnits(room) == 1 ? "towel" : "towels")}",
            GuestRequestKind.Pillow => "Deliver an extra pillow",
            GuestRequestKind.Toiletries => "Deliver toiletries",
            _ => service.RequestLabel(room)
        };

        private void DrawGuestTask(Rect area, float scale, MotelService service, int room)
        {
            bool due = service.RequestDue(room);
            bool mine = service.OwnsGuestTask(room, LocalWorker);
            bool item = service.RequestNeedsItem(room);
            bool collected = service.RequestItemCollected(room);
            bool shortage = item && !service.RequestSuppliesAvailable(room);

            DeskFrame(area, DeskCard, DeskTrim, 7 * scale, 1);
            Rect body = InsetDesk(area, 11 * scale);
            DrawFittedText(new Rect(body.x, body.y, body.width, 26 * scale),
                due ? GuestTaskTitle(service, room) : service.RequestSatisfied(room) ? "Request completed" : "No open supply request", detail);
            DrawFittedText(new Rect(body.x, body.y + 28 * scale, body.width, 22 * scale),
                $"{service.StayGuest(room)} · Room {room + 101}", label);

            if (due)
            {
                DrawChecklistRow(new Rect(body.x, body.y + 57 * scale, body.width, 23 * scale),
                    "Accept customer request", service.RequestClaimed(room), scale);
                if (item)
                    DrawChecklistRow(new Rect(body.x, body.y + 82 * scale, body.width, 23 * scale),
                        $"Collect {service.RequiredRequestUnits(room)} from housekeeping storage", collected, scale);
                DrawChecklistRow(new Rect(body.x, body.y + (item ? 107 : 82) * scale, body.width, 23 * scale),
                    item ? $"Deliver to {service.StayGuest(room)}" : "Talk to the guest", false, scale);

                string status = $"Waiting {service.RequestWait(room)} min · Assigned to: {GuestTaskAssignee(service, room)}";
                DrawFittedText(new Rect(body.x, body.y + 141 * scale, body.width, 21 * scale), status, label);
                if (item)
                    DrawFittedText(new Rect(body.x, body.y + 164 * scale, body.width, 21 * scale),
                        shortage ? $"Waiting for supplies · {service.RequestStock(room)} in stock" :
                            $"{service.RequestStock(room)} in stock", label);
            }

            var actions = new Rect(body.x, body.y + 194 * scale, body.width, 29 * scale);
            if (due && !service.RequestClaimed(room) && BookingButton(actions, "Accept request", DeskPriority))
                RequestGuestTask(room, AcceptGuestTask);
            else if (due && mine)
            {
                Rect next = new Rect(actions.x, actions.y, actions.width - 99 * scale, actions.height);
                if (BookingButton(next, item && !collected ? shortage ? "Order supplies" : "Collect from shelves" :
                    item ? "Deliver to guest" : "Talk to guest", DeskPriority))
                    AdvanceGuestTaskFromPanel(service, room);
                if (BookingButton(new Rect(next.xMax + 4 * scale, actions.y, 95 * scale, actions.height),
                    "Unassign", DeskSurface))
                    RequestGuestTask(room, ReleaseGuestTask);
            }

            GuestIssue issue = service.OutstandingIssue(room);
            if (issue != GuestIssue.None)
            {
                Rect action = new Rect(body.x, body.y + 230 * scale, body.width, 29 * scale);
                if (BookingButton(action, IssueActionLabel(issue), DeskSurface))
                {
                    if (NearActiveGuest(room, caretaker.Position))
                        RequestPropertyCare(8, room, (Fixture)issue);
                    else
                        TaskDestination(GuestTaskDestination(room));
                }
            }
        }

        private Vector3 GuestTaskDestination(int room)
        {
            MotelWalker actor = visitorRoom == room ? serviceVisitor : backgroundGuests[room];
            if (actor == null || MotelWorld.InteriorRoom(actor.Position) == room &&
                MotelWorld.InteriorRoom(caretaker.Position) != room && (Service.OpenDoors & (1 << room)) == 0)
                return MotelWorld.RoomApproach(room);
            return actor.Position;
        }

        private void AdvanceGuestTaskFromPanel(MotelService service, int room)
        {
            if (service.RequestNeedsItem(room) && !service.RequestItemCollected(room))
            {
                if (!service.RequestSuppliesAvailable(room))
                {
                    GoToComputer(SuppliesTab);
                }
                else if (AtSupplyStorage(caretaker.Position))
                    RequestGuestTask(room, CollectGuestItem);
                else
                    TaskDestination(MotelWorld.SupplyStorage);
            }
            else if (CanReachGuestTask(room, caretaker.Position))
                RequestGuestTask(room, DeliverGuestItem);
            else
                TaskDestination(GuestTaskDestination(room));
        }

    }
}
