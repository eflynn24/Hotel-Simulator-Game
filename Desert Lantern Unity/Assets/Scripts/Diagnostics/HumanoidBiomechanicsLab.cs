#if UNITY_EDITOR
using System;
using System.IO;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Animations.Rigging;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace DesertLantern
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public sealed class HumanoidBiomechanicsLab : MonoBehaviour
    {
        public enum ReviewStage { BindPose, AvatarPose, MotionOnly, TwoBoneFootIK, MovementController }
        public enum Exercise { Idle, Walk, Run, Turn, StairsUp, StairsDown, Reach, Sit, Drive, Door, Grip, Pinch, Type, Carry }
        public enum View { Front, Side, Rear, ThreeQuarter }
        public enum Framing { FullBody, UpperBody, Hands }

        [SerializeField] private AnimationClip idle, walk, run;
        [SerializeField] private GameObject candidate;
        [SerializeField] private GameObject stairFixture, seatFixture, reachFixture;
        [SerializeField] private Vector3 seatOrigin = new(0, -.02f, .13f);
        [SerializeField] private Vector3 handlePosition = new(.31f, 1.04f, .44f);
        [SerializeField] private ReviewStage stage = ReviewStage.MovementController;
        [SerializeField] private Exercise exercise = Exercise.Idle;
        [SerializeField] private View view = View.Side;
        [SerializeField] private Framing framing;
        [SerializeField] private bool correctiveShapes = true;
        [SerializeField] private bool showSkeleton = true;
        [SerializeField, Range(.1f, 1)] private float playback = 1;

        private const float StairX = -4;
        private Camera cameraRig;
        private Animator animator, referenceAnimator;
        private CharacterPresentationDriver presentation;
        private MotelWalker walker;
        private PlayerCar sedan;
        private GameObject fixture;
        private RigBuilder builder;
        private TwoBoneIKConstraint[] footRigs;
        private PlayableGraph clipGraph;
        private ReviewStage currentStage;
        private Exercise currentExercise;
        private float start;
        private bool initialized, acted;
        private Material overlay;
        private string captureDirectory;
        private string motionDirectory;
        private int captureFrame;
        private bool fitReview;
        private Texture2D pixels;
        private RenderTexture buffer;

        private static readonly HumanBodyBones[][] Bones =
        {
            new[] { HumanBodyBones.Head, HumanBodyBones.Neck, HumanBodyBones.Chest, HumanBodyBones.Spine, HumanBodyBones.Hips },
            new[] { HumanBodyBones.Hips, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes },
            new[] { HumanBodyBones.Hips, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, HumanBodyBones.RightToes },
            new[] { HumanBodyBones.Chest, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand,
                HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal },
            new[] { HumanBodyBones.Chest, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                HumanBodyBones.RightMiddleProximal, HumanBodyBones.RightMiddleIntermediate, HumanBodyBones.RightMiddleDistal },
        };

        public void SetClips(AnimationClip idleClip, AnimationClip walkClip, AnimationClip runClip)
            => (idle, walk, run) = (idleClip, walkClip, runClip);

        public void SetFixtures(GameObject stairs, GameObject seat, GameObject handle)
            => (stairFixture, seatFixture, reachFixture) = (stairs, seat, handle);

        private void Start()
        {
            cameraRig = GetComponent<Camera>();
            overlay = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
            overlay.SetInt("_ZTest", (int)CompareFunction.Always);
            overlay.SetInt("_ZWrite", 0);
            captureDirectory = Environment.GetEnvironmentVariable("MOTEL_HUMANOID_CAPTURE");
            if (string.IsNullOrWhiteSpace(captureDirectory))
                return;
            Directory.CreateDirectory(captureDirectory);
            fitReview = Environment.GetEnvironmentVariable("MOTEL_HUMANOID_FIT_REVIEW") == "1";
            if (Environment.GetEnvironmentVariable("MOTEL_HUMANOID_RECORD") == "1")
            {
                motionDirectory = Path.Combine(captureDirectory, "Motion frames");
                Directory.CreateDirectory(motionDirectory);
            }
            Time.captureFramerate = 60;
            cameraRig.enabled = false;
            buffer = new RenderTexture(960, 600, 24);
            pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
            cameraRig.targetTexture = buffer;
        }

        private void Update()
        {
            Time.timeScale = playback;
            if (captureDirectory != null)
                ConfigureCapture();
            if (!initialized || currentStage != stage || currentExercise != exercise)
                ResetActor();
            if (walker != null)
                ExerciseWalker();
            else if (builder != null)
                UpdateFootRig();
        }

        private void ResetActor()
        {
            RemoveActor();
            fixture = new GameObject("Biomechanics subject");
            stairFixture.SetActive(exercise == Exercise.StairsUp || exercise == Exercise.StairsDown);
            seatFixture.SetActive(exercise == Exercise.Sit);
            reachFixture.SetActive(exercise is Exercise.Reach or Exercise.Door or Exercise.Grip);
            currentStage = stage;
            currentExercise = exercise;
            initialized = true;
            start = Time.time;
            acted = false;
            if (stage == ReviewStage.MovementController)
            {
                Vector3 position = exercise switch
                {
                    Exercise.StairsUp => new Vector3(StairX, 0, -.65f),
                    Exercise.StairsDown => new Vector3(StairX, .72f, 2.50f),
                    _ => Vector3.zero
                };
                walker = new MotelWalker(fixture.transform, "Caretaker", position, candidate);
                animator = fixture.GetComponentInChildren<Animator>();
                presentation = animator.GetComponent<CharacterPresentationDriver>();
                if (exercise == Exercise.StairsDown)
                    walker.SetHeading(Quaternion.Euler(0, 180, 0));
                if (exercise == Exercise.Drive)
                {
                    var car = new GameObject("Driver cabin");
                    car.transform.SetParent(fixture.transform);
                    car.transform.position = Vector3.right * 1.8f;
                    var visual = new MotelSedanVisual(car.transform, new Color(.28f, .45f, .52f), .91f);
                    sedan = car.AddComponent<PlayerCar>();
                    sedan.Initialize(visual, null, VehicleProfile.Sedan(.91f), "Biomechanics sedan");
                    sedan.Paused = true;
                    walker.Warp(sedan.Doorway);
                }
                return;
            }

            var model = Instantiate(candidate != null ? candidate : MotelWalker.LoadCharacter("Caretaker"), fixture.transform);
            animator = model.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.applyRootMotion = false;
            if (stage == ReviewStage.BindPose)
                return;
            if (stage == ReviewStage.AvatarPose)
            {
                // The configured Avatar's stored reference is the authoritative
                // editor pose. Sample it without a clip, controller, or rig.
                var source = new System.Collections.Generic.Dictionary<string, SkeletonBone>(StringComparer.Ordinal);
                foreach (SkeletonBone bone in animator.avatar.humanDescription.skeleton)
                    source[bone.name] = bone;
                foreach (Transform joint in model.GetComponentsInChildren<Transform>(true))
                {
                    if (!source.TryGetValue(joint.name, out SkeletonBone bone))
                        continue;
                    joint.SetLocalPositionAndRotation(bone.position, bone.rotation);
                }
                foreach (HumanBone bone in animator.avatar.humanDescription.human)
                    if (bone.humanName == "LeftLowerLeg" || bone.humanName == "LeftLowerArm")
                        Debug.Log($"AVATAR_LIMIT {bone.humanName} defaults={bone.limit.useDefaultValues} " +
                            $"range={bone.limit.min:F1} to {bone.limit.max:F1}");
                return;
            }

            AnimationClip clip = exercise == Exercise.Walk ? walk : exercise == Exercise.Run ? run : idle;
            clipGraph = PlayableGraph.Create("Independent humanoid motion");
            clipGraph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
            var motion = AnimationClipPlayable.Create(clipGraph, clip);
            motion.SetApplyFootIK(false);
            motion.SetApplyPlayableIK(false);
            AnimationPlayableOutput.Create(clipGraph, "Humanoid recording", animator).SetSourcePlayable(motion);
            if (stage == ReviewStage.TwoBoneFootIK)
            {
                // Keep an untouched sample of the clip for contact detection.
                // Reading the already solved ankle would trap a swinging foot.
                var reference = Instantiate(candidate != null ? candidate : MotelWalker.LoadCharacter("Caretaker"), fixture.transform);
                referenceAnimator = reference.GetComponent<Animator>();
                referenceAnimator.applyRootMotion = false;
                referenceAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                foreach (Renderer renderer in reference.GetComponentsInChildren<Renderer>())
                    renderer.forceRenderingOff = true;
                var referenceMotion = AnimationClipPlayable.Create(clipGraph, clip);
                AnimationPlayableOutput.Create(clipGraph, "Unconstrained gait sample", referenceAnimator)
                    .SetSourcePlayable(referenceMotion);
                BuildRig();
            }
            clipGraph.Play();
        }

        private void BuildRig()
        {
            builder = animator.gameObject.AddComponent<RigBuilder>();
            builder.enabled = false;
            var rigObject = new GameObject("Anatomical foot test");
            rigObject.transform.SetParent(animator.transform, false);
            var rig = rigObject.AddComponent<Rig>();
            footRigs = new[] { Leg("Left", true), Leg("Right", false) };
            builder.layers.Add(new RigLayer(rig));
            builder.Build(clipGraph);
            builder.SyncLayers();

            TwoBoneIKConstraint Leg(string side, bool left)
            {
                var chain = new GameObject(side + " leg two bone solver");
                chain.transform.SetParent(rigObject.transform, false);
                var ik = chain.AddComponent<TwoBoneIKConstraint>();
                var data = ik.data;
                data.root = Joint(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                data.mid = Joint(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                data.tip = Joint(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                data.target = new GameObject("Ankle target").transform;
                data.target.SetParent(chain.transform, false);
                data.hint = new GameObject("Forward knee hint").transform;
                data.hint.SetParent(chain.transform, false);
                data.target.position = data.tip.position;
                data.targetPositionWeight = 1;
                data.targetRotationWeight = 0;
                data.hintWeight = 1;
                ik.data = data;
                ik.weight = 0;
                return ik;
            }
        }

        private void UpdateFootRig()
        {
            foreach (var ik in footRigs)
            {
                var data = ik.data;
                bool left = ik == footRigs[0];
                float sole = left ? animator.leftFeetBottomHeight : animator.rightFeetBottomHeight;
                Vector3 foot = referenceAnimator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
                Vector3 hip = referenceAnimator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position;
                data.target.position = new Vector3(foot.x, sole, foot.z);
                data.hint.position = HumanoidContactGeometry.KneeHint(hip, data.target.position,
                    animator.transform.forward, (hip - foot).magnitude);
                ik.weight = Mathf.InverseLerp(.11f, .025f, foot.y - sole);
            }
            builder.SyncLayers();
        }

        private void ExerciseWalker()
        {
            float elapsed = Time.time - start;
            presentation.UseCorrectives = correctiveShapes;
            Vector3 velocity = exercise switch
            {
                Exercise.Walk => Vector3.forward * MotelWalker.WalkSpeed,
                Exercise.Run => Vector3.forward * MotelWalker.RunSpeed,
                Exercise.StairsUp => Vector3.forward * MotelWalker.WalkSpeed,
                Exercise.StairsDown => Vector3.back * MotelWalker.WalkSpeed,
                _ => Vector3.zero
            };
            if (velocity != Vector3.zero && (walker.Position.z > 8 || walker.Position.z < -4))
                walker.Warp(Vector3.zero);
            if (exercise == Exercise.Turn)
                walker.Face(walker.Position + (elapsed % 4 < 2 ? Vector3.right : Vector3.forward), Time.deltaTime);
            if (!acted && elapsed >= .35f)
            {
                acted = true;
                switch (exercise)
                {
                    case Exercise.Reach: walker.ReachFor(handlePosition, 1.9f); break;
                    case Exercise.Door: walker.ReachFor(handlePosition, 1.9f, pose: HandPose.Door); break;
                    case Exercise.Grip: walker.ReachFor(handlePosition, 1.9f, pose: HandPose.Grip); break;
                    case Exercise.Pinch: walker.ReachFor(handlePosition, 1.9f, pose: HandPose.Pinch); break;
                    case Exercise.Type: walker.ReachFor(handlePosition, 1.9f, .023f, HandPose.Type); break;
                    case Exercise.Carry: walker.Carry(true); break;
                }
                if (exercise == Exercise.Sit)
                    walker.Sit(seatOrigin);
                if (exercise == Exercise.Drive)
                    walker.BeginBoarding();
            }
            if (exercise == Exercise.Drive && acted)
                walker.SetVehiclePose(sedan, Time.deltaTime);
            else
                walker.Move(velocity, Time.deltaTime);
        }

        private Transform Joint(HumanBodyBones bone) => animator.GetBoneTransform(bone);

        private void LateUpdate()
        {
            if (!initialized)
                return;
            Vector3 subject = walker?.Position ?? fixture.transform.position;
            Vector3 heading = walker != null ? walker.Orientation * Vector3.forward : Vector3.forward;
            if (exercise == Exercise.Sit)
                heading = Vector3.right;
            Vector3 side = Vector3.Cross(Vector3.up, heading);
            Vector3 offset = view == View.Front ? heading : view == View.Rear ? -heading : view == View.ThreeQuarter ? (heading + side).normalized : side;
            Vector3 focus = subject + Vector3.up * .88f;
            cameraRig.orthographicSize = exercise == Exercise.Drive ? 1.58f : 1.12f;
            if (framing == Framing.UpperBody)
            {
                focus = Joint(HumanBodyBones.Chest).position - Vector3.up * .18f;
                cameraRig.orthographicSize = .56f;
            }
            else if (framing == Framing.Hands)
            {
                focus = Joint(HumanBodyBones.RightHand).position + heading * .035f;
                cameraRig.orthographicSize = .24f;
            }
            Vector3 from = focus + offset * 3.5f + Vector3.up * .27f;
            cameraRig.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
            if (captureDirectory != null)
                Capture();
        }

        private void OnPostRender()
        {
            if (!showSkeleton || animator == null || overlay == null || !overlay.SetPass(0))
                return;
            GL.Begin(GL.LINES);
            for (int chain = 0; chain < Bones.Length; chain++)
            {
                GL.Color(chain == 1 || chain == 3 ? new Color(.29f, .92f, 1) : new Color(1, .74f, .34f));
                for (int link = 1; link < Bones[chain].Length; link++)
                {
                    Transform first = Joint(Bones[chain][link - 1]);
                    Transform next = Joint(Bones[chain][link]);
                    if (first == null || next == null) continue;
                    GL.Vertex(first.position);
                    GL.Vertex(next.position);
                }
            }
            GL.End();
        }

        private void ConfigureCapture()
        {
            // Six uninterrupted motion takes, with the first half of each take
            // reserved for gait transitions and the second half for recording.
            int take = captureFrame / 108;
            if (fitReview && take < 13)
            {
                if (captureFrame % 108 == 0)
                    initialized = false;
                stage = take == 11 ? ReviewStage.BindPose : take == 12 ? ReviewStage.MotionOnly : ReviewStage.MovementController;
                exercise = take switch
                {
                    4 => Exercise.Walk, 5 => Exercise.Run, 6 => Exercise.Reach,
                    7 => Exercise.Grip, 8 => Exercise.Drive, _ => Exercise.Idle
                };
                view = take < 4 ? (View)take : View.Side;
                showSkeleton = false;
                framing = Framing.FullBody;
                return;
            }
            if (take >= (fitReview ? 13 : 26))
            {
                Debug.Log("BIOMECHANICS_PLAY_REVIEW_COMPLETE");
                UnityEditor.EditorApplication.Exit(0);
                return;
            }
            stage = take switch
            {
                13 => ReviewStage.BindPose,
                14 => ReviewStage.AvatarPose,
                15 => ReviewStage.MotionOnly,
                16 => ReviewStage.TwoBoneFootIK,
                _ => ReviewStage.MovementController,
            };
            if (captureFrame % 108 == 0)
                initialized = false;
            view = take < 6 ? (View)(take % 3) : take is 6 or 13 or 14 or 22 ? View.Front :
                take == 23 ? View.Rear : View.Side;
            exercise = take switch
            {
                < 3 => Exercise.Walk,
                < 6 => Exercise.Run,
                6 => Exercise.Idle,
                7 => Exercise.Turn,
                8 => Exercise.StairsUp,
                9 => Exercise.Reach,
                10 => Exercise.Drive,
                11 => Exercise.StairsDown,
                12 => Exercise.Sit,
                15 or 16 => Exercise.Walk,
                17 => Exercise.Door,
                18 => Exercise.Grip,
                19 => Exercise.Pinch,
                20 => Exercise.Type,
                21 => Exercise.Carry,
                24 or 25 => Exercise.Reach,
                _ => Exercise.Idle,
            };
            framing = take is >= 17 and <= 21 ? Framing.Hands : take >= 22 ? Framing.UpperBody : Framing.FullBody;
            correctiveShapes = take != 25;
            showSkeleton = (take < 6 || take >= 13) && Environment.GetEnvironmentVariable("MOTEL_HUMANOID_NO_SKELETON") == null;
        }

        private void Capture()
        {
            int frame = captureFrame++;
            int take = frame / 108;
            int sample = frame % 108 - 32;
            if (fitReview)
            {
                if (sample == 45)
                {
                    if (take is 9 or 10)
                    {
                        bool left = take == 9;
                        Vector3 hand = Joint(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand).position;
                        Vector3 tip = Joint(left ? HumanBodyBones.LeftMiddleDistal : HumanBodyBones.RightMiddleDistal).position;
                        Vector3 focus = Vector3.Lerp(hand, tip, .58f);
                        Vector3 from = focus + animator.transform.right * (left ? -2 : 2) + animator.transform.forward * .9f;
                        cameraRig.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
                        cameraRig.orthographicSize = .15f;
                    }
                    string fitName = take switch
                    {
                        9 => "Idle-LeftHand", 10 => "Idle-RightHand", 11 => "Bind-Side", 12 => "ClipOnly-Side",
                        _ => $"{exercise}-{view}"
                    };
                    CaptureImage(fitName + ".jpg");
                    Debug.Log($"FIT_REVIEW {fitName} left={LegMetric(true)} right={LegMetric(false)}");
                }
                if (motionDirectory != null && take is >= 4 and <= 8 && frame % 3 == 0)
                    CaptureImage(Path.Combine("Motion frames", $"{exercise}-{frame % 108:D3}.jpg"));
                return;
            }
            bool record = motionDirectory != null && currentStage == ReviewStage.MovementController &&
                frame % 2 == 0;
            if (record)
                CaptureImage(Path.Combine("Motion frames", $"{take:D2}-{frame % 108 / 2:D4}.jpg"));
            if (sample < 0 || (take >= 6 && sample != (take == 8 ? 18 : take == 11 ? 32 : 58)))
                return;
            string name = take < 6 ? $"{exercise}-{view}-{sample:D4}.jpg" :
                take is >= 13 and <= 16 ? $"{stage}-{view}.jpg" :
                take >= 24 ? $"Correctives-{(correctiveShapes ? "on" : "off")}.jpg" :
                take >= 22 ? $"Torso-{view}.jpg" : $"{exercise}-{view}.jpg";
            CaptureImage(name);
            if (take == 6)
            {
                Vector3 focus = Joint(HumanBodyBones.Head).position + Vector3.up * .01f;
                Vector3 from = focus + new Vector3(.45f, .07f, 2.3f);
                cameraRig.transform.SetPositionAndRotation(from, Quaternion.LookRotation(focus - from));
                cameraRig.orthographicSize = .33f;
                CaptureImage("Portrait.jpg");
            }
            if (sample % 15 == 0 || take >= 6)
                Debug.Log($"BIOMECHANICS {stage} {exercise} {view} {sample} " +
                    $"root={(walker?.Position ?? animator.transform.position):F3} left={LegMetric(true)} right={LegMetric(false)}");
        }

        private void CaptureImage(string name)
        {
            cameraRig.Render();
            RenderTexture.active = buffer;
            pixels.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes(Path.Combine(captureDirectory, name), pixels.EncodeToJPG(93));
        }

        private string LegMetric(bool left)
        {
            Vector3 hip = Joint(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg).position;
            Vector3 knee = Joint(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg).position;
            Vector3 foot = Joint(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot).position;
            Vector3 forward = Vector3.ProjectOnPlane(animator.transform.forward, (foot - hip).normalized).normalized;
            return $"{Vector3.Dot(knee - hip, forward):F3}/{Vector3.Angle(knee - hip, foot - knee):F1}/{foot.y:F3}";
        }

        private void RemoveActor()
        {
            if (clipGraph.IsValid())
                clipGraph.Destroy();
            if (builder != null)
                builder.Clear();
            walker?.Dispose();
            walker = null;
            builder = null;
            footRigs = null;
            referenceAnimator = null;
            if (fixture != null)
            {
                fixture.SetActive(false);
                Destroy(fixture);
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1;
            Time.captureFramerate = 0;
            RemoveActor();
            if (buffer != null) Destroy(buffer);
            if (pixels != null) Destroy(pixels);
            if (overlay != null) Destroy(overlay);
        }
    }
}
#endif
