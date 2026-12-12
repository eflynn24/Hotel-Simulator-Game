using UnityEngine;

namespace DesertLantern
{
    internal sealed class CharacterPresentationDriver : MonoBehaviour
    {
        private const int GroundMask = (1 << MotelWorld.GroundLayer) | 1;
        private Animator animator;
        private Transform hips, leftThigh, rightThigh;
        private Transform leftToe, rightToe;
        private float leftToeRestHeight, rightToeRestHeight;
        // Small reach correction absorbs the difference between the capsule's
        // support plane and the rendered ankle. Stairs are solved per tread.
        private const float MaxPelvisDrop = .065f;
        private float leftReach, rightReach, pelvisDrop;
        private FootContact leftFoot, rightFoot;
        private HandContact leftHand, rightHand;
        private HumanoidHandPoses leftFingers, rightFingers;
        private CaretakerCorrectives correctives;
        private HandPose reachPose, activePose;
        private float poseWeight, closure;

        private struct HandContact
        {
            public Transform Wrist;
            public Quaternion PalmFrame;
            public float PalmLength;
        }

        private struct FootContact
        {
            public bool Planted;
            public Vector3 Anchor;
            public Vector3 PreviousLocalPosition;
            public Vector3 PreviousWorldPosition;
            public Vector3 PreviousDirection;
            public bool Sampled;
            public float Weight;
        }
        private Vector3 reachPoint;
        private float reachTime, reachDuration, reachSweep, phase;

        public float Speed { get; set; }
        public float Seated { get; set; }
        public bool Grounded { get; set; } = true;
        public PlayerCar Vehicle { get; set; }
        public bool Carrying { get; set; }
        public Vector3? LookTarget { get; set; }
        public bool UseCorrectives { get; set; } = true;

        public void Initialize(Animator body, float offset)
        {
            animator = body;
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            leftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            leftReach = LegLength(leftThigh, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            rightReach = LegLength(rightThigh, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
            leftToe = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            rightToe = animator.GetBoneTransform(HumanBodyBones.RightToes);
            leftToeRestHeight = leftToe == null ? 0 : transform.InverseTransformPoint(leftToe.position).y;
            rightToeRestHeight = rightToe == null ? 0 : transform.InverseTransformPoint(rightToe.position).y;
            leftHand = MeasureHand(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal,
                HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftLittleProximal, -1);
            rightHand = MeasureHand(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal,
                HumanBodyBones.RightIndexProximal, HumanBodyBones.RightLittleProximal, 1);
            correctives = new CaretakerCorrectives(animator);
            if (correctives.Available && leftHand.Wrist != null)
                leftFingers = new HumanoidHandPoses(animator, true, leftHand.Wrist.rotation * leftHand.PalmFrame * Vector3.up);
            if (rightHand.Wrist != null)
                rightFingers = new HumanoidHandPoses(animator, false, rightHand.Wrist.rotation * rightHand.PalmFrame * Vector3.up);
            phase = offset * Mathf.PI * 2f;
        }

        private HandContact MeasureHand(HumanBodyBones wristBone, HumanBodyBones middleBone,
            HumanBodyBones indexBone, HumanBodyBones littleBone, float palmSide)
        {
            Transform wrist = animator.GetBoneTransform(wristBone);
            Transform middle = animator.GetBoneTransform(middleBone);
            Transform index = animator.GetBoneTransform(indexBone);
            Transform little = animator.GetBoneTransform(littleBone);
            if (wrist == null || middle == null || index == null || little == null)
                return default;
            Vector3 fingers = middle.position - wrist.position;
            Vector3 palm = Vector3.Cross(fingers, index.position - little.position) * palmSide;
            if (palm.sqrMagnitude < .00000001f)
                return default;
            return new HandContact
            {
                Wrist = wrist,
                PalmFrame = Quaternion.Inverse(wrist.rotation) * Quaternion.LookRotation(fingers, palm),
                PalmLength = fingers.magnitude,
            };
        }

        private float LegLength(Transform thigh, HumanBodyBones kneeBone, HumanBodyBones footBone)
        {
            Transform knee = animator.GetBoneTransform(kneeBone);
            Transform foot = animator.GetBoneTransform(footBone);
            return Vector3.Distance(thigh.position, knee.position) + Vector3.Distance(knee.position, foot.position);
        }

        public void ReachFor(Vector3 point, float duration, float sweep, HandPose pose)
        {
            reachPoint = point;
            reachDuration = duration;
            reachTime = Time.time;
            reachSweep = sweep;
            reachPose = pose;
        }

        public void ResetTargets()
        {
            reachDuration = 0;
            LookTarget = null;
            leftFoot = rightFoot = default;
            pelvisDrop = 0;
            poseWeight = closure = 0;
        }

        private void OnAnimatorIK(int layer)
        {
            if (animator == null)
                return;
            float seated = Mathf.SmoothStep(0f, 1f, Seated);
            float standing = Grounded && Vehicle == null ? 1 - seated : 0;
            float leftDrop = PlantFoot(AvatarIKGoal.LeftFoot, animator.leftFeetBottomHeight, standing,
                AvatarIKHint.LeftKnee, leftThigh, leftReach, leftToe, leftToeRestHeight, ref leftFoot);
            float rightDrop = PlantFoot(AvatarIKGoal.RightFoot, animator.rightFeetBottomHeight, standing,
                AvatarIKHint.RightKnee, rightThigh, rightReach, rightToe, rightToeRestHeight, ref rightFoot);
            float drop = Mathf.Clamp(Mathf.Max(leftDrop, rightDrop), 0, MaxPelvisDrop);
            pelvisDrop = Mathf.Lerp(pelvisDrop, drop, 1 - Mathf.Exp(-Time.deltaTime * 21f));
            if (standing > 0)
                animator.bodyPosition -= Vector3.up * (pelvisDrop * standing);

            ClearHand(AvatarIKGoal.LeftHand, AvatarIKHint.LeftElbow);
            ClearHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow);
            if (Vehicle != null)
            {
                float contact = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, 1, Seated));
                SetFingerPose(HandPose.Drive, contact, 1);
                // Lean the torso back from the hip while following the cabin pose.
                Quaternion lean = Quaternion.AngleAxis(11f * contact, Vehicle.Heading * Vector3.right);
                Vector3 center = animator.bodyPosition;
                Vector3 leanedHip = center + lean * (hips.position - center);
                animator.bodyRotation = lean * animator.bodyRotation;
                animator.bodyPosition = center + (Vehicle.HipTarget - leanedHip) * contact;
                SteerHand(true, leftHand, contact);
                SteerHand(false, rightHand, contact);
                SeatFoot(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, leftThigh, leftReach,
                    Vehicle.LeftFootrest, lean, contact);
                SeatFoot(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, rightThigh, rightReach,
                    Vehicle.RightPedal, lean, contact);
                animator.SetLookAtWeight(0);
                return;
            }

            if (seated > .8f)
            {
                float contact = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.8f, 1, seated));
                RestSeatedFoot(AvatarIKGoal.LeftFoot, AvatarIKHint.LeftKnee, leftThigh,
                    leftReach, animator.leftFeetBottomHeight, contact);
                RestSeatedFoot(AvatarIKGoal.RightFoot, AvatarIKHint.RightKnee, rightThigh,
                    rightReach, animator.rightFeetBottomHeight, contact);
            }

            float progress = reachDuration > 0 ? (Time.time - reachTime) / reachDuration : 1f;
            float reach = Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress)) * standing *
                Mathf.Clamp01(1 - Speed / MotelWalker.WalkSpeed);
            float tap = Mathf.Sin(progress * Mathf.PI * 4f);
            Vector3 hand = reachPoint + transform.right * (tap * reachSweep);
            if (reach > .01f)
            {
                Vector3 towards = Vector3.ProjectOnPlane(hand - transform.position, transform.up);
                Vector3 fingers = (transform.forward * 1.2f + towards.normalized).normalized;
                Vector3 palm = reachPose == HandPose.Door ? -transform.up - transform.right * .78f :
                    -transform.up - transform.right * .45f;
                OrientHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, rightHand,
                    hand - fingers * (rightHand.PalmLength * .65f), fingers,
                    palm, reach, 1);
                SetFingerPose(reachPose, Mathf.SmoothStep(0, 1, reach),
                    reachPose == HandPose.Type ? .5f + .5f * tap : Mathf.InverseLerp(.25f, .93f, reach));
            }
            else if (Carrying && standing > .01f)
            {
                hand = transform.TransformPoint(.31f, .79f, .14f);
                OrientHand(AvatarIKGoal.RightHand, AvatarIKHint.RightElbow, rightHand,
                    hand, -transform.up + transform.forward * .30f, -transform.right, .80f * standing, 1);
                SetFingerPose(HandPose.Carry, standing, 1);
            }
            else
                SetFingerPose(HandPose.Relaxed, 0, 0);

            float glance = Mathf.Sin(Time.time * .72f + phase);
            Vector3 idleLook = transform.TransformPoint(glance * .19f, 1.58f, 2.5f);
            animator.SetLookAtPosition(LookTarget ?? idleLook);
            animator.SetLookAtWeight(LookTarget.HasValue ? .58f : .14f, .15f, .75f, .55f, .62f);
        }

        private void SetFingerPose(HandPose pose, float weight, float contact)
        {
            if (pose != HandPose.Relaxed)
                activePose = pose;
            float blend = 1 - Mathf.Exp(-Time.deltaTime * 17);
            poseWeight = Mathf.Lerp(poseWeight, weight, blend);
            closure = Mathf.Lerp(closure, contact, blend);
        }

        private void LateUpdate()
        {
            if (correctives == null)
                return;
            correctives.Apply(Seated, UseCorrectives);
            if (correctives.Available)
            {
                float walk = Mathf.Clamp01(Speed / MotelWalker.WalkSpeed);
                float run = Mathf.InverseLerp(MotelWalker.WalkSpeed, MotelWalker.RunSpeed, Speed);
                float standing = 1 - Seated;
                leftFingers?.ApplyLocomotion(walk, run, standing);
                rightFingers?.ApplyLocomotion(walk, run, standing);
            }
            if (activePose == HandPose.Drive)
            {
                // The underlying seated clip supplies the closed grip through entry and release.
                leftFingers?.Apply(activePose, poseWeight * .28f, closure);
                if (correctives.Available)
                    rightFingers?.Apply(activePose, poseWeight * .28f, closure);
            }
            else
                rightFingers?.Apply(activePose, poseWeight, closure);
        }

        private void ClearHand(AvatarIKGoal goal, AvatarIKHint elbow)
        {
            animator.SetIKPositionWeight(goal, 0);
            animator.SetIKRotationWeight(goal, 0);
            animator.SetIKHintPositionWeight(elbow, 0);
        }

        private void SteerHand(bool left, HandContact hand, float weight)
        {
            var goal = left ? AvatarIKGoal.LeftHand : AvatarIKGoal.RightHand;
            var elbow = left ? AvatarIKHint.LeftElbow : AvatarIKHint.RightElbow;
            var rim = Vehicle.SteeringGrip(left, out Vector3 radial, out Vector3 forward);
            int side = left ? -1 : 1;
            Vector3 fingers = (forward + transform.up * .52f - transform.right * (side * .34f)).normalized;
            Vector3 wrist = rim - fingers * (hand.PalmLength * .74f) - radial * (hand.PalmLength * .20f);
            OrientHand(goal, elbow, hand, wrist, fingers, -radial, weight, side);
        }

        private void OrientHand(AvatarIKGoal goal, AvatarIKHint elbow, HandContact hand,
            Vector3 wrist, Vector3 fingers, Vector3 palm, float weight, int side)
        {
            if (weight <= .001f)
                return;
            SetTarget(goal, wrist, weight);
            if (hand.Wrist == null)
                return;
            // The imported wrist axes and the Humanoid goal axes differ by avatar.
            Quaternion goalFromWrist = Quaternion.Inverse(hand.Wrist.rotation) * animator.GetIKRotation(goal);
            Quaternion desiredWrist = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(hand.PalmFrame);
            animator.SetIKRotation(goal, desiredWrist * goalFromWrist);
            animator.SetIKRotationWeight(goal, weight);
            Vector3 bend = animator.GetIKHintPosition(elbow);
            bend += (transform.right * (side * .11f) - transform.up * .18f);
            animator.SetIKHintPosition(elbow, bend);
            animator.SetIKHintPositionWeight(elbow, weight);
        }

        private void SetTarget(AvatarIKGoal goal, Vector3 position, float weight)
        {
            animator.SetIKPositionWeight(goal, weight);
            animator.SetIKPosition(goal, position);
        }

        private void RestSeatedFoot(AvatarIKGoal goal, AvatarIKHint hint, Transform thigh,
            float reach, float sole, float weight)
        {
            Vector3 ankle = animator.GetIKPosition(goal);
            if (!Physics.Raycast(ankle + Vector3.up * .08f, Vector3.down, out RaycastHit floor,
                .45f, GroundMask, QueryTriggerInteraction.Ignore) || floor.normal.y < .70f)
                return;

            Vector3 hip = thigh.position;
            float ankleHeight = floor.point.y + sole;
            float vertical = ankleHeight - hip.y;
            float safeReach = reach * .98f;
            if (Mathf.Abs(vertical) >= safeReach)
                return;
            float horizontalReach = Mathf.Sqrt(safeReach * safeReach - vertical * vertical);
            Vector3 horizontal = Vector3.ProjectOnPlane(ankle - hip, Vector3.up);
            Vector3 target = hip + Vector3.ClampMagnitude(horizontal, horizontalReach) + Vector3.up * vertical;
            SetTarget(goal, target, weight);
            animator.SetIKHintPosition(hint, HumanoidContactGeometry.KneeHint(hip, target, Vector3.up, reach));
            animator.SetIKHintPositionWeight(hint, weight);
        }

        private void SeatFoot(AvatarIKGoal goal, AvatarIKHint hint, Transform thigh, float reach,
            Vector3 pedal, Quaternion lean, float weight)
        {
            Vector3 seatedHip = Vehicle.HipTarget + lean * (thigh.position - hips.position);
            // The dashboard target is the pedal surface. Solve the ankle
            // behind it with at least a modest bend in the seated knee.
            Vector3 target = seatedHip + Vector3.ClampMagnitude(pedal - seatedHip, reach * .975f);
            SetTarget(goal, target, weight);
            animator.SetIKHintPosition(hint, HumanoidContactGeometry.KneeHint(seatedHip, target, Vector3.up, reach));
            animator.SetIKHintPositionWeight(hint, weight);
        }

        private float PlantFoot(AvatarIKGoal goal, float sole, float standing,
            AvatarIKHint knee, Transform thigh, float reach, Transform toe, float toeRestHeight,
            ref FootContact state)
        {
            animator.SetIKPositionWeight(goal, 0);
            animator.SetIKRotationWeight(goal, 0);
            animator.SetIKHintPositionWeight(knee, 0);
            if (standing < .01f)
            {
                state = default;
                return 0;
            }

            Vector3 foot = animator.GetIKPosition(goal);
            Vector3 local = transform.InverseTransformPoint(foot);
            float delta = Mathf.Max(Time.deltaTime, .001f);
            Vector3 localVelocity = state.Sampled ? (local - state.PreviousLocalPosition) / delta : Vector3.zero;
            Vector3 worldFootVelocity = state.Sampled ? (foot - state.PreviousWorldPosition) / delta : Vector3.zero;
            bool headingChanged = state.Sampled && Vector3.Dot(transform.forward, state.PreviousDirection) < .997f;
            state.PreviousLocalPosition = local;
            state.PreviousWorldPosition = foot;
            state.PreviousDirection = transform.forward;
            state.Sampled = true;
            if (!Physics.Raycast(foot + Vector3.up * .22f, Vector3.down, out RaycastHit contact,
                .49f, GroundMask, QueryTriggerInteraction.Ignore) || contact.normal.y < .65f)
            {
                state.Planted = false;
                state.Weight = 0;
                return 0;
            }

            bool stairs = contact.collider.name == "Stair walking surface" ||
                contact.collider.name == "Stair tread walking surface";
            // On stairs, the ray hits the actual discrete tread collider. Use
            // that plane for the ankle target instead of projecting onto the
            // old continuous ramp height.
            float floor = contact.point.y;
            float ankle = floor + sole;
            if (stairs && toe != null && Physics.Raycast(toe.position + Vector3.up * .22f,
                Vector3.down, out RaycastHit toeContact, .65f, GroundMask, QueryTriggerInteraction.Ignore))
            {
                // Sample the next physical tread when the ball crosses a riser
                // before the ankle, so the foot clears the step instead of clipping.
                float toeFloor = toeContact.point.y;
                if (toeFloor > floor)
                    ankle = Mathf.Max(ankle, foot.y + toeFloor + toeRestHeight - toe.position.y);
            }
            float clearance = foot.y - ankle;
            Vector3 target = new Vector3(foot.x, ankle, foot.z);
            bool moving = Speed > .25f;
            // A planted foot moves backward relative to the animated pelvis at
            // the same rate the capsule advances. Test the compensated velocity
            // so the swing phase cannot be mistaken for ground contact.
            bool stance = worldFootVelocity.sqrMagnitude < .42f * .42f && Mathf.Abs(localVelocity.y) < .32f;
            bool support = !moving || stance || clearance < 0;
            float contactRange = stairs ? .17f : .095f;
            float weight = support ? standing * Mathf.InverseLerp(contactRange, .025f, clearance) : 0;

            // Use the recorded swing and toe-off to release an anchor before
            // the character reaches extension. Recast on turns or stairs.
            bool canAnchor = moving && !headingChanged && stance && clearance < .065f;
            if (state.Planted && (!moving || headingChanged || !stance || clearance > .12f))
                state.Planted = false;
            if (!state.Planted && canAnchor)
            {
                state.Anchor = target;
                state.Planted = true;
            }
            else if (!state.Planted)
                state.Planted = false;

            state.Weight = Mathf.MoveTowards(state.Weight, weight, delta * (weight > state.Weight ? 18f : 24f));
            if (state.Planted)
                target = state.Anchor;

            // Keep the solution on the forward hemisphere even for a fully
            // extended sampled knee. Leave several degrees before the singularity.
            Vector3 fromHip = target - thigh.position;
            float safeReach = reach * .998f;
            float lateralSquared = fromHip.x * fromHip.x + fromHip.z * fromHip.z;
            float verticalReach = Mathf.Sqrt(Mathf.Max(0, safeReach * safeReach - lateralSquared));
            float requiredDrop = Mathf.Max(0, -fromHip.y - verticalReach);
            if (requiredDrop > MaxPelvisDrop && !stairs)
                state.Weight *= Mathf.InverseLerp(.20f, MaxPelvisDrop, requiredDrop);
            SetTarget(goal, target, state.Weight);
            animator.SetIKHintPosition(knee, HumanoidContactGeometry.KneeHint(thigh.position, target,
                transform.forward, reach));
            animator.SetIKHintPositionWeight(knee, state.Weight);

            // Retain heel strike and toe-off from the capture on flat ground.
            // Ankle orientation is corrected gently on a sloped support plane.
            Vector3 normal = stairs ? Vector3.up : contact.normal;
            if (normal.y < .999f && weight > 0)
            {
                Vector3 slope = Vector3.Cross(Vector3.up, normal);
                float tilt = Mathf.Min(18f, Vector3.Angle(Vector3.up, normal));
                animator.SetIKRotation(goal, Quaternion.AngleAxis(tilt, slope) * animator.GetIKRotation(goal));
                animator.SetIKRotationWeight(goal, state.Weight * .6f);
            }
            return requiredDrop * state.Weight;
        }
    }
}
