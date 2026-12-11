using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private Transform riversideBuilding;
        private readonly Transform[] riversideDoors = new Transform[RiversideHotelLayout.RoomCount];
        private readonly GameObject[] riversideFurnishings = new GameObject[RiversideHotelLayout.RoomCount];
        private readonly bool[] riversideDoorOpen = new bool[RiversideHotelLayout.RoomCount];
        private readonly Queue<Vector3> riversideGuestRoute = new();
        private MotelWalker riversideLobbyGuest;
        private int riversideGuestRoom = -1;
        private int riversideGuestArrivals;

        private void ReleaseRiversidePresentation()
        {
            riversideLobbyGuest?.Dispose();
            riversideLobbyGuest = null;
            riversideGuestRoom = -1;
            riversideGuestRoute.Clear();
            System.Array.Clear(riversideDoorOpen, 0, riversideDoorOpen.Length);
        }

        private void UpdateRiversidePresentation(float delta)
        {
            if (riversideBuilding == null || caretaker == null)
                return;
            Vector3 local = caretaker.Position - ForestRegion.Hotel;
            for (int room = 0; room < riversideDoors.Length; room++)
            {
                Transform door = riversideDoors[room];
                bool open = riversideDoorOpen[room];
                float angle = Mathf.MoveTowardsAngle(door.localEulerAngles.y, open ? -100 : 0, 305 * delta);
                door.localRotation = Quaternion.Euler(0, angle, 0);
                var contents = riversideFurnishings[room];
                Vector3 doorPosition = RiversideHotelLayout.Door(room);
                float depth = local.x * RiversideHotelLayout.Side(room) - RiversideHotelLayout.HallHalfWidth;
                bool inside = depth > .04f && depth < RiversideHotelLayout.RoomDepth &&
                    Mathf.Abs(local.z - doorPosition.z) < RiversideHotelLayout.RoomWidth * .5f;
                bool visible = inside || (open || Mathf.Abs(Mathf.DeltaAngle(angle, 0)) > 3) &&
                    (local - doorPosition).sqrMagnitude < 24 * 24;
                if (contents.activeSelf != visible)
                    contents.SetActive(visible);
            }

            if (!IsAtRiversideSite || !Campaign.Owned(BudgetSlot))
            {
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
                    riversideGuestRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, 1.0f));
                    riversideGuestRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, RiversideHotelLayout.Door(room).z));
                    riversideGuestRoute.Enqueue(ForestRegion.Hotel + RiversideHotelLayout.Approach(room));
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
            if (remaining.sqrMagnitude < .14f * .14f)
                riversideGuestRoute.Dequeue();
            riversideLobbyGuest.Move(Vector3.ClampMagnitude(remaining * 5, MotelWalker.WalkSpeed), delta);
        }

        private void ToggleRiversideDoor()
        {
            if (!RiversideHotelLayout.TryRoom(caretaker.Position, out int room) ||
                MotelWalker.Distance(caretaker.Position, ForestRegion.Hotel + RiversideHotelLayout.Door(room)) > 1.25f)
                return;
            caretaker.ReachFor(riversideDoors[room].TransformPoint(.98f, 1.01f, -.13f));
            riversideDoorOpen[room] = !riversideDoorOpen[room];
        }

        private void ServiceRiversideRoom(int room)
        {
            var state = Campaign.RiversideRoom(room).state;
            if (state == CountyPortfolio.RoomState.Dirty &&
                Mathf.Abs(caretaker.Position.x - ForestRegion.Hotel.x) > RiversideHotelLayout.HallHalfWidth + .25f)
            {
                bool prepared = Campaign.PrepareRiversideRoom(room);
                budgetFeedback = prepared ? $"Room {RiversideHotelLayout.Number(room)} is ready." : "Clean linen or supply packs are required.";
                if (prepared)
                    Campaign.Save();
            }
            else
                budgetFeedback = state == CountyPortfolio.RoomState.Dirty
                    ? "Enter the room to prepare it."
                    : $"Room {RiversideHotelLayout.Number(room)} · {state}";
        }

        private void WalkToRiversideStation(Vector3 station)
        {
            walkRoute.Clear();
            Vector3 local = caretaker.Position - ForestRegion.Hotel;
            if (RiversideHotelLayout.TryRoom(caretaker.Position, out int fromRoom) &&
                Mathf.Abs(local.x) > RiversideHotelLayout.HallHalfWidth)
            {
                riversideDoorOpen[fromRoom] = true;
                Vector3 approach = RiversideHotelLayout.Approach(fromRoom);
                walkRoute.Enqueue(ForestRegion.Hotel + approach);
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, approach.z));
                local = new Vector3(0, 0, approach.z);
            }
            if (local.z >= RiversideHotelLayout.WingStart && station.z < RiversideHotelLayout.WingStart)
            {
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, local.z));
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, 4.5f));
                local = new Vector3(0, 0, 4.5f);
            }
            if (local.z < -6.5f && station.z > -6.5f)
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, -5.5f));
            if (Mathf.Abs(station.x) > 10.84f && Mathf.Abs(local.x) <= 10.84f)
            {
                float side = Mathf.Sign(station.x);
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(side * 9.4f, 0, -.7f));
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(side * 11.85f, 0, -.7f));
                if (station.z > 2.55f)
                    walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(side * 11.85f, 0, 3.2f));
            }
            if (station.z >= RiversideHotelLayout.WingStart && local.z < RiversideHotelLayout.WingStart)
            {
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, 5.3f));
                walkRoute.Enqueue(ForestRegion.Hotel + new Vector3(0, 0, station.z));
            }
            walkRoute.Enqueue(ForestRegion.Hotel + station);
        }

        private void DrawRiversideRoomHint(Rect hud, int room, float scale)
        {
            var record = Campaign.RiversideRoom(room);
            Rect hint = new Rect(hud.x, hud.y - 33 * scale, hud.width, 30 * scale);
            Fill(hint, Ink);
            string action = record.state == CountyPortfolio.RoomState.Dirty ? $" · {Binding(Control.Interact)} to prepare inside" : "";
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
            for (int room = 0; room < rooms; room++)
            {
                var record = Campaign.RiversideRoom(room);
                float y = (36 + room * 36) * scale;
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
