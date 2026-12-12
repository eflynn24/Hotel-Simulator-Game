using UnityEngine;

namespace DesertLantern
{
    internal enum HandPose { Relaxed, Reach, Grip, Pinch, Type, Drive, Carry, Door }

    // Flexion values describe the knuckles, middle joints, and fingertips;
    // the rig supplies each joint's local anatomical axis.
    internal sealed class HumanoidHandPoses
    {
        private readonly struct FingerJoint
        {
            public readonly Transform Bone;
            public readonly Quaternion Bind;
            public readonly Vector3 Flex;
            public readonly Quaternion Opposition, RelaxedAlignment;

            public FingerJoint(Transform bone, Transform tip, Vector3 palm, Vector3 middle, bool proximal, bool thumb)
            {
                Bone = bone;
                Bind = bone.localRotation;
                Vector3 along = (tip.position - bone.position).normalized;
                Flex = bone.InverseTransformDirection(Vector3.Cross(along, palm).normalized);
                Vector3 resting = Vector3.Lerp(along, Vector3.ProjectOnPlane(middle, palm).normalized,
                    proximal ? (thumb ? .31f : .16f) : 0f);
                Quaternion alignment = Quaternion.FromToRotation(along, resting.normalized);
                RelaxedAlignment = Quaternion.Inverse(bone.rotation) * alignment * bone.rotation;
                Vector3 opposed = Vector3.Lerp(along, middle, .52f) + palm * .18f;
                Quaternion world = Quaternion.FromToRotation(along, opposed.normalized);
                Opposition = Quaternion.Inverse(bone.rotation) * world * bone.rotation;
                if (!thumb)
                    Opposition = Quaternion.identity;
            }
        }

        private readonly FingerJoint[] joints = new FingerJoint[15];

        public HumanoidHandPoses(Animator animator, bool left, Vector3 palm)
        {
            var first = left ? HumanBodyBones.LeftThumbProximal : HumanBodyBones.RightThumbProximal;
            Transform middle = animator.GetBoneTransform(first + 6);
            Transform middleTip = animator.GetBoneTransform(first + 7);
            if (middle == null || middleTip == null || palm.sqrMagnitude < .001f)
                return;
            Vector3 middleAxis = (middleTip.position - middle.position).normalized;
            for (int i = 0; i < joints.Length; i++)
            {
                var bone = animator.GetBoneTransform(first + i);
                if (bone == null)
                    continue;
                var tip = i % 3 < 2 ? animator.GetBoneTransform(first + i + 1) :
                    bone.childCount > 0 ? bone.GetChild(0) : null;
                if (tip != null)
                    joints[i] = new FingerJoint(bone, tip, palm, middleAxis, i % 3 == 0, i == 0);
            }
        }

        public void ApplyLocomotion(float walk, float run, float weight)
        {
            // The index stays open. Flexion increases modestly toward the little finger.
            Vector3 bend = Vector3.Lerp(new(4, 7, 3), new(7, 11, 4), walk);
            bend = Vector3.Lerp(bend, new(12, 20, 8), run);
            for (int i = 0; i < joints.Length; i++)
            {
                int finger = i / 3;
                int segment = i % 3;
                float angle = finger == 0 ? (segment == 0 ? 0 : 3) :
                    bend[segment] + (finger - 1) * (segment == 1 ? 4 : 2);
                WriteJoint(i, angle, 0, weight, relaxedAlignment: true);
            }
        }

        private void WriteJoint(int index, float angle, float opposition, float weight, bool relaxedAlignment = false)
        {
            FingerJoint joint = joints[index];
            if (joint.Bone == null)
                return;
            Quaternion rotation = Quaternion.AngleAxis(angle, joint.Flex);
            if (relaxedAlignment)
                rotation = joint.RelaxedAlignment * rotation;
            else if (index == 0)
                rotation = Quaternion.Slerp(Quaternion.identity, joint.Opposition, opposition) * rotation;
            joint.Bone.localRotation = Quaternion.Slerp(joint.Bone.localRotation, joint.Bind * rotation, weight);
        }

        public void Apply(HandPose pose, float weight, float contact)
        {
            if (weight < .001f)
                return;
            Vector3 curl = pose switch
            {
                HandPose.Reach => Vector3.Lerp(new(7, 13, 5), new(15, 25, 12), contact),
                HandPose.Grip => new(49, 68, 36),
                HandPose.Pinch => new(31, 44, 22),
                HandPose.Type => new(25, 44, 20),
                HandPose.Drive => new(42, 62, 33),
                HandPose.Carry => new(34, 55, 27),
                HandPose.Door => new(37, 62, 32),
                _ => new(12, 25, 13),
            };
            for (int i = 0; i < joints.Length; i++)
            {
                int finger = i / 3;
                int segment = i % 3;
                float angle = curl[segment] + (finger - 2) * (segment == 0 ? 4 : 2);
                if (pose is HandPose.Pinch && finger > 1)
                    angle += 11;
                if (pose is HandPose.Type && finger == 1)
                    angle -= 15 * contact;
                if (finger == 0)
                    angle = segment == 0 ? 2 : pose == HandPose.Reach ? Mathf.Lerp(3, 9, contact) : Mathf.Lerp(8, 26, contact);
                float opposition = pose switch
                {
                    HandPose.Relaxed => .34f,
                    HandPose.Reach => Mathf.Lerp(.12f, .26f, contact),
                    _ => Mathf.Lerp(.42f, .89f, contact)
                };
                WriteJoint(i, angle, opposition, weight);
            }
        }
    }
}
