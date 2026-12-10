using UnityEngine;

namespace DesertLantern
{
    internal sealed class CharacterPresentationDriver : MonoBehaviour
    {
        private const int GroundMask = (1 << MotelWorld.GroundLayer) | 1;
        private Animator animator;
        private Vector3 reachPoint;
        private float reachTime, reachDuration, reachSweep, phase;

        public float Speed { get; set; }
        public float Seated { get; set; }
        public bool Carrying { get; set; }
        public Vector3? LookTarget { get; set; }

        public void Initialize(Animator body, float offset)
        {
            animator = body;
            phase = offset * Mathf.PI * 2f;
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
        }

        private void OnAnimatorIK(int layer)
        {
            if (animator == null)
                return;
            float standing = 1 - Mathf.SmoothStep(0f, 1f, Seated);
            PlantFoot(AvatarIKGoal.LeftFoot, animator.leftFeetBottomHeight, standing);
            PlantFoot(AvatarIKGoal.RightFoot, animator.rightFeetBottomHeight, standing);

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

        private void PlantFoot(AvatarIKGoal goal, float sole, float standing)
        {
            animator.SetIKPositionWeight(goal, 0);
            animator.SetIKRotationWeight(goal, 0);
            if (standing < .01f)
                return;
            Vector3 foot = animator.GetIKPosition(goal);
            if (!Physics.Raycast(foot + Vector3.up * .26f, Vector3.down, out RaycastHit contact,
                .56f, GroundMask, QueryTriggerInteraction.Ignore) || contact.normal.y < .65f)
                return;

            bool stairs = contact.collider.name == "Stair walking surface";
            float floor = stairs ? MotelWorld.StairTreadHeight(foot.z) : contact.point.y;
            float height = floor + sole;
            float clearance = foot.y - height;
            // A foot already lifted by the clip should keep its swing through the air.
            float weight = standing * Mathf.InverseLerp(.14f, .018f, clearance);
            foot.y += Mathf.Clamp(height - foot.y, -.14f, .22f);
            animator.SetIKPositionWeight(goal, weight);
            animator.SetIKRotationWeight(goal, weight * .65f);
            animator.SetIKPosition(goal, foot);
            animator.SetIKRotation(goal, Quaternion.FromToRotation(Vector3.up, stairs ? Vector3.up : contact.normal) * animator.GetIKRotation(goal));
        }
    }
}
