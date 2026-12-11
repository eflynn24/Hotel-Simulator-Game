using UnityEngine;

namespace DesertLantern
{
    internal interface IVehicleVisual
    {
        Transform Cabin { get; }
        Transform SteeringWheel { get; }
        void SetWheels(float spin, float steering);
        void SetPanels(bool trunkOpen, float leftDoor, float rightDoor, float delta);
        void SetLights(bool headlights, bool braking);
    }

    internal sealed class WagonVisual : IVehicleVisual
    {
        private readonly Transform[] wheels = new Transform[4], steering = new Transform[4];
        private readonly Quaternion[] rest = new Quaternion[4];
        private static readonly Quaternion SteeringColumn = Quaternion.Euler(-70f, 0, 0);
        public Transform Cabin { get; }
        public Transform SteeringWheel { get; }

        public WagonVisual(Transform parent)
        {
            Transform model = Object.Instantiate(Resources.Load<GameObject>("Exterior/Vehicles/MotelWagon"), parent).transform;
            model.localPosition = Vector3.up * .646f;
            model.localScale = new Vector3(2.29f, 2.14f, 2.08f);
            Cabin = new GameObject("Wagon driver rig").transform;
            Cabin.SetParent(parent, false);
            SteeringWheel = new GameObject("Wagon steering anchor").transform;
            SteeringWheel.SetParent(Cabin, false);
            SteeringWheel.SetLocalPositionAndRotation(new Vector3(-.36f, .81f, .04f), SteeringColumn);
            string[] names = { "FL", "FR", "RL", "RR" };
            foreach (Transform part in model.GetComponentsInChildren<Transform>())
            {
                int i = System.Array.FindIndex(names, name => part.name == "wheel_" + name);
                if (i < 0) continue;
                wheels[i] = part;
                rest[i] = part.localRotation;
            }
            for (int i = 0; i < 2; i++)
            {
                if (wheels[i] == null) continue;
                var pivot = new GameObject("Front wheel steering").transform;
                pivot.SetParent(wheels[i].parent, false);
                pivot.localPosition = wheels[i].localPosition;
                wheels[i].SetParent(pivot, true);
                steering[i] = pivot;
            }
        }

        public void SetWheels(float spin, float steer)
        {
            SteeringWheel.localRotation = SteeringColumn * Quaternion.Euler(0, steer * 1.15f, 0);
            for (int i = 0; i < wheels.Length; i++)
            {
                if (wheels[i] == null) continue;
                if (steering[i] != null) steering[i].localRotation = Quaternion.Euler(0, steer, 0);
                wheels[i].localRotation = rest[i] * Quaternion.Euler(spin, 0, 0);
            }
        }

        public void SetPanels(bool open, float left, float right, float delta) { }
        public void SetLights(bool headlights, bool braking) { }
    }

    internal readonly struct VehicleProfile
    {
        public readonly Vector3 Body, Seat, Hip, Pedal, Footrest, Door;
        public readonly float Wheelbase, Radius, TopSpeed, Reverse, Acceleration, Steering;
        public VehicleProfile(Vector3 body, float wheelbase, float radius, float topSpeed, float reverse,
            float acceleration, float steering, Vector3 seat, Vector3 hip, Vector3 pedal, Vector3 footrest, Vector3 door)
        {
            Body = body; Wheelbase = wheelbase; Radius = radius; TopSpeed = topSpeed; Reverse = reverse;
            Acceleration = acceleration; Steering = steering; Seat = seat; Hip = hip;
            Pedal = pedal; Footrest = footrest; Door = door;
        }

        public static VehicleProfile Sedan(float scale) => new(new Vector3(2.06f, 1.45f, 4.75f) * scale,
            2.99f * scale, .352f * scale, 15.5f, 4.3f, 4.8f, 34f,
            MotelSedanVisual.CabinFloor, MotelSedanVisual.DriverHip, MotelSedanVisual.RightPedal,
            MotelSedanVisual.LeftFootrest, MotelSedanVisual.LeftDoorway);

        public static readonly VehicleProfile Wagon = new(new Vector3(1.67f, 1.30f, 3.98f), 2.34f,
            .30f, 13.1f, 3.7f, 3.8f, 36f, new(-.35f, .24f, -.40f), new(-.35f, .405f, -.48f),
            new(-.23f, .31f, .44f), new(-.52f, .29f, .26f), new(-1.43f, 0, -.33f));
    }
}
