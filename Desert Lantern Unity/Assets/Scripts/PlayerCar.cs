using UnityEngine;

namespace DesertLantern
{
    /// <summary>Small arcade car for the single-player motel road.</summary>
    internal sealed class PlayerCar : MonoBehaviour
    {
        private readonly Collider[] overlaps = new Collider[24];
        private Transform[] wheels;
        private Quaternion[] wheelRest;
        private float wheelSpin;
        private BoxCollider body;
        private Rigidbody physicsBody;
        private NativeForestEnvironment terrain;
        private float throttleInput, steeringInput, steering;
        private bool handbrake;

        public float Speed { get; private set; }
        public bool Occupied { get; set; }
        public Vector3 Position => transform.position;
        public Quaternion Heading => transform.rotation;

        public void Initialize(Transform visual, NativeForestEnvironment ground)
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
            wheels = new Transform[4];
            int index = 0;
            foreach (Transform part in visual.GetComponentsInChildren<Transform>(true))
                if (part.name.StartsWith("Wheel_") && index < wheels.Length)
                    wheels[index++] = part;
            wheelRest = new Quaternion[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
                if (wheels[i] != null) wheelRest[i] = wheels[i].localRotation;
        }

        public void SetControls(float throttle, float steer, bool brake)
        {
            throttleInput = Mathf.Clamp(throttle, -1, 1);
            steeringInput = Mathf.Clamp(steer, -1, 1);
            handbrake = brake;
        }

        private void FixedUpdate() => DriveStep(Time.fixedDeltaTime);

        private void DriveStep(float delta)
        {
            if (delta <= 0) return;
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
            Vector3 candidate = physicsBody.position + nextRotation * Vector3.forward * (Speed * delta);
            candidate.y = GroundHeight(candidate) + .035f;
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
            for (int i = 0; i < wheels.Length; i++)
            {
                Transform wheel = wheels[i];
                if (wheel == null) continue;
                bool front = wheel.name.StartsWith("Wheel_F");
                wheel.localRotation = wheelRest[i] * Quaternion.Euler(wheelSpin, front ? steerAngle : 0, 0);
            }
        }

        public bool ClearExit(Vector3 point)
        {
            Vector3 center = point + Vector3.up * .86f;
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
            Vector3[] offsets = { new(-.68f, 0, -1.55f), new(.68f, 0, -1.55f), new(-.68f, 0, 1.55f), new(.68f, 0, 1.55f) };
            foreach (Vector3 offset in offsets)
            {
                Vector3 sample = point + offset;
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
