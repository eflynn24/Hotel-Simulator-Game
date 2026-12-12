using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace DesertLantern
{
    internal sealed class MotelWalker : IDisposable
    {
        public const float WalkSpeed = 1.5f;
        public const float RunSpeed = 3.5f;
        private const float Acceleration = 7f;
        private const float Braking = 10f;
        private const float TurnSpeed = 360f;
        private static int nextAgentIdentity;
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");
        private static readonly int SeatParameter = Animator.StringToHash("Seated");
        private static readonly int DriverParameter = Animator.StringToHash("Driving");
        private static readonly int TurnLeft = Animator.StringToHash("Turn Left");
        private static readonly int TurnRight = Animator.StringToHash("Turn Right");
        private static readonly int BodyState = Animator.StringToHash("Body");
        private readonly Transform root;
        private readonly Transform rightHand, head;
        private readonly Transform bodyModel;
        private readonly AnimatorControllerPlayable animation;
        private readonly CharacterPresentationDriver presentation;
        private float animatedSpeed;
        private PlayableGraph graph;
        private Vector3 velocity;
        private float fallSpeed;
        private readonly Renderer[] characterRenderers;
        private readonly float locomotionVariation;
        private Material housekeeperUniform;
        private bool hiddenForCamera;
        private bool presentationPaused;
        private Vector3 seatPoint;
        private float seatBlend;
        private Quaternion seatHeading;
        private Vector3 boardingPosition;
        private Quaternion boardingHeading;
        private float turnEnds;
        private bool driving;

        public Vector3 Position => root.position;
        public Vector3 ViewPosition => bodyModel.position;
        public float SeatBlend => seatBlend;
        public float UpperBodyHeight { get; }
        public Vector3 EyePosition => head.position + bodyModel.forward * .085f + bodyModel.up * .072f;
        public bool Sitting { get; private set; }
        public bool CanSit => animation.IsValid();
        public Quaternion Orientation => root.rotation;
        public Vector3 CarryPosition => rightHand != null
            ? rightHand.position + Vector3.down * .18f
            : root.TransformPoint(.39f, .68f, .15f);
        public LanPose Pose => new LanPose
        {
            Position = root.position,
            Rotation = root.rotation,
            Speed = velocity.magnitude
        };
        public CharacterController Capsule { get; }

        public void SetHeading(Quaternion heading) => root.rotation = heading;

        internal static GameObject LoadCharacter(string asset)
        {
            string model = asset switch
            {
                "Caretaker" => "CaretakerField",
                "Housekeeper" => "Bellhop",
                _ => asset,
            };
            return Resources.Load<GameObject>($"Characters/{model}/{model}");
        }

        public MotelWalker(Transform parent, string asset, Vector3 position, GameObject modelOverride = null,
            string personaId = null)
        {
            root = new GameObject(asset).transform;
            root.SetParent(parent, false);
            root.position = position;
            Capsule = root.gameObject.AddComponent<CharacterController>();

            GameObject prefab = modelOverride != null ? modelOverride : LoadCharacter(asset);
            if (prefab == null)
                throw new InvalidOperationException($"Character model is missing for {asset}.");
            GameObject model = Object.Instantiate(prefab, root);
            bodyModel = model.transform;
            characterRenderers = model.GetComponentsInChildren<Renderer>(true);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            int identity = ++nextAgentIdentity;
            uint seed = StableHash(string.IsNullOrEmpty(personaId) ? asset + ":" + identity : personaId);
            float phase = (seed % 10000) * .0001f;
            locomotionVariation = asset == "Caretaker" ? 1f : .96f + ((seed >> 12) % 801) * .0001f;
            if (asset == "Housekeeper")
                TintHousekeepingUniform();
            Animator animator = model.GetComponent<Animator>();
            if (animator == null || !animator.isHuman || !animator.avatar.isValid)
                throw new InvalidOperationException($"{asset} needs a valid Humanoid avatar.");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            UpperBodyHeight = root.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Neck).position).y;
            Transform crown = head.Find("HeadTop_End");
            float height = root.InverseTransformPoint((crown != null ? crown : head).position).y;
            Capsule.height = crown != null ? height : height + .15f;
            Capsule.radius = .28f;
            Capsule.center = Vector3.up * (Capsule.height * .5f);
            Capsule.skinWidth = Capsule.radius * .1f;
            Capsule.stepOffset = .27f;
            Capsule.minMoveDistance = 0;

            var controller = Resources.Load<RuntimeAnimatorController>("Characters/MotelHumanoid");
            if (controller == null)
                throw new InvalidOperationException("The shared Motel Humanoid Animator Controller is missing.");
            graph = PlayableGraph.Create(asset + " locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            animation = AnimatorControllerPlayable.Create(graph, controller);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(animation);
            animation.Play(BodyState, 0, phase);
            graph.Play();
            presentation = model.AddComponent<CharacterPresentationDriver>();
            presentation.Initialize(animator, phase);
        }

        private static uint StableHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                for (int index = 0; index < value.Length; index++)
                    hash = (hash ^ value[index]) * 16777619;
                return hash;
            }
        }

        private void TintHousekeepingUniform()
        {
            foreach (Renderer renderer in characterRenderers)
            {
                Material[] slots = renderer.sharedMaterials;
                int outfit = Array.FindIndex(slots, material => material != null && material.name == "Outfit");
                if (outfit < 0)
                    continue;
                housekeeperUniform ??= new Material(slots[outfit])
                {
                    name = "Housekeeping uniform",
                    color = new Color32(162, 188, 185, 255)
                };
                slots[outfit] = housekeeperUniform;
                renderer.sharedMaterials = slots;
            }
        }

        public void Move(Vector3 desiredVelocity, float delta)
        {
            if (delta <= 0)
                return;
            if (!Capsule.enabled)
            {
                UpdateSeat(delta);
                Animate(0, delta);
                return;
            }

            if (OnStairs(root.position))
                desiredVelocity = Vector3.ClampMagnitude(desiredVelocity, WalkSpeed);
            if (desiredVelocity.sqrMagnitude > .01f)
                Sitting = false;
            if (locomotionVariation != 1f)
                desiredVelocity *= locomotionVariation;
            float response = desiredVelocity.sqrMagnitude < velocity.sqrMagnitude ? Braking : Acceleration;
            velocity = Vector3.MoveTowards(velocity, desiredVelocity, response * delta);
            Vector3 start = root.position;
            fallSpeed = Capsule.isGrounded ? -2f : Mathf.Max(-15f, fallSpeed - 24f * delta);

            Vector3 motion = velocity * delta;
            Vector3 goal = start + motion;
            string sceneName = root.gameObject.scene.name;
            if (sceneName == "ForestMotel" || sceneName.StartsWith(ForestRegion.SceneName, StringComparison.Ordinal))
                goal = ForestRegion.Clamp(goal, start);
            else
            {
                goal.x = Mathf.Clamp(goal.x, -16.5f, MotelWorld.EastBoundary);
                goal.z = Mathf.Clamp(goal.z, -13.5f, 13.35f);
            }
            motion = goal - start;
            motion.y = fallSpeed * delta;
            Capsule.Move(motion);

            velocity = root.position - start;
            velocity.y = 0;
            velocity /= delta;
            float speed = velocity.magnitude;
            if (speed > .045f)
            {
                if (Time.time < turnEnds)
                {
                    animation.CrossFadeInFixedTime(BodyState, .1f, 0);
                    turnEnds = 0;
                }
                Quaternion heading = Quaternion.LookRotation(velocity, Vector3.up);
                root.rotation = Quaternion.RotateTowards(root.rotation, heading, TurnSpeed * delta);
            }

            UpdateSeat(delta);
            Animate(speed, delta);
        }

        public void Sit(Vector3 seat) => Sit(seat, Quaternion.Euler(0, 90f, 0));

        public void Sit(Vector3 seat, Quaternion heading)
        {
            if (!CanSit)
                return;
            seatPoint = seat;
            seatHeading = heading;
            driving = false;
            Sitting = true;
        }

        public void BeginBoarding()
        {
            animation.CrossFadeInFixedTime(BodyState, .08f, 0);
            presentation.ResetTargets();
            boardingPosition = bodyModel.position;
            boardingHeading = bodyModel.rotation;
            seatBlend = 0;
        }

        public void SetVehiclePose(PlayerCar car, float delta)
        {
            Capsule.enabled = false;
            root.SetPositionAndRotation(car.Position, car.Heading);
            velocity = Vector3.zero;
            fallSpeed = 0;
            driving = Sitting = true;
            seatBlend = Mathf.MoveTowards(seatBlend, 1, delta / .72f);
            float approach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0, .4f, seatBlend));
            float slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.25f, 1, seatBlend));
            Vector3 doorway = Vector3.Lerp(boardingPosition, car.Doorway, approach);
            bodyModel.SetPositionAndRotation(Vector3.Lerp(doorway, car.CabinOrigin, slide),
                Quaternion.Slerp(boardingHeading, car.Heading, Mathf.SmoothStep(0, 1, seatBlend)));
            presentation.Vehicle = car;
            Animate(0, delta);
        }

        public void StepOutOfVehicle(Vector3 seat, Vector3 exit, Quaternion heading, float progress)
        {
            Capsule.enabled = false;
            Quaternion outHeading = heading * Quaternion.Euler(0, -70f, 0);
            root.SetPositionAndRotation(exit, outHeading);
            velocity = Vector3.zero;
            fallSpeed = 0;
            Sitting = false;
            driving = false;
            seatBlend = 1 - progress;
            float blend = Mathf.SmoothStep(0, 1, progress);
            bodyModel.SetPositionAndRotation(Vector3.Lerp(seat, exit, blend), Quaternion.Slerp(heading, outHeading, blend));
            if (progress >= 1)
                Capsule.enabled = true;
            Animate(0);
        }

        public void LeaveVehicle(Vector3 position, Quaternion heading)
        {
            seatPoint = bodyModel.position;
            seatHeading = bodyModel.rotation;
            Capsule.enabled = false;
            root.SetPositionAndRotation(position, heading);
            velocity = Vector3.zero;
            fallSpeed = 0;
            Sitting = false;
            driving = false;
            presentation.Vehicle = null;
        }

        public void Stand() => Sitting = false;

        private void UpdateSeat(float delta)
        {
            if (!Sitting && seatBlend == 0)
                return;
            seatBlend = Mathf.MoveTowards(seatBlend, Sitting ? 1f : 0f, delta * 4.1f);
            float blend = Mathf.SmoothStep(0, 1, seatBlend);
            bodyModel.SetPositionAndRotation(Vector3.Lerp(root.position, seatPoint, blend),
                Quaternion.Slerp(root.rotation, seatHeading, blend));
            if (!Sitting && seatBlend == 0)
                Capsule.enabled = true;
        }

        public void Warp(Vector3 position)
        {
            bool enabled = Capsule.enabled;
            Capsule.enabled = false;
            root.position = position;
            velocity = Vector3.zero;
            fallSpeed = 0;
            presentation.ResetTargets();
            driving = false;
            presentation.Vehicle = null;
            Capsule.enabled = enabled;
            Sitting = false;
            seatBlend = 0;
            bodyModel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Animate(0);
        }

        public void ApplyReplica(LanPose pose, float delta)
        {
            if (Capsule.enabled)
            {
                Capsule.enabled = false;
                root.SetPositionAndRotation(pose.Position, pose.Rotation);
                Animate(pose.Speed, delta);
                return;
            }

            float blend = 1 - Mathf.Exp(-19f * delta);
            root.position = Vector3.Lerp(root.position, pose.Position, blend);
            root.rotation = Quaternion.Slerp(root.rotation, pose.Rotation, blend);
            Animate(pose.Speed, delta);
        }

        private void Animate(float speed, float delta = 0)
        {
            if (presentationPaused)
                speed = 0;
            if (OnStairs(root.position))
                speed = Mathf.Min(speed, WalkSpeed);
            animatedSpeed = Mathf.Lerp(animatedSpeed, speed, delta > 0 ? 1 - Mathf.Exp(-delta * 12f) : 1);
            animation.SetFloat(SpeedParameter, animatedSpeed);
            animation.SetFloat(SeatParameter, Mathf.SmoothStep(0, 1, seatBlend));
            animation.SetFloat(DriverParameter, driving ? 1 : 0);
            presentation.Speed = animatedSpeed;
            presentation.Seated = seatBlend;
            presentation.Grounded = Capsule.enabled
                ? Capsule.isGrounded || Physics.Raycast(root.position + Vector3.up * .12f, Vector3.down,
                    .24f, 1 << MotelWorld.GroundLayer, QueryTriggerInteraction.Ignore)
                : seatBlend == 0;
        }

        public void Face(Vector3 target, float delta)
        {
            Vector3 direction = target - root.position;
            direction.y = 0;
            if (Sitting || velocity.sqrMagnitude >= .15f || direction.sqrMagnitude <= .05f)
                return;
            Quaternion heading = Quaternion.LookRotation(direction);
            float angle = Vector3.SignedAngle(root.forward, direction, Vector3.up);
            if (Mathf.Abs(angle) > 34f && Time.time >= turnEnds)
            {
                animation.CrossFadeInFixedTime(angle < 0 ? TurnLeft : TurnRight, .10f, 0);
                turnEnds = Time.time + .72f;
            }
            root.rotation = Quaternion.RotateTowards(root.rotation, heading, 160f * delta);
        }

        public void LookAt(Vector3? point) => presentation.LookTarget = point;
        public void Carry(bool carrying) => presentation.Carrying = carrying;
        public void ReachFor(Vector3 point, float duration = .53f, float sweep = 0, HandPose pose = HandPose.Reach)
        {
            Face(point, Time.deltaTime);
            presentation.ReachFor(point, duration, sweep, pose);
        }

        public void HideForCloseCamera(bool hide)
        {
            if (hiddenForCamera == hide)
                return;
            hiddenForCamera = hide;
            foreach (Renderer renderer in characterRenderers)
                renderer.forceRenderingOff = hide;
        }

        public void SetPaused(bool paused)
        {
            presentationPaused = paused;
            Animate(paused ? 0 : velocity.magnitude);
        }

        public void Dispose()
        {
            if (graph.IsValid())
                graph.Destroy();
            if (root != null)
                Object.Destroy(root.gameObject);
            if (housekeeperUniform != null)
                Object.Destroy(housekeeperUniform);
        }

        public static Vector3 Toward(Vector3 from, Vector3 target, float maxSpeed)
        {
            Vector3 offset = target - from;
            offset.y = 0;
            float distance = offset.magnitude;
            if (distance < .045f)
                return Vector3.zero;
            return offset / distance * Mathf.Min(maxSpeed, Mathf.Sqrt(2 * Acceleration * distance));
        }

        public static float Distance(Vector3 a, Vector3 b)
        {
            Vector3 difference = a - b;
            difference.y = 0;
            return difference.magnitude;
        }

        private static bool OnStairs(Vector3 position) => MotelWorld.OnStairs(position) ||
            RiversideHotelLayout.OnStairs(position) || EvergreenLayout.OnStairs(position) ||
            UpscaleHotelLayout.OnStairs(position);
    }

}
