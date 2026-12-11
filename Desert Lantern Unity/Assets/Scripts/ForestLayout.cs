using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    // Shared by the terrain authoring tool, vegetation exclusions and runtime road.
    public static class ForestLayout
    {
        public static readonly Vector3[] Road = {
            new(-160, 0, -64), new(-125, 0, -58), new(-95, 0, -42),
            new(-64, 0, -34), new(-33, 0, -42), new(-4, 0, -44),
            new(28, 0, -35), new(58, 0, -34), new(89, 0, -47),
            new(123, 0, -55), new(160, 0, -49)
        };
        public static readonly Vector3[] Driveway = {
            new(8.4f, 0, -13.5f), new(12.7f, 0, -21), new(16, 0, -28), new(13, 0, -34), new(9, 0, -39)
        };

        public static List<Vector3> Sample(IReadOnlyList<Vector3> controls, float spacing = 1.5f)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < controls.Count - 1; i++)
            {
                Vector3 a = controls[Mathf.Max(0, i - 1)], b = controls[i];
                Vector3 c = controls[i + 1], d = controls[Mathf.Min(controls.Count - 1, i + 2)];
                int count = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(b, c) / spacing));
                for (int n = 0; n < count; n++)
                {
                    float t = n / (float)count;
                    result.Add(.5f * (2*b + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t*t*t));
                }
            }
            result.Add(controls[controls.Count - 1]);
            return result;
        }

        private static readonly List<Vector3> RoadSamples = Sample(Road, 2);
        private static readonly List<Vector3> DriveSamples = Sample(Driveway, 2);
        public static float RoadDistance(float x, float z) => Distance(RoadSamples, x, z);
        public static float DriveDistance(float x, float z) => Distance(DriveSamples, x, z);
        public static float Distance(IReadOnlyList<Vector3> points, float x, float z)
        {
            Vector2 p = new(x, z);
            float best = float.MaxValue;
            for (int i = 1; i < points.Count; i++)
            {
                Vector2 a = new(points[i-1].x, points[i-1].z), b = new(points[i].x, points[i].z);
                Vector2 ab = b-a;
                float t = Mathf.Clamp01(Vector2.Dot(p-a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + t*ab));
            }
            return best;
        }

        public static float ClearingDistance(float x, float z)
        {
            // Rounded edges around the actual motel footprint and forecourt.
            Vector2 q = new(Mathf.Max(0, Mathf.Abs(x-6) - 30), Mathf.Max(0, Mathf.Abs(z-1) - 18));
            return q.magnitude;
        }
        public static bool Reserved(float x, float z, float margin = 0) =>
            ClearingDistance(x,z) < 5 + margin || RoadDistance(x,z) < 7 + margin || DriveDistance(x,z) < 5.4f + margin;

        public static float GroundHeight(float x, float z)
        {
            float hills = 6f * (Mathf.PerlinNoise((x+320)*.011f, (z+170)*.011f)-.42f)
                + 1.1f * (Mathf.PerlinNoise((x+900)*.034f, (z+770)*.034f)-.5f);
            float grade = Mathf.Min(ClearingDistance(x,z) / 13f,
                Mathf.Min(RoadDistance(x,z)/12f, DriveDistance(x,z)/9f));
            float roadGrade = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(27, 145, Mathf.Abs(x)));
            float bank = roadGrade * (1.4f + Mathf.Sin(x * .025f) * .85f);
            return -.035f + Mathf.Lerp(bank, hills, Mathf.SmoothStep(0,1,Mathf.Clamp01((grade-.55f)/.7f)));
        }
    }
}
