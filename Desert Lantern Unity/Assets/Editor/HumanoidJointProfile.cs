using System;
using UnityEngine;

namespace DesertLantern.Editor
{
    /// <summary>
    /// Humanoid limits in Unity muscle coordinates. Anatomical zero and muscle
    /// zero differ, most visibly at the knee, elbow, and finger joints.
    /// Ranges are game-rig presets informed by CDC ROM and the ISB joint axes.
    /// </summary>
    internal static class HumanoidJointProfile
    {
        public static void Apply(HumanBone[] mapping)
        {
            for (int i = 0; i < mapping.Length; i++)
            {
                HumanBone bone = mapping[i];
                if (!Enum.TryParse(bone.humanName.Replace(" ", ""), out HumanBodyBones humanoid))
                    continue;
                var min = Vector3.zero;
                var max = Vector3.zero;
                bool hasMuscles = false;
                for (int axis = 0; axis < 3; axis++)
                {
                    int index = HumanTrait.MuscleFromBone((int)humanoid, axis);
                    if (index < 0)
                        continue;
                    hasMuscles = true;
                    var range = Range(HumanTrait.MuscleName[index],
                        HumanTrait.GetMuscleDefaultMin(index), HumanTrait.GetMuscleDefaultMax(index));
                    min[axis] = range.x;
                    max[axis] = range.y;
                }
                if (!hasMuscles)
                    continue;
                bone.limit = new HumanLimit { useDefaultValues = false, min = min, max = max };
                mapping[i] = bone;
            }
        }

        private static Vector2 Range(string name, float min, float max)
        {
            if (name.StartsWith("Left ", StringComparison.Ordinal))
                name = name.Substring(5);
            else if (name.StartsWith("Right ", StringComparison.Ordinal))
                name = name.Substring(6);

            return name switch
            {
                // Positive stretch extends the joint. Measured center of the
                // Caretaker Avatar is approximately 86° at knee, 83° at elbow.
                "Lower Leg Stretch" => new Vector2(-52, 85),
                "Lower Leg Twist In-Out" => new Vector2(-23, 23),
                "Forearm Stretch" => new Vector2(-66, 83),
                "Forearm Twist In-Out" => new Vector2(-80, 80),
                "Upper Leg Front-Back" => new Vector2(-112, 28),
                "Upper Leg In-Out" => new Vector2(-30, 45),
                "Upper Leg Twist In-Out" => new Vector2(-42, 45),
                "Foot Up-Down" => new Vector2(-48, 23),
                "Foot Twist In-Out" => new Vector2(-24, 24),
                "Toes Up-Down" => new Vector2(-30, 55),
                "Hand Down-Up" => new Vector2(-66, 65),
                "Hand In-Out" => new Vector2(-32, 22),
                "Arm Twist In-Out" => new Vector2(-74, 90),
                "Shoulder Down-Up" => new Vector2(-13, 25),
                "Shoulder Front-Back" => new Vector2(-14, 14),
                _ when name.EndsWith(" 2 Stretched", StringComparison.Ordinal) && !name.StartsWith("Thumb", StringComparison.Ordinal)
                    => new Vector2(-63, 41),
                _ when name.EndsWith(" 3 Stretched", StringComparison.Ordinal) && !name.StartsWith("Thumb", StringComparison.Ordinal)
                    => new Vector2(-48, 43),
                _ => new Vector2(min, max),
            };
        }
    }
}
