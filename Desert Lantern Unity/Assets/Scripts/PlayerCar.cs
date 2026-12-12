using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    /// <summary>Vehicle kinematics and collision checks shared by manual controls and parking pilots.</summary>
    internal sealed class PlayerCar : MonoBehaviour
    {
        private readonly Collider[] overlaps = new Collider[32];
        private IVehicleVisual visual;
        private VehicleProfile profile;
        private float leftDoorOpenUntil, rightDoorOpenUntil, wheelSpin;
        private BoxCollider body;
        private Rigidbody physicsBody;
        private NativeForestEnvironment terrain;
        private float throttleInput, steeringInput, steering;
        private bool handbrake, trunkOpen;
        private readonly Light[] lamps = new Light[4];
        private GameObject cover;
        private Queue<ParkingPilot.Leg> legs;
        private float legRemaining;

        public VehicleRecord Record { get; set; }
        public string DisplayName { get; private set; }
        public float Speed { get; private set; }
        public bool Paused { get; set; }
        public bool Occupied { get; set; }
        public bool Reserved { get; set; }
        public bool Headlights { get; set; }
        public bool Ready => isActiveAndEnabled && !Occupied && !Reserved && Mathf.Abs(Speed) < .2f;
        public bool PilotDriving => legs != null;
        public bool PilotBlocked { get; private set; }
        public Vector3 Position => transform.position;
        public Quaternion Heading => transform.rotation;
        public float MaxCurvature => Mathf.Tan(profile.Steering * Mathf.Deg2Rad) / profile.Wheelbase;
        public Vector3 CabinOrigin => visual.Cabin.TransformPoint(profile.Seat);
        public Vector3 HipTarget => visual.Cabin.TransformPoint(profile.Hip);
        public Vector3 Doorway => ExitPoint(true);
        public Vector3 LeftFootrest => visual.Cabin.TransformPoint(profile.Footrest);
        public Vector3 RightPedal => visual.Cabin.TransformPoint(profile.Pedal + Vector3.forward * (.05f * Mathf.Abs(throttleInput)));
        public Vector3 Trunk => Position + Heading * new Vector3(0, .76f, -profile.Body.z * .5f - .56f);
        public Vector3 SteeringGrip(bool left, out Vector3 radial, out Vector3 forward)
        {
            Transform wheel = visual.SteeringWheel;
            // The rim lies in the wheel's local XZ plane. Its normal is local Y.
            Vector3 offset = new(left ? -.149f : .149f, 0, .104f);
            radial = wheel.TransformDirection(offset.normalized);
            forward = wheel.up;
            if (Vector3.Dot(forward, transform.forward) < 0)
                forward = -forward;
            return wheel.TransformPoint(offset + new Vector3(0, -.009f, -.010f));
        }

        public bool OwnsCollider(Collider collider) => collider == body || collider.transform.IsChildOf(transform);

        public Vector3 ExitPoint(bool driverSide)
        {
            Vector3 door = profile.Door;
            if (!driverSide) door.x = -door.x;
            Vector3 point = visual.Cabin.TransformPoint(door);
            if (Physics.Raycast(point + Vector3.up * 1.1f, Vector3.down, out RaycastHit hit, 2.2f,
                1 << MotelWorld.GroundLayer, QueryTriggerInteraction.Ignore))
                point.y = hit.point.y;
            return point;
        }

        public void Initialize(IVehicleVisual vehicle, NativeForestEnvironment ground, VehicleProfile handling, string label)
        {
            terrain = ground;
            profile = handling;
            DisplayName = label;
            visual = vehicle;
            body = gameObject.AddComponent<BoxCollider>();
            body.center = Vector3.up * (profile.Body.y * .5f);
            body.size = profile.Body;
            gameObject.layer = MotelWorld.SolidLayer;
            physicsBody = gameObject.AddComponent<Rigidbody>();
            physicsBody.isKinematic = true;
            physicsBody.interpolation = RigidbodyInterpolation.Interpolate;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        }

        public void SetCover(GameObject parkedCover)
        {
            cover = parkedCover;
            foreach (Transform child in transform)
                if (child.gameObject != cover)
                    child.gameObject.SetActive(false);
        }

        public void Uncover()
        {
            if (cover == null) return;
            cover.SetActive(false);
            if (Record != null) Record.uncovered = true;
            visual.Cabin.gameObject.SetActive(true);
            foreach (Transform child in transform)
                if (child.gameObject != cover)
                    child.gameObject.SetActive(true);
        }

        public void Relocate(Vector3 point, Quaternion heading)
        {
            CancelPilot();
            physicsBody.position = point;
            physicsBody.rotation = heading;
            transform.SetPositionAndRotation(point, heading);
            Speed = 0;
        }

        public void OpenDoor(bool driverSide)
        {
            Uncover();
            if (driverSide) leftDoorOpenUntil = Time.time + .92f;
            else rightDoorOpenUntil = Time.time + .92f;
        }

        public void SetTrunk(bool open) => trunkOpen = open;

        private void Update()
        {
            visual.SetPanels(trunkOpen, Time.time < leftDoorOpenUntil ? 64f : 0,
                Time.time < rightDoorOpenUntil ? 64f : 0, Time.deltaTime);
            bool braking = (handbrake || throttleInput * Speed < -.04f) && (Occupied || Reserved);
            visual.SetLights(Headlights, braking);
            for (int i = 0; i < lamps.Length; i++)
            {
                bool lit = i < 2 ? Headlights : braking || Headlights;
                if (lit && lamps[i] == null)
                    lamps[i] = CreateLamp(i);
                if (lamps[i] != null)
                {
                    lamps[i].enabled = lit;
                    lamps[i].intensity = i < 2 ? 2.5f : braking ? 1.65f : .30f;
                }
            }
        }

        private Light CreateLamp(int i)
        {
            bool front = i < 2;
            var lamp = new GameObject(front ? "Headlight" : "Tail and brake light").AddComponent<Light>();
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = new Vector3((i % 2 == 0 ? -.33f : .33f) * profile.Body.x,
                profile.Body.y * .48f, (front ? .503f : -.503f) * profile.Body.z);
            lamp.transform.localRotation = Quaternion.Euler(front ? 7 : 15, front ? 0 : 180, 0);
            lamp.type = LightType.Spot;
            lamp.spotAngle = front ? 52 : 115;
            lamp.range = front ? 25 : 4;
            lamp.color = front ? new Color(1, .94f, .79f) : new Color(1, .09f, .055f);
            lamp.shadows = LightShadows.None;
            return lamp;
        }

        public void SetControls(float throttle, float steer, bool brake)
        {
            throttleInput = Mathf.Clamp(throttle, -1, 1);
            steeringInput = Mathf.Clamp(steer, -1, 1);
            handbrake = brake;
        }

        public void BeginPilot(Queue<ParkingPilot.Leg> route)
        {
            legs = route;
            legRemaining = route.Count > 0 ? Mathf.Abs(route.Peek().Distance) : 0;
            PilotBlocked = false;
        }

        public void CancelPilot()
        {
            legs = null;
            legRemaining = 0;
            SetControls(0, 0, true);
        }

        private void FixedUpdate()
        {
            if (Paused) return;
            float delta = Time.fixedDeltaTime;
            if (legs != null)
            {
                DrivePilot(delta);
                return;
            }
            if (Speed == 0 && Mathf.Abs(throttleInput) < .05f) return;
            float target = handbrake ? 0 : throttleInput > .05f ? Speed < -.12f ? 0 : profile.TopSpeed * throttleInput :
                throttleInput < -.05f ? Speed > .12f ? 0 : profile.Reverse * throttleInput : 0;
            float response = handbrake ? 25f : Mathf.Abs(throttleInput) > .05f ? profile.Acceleration : 2f;
            Speed = Mathf.MoveTowards(Speed, target, response * delta);
            if (Mathf.Abs(Speed) < .025f) Speed = 0;
            steering = Mathf.MoveTowards(steering, steeringInput, 5.5f * delta);
            float authority = Mathf.Lerp(.5f, 1, Mathf.Clamp01(Mathf.Abs(Speed) / 3.5f));
            Move(Speed * delta, Mathf.Tan(steering * profile.Steering * authority * Mathf.Deg2Rad) / profile.Wheelbase);
        }

        private void DrivePilot(float delta)
        {
            if (legs.Count == 0)
            {
                Speed = 0;
                CancelPilot();
                return;
            }
            var leg = legs.Peek();
            float sign = Mathf.Sign(leg.Distance);
            float distanceToStop = legRemaining;
            bool first = true;
            foreach (var next in legs)
            {
                if (first) { first = false; continue; }
                if (Mathf.Sign(next.Distance) != sign) break;
                distanceToStop += Mathf.Abs(next.Distance);
                if (distanceToStop > 4f) break;
            }
            float cap = Mathf.Abs(leg.Curvature) > .03f ? 3.1f : 4.7f;
            float target = sign * Mathf.Min(cap, Mathf.Sqrt(7f * distanceToStop));
            handbrake = Mathf.Abs(target) < Mathf.Abs(Speed);
            Speed = Mathf.MoveTowards(Speed, target, (handbrake ? 6f : 3f) * delta);
            float travel = Mathf.Min(legRemaining, Mathf.Abs(Speed) * delta);
            if (!Move(sign * travel, leg.Curvature))
            {
                PilotBlocked = true;
                CancelPilot();
                return;
            }
            legRemaining -= travel;
            if (legRemaining > .001f) return;
            legs.Dequeue();
            if (legs.Count == 0 || Mathf.Sign(legs.Peek().Distance) != sign) Speed = 0;
            legRemaining = legs.Count == 0 ? 0 : Mathf.Abs(legs.Peek().Distance);
        }

        internal static Vector3 Advance(Vector3 origin, float yaw, float distance, float curvature, out float finishYaw)
        {
            float arc = distance * curvature;
            finishYaw = yaw + arc;
            float middle = yaw + arc * .5f;
            float chord = Mathf.Abs(arc) < .0001f ? distance : 2f * Mathf.Sin(arc * .5f) / curvature;
            return origin + new Vector3(Mathf.Sin(middle) * chord, 0, Mathf.Cos(middle) * chord);
        }

        private bool Move(float distance, float curvature)
        {
            Vector3 start = physicsBody.position;
            Vector3 next = Advance(start, physicsBody.rotation.eulerAngles.y * Mathf.Deg2Rad, distance, curvature, out float yaw);
            Vector3 candidate = ForestRegion.Clamp(next, start);
            Quaternion heading = Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0);
            candidate.y = GroundHeight(candidate, heading) + .012f;
            if (!ClearHull(candidate, heading, true))
            {
                Speed = 0;
                return false;
            }
            physicsBody.MovePosition(candidate);
            physicsBody.MoveRotation(heading);
            wheelSpin = Mathf.Repeat(wheelSpin + distance / profile.Radius * Mathf.Rad2Deg, 360);
            visual.SetWheels(wheelSpin, Mathf.Atan(curvature * profile.Wheelbase) * Mathf.Rad2Deg);
            return true;
        }

        public bool ClearHull(Vector3 point, Quaternion heading, bool pedestrians = false)
        {
            int mask = 1 << MotelWorld.SolidLayer;
            if (pedestrians) mask |= 1;
            Vector3 half = profile.Body * .5f - new Vector3(.035f, .12f, .045f);
            int count = Physics.OverlapBoxNonAlloc(point + Vector3.up * (profile.Body.y * .5f),
                half, overlaps, heading, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlaps[i];
                if (hit != null && !OwnsCollider(hit) &&
                    (hit.gameObject.layer == MotelWorld.SolidLayer || hit is CharacterController))
                    return false;
            }
            return true;
        }

        public bool ClearExit(Vector3 point)
        {
            int count = Physics.OverlapCapsuleNonAlloc(point + Vector3.up * .16f,
                point + Vector3.up * 1.68f, .29f, overlaps, 1 << MotelWorld.SolidLayer,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
                if (overlaps[i] != null && !OwnsCollider(overlaps[i]))
                    return false;
            return true;
        }

        private float GroundHeight(Vector3 point, Quaternion heading)
        {
            float sum = 0;
            int hits = 0;
            for (int wheel = 0; wheel < 4; wheel++)
            {
                Vector3 offset = new((wheel % 2 == 0 ? -.37f : .37f) * profile.Body.x,
                    0, (wheel < 2 ? -.5f : .5f) * profile.Wheelbase);
                Vector3 sample = point + heading * offset;
                if (Physics.Raycast(sample + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 18f,
                    1 << MotelWorld.GroundLayer, QueryTriggerInteraction.Ignore))
                {
                    sum += hit.point.y;
                    hits++;
                }
            }
            return hits > 0 ? sum / hits : terrain != null ? terrain.Ground(point.x, point.z) : point.y;
        }
    }
}
