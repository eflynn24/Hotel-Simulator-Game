using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte CleanRoomAction = 14;
        private const byte LaundryAction = 15;
        private const float CleaningReach = 1.06f;
        private CleaningTask heldCleaningTool;
        private float cleaningToolUntil;
        private Rect housekeepingPanel;
        private int lastCleanedRoom = NoRoom;
        private float checklistVisibleUntil;

        private static readonly string[] CleaningLabels =
        {
            "Remove garbage", "Wipe surfaces", "Vacuum the carpet", "Remove used bed linens",
            "Make beds with clean linens", "Mop the hard floor", "Clean bathroom and toilet",
            "Collect dirty towels", "Restock towels, toiletries and toilet paper"
        };

        private static readonly CleaningTask[] ChecklistOrder =
        {
            CleaningTask.Trash, CleaningTask.Towels, CleaningTask.Strip, CleaningTask.MakeBeds,
            CleaningTask.Bathroom, CleaningTask.Wipe, CleaningTask.Vacuum, CleaningTask.Mop, CleaningTask.Restock
        };

        private static bool NearLaundry(Vector3 point) =>
            MotelWorld.NearFloor(point, MotelWorld.LaundryApproach) &&
            MotelWalker.Distance(point, MotelWorld.LaundryApproach) < .66f;

        private static bool AtCleaningArea(int room, Vector3 position, Vector3 target) =>
            MotelWorld.InteriorRoom(position) == room &&
            MotelWorld.SameGuestRoomSection(room, position, target) &&
            MotelWalker.Distance(position, target) <= CleaningReach;

        private void HandleCleaning(ulong worker, int room, CleaningTask task, Vector3 position)
        {
            if (!AtCleaningArea(room, position, MotelWorld.CleaningPoint(room, task)))
                return;
            MotelService service = Service;
            service.CleanFor(room, task, worker);
            Service = service;
        }

        private void HandleLaundry(Vector3 position, ulong worker)
        {
            if (!NearLaundry(position))
                return;
            MotelService service = Service;
            if (service.CanWorkOperation(OperationKind.Laundry, 0, 0, worker))
            {
                service.StartLaundry();
                Service = service;
            }
        }

        private void RequestLaundry()
        {
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(LaundryAction, Vector3.zero);
            else
                HandleLaundry(caretaker.Position, LocalWorker);
        }

        private bool RequestClean(int room, CleaningTask task)
        {
            Vector3 position = caretaker.Position;
            if (!AtCleaningArea(room, position, MotelWorld.CleaningPoint(room, task)))
                return false;
            if (!Service.CanCleanFor(room, task, LocalWorker))
                return true;
            Vector3 target = MotelWorld.CleaningPoint(room, task);
            float height = task is CleaningTask.Trash or CleaningTask.Mop or CleaningTask.Vacuum ? .67f : .91f;
            caretaker.ReachFor(target + Vector3.up * height, .95f, task is CleaningTask.Mop or CleaningTask.Wipe ? .15f : .04f);
            heldCleaningTool = task;
            cleaningToolUntil = Time.unscaledTime + .95f;
            lastCleanedRoom = room;
            checklistVisibleUntil = Time.unscaledTime + 6f;
            if (lan != null && !lan.IsHost)
                lan.State?.ActionRpc(CleanRoomAction, new Vector3(room, (int)task, 0));
            else
                HandleCleaning(LocalWorker, room, task, position);
            return true;
        }

        private bool TryNearbyCleaningTask(int room, out CleaningTask task)
        {
            MotelService service = Service;
            task = default;
            if (room == NoRoom || !service.RoomDirty(room))
                return false;
            float closest = CleaningReach;
            bool found = false;
            for (int i = 0; i < MotelService.CleaningTaskCount; i++)
            {
                var candidate = (CleaningTask)i;
                if (!service.TaskPending(room, candidate) ||
                    (candidate == CleaningTask.MakeBeds && service.TaskPending(room, CleaningTask.Strip)) ||
                    (candidate == CleaningTask.Restock && service.TaskPending(room, CleaningTask.Towels)))
                    continue;
                Vector3 target = MotelWorld.CleaningPoint(room, candidate);
                if (!MotelWorld.SameGuestRoomSection(room, caretaker.Position, target))
                    continue;
                float distance = MotelWalker.Distance(caretaker.Position, target);
                if (distance >= closest)
                    continue;
                task = candidate;
                closest = distance;
                found = true;
            }
            return found;
        }

        private string CleaningRequirement(int room, CleaningTask task)
        {
            MotelService service = Service;
            if (service.DoNotDisturb(room))
                return "Do not disturb";
            if ((service.ActiveRooms & (1 << room)) != 0 && !service.HousekeepingRequested(room))
                return "Guest has declined housekeeping";
            if ((!service.CartInUse || service.CartCarrier != LocalWorker) &&
                task is CleaningTask.Trash or CleaningTask.Wipe or CleaningTask.Vacuum or CleaningTask.MakeBeds or
                    CleaningTask.Bathroom or CleaningTask.Restock)
                return service.CartParked ? "Pick up the parked cart" : "Load the cart in Housekeeping";
            return task switch
            {
                CleaningTask.Trash => "Needs a trash bag",
                CleaningTask.Wipe => "Needs a reusable cloth kit",
                CleaningTask.Bathroom => "Needs disinfectant",
                CleaningTask.Vacuum => service.TaskPending(room, CleaningTask.Trash)
                    ? "Clear trash first" : "Needs a vacuum",
                CleaningTask.MakeBeds => service.TaskPending(room, CleaningTask.Strip)
                    ? "Strip beds first" : "Needs 2 clean linen sets",
                CleaningTask.Restock => service.TaskPending(room, CleaningTask.Towels)
                    ? "Collect dirty towels first" : "Reload towels, toiletries and toilet paper",
                _ => ""
            };
        }

        private bool RequestHousekeeping()
        {
            if (NearLaundry(caretaker.Position) &&
                (Service.LaundryRunning || Service.DirtyLinens + Service.DirtyTowels > 0))
            {
                RequestLaundry();
                return true;
            }
            if ((Service.CartInUse && Service.CartCarrier == LocalWorker && AtCartStation(caretaker.Position)) ||
                (!Service.CartInUse && AtHousekeepingCart(caretaker.Position)))
            {
                RequestPropertyCare(7);
                return true;
            }
            int room = MotelWorld.InteriorRoom(caretaker.Position);
            return TryNearbyCleaningTask(room, out CleaningTask task) && RequestClean(room, task);
        }

        private string LaundryDescription(MotelService service)
        {
            if (service.WasherBroken)
                return "Laundry · Washer needs repair";
            if (service.LaundryRunning)
                return $"Laundry washing  ·  {service.DirtyLinens} linens and {service.DirtyTowels} towels waiting";
            if (service.DirtyLinens + service.DirtyTowels == 0)
                return "Laundry  ·  Hamper empty";
            return service.Detergent == 0 ? "Laundry  ·  Order detergent" :
                $"E  ·  Wash laundry ({service.DirtyLinens} linens, {service.DirtyTowels} towels)";
        }

        private static bool AtCartStation(Vector3 position) =>
            MotelWorld.InsideUtility(position) && MotelWalker.Distance(position, MotelWorld.CartStation) < .85f;

        private static Vector3 HousekeepingCartTarget(MotelService service) =>
            service.CartParked ? service.ParkedCartPosition + Vector3.left * .72f :
                MotelWorld.UtilityApproach;

        private bool AtHousekeepingCart(Vector3 position)
        {
            MotelService service = Service;
            if (!service.CartParked)
            {
                bool atUtilityEntrance = MotelWorld.NearFloor(position, MotelWorld.UtilityThreshold) &&
                    MotelWalker.Distance(position, MotelWorld.UtilityThreshold) < 1.8f &&
                    MotelWalker.Distance(position, MotelWorld.CartStation) < 3.7f;
                return MotelWorld.InsideUtility(position) && MotelWalker.Distance(position, MotelWorld.CartStation) < 2.6f ||
                    atUtilityEntrance;
            }
            return MotelWorld.NearFloor(position, service.ParkedCartPosition) &&
                MotelWalker.Distance(position, service.ParkedCartPosition) < 1.15f;
        }

        private void DrawCartControls(Rect screen, float scale)
        {
            if (Modal)
                return;
            MotelService service = Service;
            string caption = service.CartInUse && service.CartCarrier == LocalWorker ? "R  ·  Park housekeeping cart" :
                !service.CartInUse && AtHousekeepingCart(caretaker.Position) ?
                    service.CartParked ? "E  ·  Pick up the parked cart" : "E  ·  Load housekeeping cart" : null;
            if (caption != null && MotelHudButton(new Rect(screen.center.x - 120 * scale, screen.yMax - 102 * scale,
                240 * scale, 27 * scale), caption, scale))
                RequestPropertyCare(service.CartInUse ? 10 : 7);
        }

        private void DrawChecklistRow(Rect row, string caption, bool done, float scale)
        {
            Rect icon = new Rect(row.x + 5 * scale, row.center.y - 6 * scale, 12 * scale, 12 * scale);
            DeskFrame(icon, done ? DeskAvailable : DeskCard, done ? DeskAvailable : DeskTrim, 6 * scale, 1);
            var text = new Rect(row.x + 24 * scale, row.y, row.width - 29 * scale, row.height);
            DrawFittedText(text, caption, label);
            if (done)
            {
                Fill(new Rect(icon.center.x - 3 * scale, icon.center.y, 3 * scale, 2 * scale), DeskPaper);
                Fill(new Rect(icon.center.x - scale, icon.center.y - 2 * scale, 4 * scale, 2 * scale), DeskPaper);
                float strikeWidth = Mathf.Min(text.width, label.CalcSize(new GUIContent(caption)).x);
                Fill(new Rect(text.x, text.center.y, strikeWidth, scale), DeskTrim);
            }
        }

        private void DrawHousekeeping(Rect screen, float margin, float scale)
        {
            housekeepingPanel = default;
            MotelService service = Service;
            int inside = MotelWorld.InteriorRoom(caretaker.Position);
            if (inside != NoRoom && (service.RoomDirty(inside) ||
                inside == lastCleanedRoom && Time.unscaledTime < checklistVisibleUntil))
            {
                float width = Mathf.Min(320 * scale, screen.width - margin * 2);
                float top = margin + (lan == null ? 53 : 89) * scale;
                bool starterRoom = service.GuidedFirstDay && service.FirstDayStep == FirstDay.PrepareRoom &&
                    inside == service.FirstDayRoomToPrepare;
                float height = (starterRoom ? 224 : 126 + ChecklistOrder.Length * 25) * scale;
                housekeepingPanel = new Rect(screen.xMax - margin - width, top, width, height);
                DeskFrame(housekeepingPanel, DeskShell, DeskTrim, 7 * scale, 1);
                Rect content = InsetDesk(housekeepingPanel, 10 * scale);
                int cleanliness = service.Cleanliness(inside);
                DrawFittedText(new Rect(content.x, content.y, content.width, 23 * scale),
                    $"Room {inside + 101} · Housekeeping", detail);
                int arrival = service.NextConfirmedArrival(inside);
                DrawFittedText(new Rect(content.x, content.y + 23 * scale, content.width, 20 * scale),
                    arrival < 0 ? "No upcoming arrival" : $"Next arrival · {MotelService.DisplayTime(arrival)}", label);
                DrawFittedText(new Rect(content.x, content.y + 44 * scale, content.width, 19 * scale),
                    cleanliness == 100 ? "Room ready" : $"Room preparation · {cleanliness}%", label);
                Rect bar = new Rect(content.x, content.y + 66 * scale, content.width, 5 * scale);
                DeskRound(bar, DeskTrim, 2 * scale, 0);
                bar.width *= cleanliness / 100f;
                if (bar.width > 0)
                    DeskRound(bar, DeskPriority, 2 * scale, 0);
                if (starterRoom)
                {
                    CleaningTask[] starterTasks = { CleaningTask.MakeBeds, CleaningTask.Bathroom, CleaningTask.Restock };
                    for (int index = 0; index < starterTasks.Length; index++)
                    {
                        CleaningTask task = starterTasks[index];
                        Rect row = new Rect(content.x, content.y + (77 + index * 24) * scale, content.width, 22 * scale);
                        DrawChecklistRow(row, CleaningLabels[(int)task], !service.TaskPending(inside, task), scale);
                    }

                    Rect finish = new Rect(content.x, content.y + 151 * scale, content.width, 31 * scale);
                    bool canFinish = service.CanCompleteStarterRoomPreparation(inside, LocalWorker);
                    GUI.enabled = canFinish;
                    if (BookingButton(finish, canFinish ? "Finish room prep with cart" : $"Bring the stocked cart into Room {inside + 101}",
                        canFinish ? DeskPriority : DeskSurface))
                        RequestPropertyCare(11, inside);
                    GUI.enabled = true;
                    string starterStatus = canFinish ? "Linens · bathroom · towels and toiletries" :
                        service.CartInUse ? "Cart or essential supplies are missing" : "The loaded cart is waiting in Housekeeping";
                    DrawFittedText(new Rect(content.x, content.y + 184 * scale, content.width, 22 * scale), starterStatus, label);
                    return;
                }
                for (int index = 0; index < ChecklistOrder.Length; index++)
                {
                    CleaningTask task = ChecklistOrder[index];
                    bool pending = service.TaskPending(inside, task);
                    Rect row = new Rect(content.x, content.y + (77 + index * 25) * scale, content.width, 23 * scale);
                    bool canClean = pending && service.CanCleanFor(inside, task, LocalWorker);
                    if (canClean && row.Contains(Event.current.mousePosition))
                        DeskRound(row, DeskSurface, 3 * scale, 0);
                    DrawChecklistRow(row, CleaningLabels[(int)task], !pending, scale);
                    if (canClean && GUI.Button(row, GUIContent.none, GUIStyle.none) && !RequestClean(inside, task))
                        SetDestination(MotelWorld.CleaningPoint(inside, task));
                }

                string status = TryNearbyCleaningTask(inside, out CleaningTask nearby) &&
                    !service.CanCleanFor(inside, nearby, LocalWorker) ? CleaningRequirement(inside, nearby) : "";
                if (status.Length == 0 && !service.CartInUse && service.RoomDirty(inside))
                    status = service.CartParked ? "Pick up the parked cart" : "Load the cart in Housekeeping";
                DrawFittedText(new Rect(content.x, content.yMax - 24 * scale, content.width, 22 * scale), status, label);
                return;
            }

            for (int room = 0; room < Guests.Length; room++)
            {
                if (!service.RoomDirty(room) || (escorting && room == Occupied))
                    continue;
                if (DrawWorldButton(MotelWorld.RoomSign(room), service.DoNotDisturb(room) ? "Do not disturb" : service.HousekeepingRequested(room) ? "Housekeeping requested" : $"Room {room + 101} dirty", 132 * scale, scale))
                {
                    if (MotelWorld.NearFloor(caretaker.Position, MotelWorld.RoomDoor(room)) &&
                        MotelWalker.Distance(caretaker.Position, MotelWorld.RoomDoor(room)) <= 1.5f &&
                        (service.OpenDoors & (1 << room)) == 0)
                        RequestDoor(room);
                    else
                        SetDestination((service.OpenDoors & (1 << room)) == 0
                            ? MotelWorld.RoomApproach(room) : MotelWorld.CleaningPoint(room, CleaningTask.Wipe));
                }
            }
        }
    }
}
