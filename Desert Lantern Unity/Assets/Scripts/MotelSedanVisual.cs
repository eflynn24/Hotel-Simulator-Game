using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed class MotelSedanVisual : IVehicleVisual
    {
        private static readonly string[] WheelNames = { "wheel_FL", "wheel_FR", "wheel_RL", "wheel_RR" };
        private static readonly int BaseColor = Shader.PropertyToID("baseColorFactor");
        private readonly SedanParts near, distant;
        private float trunkAngle, leftDoorAngle, rightDoorAngle;
        private bool lightsInitialized, lampsOn, previousBraking;

        public Transform SteeringWheel => near.SteeringWheel;
        public Transform Cabin => near.Model;
        internal static readonly Vector3 DriverHip = new(-.37f, .474f, -.57f);
        internal static readonly Vector3 CabinFloor = new(-.37f, .26f, -.45f);
        internal static readonly Vector3 LeftFootrest = new(-.56f, .355f, .33f);
        internal static readonly Vector3 RightPedal = new(-.24f, .38f, .47f);
        internal static readonly Vector3 LeftDoorway = new(-1.57f, 0, -.41f);
        internal static readonly Vector3 RightDoorway = new(1.57f, 0, -.41f);

        public MotelSedanVisual(Transform parent, Color paint, float scale)
        {
            near = new SedanParts(parent, "MotelSedan", scale, paint);
            distant = new SedanParts(parent, "MotelSedanDistant", scale, paint);
            var lod = parent.gameObject.AddComponent<LODGroup>();
            lod.SetLODs(new[] { new LOD(.11f, near.Renderers), new LOD(.013f, distant.Renderers) });
            lod.RecalculateBounds();
        }

        public void SetWheels(float spin, float steering)
        {
            near.SetWheels(spin, steering);
            distant.SetWheels(spin, steering);
        }

        public void SetPanels(bool trunkOpen, float leftDoor, float rightDoor, float delta)
        {
            trunkAngle = Mathf.MoveTowards(trunkAngle, trunkOpen ? 63f : 0f, delta * 150f);
            leftDoorAngle = Mathf.MoveTowards(leftDoorAngle, leftDoor, delta * 185f);
            rightDoorAngle = Mathf.MoveTowards(rightDoorAngle, rightDoor, delta * 185f);
            near.SetPanels(trunkAngle, leftDoorAngle, rightDoorAngle);
            distant.SetPanels(trunkAngle, leftDoorAngle, rightDoorAngle);
        }

        public void SetLights(bool headlights, bool braking)
        {
            if (lightsInitialized && lampsOn == headlights && previousBraking == braking) return;
            lightsInitialized = true;
            lampsOn = headlights;
            previousBraking = braking;
            near.SetLights(headlights, braking);
            distant.SetLights(headlights, braking);
        }

        private sealed class SedanParts
        {
            private static readonly int Emission = Shader.PropertyToID("emissiveFactor");
            private readonly List<(MeshRenderer Renderer, int Slot, bool Front)> lamps = new();
            private readonly MaterialPropertyBlock illumination = new();
            private readonly Transform[] wheels = new Transform[4];
            private readonly Quaternion[] rest = new Quaternion[4];
            private readonly Transform leftSteering, rightSteering, leftDoor, rightDoor, trunk;
            public MeshRenderer[] Renderers { get; }
            public Transform Model { get; }
            public Transform SteeringWheel { get; private set; }
            private Quaternion steeringWheelRest;

            public SedanParts(Transform parent, string asset, float scale, Color paint)
            {
                var source = Resources.Load<GameObject>("Exterior/Vehicles/" + asset);
                var model = Object.Instantiate(source, parent).transform;
                Model = model;
                model.localScale = Vector3.one * scale;
                foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
                {
                    switch (part.name)
                    {
                        case "steer_FL": leftSteering = part; break;
                        case "steer_FR": rightSteering = part; break;
                        case "door_FL": leftDoor = part; break;
                        case "door_FR": rightDoor = part; break;
                        case "boot": trunk = part; break;
                        case "steering_wheel":
                            SteeringWheel = part;
                            steeringWheelRest = part.localRotation;
                            break;
                    }
                    int wheel = System.Array.IndexOf(WheelNames, part.name);
                    if (wheel >= 0)
                    {
                        wheels[wheel] = part;
                        rest[wheel] = part.localRotation;
                    }
                }

                var block = new MaterialPropertyBlock();
                block.SetColor(BaseColor, paint);
                Renderers = model.GetComponentsInChildren<MeshRenderer>();
                foreach (var renderer in Renderers)
                {
                    renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
                    Material[] slots = renderer.sharedMaterials;
                    for (int index = 0; index < slots.Length; index++)
                    {
                        string materialName = slots[index].name;
                        if (materialName == "paint" || materialName == "paint_body")
                            renderer.SetPropertyBlock(block, index);
                        else if (materialName == "light_front" || materialName == "light_rear")
                            lamps.Add((renderer, index, materialName == "light_front"));
                    }
                }
            }

            public void SetLights(bool headlights, bool braking)
            {
                foreach (var lamp in lamps)
                {
                    Color glow = lamp.Front
                        ? headlights ? new Color(2, 1.88f, 1.67f) : Color.black
                        : braking ? new Color(2.6f, .09f, .055f) : headlights ? new Color(.44f, .023f, .013f) : Color.black;
                    illumination.SetColor(Emission, glow);
                    lamp.Renderer.SetPropertyBlock(illumination, lamp.Slot);
                }
            }

            public void SetWheels(float spin, float steering)
            {
                leftSteering.localRotation = Quaternion.Euler(0, steering, 0);
                rightSteering.localRotation = Quaternion.Euler(0, steering, 0);
                if (SteeringWheel != null)
                    SteeringWheel.localRotation = steeringWheelRest * Quaternion.Euler(0, steering * 1.15f, 0);
                for (int index = 0; index < wheels.Length; index++)
                    wheels[index].localRotation = rest[index] * Quaternion.Euler(index % 2 == 0 ? spin : -spin, 0, 0);
            }

            public void SetPanels(float trunkAngle, float leftAngle, float rightAngle)
            {
                trunk.localRotation = Quaternion.Euler(trunkAngle, 0, 0);
                leftDoor.localRotation = Quaternion.Euler(0, leftAngle, 0);
                rightDoor.localRotation = Quaternion.Euler(0, -rightAngle, 0);
            }
        }
    }
}
