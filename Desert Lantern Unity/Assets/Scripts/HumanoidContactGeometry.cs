using UnityEngine;

namespace DesertLantern
{
    internal static class HumanoidContactGeometry
    {
        public static Vector3 KneeHint(Vector3 hip, Vector3 ankle, Vector3 direction, float legLength)
        {
            Vector3 axis = ankle - hip;
            Vector3 pole = Vector3.ProjectOnPlane(direction, axis).normalized;
            return hip + axis * .5f + pole * (legLength * .45f);
        }
    }
}
