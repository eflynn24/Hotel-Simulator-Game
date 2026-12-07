using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const byte DestinationAction = 0;
        private const byte ReceptionAction = 1;
        private const float InputInterval = 1f / 30;
        private const float SnapshotInterval = 1f / 15;
        private const float InputTimeout = .30f;

        private sealed class Peer
        {
            public readonly MotelWalker Walker;
            public readonly Queue<Vector3> Route = new Queue<Vector3>();
            public Vector2 Direction;
            public bool Run;
            public float LastInput;
            public float NextDestination;

            public Peer(MotelWalker walker) => Walker = walker;
        }

        private LanSession lan;
        private int lanOccupied;
        private bool lanMenu;
        private string joinAddress = "127.0.0.1";
#if UNITY_WEBGL && !UNITY_EDITOR
        private const bool CanHostLan = false;
#else
        private const bool CanHostLan = true;
#endif
        private const string PublishedLanAddress = "192.168.4.43";
        private bool quickJoinLan;
        private bool browserLan = !CanHostLan;
        private bool secureBrowserLan;
        private string portInput;

        private void InitializeLanMenu()
        {
            portInput = (browserLan ? LanSession.WebSocketPort : LanSession.DefaultPort).ToString();
            if (CanHostLan || !System.Uri.TryCreate(Application.absoluteURL, System.UriKind.Absolute, out var url))
                return;

            // A browser build on GitHub Pages cannot assume the desktop host is
            // running at the developer's private address. Leave the address
            // editable there; retain one-click join for the LAN-served copy.
            quickJoinLan = string.Equals(url.Host, PublishedLanAddress, System.StringComparison.OrdinalIgnoreCase);
            if (quickJoinLan)
                joinAddress = PublishedLanAddress;
            else if (IPAddress.TryParse(url.Host, out IPAddress address) && address.AddressFamily == AddressFamily.InterNetwork)
                joinAddress = url.Host;
            else if (!quickJoinLan)
                joinAddress = "";
        }

        private void JoinConfiguredLan()
        {
            lanMenu = true;
            joinAddress = PublishedLanAddress;
            secureBrowserLan = false;
            portInput = LanSession.WebSocketPort.ToString();
            LanSession.StartLan(false, joinAddress, portInput, webSocket: true);
        }

        private string hostAddress;
        private const string LanSaveKey = "DesertLantern.LanMotel";
        private float nextInput, nextSnapshot, nextLanSave;
        private MotelService lastLanSave;
        private readonly Dictionary<ulong, Peer> peers = new Dictionary<ulong, Peer>();
        private readonly List<ulong> departing = new List<ulong>();

        private int Occupied
        {
            get => lan == null ? occupiedRooms : lanOccupied;
            set
            {
                if (lan == null) occupiedRooms = value;
                else lanOccupied = value;
            }
        }

        private void InitializeLan()
        {
            lan = LanSession.Active;
            if (lan == null)
                return;
            lan.BookingResultReceived = ReceiveBookingResult;
            if (!lan.IsHost)
                return;

            LoadLanMotel();
            hostAddress = LanSession.FindAddress();
            lan.MovementReceived = ReceiveMovement;
            lan.ActionReceived = ReceiveAction;
        }

        private void LoadLanMotel()
        {
            string saved = PlayerPrefs.GetString(LanSaveKey);
            if (saved.Length > 0)
            {
                try
                {
                    lanService = CountyPortfolio.DecodeMotel(saved, PropertyId.RoadsideMotel);
                    lanService.ResetGuestTaskAssignments();
                    lanService.ResetOperationClaims();
                    lanService.RecoverBag(lanService.Carrier);
                    lanService.RecoverSupplyCarriers();
                    lanService.RecoverHousekeepingCart(lanService.CartCarrier);
                }
                catch (System.Exception exception)
                {
                    Debug.LogWarning($"LAN motel save could not be loaded: {exception.Message}");
                    PlayerPrefs.SetString(LanSaveKey + ".recovery", saved);
                    lanService = MotelService.NewGuided();
                }
            }
            lastLanSave = lanService;
        }

        private void SaveLanMotel()
        {
            if (lan == null || !lan.IsHost || lanService.Equals(lastLanSave))
                return;
            PlayerPrefs.SetString(LanSaveKey, CountyPortfolio.EncodeMotel(lanService));
            PlayerPrefs.Save();
            lastLanSave = lanService;
        }

        private static Vector3 SlotSpawn(byte slot)
        {
            Vector3 offset = slot switch
            {
                1 => new Vector3(-.87f, 0, 0),
                2 => new Vector3(-.29f, 0, 0),
                3 => new Vector3(.29f, 0, 0),
                _ => Vector3.zero
            };
            return MotelWorld.Spawn + offset;
        }

        private MotelWalker SpawnPeer(byte slot, Vector3 position)
        {
            var walker = new MotelWalker(transform, slot == 0 ? "Caretaker" : Guests[slot], position);
            walker.SetHeading(Quaternion.Euler(0, 180, 0));
            return walker;
        }

        private void UpdateLan(float delta)
        {
            if (!lan.Connected || lan.State == null)
                return;

            if (!lan.IsHost)
            {
                ApplySnapshots(delta);
                if (Time.unscaledTime >= nextInput && caretaker != null)
                {
                    nextInput = Time.unscaledTime + InputInterval;
                    Vector3 input = Modal ? Vector3.zero : ReadMovement();
                    lan.State.MoveRpc(new Vector2(input.x, input.z), !Modal && ReadSprint());
                }
                return;
            }

            ReconcileHostPeers();
            if (Time.unscaledTime >= nextLanSave)
            {
                SaveLanMotel();
                nextLanSave = Time.unscaledTime + 15;
            }
            foreach (var entry in peers)
            {
                if (entry.Key == lan.LocalId)
                    continue;
                Peer peer = entry.Value;
                bool fresh = Time.unscaledTime - peer.LastInput <= InputTimeout;
                Vector3 movement = fresh ? new Vector3(peer.Direction.x, 0, peer.Direction.y) : Vector3.zero;
                Drive(peer.Walker, peer.Route, movement, fresh && peer.Run, delta);
                if (Service.FirstDayStep == FirstDay.FindReception && InsideOffice(peer.Walker.Position))
                    HandleOpeningDay(0, peer.Walker.Position);
            }

            UpdateGuest(delta);

            UpdateServiceActors(delta);
            if (Time.unscaledTime >= nextSnapshot)
            {
                nextSnapshot = Time.unscaledTime + SnapshotInterval;
                PublishSnapshots();
            }
        }

        private void ReconcileHostPeers()
        {
            departing.Clear();
            foreach (var entry in peers)
                if (!lan.Slots.ContainsKey(entry.Key) || !lan.HasPeer(entry.Key))
                    departing.Add(entry.Key);

            foreach (ulong id in departing)
            {
                MotelService service = Service;
                service.ReleaseGuestTasks(id);
                service.ReleaseOperations(id);
                service.RecoverBag(id);
                service.RecoverSupply(id);
                service.RecoverHousekeepingCart(id);
                selectedKeys.Remove(id);
                Service = service;
                peers[id].Walker.Dispose();
                peers.Remove(id);
            }

            foreach (var entry in lan.Slots)
            {
                if (!lan.HasPeer(entry.Key) || peers.ContainsKey(entry.Key))
                    continue;
                bool local = entry.Key == lan.LocalId;
                MotelWalker actor = local ? caretaker : SpawnPeer(entry.Value, SlotSpawn(entry.Value));
                foreach (Peer existing in peers.Values)
                    Physics.IgnoreCollision(actor.Capsule, existing.Walker.Capsule);
                if (guest != null)
                    Physics.IgnoreCollision(actor.Capsule, guest.Capsule);
                IgnoreActorCollision(actor, bellhop);
                IgnoreActorCollision(actor, serviceVisitor);
                peers.Add(entry.Key, new Peer(actor));
            }
        }

        private void PublishSnapshots()
        {
            var list = lan.State.Players;
            for (int i = list.Count - 1; i >= 0; i--)
                if (!peers.ContainsKey(list[i].Id))
                    list.RemoveAt(i);

            foreach (var entry in lan.Slots)
            {
                if (!peers.TryGetValue(entry.Key, out Peer peer))
                    continue;
                var state = new LanPlayer { Id = entry.Key, Slot = entry.Value, Pose = peer.Walker.Pose };
                int index = 0;
                while (index < list.Count && list[index].Id != state.Id)
                    index++;
                if (index == list.Count)
                    list.Add(state);
                else if (!list[index].Equals(state))
                    list[index] = state;
            }

            lan.State.Motel.Value = new LanMotel
            {
                Occupied = Occupied, Escorting = escorting, GuestPresent = guest != null, GuestArriving = guestArriving,
                VehicleArriving = vehicleArriving, ArrivalCarProgress = arrivalCarProgress,
                DeskCheckInApproved = deskCheckInApproved, GuestArrivalMinute = guestArrivalMinute,
                Guest = guest == null ? default : guest.Pose, Service = Service,
                Bellhop = bellhop == null ? default : bellhop.Pose,
                VisitorRoom = visitorRoom, Visitor = serviceVisitor == null ? default : serviceVisitor.Pose
            };
        }

        private void ApplySnapshots(float delta)
        {
            departing.Clear();
            foreach (ulong id in peers.Keys)
                departing.Add(id);

            foreach (LanPlayer state in lan.State.Players)
            {
                departing.Remove(state.Id);
                if (!peers.TryGetValue(state.Id, out Peer existing))
                {
                    existing = new Peer(SpawnPeer(state.Slot, state.Pose.Position));
                    peers.Add(state.Id, existing);
                    if (state.Id == lan.LocalId)
                    {
                        caretaker = existing.Walker;
                        yaw = state.Pose.Rotation.eulerAngles.y;
                        InitializeForestTravel();
                        PlaceCamera(1);
                    }
                }
                existing.Walker.ApplyReplica(state.Pose, delta);
            }
            foreach (ulong id in departing)
            {
                if (id == lan.LocalId)
                    caretaker = null;
                peers[id].Walker.Dispose();
                peers.Remove(id);
            }

            LanMotel shared = lan.State.Motel.Value;
            if (guest != null && (!shared.GuestPresent || Occupied != shared.Occupied))
            {
                guest.Dispose();
                guest = null;
            }
            Occupied = shared.Occupied;
            Service = shared.Service;
            escorting = shared.Escorting;
            if (!shared.GuestPresent || shared.GuestArrivalMinute != guestArrivalMinute)
                selectedKeys.Clear();
            deskCheckInApproved = shared.DeskCheckInApproved;
            guestArrivalMinute = shared.GuestArrivalMinute;
            if (guestArriving && !shared.GuestArriving)
                guestWaitStart = Service.ClockMinute;
            guestArriving = shared.GuestArriving;
            vehicleArriving = shared.VehicleArriving;
            arrivalCarProgress = shared.ArrivalCarProgress;
            ApplyServiceActors(shared, delta);
            if (shared.GuestPresent && Occupied < Guests.Length)
            {
                if (guest == null)
                {
                    guestWaitStart = Service.ClockMinute;
                    guest = new MotelWalker(transform, CurrentGuestModel, shared.Guest.Position);
                }
                guest.ApplyReplica(shared.Guest, delta);
            }
        }

        private void ReceiveMovement(ulong id, Vector2 direction, bool run)
        {
            if (!peers.TryGetValue(id, out Peer peer) || !Finite(direction.x) || !Finite(direction.y))
                return;
            peer.Direction = Vector2.ClampMagnitude(direction, 1);
            peer.Run = run;
            peer.LastInput = Time.unscaledTime;
        }

        private void ReceiveAction(ulong id, byte action, Vector3 position)
        {
            if (!peers.TryGetValue(id, out Peer peer))
                return;
            if (action == ReceptionAction)
                HandleReception(id, peer.Walker.Position);
            else if (action == SelectKeyAction && position.x >= 0 && position.x < Guests.Length &&
                position.x == Mathf.Floor(position.x))
                PickReceptionKey(id, (int)position.x, peer.Walker.Position);
            else if (action == LuggageAction)
                TryLuggage(id, peer.Walker.Position);
            else if (action == ClockSpeedAction && (position.x == 1 || position.x == 2 ||
                position.x == 4 || position.x == 8))
                SetClockSpeed((byte)position.x);
            else if (action == HireBellhopAction)
                HandleGuestAction(action, 0, peer.Walker.Position, id);
            else if (action == SellUpgradeAction && position.x >= 0 && position.x < 2 * Guests.Length &&
                position.x == Mathf.Floor(position.x))
                HandleGuestAction(action, (int)position.x, peer.Walker.Position, id);
            else if (action == CleanRoomAction && position.x >= 0 && position.x < Guests.Length &&
                position.y >= 0 && position.y < MotelService.CleaningTaskCount &&
                position.x == Mathf.Floor(position.x) && position.y == Mathf.Floor(position.y))
                HandleCleaning(id, (int)position.x, (CleaningTask)(int)position.y, peer.Walker.Position);
            else if (action == GuestTaskAction)
                HandleGuestTask(id, position, peer.Walker.Position);
            else if (action == LaundryAction)
                HandleLaundry(peer.Walker.Position, id);
            else if (action == SupplyDeliveryAction && position.x == (int)Service.Property &&
                position.y >= 1 && position.y <= 16777216 && position.y == Mathf.Floor(position.y) && position.z == (int)DeliveryDock.SupplyBay)
                HandleSupplyDelivery(id, peer.Walker.Position,
                    new PropertyDelivery(Service.Property, DeliveryDock.SupplyBay, (int)position.y));
            else if (action == DecisionAction)
                HandleDecision(position, peer.Walker.Position);
            else if (action == ManagementOfficeAction)
                HandleManagement(position, peer.Walker.Position);
            else if (action == ExpansionOfficeAction)
                HandleExpansionAction(position, peer.Walker.Position);
            else if (action == PropertyCareAction)
                HandlePropertyCare(id, position, peer.Walker.Position);
            else if (action == OpeningDayAction)
                HandleOpeningDay(position.x, peer.Walker.Position);
            else if (action == StaffAction)
                HandleOperations(action, position, peer.Walker.Position);
            else if (action == CartOrderAction && position.x >= 0 && position.x <= 65535 &&
                position.y >= 0 && position.y <= 65535 && position.x == Mathf.Floor(position.x) &&
                position.y == Mathf.Floor(position.y))
                SubmitCart((int)position.x | ((int)position.y << 16), peer.Walker.Position);
            else if (action == PurchaseAction && Finite(position.x) &&
                position.x >= 0 && position.x < MotelService.Catalog.Length)
                TryPurchase((int)position.x, peer.Walker.Position);
            else if (action == DeskCheckInAction || action == DeskCheckOutAction || action == ConfirmReservationAction || action == OnlineApprovalAction)
                HandleDeskAction(action, position, peer.Walker.Position);
            else if (action == EditBookingAction)
                ChangeBooking(action, position, peer.Walker.Position, id);
            else if (action == DoorAction && Finite(position.x) && position.x >= 0 && position.x < Guests.Length)
                ToggleDoor((int)position.x, peer.Walker.Position);
            else if (action == DestinationAction && ValidDestination(position) &&
                Time.unscaledTime >= peer.NextDestination)
            {
                peer.NextDestination = Time.unscaledTime + .08f;
                peer.Direction = Vector2.zero;
                QueuePlayerDestination(peer.Route, peer.Walker.Position, position);
            }
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private static bool ValidDestination(Vector3 position) =>
            Finite(position.x) && Finite(position.y) && Finite(position.z) &&
            position.x >= -17.1f && position.x <= MotelWorld.EastBoundary + .5f && position.z >= -15f && position.z <= 13.35f && position.y >= -.75f && position.y <= MotelWorld.UpperFloor + .75f;

        private void DrawLanMenu(Rect screen, float scale)
        {
            Rect panel = DrawOverlay(screen, 411 * scale, scale);
            float left = panel.x + 20 * scale;
            float width = panel.width - 40 * scale;
            GUI.Label(new Rect(left, panel.y + 9 * scale, width, 48 * scale), "LAN co-op", title);
            bool connecting = LanSession.Active != null;
            GUI.enabled = !connecting;
            if (CanHostLan)
            {
                bool selected = GUI.Toggle(new Rect(left, panel.y + 62 * scale, width, 30 * scale),
                    browserLan, "Allow browser players (WebSocket)");
                if (selected != browserLan)
                {
                    browserLan = selected;
                    portInput = (browserLan ? LanSession.WebSocketPort : LanSession.DefaultPort).ToString();
                }
            }
            else
            {
                bool secure = GUI.Toggle(new Rect(left, panel.y + 62 * scale, width, 30 * scale),
                    secureBrowserLan, "Secure WebSocket (WSS)");
                if (secure != secureBrowserLan)
                {
                    secureBrowserLan = secure;
                    portInput = secure ? "443" : LanSession.WebSocketPort.ToString();
                }
            }

            GUI.Label(new Rect(left, panel.y + 110 * scale, width, 25 * scale), secureBrowserLan ? "Host DNS name" : "Host IPv4 address", detail);
            joinAddress = GUI.TextField(new Rect(left, panel.y + 137 * scale, width, 33 * scale), joinAddress, secureBrowserLan ? 253 : 15);
            GUI.Label(new Rect(left, panel.y + 179 * scale, width, 24 * scale), browserLan ? "TCP port" : "UDP port", detail);
            portInput = GUI.TextField(new Rect(left, panel.y + 205 * scale, width, 33 * scale), portInput, 5);
            float half = (width - 8 * scale) / 2;
            if (CanHostLan && DrawButton(new Rect(left, panel.y + 259 * scale, half, 41 * scale), "Host motel"))
                LanSession.StartLan(true, null, portInput, browserLan);
            float joinX = CanHostLan ? left + half + 8 * scale : left;
            if (DrawButton(new Rect(joinX, panel.y + 259 * scale, CanHostLan ? half : width, 41 * scale), "Join motel"))
                LanSession.StartLan(false, joinAddress, portInput, browserLan, secureBrowserLan);
            GUI.enabled = true;
            if (DrawButton(new Rect(left, panel.y + 313 * scale, width, 37 * scale), connecting ? "Cancel" : "Back"))
            {
                LanSession.Active?.Stop("Connection cancelled.");
                lanMenu = false;
            }
            GUI.Label(new Rect(left, panel.y + 359 * scale, width, 42 * scale),
                LanSession.Notice ?? (CanHostLan ? "Up to four players on one local network."
                    : "Enter the desktop host's private IPv4 address · TCP 7778."), detail);
        }
    }
}
