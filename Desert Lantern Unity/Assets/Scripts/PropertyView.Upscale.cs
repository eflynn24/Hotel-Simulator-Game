using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static int UpscaleSlot => CountyPortfolio.MapSlot(PropertyId.LuxuryHotel);
        private Terrain upscaleTerrain => regionTiles[ForestRegion.TileAt(UpscaleHotelLayout.Origin.x)];
        private Transform upscaleBuilding, upscaleLift, upscaleLeft, upscaleRight;
        private readonly Transform[] upscaleDoors = new Transform[UpscaleHotelLayout.RoomCount];
        private readonly GameObject[] upscaleFurnishings = new GameObject[UpscaleHotelLayout.RoomCount];
        private readonly bool[] upscaleDoorOpen = new bool[UpscaleHotelLayout.RoomCount];
        private readonly Transform[] upscaleLiftGates = new Transform[UpscaleHotelLayout.FloorCount];
        private bool arriveAtUpscaleHotel, upscaleAcquisition, upscaleElevatorMenu, ridingUpscaleElevator;
        private int upscaleTargetFloor;
        private float upscaleLiftHeight, upscaleEntryAmount;
        private string upscaleFeedback;
        private bool IsAtUpscaleSite => upscaleBuilding != null && caretaker != null && UpscaleHotelLayout.Contains(caretaker.Position);
        private bool AtUpscaleHotel => IsAtUpscaleSite && !Driving;

        private void LoadUpscale(Terrain terrain)
        {
            upscaleBuilding = new GameObject(UpscaleHotelLayout.Name).transform;
            upscaleBuilding.SetParent(terrain.transform.parent, false);
            upscaleBuilding.position = UpscaleHotelLayout.Origin;
            world.BuildUpscaleHotel(upscaleBuilding, upscaleDoors, upscaleFurnishings,
                out upscaleLeft, out upscaleRight, out upscaleLift, out Transform[] gates);
            for (int floor = 0; floor < upscaleLiftGates.Length; floor++)
                upscaleLiftGates[floor] = gates[floor];
            upscaleLiftHeight = 0;
            upscaleTargetFloor = 0;
            InitializeUpscaleFleet();
        }

        private void ReleaseUpscale()
        {
            upscaleBuilding = upscaleLift = upscaleLeft = upscaleRight = null;
            upscaleAcquisition = upscaleElevatorMenu = ridingUpscaleElevator = false;
            System.Array.Clear(upscaleDoors, 0, upscaleDoors.Length);
            System.Array.Clear(upscaleFurnishings, 0, upscaleFurnishings.Length);
            System.Array.Clear(upscaleLiftGates, 0, upscaleLiftGates.Length);
            System.Array.Clear(upscaleDoorOpen, 0, upscaleDoorOpen.Length);
        }

        private void InitializeUpscaleFleet()
        {
            // The existing hotel operations lazily create and persist the upscale room ledger.
        }

        private void UpdateUpscale(float delta)
        {
            if (upscaleBuilding == null || caretaker == null) return;
            Vector3 local = caretaker.Position - UpscaleHotelLayout.Origin;
            float liftX = local.x - UpscaleHotelLayout.Elevator.x;
            float liftZ = local.z - UpscaleHotelLayout.Elevator.z;
            bool nearEntry = !Driving && Mathf.Abs(local.x) < 3.8f && Mathf.Abs(local.z - UpscaleHotelLayout.Front) < 2.4f;
            if (policeOfficer != null)
            {
                Vector3 officerLocal = policeOfficer.Position - UpscaleHotelLayout.Origin;
                nearEntry |= Mathf.Abs(officerLocal.x) < 3.8f && Mathf.Abs(officerLocal.z - UpscaleHotelLayout.Front) < 2.4f;
            }
            upscaleEntryAmount = Mathf.MoveTowards(upscaleEntryAmount, nearEntry ? 1 : 0, delta * 3.1f);
            if (upscaleLeft != null) upscaleLeft.localPosition = new Vector3(-.96f * upscaleEntryAmount, 0, 0);
            if (upscaleRight != null) upscaleRight.localPosition = new Vector3(.96f * upscaleEntryAmount, 0, 0);

            for (int room = 0; room < upscaleDoors.Length; room++)
            {
                Transform door = upscaleDoors[room];
                if (door == null) continue;
                float angle = Mathf.MoveTowardsAngle(door.localEulerAngles.y, upscaleDoorOpen[room] ? -98 : 0, delta * 310);
                door.localRotation = Quaternion.Euler(0, angle, 0);
                Vector3 inside = UpscaleHotelLayout.RoomLocal(room, local);
                bool close = Mathf.Abs(inside.y) < 1.7f && Mathf.Abs(inside.x) < 6.2f &&
                    inside.z > -1.3f && inside.z < 8.6f;
                bool show = close && (upscaleDoorOpen[room] || inside.z > 0 && Mathf.Abs(inside.x) < 2.8f);
                if (upscaleFurnishings[room] != null && upscaleFurnishings[room].activeSelf != show)
                    upscaleFurnishings[room].SetActive(show);
            }

            if (upscaleLift == null) return;
            float targetHeight = upscaleTargetFloor * UpscaleHotelLayout.FloorHeight;
            upscaleLiftHeight = Mathf.MoveTowards(upscaleLiftHeight, targetHeight, delta * 1.45f);
            upscaleLift.localPosition = UpscaleHotelLayout.Elevator + Vector3.up * upscaleLiftHeight;
            bool atFloor = Mathf.Abs(upscaleLiftHeight - targetHeight) < .01f;
            for (int floor = 0; floor < upscaleLiftGates.Length; floor++)
                if (upscaleLiftGates[floor] != null)
                    upscaleLiftGates[floor].gameObject.SetActive(!atFloor || floor != upscaleTargetFloor);
            if (ridingUpscaleElevator)
            {
                Vector3 rider = UpscaleHotelLayout.Origin + UpscaleHotelLayout.Elevator + Vector3.up * (upscaleLiftHeight + .025f);
                caretaker.Warp(rider);
                if (atFloor) ridingUpscaleElevator = false;
            }
        }

        private bool InteractWithUpscale()
        {
            if (!AtUpscaleHotel) return false;
            Vector3 local = caretaker.Position - UpscaleHotelLayout.Origin;
            if (Mathf.Abs(local.x - UpscaleHotelLayout.Elevator.x) < 2.4f &&
                Mathf.Abs(local.z - UpscaleHotelLayout.Elevator.z) < 2.4f)
            {
                upscaleElevatorMenu = true;
                walkRoute.Clear();
                SetActorPause(true);
                return true;
            }
            if (Vector3.Distance(local, UpscaleHotelLayout.Reception) < 4.2f)
            {
                if (Campaign.Owned(UpscaleSlot))
                    SetHotelComputer(true, PropertyId.LuxuryHotel);
                else
                {
                    upscaleAcquisition = true;
                    walkRoute.Clear();
                    SetActorPause(true);
                }
            }
            return true;
        }

        private void ToggleUpscaleRoomDoor()
        {
            Vector3 local = caretaker.Position - UpscaleHotelLayout.Origin;
            for (int room = 0; room < UpscaleHotelLayout.RoomCount; room++)
            {
                if (Vector3.Distance(local, UpscaleHotelLayout.Door(room)) > 1.55f || upscaleDoors[room] == null)
                    continue;
                upscaleDoorOpen[room] = !upscaleDoorOpen[room];
                caretaker.ReachFor(upscaleDoors[room].TransformPoint(.98f, 1.01f, -.12f), pose: HandPose.Door);
                return;
            }
        }

        private void ChooseUpscaleFloor(int floor)
        {
            upscaleTargetFloor = Mathf.Clamp(floor, 0, UpscaleHotelLayout.FloorCount - 1);
            upscaleElevatorMenu = false;
            SetActorPause(false);
            ridingUpscaleElevator = true;
            caretaker.Warp(UpscaleHotelLayout.Origin + UpscaleHotelLayout.Elevator + Vector3.up * (upscaleLiftHeight + .025f));
        }

        private void DrawUpscaleLobby(Rect screen, float margin, float scale)
        {
            DrawForestMinimap(screen, margin, scale);
            DrawVehiclePrompt(screen, margin, scale);
            string status = Campaign.Owned(UpscaleSlot)
                ? $"{UpscaleHotelLayout.Name} · Press {Binding(Control.Interact)} at reception to manage operations"
                : $"{UpscaleHotelLayout.Name} · Press {Binding(Control.Interact)} at reception to review purchase";
            if (!string.IsNullOrEmpty(upscaleFeedback)) status = upscaleFeedback;
            GUI.Label(new Rect(margin, screen.yMax - margin - 30 * scale, screen.width - 2 * margin, 30 * scale), status, detail);
            if (MotelWalker.Distance(caretaker.Position, UpscaleHotelLayout.Origin + UpscaleHotelLayout.Reception) < 24 &&
                DrawWorldButton(UpscaleHotelLayout.Origin + UpscaleHotelLayout.Reception + Vector3.up * 1.3f,
                    Campaign.Owned(UpscaleSlot) ? "Hotel operations" : "Property information", 156 * scale, scale))
            {
                if (Campaign.Owned(UpscaleSlot)) SetHotelComputer(true, PropertyId.LuxuryHotel);
                else { upscaleAcquisition = true; SetActorPause(true); }
            }
        }

        private void DrawUpscaleAcquisition(Rect screen, float scale)
        {
            Rect panel = DrawOverlay(screen, 245 * scale, scale);
            float x = panel.x + 16 * scale, width = panel.width - 32 * scale;
            var offer = CountyPortfolio.Offers[UpscaleSlot];
            GUI.Label(new Rect(x, panel.y + 8 * scale, width, 48 * scale), offer.Name, title);
            GUI.Label(new Rect(x, panel.y + 60 * scale, width, 34 * scale),
                $"Four stories · 72 rooms · Restaurant, bar, pool, spa and events · ${offer.Price:N0}", detail);
            GUI.Label(new Rect(x, panel.y + 99 * scale, width, 34 * scale),
                Campaign.TutorialInProgress
                    ? $"Group funds ${Campaign.Funds:N0}. Unavailable During Tutorial."
                    : $"Group funds ${Campaign.Funds:N0}. Existing hotel departments and room records are shared.", label);
            bool before = GUI.enabled;
            GUI.enabled &= Campaign.Available(UpscaleSlot) && Campaign.Funds >= offer.Price;
            if (DrawButton(new Rect(x, panel.y + 143 * scale, width, 34 * scale),
                Campaign.TutorialInProgress ? "Unavailable During Tutorial" : "Acquire hotel") && Campaign.BuyProperty(UpscaleSlot))
            {
                Campaign.Visit(UpscaleSlot);
                upscaleFeedback = "Acquired · Reception now opens hotel operations.";
                upscaleAcquisition = false;
                SetActorPause(false);
            }
            GUI.enabled = before;
            if (DrawButton(new Rect(x, panel.y + 188 * scale, width, 32 * scale), "Close"))
            {
                upscaleAcquisition = false;
                SetActorPause(false);
            }
        }

        private void DrawUpscaleElevator(Rect screen, float scale)
        {
            Rect panel = DrawOverlay(screen, 210 * scale, scale);
            float x = panel.x + 18 * scale, width = panel.width - 36 * scale;
            GUI.Label(new Rect(x, panel.y + 10 * scale, width, 35 * scale), "Guest elevator", title);
            for (int floor = 0; floor < UpscaleHotelLayout.FloorCount; floor++)
            {
                int selected = floor;
                float y = panel.y + (52 + floor * 38) * scale;
                if (DrawButton(new Rect(x, y, width, 32 * scale), floor == 0 ? "Lobby" : $"Guest floor {floor + 1}"))
                    ChooseUpscaleFloor(selected);
            }
            if (DrawButton(new Rect(x, panel.y + 210 * scale, width, 30 * scale), "Close"))
            {
                upscaleElevatorMenu = false;
                SetActorPause(false);
            }
        }
    }
}
