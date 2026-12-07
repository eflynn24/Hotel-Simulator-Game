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

        public float Speed { get; private set; }
        public bool Occupied { get; set; }
        public Vector3 Position => transform.position;
        public Quaternion Heading => transform.rotation;

        public void Initialize(Transform visual)
        {
            body = gameObject.AddComponent<BoxCollider>();
            body.center = new Vector3(0, .66f, 0);
            body.size = new Vector3(1.88f, 1.32f, 4.32f);
            gameObject.layer = MotelWorld.SolidLayer;
            wheels = new Transform[4];
            int index = 0;
            foreach (Transform part in visual.GetComponentsInChildren<Transform>(true))
                if (part.name.StartsWith("Wheel_") && index < wheels.Length)
                    wheels[index++] = part;
            wheelRest = new Quaternion[wheels.Length];
            for (int i = 0; i < wheels.Length; i++)
                if (wheels[i] != null) wheelRest[i] = wheels[i].localRotation;
        }

        public void Drive(float acceleration, float steering, bool brake, float delta, NativeForestEnvironment terrain)
        {
            if (delta <= 0) return;
            float target = brake ? 0 : acceleration > .05f ? 15.5f : acceleration < -.05f ? -4.3f : 0;
            float response = brake ? 22f : Mathf.Abs(acceleration) > .05f ? 5.1f : 2.4f;
            Speed = Mathf.MoveTowards(Speed, target, response * delta);
            if (Mathf.Abs(Speed) < .025f) Speed = 0;

            float steeringAuthority = Mathf.Clamp01(Mathf.Abs(Speed) / 2.0f);
            int steps = Mathf.Max(1, Mathf.CeilToInt(delta / .08f));
            float subDelta = delta / steps;
            for (int step = 0; step < steps; step++)
            {
                float yawDelta = steering * 37f * steeringAuthority * Mathf.Sign(Mathf.Abs(Speed) < .15f ? 1 : Speed) * subDelta;
                Quaternion nextRotation = transform.rotation * Quaternion.Euler(0, yawDelta, 0);
                Vector3 candidate = transform.position + nextRotation * Vector3.forward * (Speed * subDelta);
                int count = Physics.OverlapBoxNonAlloc(candidate + Vector3.up * .68f,
                    new Vector3(.92f, .63f, 2.12f), overlaps, nextRotation, 1 << MotelWorld.SolidLayer,
                    QueryTriggerInteraction.Ignore);
                bool blocked = false;
                for (int i = 0; i < count; i++)
                {
                    Collider hit = overlaps[i];
                    overlaps[i] = null;
                    if (hit != null && hit != body && !hit.transform.IsChildOf(transform)) blocked = true;
                }
                if (blocked) { Speed = 0; return; }
                transform.SetPositionAndRotation(candidate, nextRotation);
            }
            Vector3 grounded = transform.position;
            grounded.y = GroundHeight(grounded, terrain) + .035f;
            transform.position = grounded;
            wheelSpin += Speed * delta / .32f * Mathf.Rad2Deg;
            for (int i = 0; i < wheels.Length; i++)
            {
                Transform wheel = wheels[i];
                if (wheel == null) continue;
                bool front = wheel.name.StartsWith("Wheel_F");
                wheel.localRotation = wheelRest[i] * Quaternion.Euler(wheelSpin,
                    front ? steering * 22f * steeringAuthority : 0, 0);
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

        private static float GroundHeight(Vector3 point, NativeForestEnvironment terrain)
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
