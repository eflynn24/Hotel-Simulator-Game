using System.Collections.Generic;
using UnityEngine;
using static DesertLantern.EvergreenLayout;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static int EvergreenSlot => CountyPortfolio.MapSlot(PropertyId.BusinessHotel);
        private bool arriveAtEvergreen;
        private Terrain evergreenTerrain => regionTiles[ForestRegion.TileAt(Origin.x)];
        private bool IsAtEvergreenSite => evergreenBuilding != null && caretaker != null && Contains(caretaker.Position);
        private bool AtEvergreen => IsAtEvergreenSite && !Driving;
        private Transform evergreenBuilding, evergreenLift, evergreenLeft, evergreenRight;
        private readonly Transform[] lodgeLiftGates = new Transform[3];
        private readonly Transform[] evergreenDoors = new Transform[RoomCount];
        private readonly GameObject[] evergreenFurniture = new GameObject[RoomCount];
        private readonly bool[] evergreenOpen = new bool[RoomCount];
        private float evergreenEntryAmount, liftHeight, lodgeNextGuest;
        private int liftFloor;
        private bool ridingLift, lodgeLiftMenu;
        private int lodgeGuestLiftTrip, guestLiftDestination;
        private MotelWalker lodgeGuest;
        private int lodgeRoom = -1, lodgeGuestDay = -1;
        private readonly HashSet<int> lodgeVisits = new();
        private readonly Queue<Vector3> lodgeRoute = new();
        private readonly MotelWalker[] lodgeStaff = new MotelWalker[6];
        private readonly Queue<Vector3>[] lodgeStaffPaths =
            { new(), new(), new(), new(), new(), new() };
        private readonly float[] lodgeStaffNext = new float[6];

        private void LoadEvergreen(Terrain terrain)
        {
            evergreenBuilding = new GameObject(EvergreenLayout.Name).transform;
            evergreenBuilding.SetParent(terrain.transform.parent, false);
            evergreenBuilding.position = Origin;
            evergreenLift = world.BuildEvergreen(evergreenBuilding, forestGround.asphalt, evergreenDoors, evergreenFurniture);
            for (int floor = 0; floor < lodgeLiftGates.Length; floor++)
                lodgeLiftGates[floor] = evergreenBuilding.Find($"Lift landing door {floor + 1}");
            evergreenLeft = evergreenBuilding.Find("Evergreen left slider");
            evergreenRight = evergreenBuilding.Find("Evergreen right slider");
            evergreenEntryAmount = liftHeight = 0;
            liftFloor = 0;
            InitializeEvergreenFleet();
        }

        private void ReleaseEvergreen()
        {
            world.ReleaseLodgeRoof();
            evergreenBuilding = evergreenLift = evergreenLeft = evergreenRight = null;
            ridingLift = lodgeLiftMenu = false;
            lodgeGuestLiftTrip = 0;
            lodgeGuest?.Dispose();
            lodgeGuest = null;
            lodgeRoom = -1;
            lodgeWalkingVehicle = null;
            lodgeRoute.Clear();
            lodgeDepartures.Clear();
            for (int i = 0; i < lodgeStaff.Length; i++)
            {
                lodgeStaff[i]?.Dispose();
                lodgeStaff[i] = null;
                lodgeStaffPaths[i].Clear();
            }
            System.Array.Clear(evergreenOpen, 0, evergreenOpen.Length);
            System.Array.Clear(evergreenDoors, 0, evergreenDoors.Length);
            System.Array.Clear(evergreenFurniture, 0, evergreenFurniture.Length);
        }

        private void UpdateEvergreen(float delta)
        {
            if (evergreenBuilding == null || caretaker == null) return;
            Vector3 local = caretaker.Position - Origin;
            Vector3 sensor = new(0, 0, Front);
            bool passing = !Driving && (local - sensor).sqrMagnitude < 7;
            if (lodgeGuest != null)
                passing |= (lodgeGuest.Position - Origin - sensor).sqrMagnitude < 7;
            if (policeOfficer != null)
                passing |= (policeOfficer.Position - Origin - sensor).sqrMagnitude < 7;
            evergreenEntryAmount = Mathf.MoveTowards(evergreenEntryAmount, passing ? 1 : 0, delta * 2.9f);
            evergreenLeft.localPosition = new Vector3(-.64f - 1.28f * evergreenEntryAmount, 0, Front);
            evergreenRight.localPosition = new Vector3(.64f + 1.28f * evergreenEntryAmount, 0, Front);
            for (int room = 0; room < evergreenDoors.Length; room++)
            {
                Transform door = evergreenDoors[room];
                float angle = Mathf.MoveTowardsAngle(door.localEulerAngles.y, evergreenOpen[room] ? -99 : 0, delta * 320);
                door.localRotation = Quaternion.Euler(0, angle, 0);
                var inside = RoomLocal(room, local);
                bool close = Mathf.Abs(inside.y) < 1.7f && Mathf.Abs(inside.x) < 7f &&
                    inside.z > -8 && inside.z < Depth(room) + .6f;
                bool visible = close && (evergreenOpen[room] || inside.z > 0 && Mathf.Abs(inside.x) < Width(room) * .5f);
                if (evergreenFurniture[room].activeSelf != visible)
                    evergreenFurniture[room].SetActive(visible);
            }

            if (!showPause)
                UpdateLodgeLift(delta);
            if (!IsAtEvergreenSite || !Campaign.Owned(EvergreenSlot) || showPause) return;
            UpdateLodgeGuest(delta);
            UpdateLodgeEmployees(delta);
        }

        private void UpdateLodgeLift(float delta)
        {
            float previous = liftHeight;
            liftHeight = Mathf.MoveTowards(previous, liftFloor * FloorHeight, delta * 1.35f);
            evergreenLift.localPosition = Lift + Vector3.up * liftHeight;
            bool arrived = Mathf.Approximately(liftHeight, liftFloor * FloorHeight);
            for (int floor = 0; floor < lodgeLiftGates.Length; floor++)
            {
                var gate = lodgeLiftGates[floor];
                if (gate != null) gate.gameObject.SetActive(!arrived || liftFloor != floor);
            }
            if (ridingLift)
            {
                MoveRider(caretaker);
                if (arrived) ridingLift = false;
            }
            if (lodgeGuestLiftTrip == 2 && lodgeGuest != null)
            {
                MoveRider(lodgeGuest);
                if (arrived) lodgeGuestLiftTrip = 3;
            }

            void MoveRider(MotelWalker rider)
            {
                Vector3 position = rider.Position;
                position.y = Origin.y + liftHeight + .025f;
                rider.Warp(position);
            }
        }

        private void ToggleLodgeRoom()
        {
            var local = caretaker.Position - Origin;
            if (!FindRoom(local, out int room) || Vector3.Distance(local, Door(room)) > 1.40f) return;
            evergreenOpen[room] = !evergreenOpen[room];
            caretaker.ReachFor(evergreenDoors[room].TransformPoint(.98f, 1.01f, -.13f), pose: HandPose.Door);
        }

        private bool InteractWithEvergreen()
        {
            if (!AtEvergreen) return false;
            Vector3 local = caretaker.Position - Origin;
            int floor = Mathf.Clamp(Mathf.RoundToInt(local.y / FloorHeight), 0, 2);
            if (Mathf.Abs(local.z - Lift.z) < 1.65f && local.x > 25.8f)
            {
                if (ridingLift || lodgeGuestLiftTrip == 2)
                {
                    budgetFeedback = "Elevator in use.";
                    return true;
                }
                if (!Mathf.Approximately(liftHeight, floor * FloorHeight) && local.x < 27.65f)
                {
                    liftFloor = floor;
                    walkRoute.Clear();
                    budgetFeedback = $"Elevator called to floor {floor + 1}.";
                }
                else
                    lodgeLiftMenu = true;
                return true;
            }
            if (Vector3.Distance(local, Desk) < 1.65f)
            {
                if (Campaign.Owned(EvergreenSlot)) SetHotelComputer(true, PropertyId.BusinessHotel);
                else
                {
                    deskHotel = PropertyId.BusinessHotel;
                    SetBudgetAcquisition(true);
                }
                return true;
            }
            if (!Campaign.Owned(EvergreenSlot))
            {
                budgetFeedback = "Visit the Evergreen front desk to review acquisition.";
                return true;
            }
            if (FindRoom(local, out int room) && RoomLocal(room, local).z > .17f)
            {
                InteractWithLodgeRoom(room, RoomLocal(room, local));
                return true;
            }
            for (int station = 0; station < Stations.Length; station++)
            {
                if (Vector3.Distance(local, Stations[station]) > 1.5f) continue;
                int action = StationActions[station];
                if (action is 37 or 38 or 39)
                {
                    if (action == 37) SetHotelComputer(true, PropertyId.BusinessHotel);
                    else
                    {
                        Vector3 seat = Origin + (action == 39 ? new Vector3(32.15f, 0, -5) : Stations[station]);
                        caretaker.Sit(seat, Quaternion.Euler(0, action == 39 ? 270 : 180, 0));
                        budgetFeedback = action == 39 ? "Woodland terrace · resting" : "Employee break room · resting";
                    }
                }
                else
                {
                    if (action == 30 && Campaign.Evergreen().groupDay > 0) action = 31;
                    if (action == 0 && Campaign.HotelDeliveryReady(PropertyId.BusinessHotel)) action = 6;
                    bool worked = Campaign.RunHotelAction(EvergreenSlot, action);
                    budgetFeedback = worked ? StationNames[station] + " serviced." : LodgeStationStatus(station);
                    if (worked) Campaign.Save();
                }
                return true;
            }
            return true;
        }

        private void InteractWithLodgeRoom(int room, Vector3 inside)
        {
            var state = Campaign.PhysicalRoom(PropertyId.BusinessHotel, room);
            Transform objects = evergreenFurniture[room].transform;
            float half = Width(room) * .5f;
            if (inside.z < 1 && inside.x < half - 2)
            {
                Light lamp = objects.GetComponentInChildren<Light>(true);
                lamp.enabled = !lamp.enabled;
                budgetFeedback = lamp.enabled ? "Guest room lighting on." : "Guest room lighting off.";
                return;
            }
            if (inside.z < 2.45f && inside.x > half - 2)
            {
                GameObject spray = objects.Find("Shower spray").gameObject;
                spray.SetActive(!spray.activeSelf);
                budgetFeedback = spray.activeSelf ? "Shower running." : "Bathroom fixtures inspected.";
                return;
            }
            if (state.requested && Campaign.ServeHotelRoomRequest(EvergreenSlot, room))
                budgetFeedback = $"Room {Number(room)} service request fulfilled.";
            else if (state.state == CountyPortfolio.RoomState.Dirty && Campaign.PreparePhysicalRoom(PropertyId.BusinessHotel, room))
                budgetFeedback = $"Room {Number(room)} cleaned and ready.";
            else if (inside.z < 4.5f)
            {
                var power = objects.Find("Television power indicator").gameObject;
                power.SetActive(!power.activeSelf);
                objects.Find("Television display").gameObject.SetActive(power.activeSelf);
                budgetFeedback = power.activeSelf ? "Television on." : "Television off.";
                return;
            }
            else
                budgetFeedback = $"Room {Number(room)} · {state.state}";
            Campaign.Save();
        }

        private string LodgeStationStatus(int station)
        {
            var hotel = Campaign.Evergreen();
            return station switch
            {
                7 => $"Water quality {hotel.poolQuality}% · {hotel.poolTowels} fresh towels",
                8 => $"Equipment condition {hotel.fitnessCondition}%",
                9 => hotel.meetingPrepared ? "Conference room ready." : "Reserve or prepare the next meeting.",
                10 => $"Business center supplies {hotel.businessSupplies}/8",
                _ => "No available task at this station."
            };
        }

        private void DrawEvergreen(Rect screen, float margin, float scale)
        {
            DrawForestMinimap(screen, margin, scale);
            DrawVehiclePrompt(screen, margin, scale);
            var hotel = Campaign.Evergreen();
            bool owned = hotel.owned;
            var hud = new Rect(margin, screen.yMax - margin - 57 * scale, Mathf.Min(650 * scale, screen.width - 2 * margin), 57 * scale);
            Fill(hud, Ink);
            GUI.Label(new Rect(hud.x + 9 * scale, hud.y + 2 * scale, hud.width - 18 * scale, 26 * scale),
                owned ? $"Evergreen Lodge · {hotel.occupied}/{RoomCount} occupied · {hotel.prepared} ready · ${hotel.cash:N0}" : EvergreenLayout.Name, detail);
            GUI.Label(new Rect(hud.x + 9 * scale, hud.y + 28 * scale, hud.width - 18 * scale, 26 * scale),
                budgetFeedback ?? $"Press {Binding(Control.Interact)} at reception or a facility, {Binding(Control.Door)} at a guest room.", label);
            if (lodgeLiftMenu)
            {
                Rect panel = DrawOverlay(screen, 191 * scale, scale);
                GUI.Label(new Rect(panel.x + 14 * scale, panel.y + 10 * scale, panel.width - 28 * scale, 34 * scale), "Evergreen elevator", title);
                for (int floor = 0; floor < 3; floor++)
                {
                    if (!DrawButton(new Rect(panel.x + 14 * scale, panel.y + (46 + 35 * floor) * scale, panel.width - 28 * scale, 30 * scale),
                        floor == 0 ? "1 · Lobby and amenities" : $"{floor + 1} · Guest rooms")) continue;
                    var local = caretaker.Position - Origin;
                    if (Mathf.Abs(liftHeight - local.y) < .45f)
                    {
                        caretaker.Warp(Origin + Lift + Vector3.up * (liftHeight + .025f));
                        liftFloor = floor;
                        ridingLift = true;
                        walkRoute.Clear();
                    }
                    lodgeLiftMenu = false;
                }
                if (DrawButton(new Rect(panel.x + 14 * scale, panel.y + 151 * scale, panel.width - 28 * scale, 28 * scale), "Close"))
                    lodgeLiftMenu = false;
                return;
            }
            Vector3 position = caretaker.Position - Origin;
            if (Vector3.Distance(position, Desk) < 12 && DrawWorldButton(Origin + Desk + Vector3.up * 1.5f,
                owned ? "Evergreen reception" : "Property information", 160 * scale, scale) && Vector3.Distance(position, Desk) < 1.65f)
                InteractWithEvergreen();
            if (owned)
                for (int i = 0; i < Stations.Length; i++)
                    if (Vector3.Distance(position, Stations[i]) < 5 && DrawWorldButton(Origin + Stations[i] + Vector3.up * 1.23f,
                        StationNames[i], 135 * scale, scale) && Vector3.Distance(position, Stations[i]) < 1.5f)
                        InteractWithEvergreen();
        }

        private static void RouteEvergreen(Queue<Vector3> path, Vector3 from, Vector3 to)
        {
            int start = Mathf.Clamp(Mathf.RoundToInt(from.y / FloorHeight), 0, 2);
            int goal = Mathf.Clamp(Mathf.RoundToInt(to.y / FloorHeight), 0, 2);
            if (start == 0 && from.x > 31.3f)
            {
                Add(new Vector3(32.2f, 0, -14.1f));
                from = new Vector3(32.2f, 0, -14.1f);
            }
            if (start == 0 && goal == 0 && to.x > 31.3f)
            {
                if (from.z > Front)
                {
                    Add(new Vector3(0, 0, Front + 1.3f));
                    Add(new Vector3(0, 0, Front - 1.4f));
                }
                Add(new Vector3(32.2f, 0, -14.1f));
                Add(to);
                return;
            }
            if (start == 0 && from.z < Front && to.z > Front)
            {
                Add(new Vector3(0, 0, Front - 1.4f));
                Add(new Vector3(0, 0, Front + 1.3f));
                from = new Vector3(0, 0, Front + 1.3f);
            }
            // Public rooms open onto the wider ground-level lobby or service gallery.
            if (start == 0 && from.x < -16.4f && from.z < 2.23f)
            {
                Add(new Vector3(from.x, 0, -5.41f));
                Add(new Vector3(-13.20f, 0, -5.41f));
                from = new Vector3(-13.20f, 0, -5.41f);
            }
            if (start == 0 && from.z < -5.4f && from.x > 11)
            {
                Add(new Vector3(from.x, 0, -7.05f));
                Add(new Vector3(from.x < 0 ? -12.9f : 11.2f, 0, -7.05f));
            }
            if (start == 0 && from.z < 2.23f && to.z >= 2.23f)
            {
                Add(new Vector3(0, 0, -5.7f));
                Add(new Vector3(0, 0, Hall));
            }
            if (start != goal)
            {
                Add(new Vector3(-31.7f, start * FloorHeight, Hall));
                int step = start < goal ? 1 : -1;
                for (int level = start; level != goal; level += step)
                {
                    int flight = Mathf.Min(level, level + step);
                    float bottom = flight == 0 ? -8.65f : 1.76f;
                    float top = flight == 0 ? 1.76f : -8.65f;
                    float begin = step > 0 ? bottom : top, end = step > 0 ? top : bottom;
                    Add(new Vector3(-31.7f, level * FloorHeight, begin));
                    Add(new Vector3(StairCenter(flight), level * FloorHeight, begin));
                    Add(new Vector3(StairCenter(flight), (level + step) * FloorHeight, end));
                    Add(new Vector3(-31.7f, (level + step) * FloorHeight, end));
                }
                Add(new Vector3(-31.7f, goal * FloorHeight, Hall));
                Add(new Vector3(-28.5f, goal * FloorHeight, Hall));
            }
            if (goal == 0 && to.x < -16.4f && to.z < 2.23f)
            {
                if (start != 0 || from.z >= 2.23f)
                    Add(new Vector3(-13.2f, 0, Hall));
                Add(new Vector3(-13.2f, 0, -5.41f));
                Add(new Vector3(to.x, 0, -5.41f));
            }
            else if (to.z >= 2.23f || goal > 0)
                Add(new Vector3(to.x, to.y, Hall));
            else if (from.z >= 2.23f || start != goal)
                Add(new Vector3(to.x < -15 ? -18 : to.x < 0 ? -1.8f : 11, 0, Hall));
            Add(to);

            void Add(Vector3 at) => path.Enqueue(Origin + at);
        }

        private void WalkToEvergreen(Vector3 destination)
        {
            walkRoute.Clear();
            RouteEvergreen(walkRoute, caretaker.Position - Origin, destination - Origin);
        }
    }
}
