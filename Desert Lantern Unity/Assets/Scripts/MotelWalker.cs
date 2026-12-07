using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

namespace DesertLantern
{
    internal sealed class MotelWalker : IDisposable
    {
        public const float WalkSpeed = 2.15f;
        public const float RunSpeed = 4.25f;
        private const float Acceleration = 9f;
        private const float TurnSpeed = 435f;
        // In-place clips were authored from a 1.35 m walk cycle and 3.6 m run cycle.
        private const float AuthoredWalkSpeed = 1.35f / 1.10f;
        private const float AuthoredRunSpeed = 3.60f / .72f;
        private readonly Transform root;
        private readonly Transform rightHand;
        private readonly Transform bodyModel;
        private readonly bool hasSeatedClip;
        private readonly AnimationMixerPlayable mixer;
        private readonly AnimationClipPlayable idle;
        private readonly AnimationClipPlayable walk;
        private readonly AnimationClipPlayable run;
        private readonly CharacterPresentationDriver presentation;
        private readonly float presentationScale;
        private readonly float animationPhase;
        private PlayableGraph graph;
        private Vector3 velocity;
        private float fallSpeed;
        private readonly Renderer[] characterRenderers;
        private readonly List<Material> presentationMaterials = new List<Material>();
        private bool hiddenForCamera;
        private bool presentationPaused;
        private Vector3 seatPoint;
        private float seatBlend;

        public Vector3 Position => root.position;
        public Vector3 ViewPosition => bodyModel.position;
        public float SeatBlend => seatBlend;
        public bool Sitting { get; private set; }
        public bool CanSit => hasSeatedClip;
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

        public MotelWalker(Transform parent, string asset, Vector3 position)
        {
            root = new GameObject(asset).transform;
            root.SetParent(parent, false);
            root.position = position;
            Capsule = root.gameObject.AddComponent<CharacterController>();
            Capsule.height = 1.81f;
            Capsule.radius = .28f;
            Capsule.center = Vector3.up * .905f;
            Capsule.stepOffset = .24f;
            Capsule.minMoveDistance = 0;

            string folder = $"Characters/{asset}/{asset}";
            GameObject prefab = Resources.Load<GameObject>(folder);
            if (prefab == null)
                throw new InvalidOperationException($"Character model is missing at Resources/{folder}.");
            GameObject model = Object.Instantiate(prefab, root);
            bodyModel = model.transform;
            characterRenderers = model.GetComponentsInChildren<Renderer>(true);
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            uint profile = StableHash(asset);
            presentationScale = .975f + (profile % 6) * .01f;
            animationPhase = (profile % 1000) * .013f;
            model.transform.localScale = Vector3.one * presentationScale;
            RepairOutfitMaterials(asset);
            TuneCharacterMaterials();
            foreach (Transform bone in model.GetComponentsInChildren<Transform>())
            {
                if (!bone.name.EndsWith("RightHand", StringComparison.OrdinalIgnoreCase))
                    continue;
                rightHand = bone;
                break;
            }
            Animator animator = model.GetComponent<Animator>();
            if (animator == null)
                animator = model.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.feetPivotActive = 1;
            animator.stabilizeFeet = true;

            AnimationClip[] clips = Resources.LoadAll<AnimationClip>(folder);
            graph = PlayableGraph.Create(asset + " locomotion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            mixer = AnimationMixerPlayable.Create(graph, 4);
            idle = Clip(clips, "Idle");
            walk = Clip(clips, "Walk");
            run = Clip(clips, "Run");
            idle.SetTime(animationPhase % 1.7f);
            walk.SetTime(animationPhase % 1.1f);
            run.SetTime(animationPhase % .75f);
            graph.Connect(idle, 0, mixer, 0);
            graph.Connect(walk, 0, mixer, 1);
            graph.Connect(run, 0, mixer, 2);
            AnimationClip seated = FindClip(clips, "Sit (passenger)");
            hasSeatedClip = seated != null;
            if (hasSeatedClip)
            {
                AnimationClipPlayable seat = AnimationClipPlayable.Create(graph, seated);
                seat.SetApplyFootIK(false);
                graph.Connect(seat, 0, mixer, 3);
            }
            mixer.SetInputWeight(0, 1);
            AnimationPlayableOutput.Create(graph, "Body", animator).SetSourcePlayable(mixer);
            graph.Play();
            presentation = model.AddComponent<CharacterPresentationDriver>();
            presentation.Initialize(model.transform, animationPhase);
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

        private void RepairOutfitMaterials(string asset)
        {
            Color outfit = asset switch
            {
                "Caretaker" => new Color32(64, 82, 70, 255),
                "Guest-Eli" => new Color32(61, 78, 103, 255),
                "Guest-June" => new Color32(126, 67, 61, 255),
                "Guest-Mara" => new Color32(92, 57, 77, 255),
                "Guest-Vic" => new Color32(54, 91, 91, 255),
                _ => new Color32(76, 78, 82, 255)
            };

            foreach (Renderer renderer in characterRenderers)
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;
                for (int index = 0; index < materials.Length; index++)
                {
                    Material source = materials[index];
                    if (source == null || !source.name.Equals("Outfit", StringComparison.OrdinalIgnoreCase) ||
                        source.shader == null || !source.shader.name.Equals("Standard", StringComparison.OrdinalIgnoreCase))
                        continue;

                    Shader humanoidShader = Shader.Find("Desert Lantern/Humanoid");
                    Material fabric = new Material(source)
                    {
                        name = asset + " outfit fabric"
                    };
                    if (humanoidShader != null)
                        fabric.shader = humanoidShader;
                    fabric.color = outfit;
                    fabric.SetFloat("_Metallic", 0);
                    fabric.SetFloat("_Smoothness", .2f);
                    materials[index] = fabric;
                    presentationMaterials.Add(fabric);
                    changed = true;
                }
                if (changed)
                    renderer.sharedMaterials = materials;
            }
        }

        private void TuneCharacterMaterials()
        {
            foreach (Renderer renderer in characterRenderers)
            {
                Material[] materials = renderer.sharedMaterials;
                for (int index = 0; index < materials.Length; index++)
                {
                    Material material = materials[index];
                    if (material == null)
                        continue;

                    string name = material.name;
                    float smoothness = name.IndexOf("Skin", StringComparison.OrdinalIgnoreCase) >= 0 ? .32f :
                        name.IndexOf("Hair", StringComparison.OrdinalIgnoreCase) >= 0 ? .2f :
                        name.IndexOf("Eye", StringComparison.OrdinalIgnoreCase) >= 0 ? .42f :
                        name.IndexOf("Shoe", StringComparison.OrdinalIgnoreCase) >= 0 ? .28f : .2f;
                    MaterialPropertyBlock properties = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(properties, index);
                    properties.SetFloat("_Smoothness", smoothness);
                    renderer.SetPropertyBlock(properties, index);
                }
            }
        }

        private static AnimationClip FindClip(AnimationClip[] clips, string name) =>
            Array.Find(clips, clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal) &&
                (clip.name.Equals(name, StringComparison.OrdinalIgnoreCase) ||
                 clip.name.EndsWith("|" + name, StringComparison.OrdinalIgnoreCase)));

        private AnimationClipPlayable Clip(AnimationClip[] clips, string name)
        {
            AnimationClip source = FindClip(clips, name);
            if (source == null)
                throw new InvalidOperationException($"{root.name} is missing its {name} clip.");
            AnimationClipPlayable playable = AnimationClipPlayable.Create(graph, source);
            playable.SetApplyFootIK(true);
            return playable;
        }

        public void Move(Vector3 desiredVelocity, float delta)
        {
            if (delta <= 0)
                return;

            if (desiredVelocity.sqrMagnitude > .01f)
                Sitting = false;
            velocity = Vector3.MoveTowards(velocity, desiredVelocity, Acceleration * delta);
            Vector3 start = root.position;
            fallSpeed = Capsule.isGrounded ? -2f : Mathf.Max(-15f, fallSpeed - 24f * delta);

            Vector3 motion = velocity * delta;
            Vector3 goal = start + motion;
            bool forest = root.gameObject.scene.name == "ForestMotel";
            goal.x = Mathf.Clamp(goal.x, forest ? -150 : -16.5f, forest ? 150 : MotelWorld.EastBoundary);
            goal.z = Mathf.Clamp(goal.z, forest ? -150 : -13.5f, forest ? 150 : 13.35f);
            motion = goal - start;
            motion.y = fallSpeed * delta;
            Capsule.Move(motion);

            velocity = root.position - start;
            velocity.y = 0;
            velocity /= delta;
            float speed = velocity.magnitude;
            if (speed > .045f)
            {
                Quaternion heading = Quaternion.LookRotation(velocity, Vector3.up);
                root.rotation = Quaternion.RotateTowards(root.rotation, heading, TurnSpeed * delta);
            }

            UpdateSeat(delta);
            Animate(speed, delta);
        }

        public void Sit(Vector3 seat)
        {
            if (!hasSeatedClip)
                return;
            seatPoint = seat;
            Sitting = true;
        }

        public void SetVehiclePose(Vector3 position, Quaternion heading, Vector3 seatPosition, float delta)
        {
            if (Capsule.enabled)
                Capsule.enabled = false;
            root.SetPositionAndRotation(position, heading);
            velocity = Vector3.zero;
            fallSpeed = 0;
            seatPoint = seatPosition;
            Sitting = true;
            seatBlend = 1f;
            bodyModel.SetPositionAndRotation(seatPosition, heading);
            Animate(0, delta);
        }

        public void LeaveVehicle(Vector3 position, Quaternion heading)
        {
            Capsule.enabled = false;
            root.SetPositionAndRotation(position, heading);
            velocity = Vector3.zero;
            fallSpeed = 0;
            Sitting = false;
            seatBlend = 0;
            bodyModel.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Capsule.enabled = true;
            Animate(0);
        }

        public void Stand() => Sitting = false;

        private void UpdateSeat(float delta)
        {
            if (!Sitting && seatBlend == 0)
                return;
            seatBlend = Mathf.MoveTowards(seatBlend, Sitting ? 1f : 0f, delta * 4.1f);
            float blend = Mathf.SmoothStep(0, 1, seatBlend);
            bodyModel.SetPositionAndRotation(Vector3.Lerp(root.position, seatPoint, blend),
                Quaternion.Slerp(root.rotation, Quaternion.Euler(0, 90f, 0), blend));
        }

        public void Warp(Vector3 position)
        {
            bool enabled = Capsule.enabled;
            Capsule.enabled = false;
            root.position = position;
            velocity = Vector3.zero;
            fallSpeed = 0;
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
            float moving = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.06f, WalkSpeed * .73f, speed));
            float sprint = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(WalkSpeed, RunSpeed, speed));
            float seated = Mathf.SmoothStep(0, 1, seatBlend);
            float upright = 1f - seated;
            float blend = delta > 0 ? 1 - Mathf.Exp(-delta * 11f) : 1;
            SetAnimationWeight(0, upright * (1 - moving), blend);
            SetAnimationWeight(1, upright * moving * (1 - sprint), blend);
            SetAnimationWeight(2, upright * moving * sprint, blend);
            SetAnimationWeight(3, seated, blend);
            float cadence = Mathf.Clamp(speed / Mathf.Lerp(AuthoredWalkSpeed, AuthoredRunSpeed, sprint), .23f, 1.82f);
            walk.SetSpeed(cadence);
            run.SetSpeed(cadence);
            idle.SetSpeed(1f + Mathf.Sin(Time.time * .37f + animationPhase) * .025f);
            presentation.MotionAmount = moving;
            presentation.Paused = presentationPaused;
        }

        private void SetAnimationWeight(int input, float target, float blend)
        {
            float current = mixer.GetInputWeight(input);
            mixer.SetInputWeight(input, Mathf.Lerp(current, target, blend));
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
            foreach (Material material in presentationMaterials)
                Object.Destroy(material);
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
    }

    internal sealed class CharacterPresentationDriver : MonoBehaviour
    {
        private Transform head;
        private Transform neck;
        private float phase;
        private bool initialized;

        public float MotionAmount { get; set; }
        public bool Paused { get; set; }

        public void Initialize(Transform model, float animationPhase)
        {
            phase = animationPhase;
            head = Find(model, "Head");
            neck = Find(model, "Neck");
            initialized = head != null || neck != null;
        }

        private void LateUpdate()
        {
            if (!initialized || Paused || MotionAmount > .2f)
                return;

            float time = Time.time + phase;
            float glance = Mathf.Sin(time * .43f) * 2.2f + Mathf.Sin(time * .17f + 1.4f) * 1.1f;
            float nod = Mathf.Sin(time * .61f + .8f) * .85f;
            if (neck != null)
                neck.localRotation *= Quaternion.Euler(nod * .35f, glance * .25f, 0);
            if (head != null)
                head.localRotation *= Quaternion.Euler(nod, glance, Mathf.Sin(time * .29f) * .35f);
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                if (child.name.Equals(name, StringComparison.OrdinalIgnoreCase))
                    return child;
            return null;
        }
    }
}
