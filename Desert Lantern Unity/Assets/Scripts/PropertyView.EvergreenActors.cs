using System.Collections.Generic;
using UnityEngine;
using static DesertLantern.EvergreenLayout;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static readonly StaffRole[] LodgeStaffRoles = { StaffRole.Receptionist, StaffRole.Housekeeper,
            StaffRole.Technician, StaffRole.BreakfastAttendant, StaffRole.Manager, StaffRole.Stocker };
        private static readonly int[] LodgeStaffStations = { -1, 2, 8, 4, 11, 0 };
        private enum LodgeGuestLeg { Reception, Room, Amenity, Lounge, Checkout, Pickup }
        private LodgeGuestLeg lodgeGuestLeg;
        private readonly Queue<int> lodgeDepartures = new();
        private string lodgeParty;
        private Vector3 lodgeCurb;

        private void UpdateLodgeGuest(float delta)
        {
            if (Campaign.Day != lodgeGuestDay)
            {
                lodgeGuestDay = Campaign.Day;
                lodgeVisits.Clear();
                lodgeDepartures.Clear();
                lodgeGuest?.Dispose();
                lodgeGuest = null;
                lodgeRoute.Clear();
                lodgeRoom = -1;
                lodgeGuestLiftTrip = 0;
            }
            var hotel = Campaign.Evergreen();
            if (lodgeGuest == null)
            {
                if (Time.time < lodgeNextGuest) return;
                if (lodgeDepartures.Count > 0)
                {
                    int departingRoom = lodgeDepartures.Dequeue();
                    lodgeGuest = new MotelWalker(evergreenBuilding, Guests[departingRoom % Guests.Length], Origin + Inside(departingRoom));
                    lodgeRoom = departingRoom;
                    evergreenOpen[lodgeRoom] = true;
                    lodgeGuestLeg = LodgeGuestLeg.Checkout;
                    lodgeRoute.Enqueue(Origin + Approach(departingRoom));
                    RouteEvergreen(lodgeRoute, Approach(departingRoom), Desk);
                    return;
                }
                int assigned = FindLodgeGuestRoom();
                PlayerCar arriving = FindLodgeGuestCar();
                if (assigned < 0 && (arriving == null || hotel.arriving <= 0)) return;
                lodgeParty = arriving != null ? arriving.Record.guest : null;
                lodgeCurb = arriving != null ? arriving.Doorway - Origin : new Vector3(-4.2f, 0, -16.4f);
                lodgeGuest = new MotelWalker(evergreenBuilding, Guests[(Campaign.Day + lodgeVisits.Count) % Guests.Length], Origin + lodgeCurb);
                lodgeRoom = -1;
                lodgeGuestLeg = LodgeGuestLeg.Reception;
                lodgeRoute.Enqueue(Origin + new Vector3(0, 0, Front - 1.0f));
                lodgeRoute.Enqueue(Origin + new Vector3(0, 0, Front + 1.0f));
                lodgeRoute.Enqueue(Origin + new Vector3(.5f, 0, -6.1f));
                lodgeRoute.Enqueue(Origin + Desk);
                if (arriving != null) arriving.OpenDoor(true);
            }
            if (lodgeGuestLiftTrip != 0 && FollowGuestLift()) return;
            if (lodgeRoute.Count == 0)
            {
                if (lodgeGuestLeg == LodgeGuestLeg.Reception)
                {
                    lodgeRoom = FindLodgeGuestRoom(lodgeParty);
                    if (lodgeRoom < 0)
                    {
                        lodgeGuest.Move(Vector3.zero, delta);
                        if (hotel.arriving <= 0) ReleaseLodgeGuest();
                        return;
                    }
                    lodgeVisits.Add(lodgeRoom);
                    if (lodgeWalkingVehicle != null)
                    {
                        lodgeWalkingVehicle.Record.guest = Campaign.PhysicalRoom(PropertyId.BusinessHotel, lodgeRoom).guest;
                        lodgeWalkingVehicle.Record.checkedIn = true;
                        lodgeWalkingVehicle = null;
                    }
                    lodgeGuestLeg = LodgeGuestLeg.Room;
                    if (Floor(lodgeRoom) == 2)
                    {
                        RouteEvergreen(lodgeRoute, lodgeGuest.Position - Origin, new Vector3(26.7f, 0, Hall));
                        lodgeGuestLiftTrip = 1;
                        guestLiftDestination = Floor(lodgeRoom);
                        if (!ridingLift) liftFloor = 0;
                    }
                    else
                    {
                        RouteEvergreen(lodgeRoute, lodgeGuest.Position - Origin, Approach(lodgeRoom));
                        lodgeRoute.Enqueue(Origin + Inside(lodgeRoom));
                    }
                }
                else if (lodgeGuestLeg == LodgeGuestLeg.Room)
                {
                    lodgeGuestLeg = LodgeGuestLeg.Amenity;
                    lodgeRoute.Enqueue(Origin + Approach(lodgeRoom));
                    int amenity = hotel.poolQuality >= 55 && hotel.poolTowels > 0 ? 7 : 8;
                    RouteEvergreen(lodgeRoute, Approach(lodgeRoom), Stations[amenity]);
                }
                else if (lodgeGuestLeg == LodgeGuestLeg.Amenity)
                {
                    lodgeGuestLeg = LodgeGuestLeg.Lounge;
                    evergreenOpen[lodgeRoom] = false;
                    lodgeRoom = -1;
                    RouteEvergreen(lodgeRoute, lodgeGuest.Position - Origin, new Vector3(-2.5f, 0, -7.25f));
                }
                else if (lodgeGuestLeg == LodgeGuestLeg.Checkout)
                {
                    lodgeGuestLeg = LodgeGuestLeg.Pickup;
                    evergreenOpen[lodgeRoom] = false;
                    lodgeRoom = -1;
                    RouteEvergreen(lodgeRoute, lodgeGuest.Position - Origin, new Vector3(0, 0, -10.5f));
                    lodgeRoute.Enqueue(Origin + new Vector3(0, 0, -14.7f));
                    lodgeRoute.Enqueue(evergreenValet.Pickup + Vector3.forward * 1.8f);
                }
                else
                {
                    ReleaseLodgeGuest();
                    return;
                }
            }
            if (lodgeRoom >= 0 && (lodgeGuest.Position - Origin - Door(lodgeRoom)).sqrMagnitude < 8)
                evergreenOpen[lodgeRoom] = true;
            FollowLodgeRoute(lodgeGuest, lodgeRoute, delta);
        }

        private bool FollowGuestLift()
        {
            if (lodgeGuestLiftTrip == 1 && lodgeRoute.Count == 0)
            {
                if (ridingLift || lodgeLiftMenu) return true;
                liftFloor = 0;
                if (liftHeight > .03f) return true;
                lodgeGuest.Warp(Origin + Lift + Vector3.up * .025f);
                lodgeGuestLiftTrip = 2;
                liftFloor = guestLiftDestination;
                return true;
            }
            if (lodgeGuestLiftTrip == 2) return true;
            if (lodgeGuestLiftTrip == 3)
            {
                lodgeGuestLiftTrip = 0;
                RouteEvergreen(lodgeRoute, lodgeGuest.Position - Origin, Approach(lodgeRoom));
                lodgeRoute.Enqueue(Origin + Inside(lodgeRoom));
            }
            return false;
        }

        private int FindLodgeGuestRoom(string guest = null)
        {
            for (int room = 0; room < RoomCount; room++)
            {
                var state = Campaign.PhysicalRoom(PropertyId.BusinessHotel, room);
                if (state.state == CountyPortfolio.RoomState.Occupied && !lodgeVisits.Contains(room) &&
                    (string.IsNullOrEmpty(guest) || state.guest == guest)) return room;
            }
            return string.IsNullOrEmpty(guest) || Campaign.Evergreen().arriving > 0
                ? -1 : FindLodgeGuestRoom();
        }

        private void ReleaseLodgeGuest()
        {
            if (lodgeRoom >= 0) evergreenOpen[lodgeRoom] = false;
            lodgeGuest.Dispose();
            lodgeGuest = null;
            lodgeRoom = -1;
            lodgeRoute.Clear();
            lodgeWalkingVehicle = null;
            lodgeNextGuest = Time.time + 2.1f;
        }

        private void UpdateLodgeEmployees(float delta)
        {
            for (int i = 0; i < lodgeStaff.Length; i++)
            {
                StaffRole role = LodgeStaffRoles[i];
                if (!Campaign.HotelEmployeeOnDuty(EvergreenSlot, (int)role))
                {
                    lodgeStaff[i]?.Dispose();
                    lodgeStaff[i] = null;
                    lodgeStaffPaths[i].Clear();
                    continue;
                }
                Vector3 station = i == 0 ? new Vector3(4.8f, 0, -3.55f) : Stations[LodgeStaffStations[i]];
                if (lodgeStaff[i] == null)
                {
                    string model = i == 0 || i == 4 ? "Receptionist" : i == 1 ? "Housekeeper" : "Bellhop";
                    lodgeStaff[i] = new MotelWalker(evergreenBuilding, model, Origin + station);
                    lodgeStaff[i].SetHeading(Quaternion.Euler(0, i == 0 ? 180 : 90, 0));
                    lodgeStaffNext[i] = Time.time + 5 + i * 1.25f;
                }
                MotelWalker employee = lodgeStaff[i];
                var path = lodgeStaffPaths[i];
                if (i > 0 && path.Count == 0 && Time.time >= lodgeStaffNext[i])
                {
                    Vector3 current = employee.Position - Origin;
                    Vector3 target = Vector3.Distance(current, station) > 1.3f ? station : role switch
                    {
                        StaffRole.Housekeeper => Approach(11 + Campaign.Day % 14),
                        StaffRole.Technician => Stations[7],
                        StaffRole.BreakfastAttendant => Stations[5],
                        StaffRole.Manager => Stations[9],
                        _ => Stations[10]
                    };
                    RouteEvergreen(path, current, target);
                    lodgeStaffNext[i] = Time.time + 21 + i * 2;
                }
                FollowLodgeRoute(employee, path, delta);
            }
        }

        private static void FollowLodgeRoute(MotelWalker actor, Queue<Vector3> route, float delta)
        {
            while (route.Count > 0)
            {
                Vector3 goal = route.Peek();
                Vector3 movement = goal - actor.Position;
                float y = movement.y;
                movement.y = 0;
                if (movement.sqrMagnitude <= .17f * .17f && Mathf.Abs(y) < .51f)
                {
                    route.Dequeue();
                    continue;
                }
                actor.Move(Vector3.ClampMagnitude(movement * 5, MotelWalker.WalkSpeed), delta);
                return;
            }
            actor.Move(Vector3.zero, delta);
        }
    }
}
