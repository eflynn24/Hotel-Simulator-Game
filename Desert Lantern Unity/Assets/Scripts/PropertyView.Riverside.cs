using System.Collections.Generic;
using UnityEngine;
using static DesertLantern.RiversideHotelLayout;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private Transform riversideBuilding;
        private readonly Transform[] riversideDoors = new Transform[RiversideHotelLayout.RoomCount];
        private readonly GameObject[] riversideFurnishings = new GameObject[RiversideHotelLayout.RoomCount];
        private readonly bool[] riversideDoorOpen = new bool[RiversideHotelLayout.RoomCount];
        private readonly Queue<Vector3> riversideGuestRoute = new();
        private MotelWalker riversideLobbyGuest, riversideClerk, riversideBreakfastAttendant;
        private int riversideGuestRoom = -1;
        private int riversideGuestArrivals;
        private Transform leftHotelEntry, rightHotelEntry, breakfastSpread;
        private float hotelEntryOpen;

        private void ReleaseRiversidePresentation()
        {
            riversideLobbyGuest?.Dispose();
            riversideLobbyGuest = null;
            ReleaseHotelEmployees();
            riversideGuestRoom = -1;
            riversideGuestRoute.Clear();
            System.Array.Clear(riversideDoorOpen, 0, riversideDoorOpen.Length);
            leftHotelEntry = rightHotelEntry = breakfastSpread = null;
            hotelEntryOpen = 0;
        }

        private void UpdateRiversidePresentation(float delta)
        {
            if (riversideBuilding == null || caretaker == null)
                return;
            Vector3 local = caretaker.Position - ForestRegion.Hotel;
            UpdateHotelEntrance(local, delta);
            if (breakfastSpread == null)
                breakfastSpread = riversideBuilding.Find("Buffet portions");
            if (breakfastSpread != null)
            {
                bool displayed = !Campaign.Owned(BudgetSlot) || Campaign.Business(BudgetSlot).breakfast > 0;
                if (breakfastSpread.gameObject.activeSelf != displayed)
                    breakfastSpread.gameObject.SetActive(displayed);
            }
            for (int room = 0; room < riversideDoors.Length; room++)
            {
                Transform door = riversideDoors[room];
                bool open = riversideDoorOpen[room];
                float angle = Mathf.MoveTowardsAngle(door.localEulerAngles.y, open ? -100 : 0, 305 * delta);
                door.localRotation = Quaternion.Euler(0, angle, 0);
                var contents = riversideFurnishings[room];
                Vector3 doorPosition = RiversideHotelLayout.Door(room);
                bool visible = IsInside(room, local) || (open || Mathf.Abs(Mathf.DeltaAngle(angle, 0)) > 3) &&
                    Mathf.Abs(local.y - doorPosition.y) < 1.8f &&
                    (local - doorPosition).sqrMagnitude < 20 * 20;
                if (contents.activeSelf != visible)
                    contents.SetActive(visible);
            }

            if (!IsAtRiversideSite || !Campaign.Owned(BudgetSlot))
            {
                ReleaseHotelEmployees();
                if (riversideLobbyGuest != null)
                {
                    riversideLobbyGuest.Dispose();
                    riversideLobbyGuest = null;
                    riversideGuestRoom = -1;
                    riversideGuestRoute.Clear();
                }
                return;
            }
            if (Modal || Driving)
                return;
            UpdateRiversideGuestOnFoot(delta);
            UpdateHotelEmployee(ref riversideClerk, StaffRole.Receptionist, new Vector3(7.95f, 0, -.34f), 180, delta);
            UpdateHotelEmployee(ref riversideBreakfastAttendant, StaffRole.BreakfastAttendant,
                new Vector3(-11.4f, 0, -1.44f), 0, delta);
        }

        private void ReleaseHotelEmployees()
        {
            riversideClerk?.Dispose();
            riversideBreakfastAttendant?.Dispose();
            riversideClerk = riversideBreakfastAttendant = null;
        }

        private void UpdateHotelEmployee(ref MotelWalker actor, StaffRole role, Vector3 at, float heading, float delta)
        {
            if (!Campaign.HotelEmployeeOnDuty(BudgetSlot, (int)role))
            {
                actor?.Dispose();
                actor = null;
                return;
            }
            if (actor == null)
            {
                string model = role == StaffRole.Receptionist ? "Receptionist" : "Housekeeper";
                actor = new MotelWalker(riversideBuilding, model, ForestRegion.Hotel + at);
                actor.SetHeading(Quaternion.Euler(0, heading, 0));
            }
            actor.Move(Vector3.zero, delta);
        }

        private void UpdateHotelEntrance(Vector3 local, float delta)
        {
            if (leftHotelEntry == null)
            {
                leftHotelEntry = riversideBuilding.Find("Left entry slider");
                rightHotelEntry = riversideBuilding.Find("Right entry slider");
            }
            if (leftHotelEntry == null || rightHotelEntry == null) return;
            Vector3 sensor = new Vector3(0, 0, -7.76f);
            bool passing = !Driving && (local - sensor).sqrMagnitude < 5.3f;
            if (riversideLobbyGuest != null)
                passing |= (riversideLobbyGuest.Position - ForestRegion.Hotel - sensor).sqrMagnitude < 5.3f;
            if (policeOfficer != null)
                passing |= (policeOfficer.Position - ForestRegion.Hotel - sensor).sqrMagnitude < 5.3f;
            hotelEntryOpen = Mathf.MoveTowards(hotelEntryOpen, passing ? 1 : 0, 2.8f * delta);
            leftHotelEntry.localPosition = new Vector3(-.625f - hotelEntryOpen * 1.27f, 0, -7.76f);
            rightHotelEntry.localPosition = new Vector3(.625f + hotelEntryOpen * 1.27f, 0, -7.76f);
        }

        private void UpdateRiversideGuestOnFoot(float delta)
        {
            var hotel = Campaign.Business(BudgetSlot);
            if (riversideLobbyGuest == null)
            {
                if (hotel.arriving <= 0)
                    return;
                riversideLobbyGuest = new MotelWalker(riversideBuilding, Guests[Campaign.Day % Guests.Length],
                    ForestRegion.Hotel + new Vector3(-4.5f, 0, -8.5f));
                riversideGuestArrivals = hotel.arriving;
                riversideGuestRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, -8.95f));
                riversideGuestRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, -7.2f));
                riversideGuestRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, -2.1f));
                riversideGuestRoute.Enqueue(ForestRegion.Hotel + RiversideHotelLayout.GuestQueue);
            }
            if (riversideGuestRoom < 0 && hotel.arriving < riversideGuestArrivals)
            {
                // The desk owns check-in. The lobby guest follows a room that the desk already assigned.
                for (int room = 0; room < RiversideHotelLayout.RoomCount; room++)
                {
                    if (Campaign.RiversideRoom(room).state != CountyPortfolio.RoomState.Occupied)
                        continue;
                    riversideGuestRoom = room;
                    QueueHotelPath(riversideGuestRoute, GuestQueue, Approach(room));
                    riversideGuestRoute.Enqueue(ForestRegion.Hotel + RiversideHotelLayout.Interior(room));
                    break;
                }
                riversideGuestArrivals = hotel.arriving;
            }
            if (riversideGuestRoute.Count == 0)
            {
                if (riversideGuestRoom >= 0)
                {
                    riversideDoorOpen[riversideGuestRoom] = false;
                    riversideLobbyGuest.Dispose();
                    riversideLobbyGuest = null;
                    riversideGuestRoom = -1;
                }
                else
                    riversideLobbyGuest.Move(Vector3.zero, delta);
                return;
            }
            Vector3 target = riversideGuestRoute.Peek();
            if (riversideGuestRoom >= 0 && riversideGuestRoute.Count <= 2)
                riversideDoorOpen[riversideGuestRoom] = true;
            Vector3 remaining = target - riversideLobbyGuest.Position;
            remaining.y = 0;
            if (remaining.sqrMagnitude < .14f * .14f &&
                Mathf.Abs(riversideLobbyGuest.Position.y - target.y) < .64f)
                riversideGuestRoute.Dequeue();
            riversideLobbyGuest.Move(Vector3.ClampMagnitude(remaining * 5, MotelWalker.WalkSpeed), delta);
        }

        private void ToggleRiversideDoor()
        {
            if (!RiversideHotelLayout.TryRoom(caretaker.Position, out int room) ||
                MotelWalker.Distance(caretaker.Position, ForestRegion.Hotel + RiversideHotelLayout.Door(room)) > 1.25f)
                return;
            caretaker.ReachFor(riversideDoors[room].TransformPoint(.98f, 1.01f, -.13f), pose: HandPose.Door);
            riversideDoorOpen[room] = !riversideDoorOpen[room];
        }

        private void ServiceRiversideRoom(int room)
        {
            var state = Campaign.RiversideRoom(room).state;
            Vector3 local = caretaker.Position - ForestRegion.Hotel;
            if (!IsInside(room, local))
            {
                budgetFeedback = $"Room {Number(room)} · {state}";
                return;
            }
            Vector3 fixture = RoomLocal(room, local);
            Room plan = GetRoom(room);
            float half = plan.Width * .5f;
            Transform contents = riversideFurnishings[room].transform;
            if (fixture.z < .94f)
            {
                var lamp = contents.GetComponentInChildren<Light>(true);
                lamp.enabled = !lamp.enabled;
                budgetFeedback = lamp.enabled ? "Room lighting on." : "Room lighting off.";
                return;
            }
            if (fixture.z < 2.45f && fixture.x > half - 2.0f)
            {
                Transform spray = contents.Find("Shower spray");
                if (fixture.z > 1.45f && spray != null)
                {
                    spray.gameObject.SetActive(!spray.gameObject.activeSelf);
                    caretaker.ReachFor(contents.TransformPoint(half - .56f, 1.03f, 1.94f));
                    budgetFeedback = spray.gameObject.activeSelf ? "Shower running." : "Shower off.";
                }
                else
                {
                    caretaker.ReachFor(contents.TransformPoint(half - .44f, 1.01f, 1.30f));
                    budgetFeedback = "Bathroom fixtures checked.";
                }
                return;
            }
            if (state == CountyPortfolio.RoomState.Dirty)
            {
                bool prepared = Campaign.PrepareRiversideRoom(room);
                budgetFeedback = prepared ? $"Room {Number(room)} cleaned and restocked." : "Clean linen or supply packs are required.";
                if (prepared) Campaign.Save();
                return;
            }
            if (Campaign.ServeHotelRoomRequest(BudgetSlot, room))
            {
                budgetFeedback = $"Guest request delivered to room {Number(room)}.";
                Campaign.Save();
                return;
            }
            Transform power = contents.Find("Television power indicator");
            if (fixture.z < 4.35f && power != null)
            {
                power.gameObject.SetActive(!power.gameObject.activeSelf);
                caretaker.ReachFor(power.position, pose: HandPose.Pinch);
                budgetFeedback = power.gameObject.activeSelf ? "Television on." : "Television off.";
                return;
            }
            Transform chair = contents.Find("Café seat");
            if (chair != null && Vector3.Distance(chair.position, caretaker.Position) < 1.25f)
            {
                caretaker.Sit(chair.position + Vector3.up * .45f, chair.rotation);
                return;
            }
            budgetFeedback = $"Room {Number(room)} · {state}";
        }

        private void WalkToRiversideStation(Vector3 station)
        {
            walkRoute.Clear();
            Vector3 local = caretaker.Position - ForestRegion.Hotel;
            if (TryRoom(caretaker.Position, out int fromRoom) && IsInside(fromRoom, local))
            {
                riversideDoorOpen[fromRoom] = true;
                local = Approach(fromRoom);
                walkRoute.Enqueue(ForestRegion.Hotel + local);
            }
            QueueHotelPath(walkRoute, local, station);
        }

        private static void QueueHotelPath(Queue<Vector3> route, Vector3 local, Vector3 station)
        {
            bool upstairs = local.y > UpperFloor * .5f;
            bool destinationUpstairs = station.y > UpperFloor * .5f;
            bool fromHall = local.z >= SouthHall - .2f;
            bool toHall = station.z >= SouthHall - .2f || destinationUpstairs;
            bool fromService = local.x > 4.80f && local.z > .11f && local.z < SouthHall - .2f;
            bool toService = !destinationUpstairs && station.x > 4.80f && station.z > .11f && station.z < SouthHall - .2f;
            if (fromService)
            {
                Vector3 doorway = new Vector3(local.x < 11.1f ? 6.75f : 14f, 0, Hall);
                Add(new Vector3(doorway.x, 0, 5.13f));
                Add(doorway);
                local = doorway;
                fromHall = true;
            }
            if (upstairs && !destinationUpstairs)
            {
                Add(new Vector3(0, UpperFloor, Hall));
                Add(StairHead);
                Add(StairFoot);
                Add(new Vector3(0, 0, -1.45f));
                local = new Vector3(0, 0, -1.45f);
                fromHall = false;
            }
            if (!upstairs && destinationUpstairs)
            {
                if (fromHall) ExitHall();
                Add(new Vector3(0, 0, -1.45f));
                Add(StairFoot);
                Add(StairHead);
                Add(new Vector3(0, UpperFloor, Hall));
                fromHall = true;
            }
            if (fromHall && !toHall && !toService)
                ExitHall();
            if (!fromHall && (toHall || toService))
            {
                if (local.z < -6.50f)
                    Add(new Vector3(0, 0, -5.50f));
                Add(new Vector3(3.47f, 0, -2.32f));
                Add(new Vector3(3.47f, 0, Hall));
            }
            if (toHall)
                Add(new Vector3(station.x, station.y, Hall));
            if (toService)
            {
                float door = station.x < 11.1f ? 6.75f : 14f;
                Add(new Vector3(door, 0, Hall));
                Add(new Vector3(door, 0, 5.15f));
            }
            Add(station);

            void ExitHall()
            {
                Add(new Vector3(3.47f, 0, Hall));
                Add(new Vector3(3.47f, 0, -2.28f));
            }

            void Add(Vector3 point) => route.Enqueue(ForestRegion.Hotel + point);
        }

        private void DrawRiversideRoomHint(Rect hud, int room, float scale)
        {
            var record = Campaign.RiversideRoom(room);
            Rect hint = new Rect(hud.x, hud.y - 33 * scale, hud.width, 30 * scale);
            Fill(hint, Ink);
            string action = record.state == CountyPortfolio.RoomState.Dirty ? $" · {Binding(Control.Interact)} to prepare inside" :
                record.requested ? " · Guest request waiting" : "";
            GUI.Label(new Rect(hint.x + 9 * scale, hint.y, hint.width - 18 * scale, hint.height),
                $"Room {RiversideHotelLayout.Number(room)} · {RiversideHotelLayout.Category(room)} · {record.state}{action}", detail);
        }

        private void DrawRiversideRooms(Rect area, float scale)
        {
            const int rooms = RiversideHotelLayout.RoomCount;
            var hotel = Campaign.Business(BudgetSlot);
            float width = area.width - 20 * scale;
            countyScroll = GUI.BeginScrollView(area, countyScroll, new Rect(0, 0, width, (44 + rooms * 36) * scale));
            GUI.Label(new Rect(0, 0, width, 32 * scale),
                $"Reputation {hotel.reputation}% · {hotel.completed} stays completed", detail);
            for (int row = 0; row < rooms; row++)
            {
                int room = DisplayOrder[row];
                var record = Campaign.RiversideRoom(room);
                float y = (36 + row * 36) * scale;
                int rate = RiversideHotelLayout.NightlyRate(room) + hotel.suiteLevel * 12;
                string guest = record.guest ?? record.state.ToString();
                GUI.Label(new Rect(0, y, width - 93 * scale, 17 * scale),
                    $"{RiversideHotelLayout.Number(room)} · {RiversideHotelLayout.Category(room)} · ${rate}/night", detail);
                GUI.Label(new Rect(0, y + 16 * scale, width - 93 * scale, 17 * scale), guest, settingsLabelStyle);
                Rect button = new Rect(width - 92 * scale, y + 2 * scale, 92 * scale, 27 * scale);
                if (record.state == CountyPortfolio.RoomState.Occupied)
                {
                    if (DrawButton(button, "Check out") && Campaign.CheckOutRiversideRoom(room))
                        Campaign.Save();
                }
                else if (DrawButton(button, "Walk to room"))
                {
                    SetBudgetComputer(false);
                    WalkToRiversideStation(RiversideHotelLayout.Approach(room));
                }
            }
            GUI.EndScrollView();
        }
    }
}
