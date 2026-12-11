using UnityEngine;

namespace DesertLantern
{
    internal sealed class CharacterPresentationDriver : MonoBehaviour
    {
        private const int GroundMask = (1 << MotelWorld.GroundLayer) | 1;
        private Animator animator;
        private Transform hips, leftThigh, rightThigh, leftToes, rightToes;
        private float leftReach, rightReach, pelvisDrop;
        private FootContact leftFoot, rightFoot;

        private struct FootContact
        {
            public bool Planted;
            public Vector3 Anchor;
            public Vector3 PreviousLocalPosition;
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
            leftToes = animator.GetBoneTransform(HumanBodyBones.LeftToes);
            rightToes = animator.GetBoneTransform(HumanBodyBones.RightToes);
            leftReach = LegLength(leftThigh, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot);
            rightReach = LegLength(rightThigh, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot);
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
                leftThigh, leftToes, leftReach, ref leftFoot);
            float rightDrop = PlantFoot(AvatarIKGoal.RightFoot, animator.rightFeetBottomHeight, standing,
                rightThigh, rightToes, rightReach, ref rightFoot);
            float drop = Mathf.Clamp(Mathf.Max(leftDrop, rightDrop), 0, .23f);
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
                SetTarget(AvatarIKGoal.LeftFoot, Vehicle.LeftFootrest, contact);
                SetTarget(AvatarIKGoal.RightFoot, Vehicle.RightPedal, contact);
                animator.SetLookAtWeight(0);
                return;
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

        private float PlantFoot(AvatarIKGoal goal, float sole, float standing,
            Transform thigh, Transform toes, float reach, ref FootContact state)
        {
            animator.SetIKPositionWeight(goal, 0);
            animator.SetIKRotationWeight(goal, 0);
            if (standing < .01f)
            {
                state = default;
                return 0;
            }

            Vector3 foot = animator.GetIKPosition(goal);
            Vector3 local = transform.InverseTransformPoint(foot);
            bool swingingForward = state.Sampled && local.z > state.PreviousLocalPosition.z + .002f;
            state.PreviousLocalPosition = local;
            state.Sampled = true;
            if (!Physics.Raycast(foot + Vector3.up * .29f, Vector3.down, out RaycastHit contact,
                .59f, GroundMask, QueryTriggerInteraction.Ignore) || contact.normal.y < .65f)
            {
                state.Planted = false;
                state.Weight = 0;
                return 0;
            }

            bool stairs = contact.collider.name == "Stair walking surface";
            Vector3 normal = stairs ? Vector3.up : contact.normal;
            float floor = stairs ? MotelWorld.StairTreadHeight(foot.z) : contact.point.y;
            float ankle = floor + sole;
            float clearance = foot.y - ankle;
            // Follow a planted foot in world space only while the clip is in its stance phase.
            float range = stairs ? .23f : .15f;
            float movingContact = Mathf.InverseLerp(range, .033f, clearance);
            float weight = standing * Mathf.Lerp(1, movingContact, Mathf.InverseLerp(.08f, .75f, Speed));
            if (Speed > .4f && !stairs && !swingingForward && clearance < .042f)
            {
                if (!state.Planted || (state.Anchor - foot).sqrMagnitude > .17f * .17f)
                    state.Anchor = new Vector3(foot.x, ankle, foot.z);
                state.Planted = true;
            }
            else
                state.Planted = false;

            state.Weight = Mathf.MoveTowards(state.Weight, weight, Time.deltaTime * 20f);
            Vector3 target = state.Planted ? state.Anchor : new Vector3(foot.x, ankle, foot.z);
            SetTarget(goal, target, state.Weight);
            animator.SetIKRotationWeight(goal, state.Weight * .75f);
            Quaternion rotation = animator.GetIKRotation(goal);
            if (toes != null)
            {
                Vector3 footDirection = toes.position - foot;
                Vector3 level = Vector3.ProjectOnPlane(footDirection, normal);
                if (level.sqrMagnitude > .0001f)
                    rotation = Quaternion.FromToRotation(footDirection, level) * rotation;
            }
            animator.SetIKRotation(goal, rotation);

            // Move the hips inside the leg's reach before IK solves the knee and ankle.
            Vector3 fromHip = target - thigh.position;
            float lateral = fromHip.x * fromHip.x + fromHip.z * fromHip.z;
            float verticalReach = Mathf.Sqrt(Mathf.Max(0, reach * reach * .996f - lateral));
            return Mathf.Max(0, -fromHip.y - verticalReach) * state.Weight;
        }
    }
}
