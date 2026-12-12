using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static readonly Vector3 StaffDesk = new Vector3(-8.60f, .025f, 7.53f);
        private readonly Queue<Vector3> housekeeperRoute = new();
        private MotelWalker receptionist, housekeeper;
        private int staffCleaningRoom = NoRoom;
        private CleaningTask staffCleaningTask;
        private float nextDeskGesture, nextCleaningGesture, staffCleaningToolUntil, staffCleaningCompleteAt;

        private void UpdateStaffPresentation(MotelService service, float delta)
        {
            if (service.StaffHired(StaffRole.Receptionist))
            {
                receptionist ??= new MotelWalker(transform, "Receptionist", StaffDesk);
                receptionist.ApplyReplica(new LanPose
                {
                    Position = StaffDesk,
                    Rotation = Quaternion.Euler(0, 180, 0)
                }, delta);
                MotelWalker customer = VisitorAtDesk ? serviceVisitor : GuestWaiting ? guest : null;
                receptionist.LookAt(customer == null ? null : customer.Position + Vector3.up * 1.56f);
                if (Time.time >= nextDeskGesture)
                {
                    nextDeskGesture = Time.time + (customer == null ? 4.2f : 2.5f);
                    receptionist.ReachFor(StaffDesk + new Vector3(.12f, 1.08f, -.48f), .9f, .11f, customer == null ? HandPose.Type : HandPose.Reach);
                }
            }
            else
            {
                receptionist?.Dispose();
                receptionist = null;
            }

            // LAN staff decisions remain on the host. The housekeeping route is local single-player presentation.
            if (lan != null)
                return;
            if (!service.StaffHired(StaffRole.Housekeeper))
            {
                housekeeper?.Dispose();
                housekeeper = null;
                staffCleaningRoom = NoRoom;
                housekeeperRoute.Clear();
                staffCleaningCompleteAt = 0;
                return;
            }

            if (housekeeper == null)
            {
                housekeeper = CreateServiceWalker("Housekeeper", MotelWorld.CartStation + Vector3.right * .55f);
                housekeeper.SetHeading(Quaternion.Euler(0, 90, 0));
            }

            service.TryStaffCleaning(out int room, out CleaningTask task);
            if (room != staffCleaningRoom || task != staffCleaningTask)
            {
                staffCleaningToolUntil = 0;
                staffCleaningCompleteAt = 0;
                staffCleaningRoom = room;
                staffCleaningTask = task;
                Vector3 destination = room == NoRoom ? MotelWorld.CartStation + Vector3.right * .55f :
                    MotelWorld.CleaningPoint(room, task);
                QueuePlayerDestination(housekeeperRoute, housekeeper.Position, destination);
                service = Service;
            }

            if (room != NoRoom && (service.OpenDoors & (1 << room)) == 0 &&
                MotelWorld.NearFloor(housekeeper.Position, MotelWorld.RoomDoor(room)) &&
                MotelWalker.Distance(housekeeper.Position, MotelWorld.RoomDoor(room)) < .94f)
            {
                housekeeper.ReachFor(world.DoorHandle(room, housekeeper.Position), pose: HandPose.Door);
                service.OpenDoorFromInside(room);
                Service = service;
            }
            Drive(housekeeper, housekeeperRoute, Vector3.zero, false, delta);
            if (room != NoRoom && housekeeperRoute.Count == 0 && staffCleaningCompleteAt > 0 &&
                Time.time >= staffCleaningCompleteAt)
            {
                service = Service;
                service.Clean(room, task);
                Service = service;
                staffCleaningCompleteAt = 0;
                nextCleaningGesture = Time.time + .18f;
            }
            else if (room != NoRoom && housekeeperRoute.Count == 0 && staffCleaningCompleteAt <= 0 &&
                Time.time >= nextCleaningGesture)
            {
                nextCleaningGesture = Time.time + 1.35f;
                staffCleaningToolUntil = Time.time + .97f;
                staffCleaningCompleteAt = Time.time + .95f;
                housekeeper.ReachFor(housekeeper.Position + housekeeper.Orientation * new Vector3(.22f, .84f, .42f),
                    1.1f, .19f);
            }
        }
    }
}
