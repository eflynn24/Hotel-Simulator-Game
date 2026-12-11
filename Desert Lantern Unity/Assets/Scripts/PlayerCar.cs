using UnityEngine;

namespace DesertLantern
{
    /// <summary>Small arcade car for the single-player motel road.</summary>
    internal sealed class PlayerCar : MonoBehaviour
    {
        private readonly Collider[] overlaps = new Collider[24];
        private MotelSedanVisual visual;
        private float leftDoorOpenUntil, rightDoorOpenUntil;
        private float wheelSpin;
        private BoxCollider body;
        private Rigidbody physicsBody;
        private NativeForestEnvironment terrain;
        private static readonly Vector3[] WheelContacts =
            { new(-.68f, 0, -1.55f), new(.68f, 0, -1.55f), new(-.68f, 0, 1.55f), new(.68f, 0, 1.55f) };
        private float throttleInput, steeringInput, steering;
        private bool handbrake;

        public float Speed { get; private set; }
        public bool Paused { get; set; }
        public bool Occupied { get; set; }
        public Vector3 Position => transform.position;
        public Quaternion Heading => transform.rotation;
        public Vector3 CabinOrigin => visual.Cabin.TransformPoint(MotelSedanVisual.CabinFloor);
        public Vector3 HipTarget => visual.Cabin.TransformPoint(MotelSedanVisual.DriverHip);
        public Vector3 Doorway => ExitPoint(true);
        public Vector3 LeftFootrest => visual.Cabin.TransformPoint(MotelSedanVisual.LeftFootrest);
        public Vector3 RightPedal => visual.Cabin.TransformPoint(MotelSedanVisual.RightPedal + Vector3.forward * (.05f * Mathf.Abs(throttleInput)));

        public Vector3 SteeringGrip(bool left) =>
            visual.SteeringWheel.TransformPoint(left ? -.145f : .145f, .088f, 0);

        public bool OwnsCollider(Collider collider) => collider == body || collider.transform.IsChildOf(transform);

        public Vector3 ExitPoint(bool driverSide)
        {
            Vector3 point = visual.Cabin.TransformPoint(driverSide ? MotelSedanVisual.LeftDoorway : MotelSedanVisual.RightDoorway);
            if (Physics.Raycast(point + Vector3.up * 1.1f, Vector3.down, out RaycastHit hit, 2.2f,
                1 << MotelWorld.GroundLayer, QueryTriggerInteraction.Ignore))
                point.y = hit.point.y;
            return point;
        }

        public void Initialize(MotelSedanVisual sedan, NativeForestEnvironment ground)
        {
            terrain = ground;
            body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0, .66f, 0);
            body.size = new Vector3(1.88f, 1.32f, 4.32f);
            gameObject.layer = MotelWorld.SolidLayer;
            physicsBody = gameObject.AddComponent<Rigidbody>();
            physicsBody.isKinematic = true;
            physicsBody.interpolation = RigidbodyInterpolation.Interpolate;
            physicsBody.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            visual = sedan;
        }

        public void Relocate(Vector3 point, Quaternion heading)
        {
            physicsBody.position = point;
            physicsBody.rotation = heading;
            transform.SetPositionAndRotation(point, heading);
            Speed = 0;
        }

        public void OpenDoor(bool driverSide)
        {
            if (driverSide)
                leftDoorOpenUntil = Time.time + .92f;
            else
                rightDoorOpenUntil = Time.time + .92f;
        }

        private void Update() => visual.SetPanels(false, Time.time < leftDoorOpenUntil ? 64f : 0,
            Time.time < rightDoorOpenUntil ? 64f : 0, Time.deltaTime);

        public void SetControls(float throttle, float steer, bool brake)
        {
            throttleInput = Mathf.Clamp(throttle, -1, 1);
            steeringInput = Mathf.Clamp(steer, -1, 1);
            handbrake = brake;
        }

        private void FixedUpdate() => DriveStep(Time.fixedDeltaTime);

        private void DriveStep(float delta)
        {
            if (delta <= 0 || Paused) return;
            float target = handbrake ? 0 : throttleInput > .05f ? 15.5f :
                throttleInput < -.05f ? Speed > .12f ? 0 : -4.3f : 0;
            float response = handbrake ? 25f : Mathf.Abs(throttleInput) > .05f ? 4.8f : 2.0f;
            Speed = Mathf.MoveTowards(Speed, target, response * delta);
            if (Mathf.Abs(Speed) < .025f) Speed = 0;

            steering = Mathf.MoveTowards(steering, steeringInput, 5.5f * delta);
            float steeringAuthority = Mathf.Lerp(.36f, 1f, Mathf.Clamp01(Mathf.Abs(Speed) / 4f));
            float steerAngle = steering * 29f * steeringAuthority;
            float yawDelta = Speed / 2.72f * Mathf.Tan(steerAngle * Mathf.Deg2Rad) * Mathf.Rad2Deg * delta;
            Quaternion nextRotation = physicsBody.rotation * Quaternion.Euler(0, yawDelta, 0);
            Vector3 candidate = ForestRegion.Clamp(physicsBody.position + nextRotation * Vector3.forward * (Speed * delta), physicsBody.position);
            candidate.y = GroundHeight(candidate) + .012f;
            int count = Physics.OverlapBoxNonAlloc(candidate + Vector3.up * .68f,
                new Vector3(.92f, .63f, 2.12f), overlaps, nextRotation, 1 << MotelWorld.SolidLayer,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlaps[i];
                overlaps[i] = null;
                if (hit != null && hit != body && !hit.transform.IsChildOf(transform))
                {
                    Speed = 0;
                    return;
                }
            }

            physicsBody.MovePosition(candidate);
            physicsBody.MoveRotation(nextRotation);
            wheelSpin += Speed * delta / .32f * Mathf.Rad2Deg;
            visual.SetWheels(wheelSpin, steerAngle);
        }

        public bool ClearExit(Vector3 point)
        {
            int count = Physics.OverlapCapsuleNonAlloc(point + Vector3.up * .16f,
                point + Vector3.up * 1.68f, .31f, overlaps, 1 << MotelWorld.SolidLayer,
                QueryTriggerInteraction.Ignore);
            bool clear = true;
            for (int i = 0; i < count; i++)
            {
                Collider hit = overlaps[i];
                overlaps[i] = null;
                if (hit != null && hit != body && !hit.transform.IsChildOf(transform)) clear = false;
            }
            return clear;
        }

        private float GroundHeight(Vector3 point)
        {
            float sum = 0;
            int hits = 0;
            foreach (Vector3 offset in WheelContacts)
            {
                Vector3 sample = point + Heading * offset;
                if (Physics.Raycast(sample + Vector3.up * 8f, Vector3.down, out RaycastHit hit, 18f,
                    1 << MotelWorld.GroundLayer, QueryTriggerInteraction.Ignore))
                {
                    sum += hit.point.y;
                    hits++;
                }
            }
            return hits > 0 ? sum / hits : terrain.Ground(point.x, point.z);
        }
    }
}
