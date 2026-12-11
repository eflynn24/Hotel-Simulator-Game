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

        private struct FootContact
        {
            public bool Planted;
            public Vector3 Anchor;
            public Vector3 PreviousLocalPosition;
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
            phase = offset * Mathf.PI * 2f;
        }

        private float LegLength(Transform thigh, HumanBodyBones kneeBone, HumanBodyBones footBone)
        {
            Transform knee = animator.GetBoneTransform(kneeBone);
            Transform foot = animator.GetBoneTransform(footBone);
            return Vector3.Distance(thigh.position, knee.position) + Vector3.Distance(knee.position, foot.position);
        }

        public void ReachFor(Vector3 point, float duration, float sweep)
        {
            reachPoint = point;
            reachDuration = duration;
            reachTime = Time.time;
            reachSweep = sweep;
        }

        public void ResetTargets()
        {
            reachDuration = 0;
            LookTarget = null;
            leftFoot = rightFoot = default;
            pelvisDrop = 0;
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

            if (Vehicle != null)
            {
                float contact = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.64f, 1, Seated));
                // Lean the torso back from the hip while following the cabin pose.
                Quaternion lean = Quaternion.AngleAxis(11f * contact, Vehicle.Heading * Vector3.right);
                Vector3 center = animator.bodyPosition;
                Vector3 leanedHip = center + lean * (hips.position - center);
                animator.bodyRotation = lean * animator.bodyRotation;
                animator.bodyPosition = center + (Vehicle.HipTarget - leanedHip) * contact;
                SetTarget(AvatarIKGoal.LeftHand, Vehicle.SteeringGrip(true), contact);
                SetTarget(AvatarIKGoal.RightHand, Vehicle.SteeringGrip(false), contact);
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

            animator.SetIKPositionWeight(AvatarIKGoal.LeftHand, 0);
            float progress = reachDuration > 0 ? (Time.time - reachTime) / reachDuration : 1f;
            float reach = Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress)) * standing *
                Mathf.Clamp01(1 - Speed / MotelWalker.WalkSpeed);
            Vector3 hand = reachPoint + transform.right * (Mathf.Sin(progress * Mathf.PI * 4f) * reachSweep);
            float handWeight = reach;
            if (reach < .01f && Carrying)
            {
                hand = transform.TransformPoint(.31f, .79f, .14f);
                handWeight = .80f * standing;
            }
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand, handWeight);
            if (handWeight > .001f)
                animator.SetIKPosition(AvatarIKGoal.RightHand, hand);

            float glance = Mathf.Sin(Time.time * .72f + phase);
            Vector3 idleLook = transform.TransformPoint(glance * .19f, 1.58f, 2.5f);
            animator.SetLookAtPosition(LookTarget ?? idleLook);
            animator.SetLookAtWeight(LookTarget.HasValue ? .58f : .14f, .15f, .75f, .55f, .62f);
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
            bool headingChanged = state.Sampled && Vector3.Dot(transform.forward, state.PreviousDirection) < .997f;
            state.PreviousLocalPosition = local;
            state.PreviousDirection = transform.forward;
            state.Sampled = true;
            if (!Physics.Raycast(foot + Vector3.up * .22f, Vector3.down, out RaycastHit contact,
                .49f, GroundMask, QueryTriggerInteraction.Ignore) || contact.normal.y < .65f)
            {
                state.Planted = false;
                state.Weight = 0;
                return 0;
            }

            bool stairs = contact.collider.name == "Stair walking surface";
            float floor = stairs ? MotelWorld.StairTreadHeight(foot.z) : contact.point.y;
            float ankle = floor + sole;
            if (stairs && toe != null)
            {
                // When the ball crosses a riser first, compute the ankle
                // height from the current boot pitch and its bind sole plane.
                float toeFloor = MotelWorld.StairTreadHeight(toe.position.z);
                if (toeFloor > floor)
                    ankle = Mathf.Max(ankle, foot.y + toeFloor + toeRestHeight - toe.position.y);
            }
            float clearance = foot.y - ankle;
            Vector3 target = new Vector3(foot.x, ankle, foot.z);
            bool moving = Speed > .25f;
            bool stance = localVelocity.z < .15f && localVelocity.y < .30f;
            bool support = !moving || stance || clearance < 0;
            float contactRange = stairs ? .17f : .095f;
            float weight = support ? standing * Mathf.InverseLerp(contactRange, .025f, clearance) : 0;

            // Use the recorded swing and toe-off to release an anchor before
            // the character reaches extension. Recast on turns or stairs.
            bool canAnchor = moving && !stairs && !headingChanged && stance && clearance < .045f;
            if (canAnchor)
            {
                if (!state.Planted)
                    state.Anchor = target;
                state.Planted = (state.Anchor - target).sqrMagnitude < .11f * .11f;
            }
            else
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
