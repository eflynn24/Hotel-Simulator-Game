using UnityEngine;

namespace DesertLantern
{
    internal sealed class CaretakerCorrectives
    {
        private readonly SkinnedMeshRenderer mesh;
        private readonly Transform torso, pelvis;
        private readonly Arm left, right;
        private readonly int chest, waist;
        public bool Available => mesh != null;

        private readonly struct Arm
        {
            public readonly Transform Shoulder, Elbow, Wrist, Finger;
            public readonly int ShoulderShape, ElbowShape, WristShape, WristExtension;
            public readonly Vector3 WristHinge;

            public Arm(Animator animator, Mesh mesh, bool left)
            {
                string side = left ? "Left" : "Right";
                Shoulder = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm);
                Elbow = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm);
                Wrist = animator.GetBoneTransform(left ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                Finger = animator.GetBoneTransform(left ? HumanBodyBones.LeftMiddleProximal : HumanBodyBones.RightMiddleProximal);
                WristHinge = Elbow.InverseTransformDirection(Vector3.Cross(
                    Finger.position - Wrist.position, -animator.transform.up).normalized);
                ShoulderShape = mesh.GetBlendShapeIndex(side + "Shoulder");
                ElbowShape = mesh.GetBlendShapeIndex(side + "Elbow");
                WristShape = mesh.GetBlendShapeIndex(side + "Wrist");
                WristExtension = mesh.GetBlendShapeIndex(side + "WristExtension");
            }
        }

        public CaretakerCorrectives(Animator animator)
        {
            foreach (var candidate in animator.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (candidate.sharedMesh.GetBlendShapeIndex("ChestReach") >= 0)
                {
                    mesh = candidate;
                    break;
                }
            }
            if (mesh == null)
                return;
            torso = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            if (torso == null)
                torso = animator.GetBoneTransform(HumanBodyBones.Chest);
            pelvis = animator.GetBoneTransform(HumanBodyBones.Hips);
            left = new Arm(animator, mesh.sharedMesh, true);
            right = new Arm(animator, mesh.sharedMesh, false);
            chest = mesh.sharedMesh.GetBlendShapeIndex("ChestReach");
            waist = mesh.sharedMesh.GetBlendShapeIndex("WaistSeated");
        }

        public void Apply(float seated, bool enabled)
        {
            if (mesh == null)
                return;
            float forwardReach = Mathf.Max(Apply(left, enabled), Apply(right, enabled));
            float spineFlex = Vector3.Angle(pelvis.up, torso.up);
            Write(chest, enabled ? forwardReach * .53f + Amount(7, 25, spineFlex) * .47f : 0);
            Write(waist, enabled ? Mathf.Max(seated * .83f, Amount(8, 26, spineFlex)) : 0);
        }

        private float Apply(Arm arm, bool enabled)
        {
            Vector3 upper = arm.Elbow.position - arm.Shoulder.position;
            Vector3 lower = arm.Wrist.position - arm.Elbow.position;
            Vector3 palm = arm.Finger.position - arm.Wrist.position;
            float reach = enabled ? Amount(.14f, .78f, Vector3.Dot(upper.normalized, torso.forward)) : 0;
            float elbow = enabled ? Amount(14, 86, Vector3.Angle(upper, lower)) : 0;
            Vector3 hinge = arm.Elbow.TransformDirection(arm.WristHinge);
            float bend = Vector3.SignedAngle(Vector3.ProjectOnPlane(lower, hinge),
                Vector3.ProjectOnPlane(palm, hinge), hinge);
            Write(arm.ShoulderShape, reach);
            Write(arm.ElbowShape, elbow);
            Write(arm.WristShape, enabled ? Amount(10, 46, bend) : 0);
            Write(arm.WristExtension, enabled ? Amount(10, 46, -bend) : 0);
            return reach;
        }

        private static float Amount(float start, float end, float value) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, value));

        private void Write(int index, float amount)
        {
            if (index >= 0)
                mesh.SetBlendShapeWeight(index, amount * 100);
        }
    }
}
