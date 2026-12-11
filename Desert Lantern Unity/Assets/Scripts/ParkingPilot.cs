using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    /// <summary>Searches short forward and reverse arcs around the actual occupied parking geometry.</summary>
    internal sealed class ParkingPilot
    {
        public readonly struct Leg
        {
            public readonly float Distance, Curvature;
            public Leg(float distance, float curvature) { Distance = distance; Curvature = curvature; }
        }

        private struct Node
        {
            public Vector3 Position;
            public float Yaw, Cost;
            public int Parent;
            public Leg Leg;
        }

        private readonly PlayerCar car;
        private readonly Vector3 target;
        private readonly float targetYaw;
        private readonly List<Node> nodes = new();
        private readonly SortedSet<(float Priority, int Index)> open = new();
        private readonly Dictionary<(int X, int Z, int Yaw, bool Reverse), float> visited = new();
        public bool Failed { get; private set; }
        public Queue<Leg> Route { get; private set; }

        public ParkingPilot(PlayerCar car, Vector3 target, Quaternion heading)
        {
            this.car = car;
            this.target = target;
            targetYaw = heading.eulerAngles.y;
            if (TryAlignedApproach()) return;
            nodes.Add(new Node { Position = car.Position, Yaw = car.Heading.eulerAngles.y * Mathf.Deg2Rad, Parent = -1 });
            open.Add((0, 0));
        }

        private bool TryAlignedApproach()
        {
            float degrees = car.Heading.eulerAngles.y;
            if (Mathf.Abs(Mathf.DeltaAngle(degrees, targetYaw)) > 3f) return false;
            Vector3 local = Quaternion.Inverse(car.Heading) * (target - car.Position);
            float direction = Mathf.Sign(local.z);
            float side = Mathf.Abs(local.x);
            float forward = Mathf.Abs(local.z);
            if (forward < .35f) return false;
            for (float radius = Mathf.Max(1f / car.MaxCurvature, side * .7f + .2f); radius < 16; radius += 1.25f)
            {
                float theta = Mathf.Acos(1 - side / (2 * radius));
                float straight = forward - 2 * radius * Mathf.Sin(theta);
                if (straight < -.05f) continue;
                straight = Mathf.Max(0, straight);
                float curvature = Mathf.Sign(local.x) / radius;
                float arc = direction * theta * radius;
                for (int step = 0; step <= 5; step++)
                {
                    float lead = straight * step / 5f;
                    var candidate = new Queue<Leg>();
                    Vector3 point = car.Position;
                    float yaw = degrees * Mathf.Deg2Rad;
                    if (!Accept(direction * lead, 0) || !Accept(arc, curvature) ||
                        !Accept(arc, -curvature) || !Accept(direction * (straight - lead), 0))
                        continue;
                    Route = candidate;
                    return true;

                    bool Accept(float distance, float turn)
                    {
                        if (Mathf.Abs(distance) < .02f) return true;
                        int parts = Mathf.CeilToInt(Mathf.Abs(distance) / .25f);
                        for (int i = 1; i <= parts; i++)
                        {
                            Vector3 check = PlayerCar.Advance(point, yaw, distance * i / parts, turn, out float heading);
                            if (!car.ClearHull(check, Quaternion.Euler(0, heading * Mathf.Rad2Deg, 0)))
                                return false;
                        }
                        point = PlayerCar.Advance(point, yaw, distance, turn, out yaw);
                        candidate.Enqueue(new Leg(distance, turn));
                        return true;
                    }
                }
            }
            return false;
        }

        public void Search(int budget = 120)
        {
            if (Route != null || Failed) return;
            while (budget-- > 0 && open.Count > 0 && nodes.Count < 8500)
            {
                var current = open.Min;
                open.Remove(current);
                Node node = nodes[current.Index];
                float angle = Mathf.Abs(Mathf.DeltaAngle(node.Yaw * Mathf.Rad2Deg, targetYaw));
                float distance = MotelWalker.Distance(node.Position, target);
                if (distance < .52f && angle < 12f)
                {
                    var parts = new Stack<Leg>();
                    for (int i = current.Index; nodes[i].Parent >= 0; i = nodes[i].Parent)
                        parts.Push(nodes[i].Leg);
                    Route = new Queue<Leg>(parts);
                    return;
                }

                for (int direction = -1; direction <= 1; direction += 2)
                for (int steering = -1; steering <= 1; steering++)
                {
                    float length = direction * (distance < 3.0f ? .62f : 1.15f);
                    float curvature = steering * car.MaxCurvature;
                    Vector3 point = PlayerCar.Advance(node.Position, node.Yaw, length, curvature, out float yaw);
                    if (point.x < Mathf.Min(car.Position.x, target.x) - 13f || point.x > Mathf.Max(car.Position.x, target.x) + 13f ||
                        point.z < Mathf.Min(car.Position.z, target.z) - 13f || point.z > Mathf.Max(car.Position.z, target.z) + 13f)
                        continue;
                    var key = (Mathf.RoundToInt(point.x / .48f), Mathf.RoundToInt(point.z / .48f),
                        Mathf.RoundToInt(Mathf.Repeat(yaw * Mathf.Rad2Deg, 360) / 12f) % 30, direction < 0);
                    float cost = node.Cost + Mathf.Abs(length) * (direction < 0 ? 1.25f : 1) +
                        (node.Leg.Distance * length < 0 ? 1.3f : 0) + (steering == 0 ? 0 : .20f);
                    if (visited.TryGetValue(key, out float earlier) && earlier <= cost) continue;
                    if (!car.ClearHull(point, Quaternion.Euler(0, yaw * Mathf.Rad2Deg, 0))) continue;
                    Vector3 middle = PlayerCar.Advance(node.Position, node.Yaw, length * .5f, curvature, out float middleYaw);
                    if (!car.ClearHull(middle, Quaternion.Euler(0, middleYaw * Mathf.Rad2Deg, 0))) continue;
                    visited[key] = cost;
                    float estimate = 1.55f * MotelWalker.Distance(point, target) +
                        .035f * Mathf.Abs(Mathf.DeltaAngle(yaw * Mathf.Rad2Deg, targetYaw));
                    open.Add((cost + estimate, nodes.Count));
                    nodes.Add(new Node { Position = point, Yaw = yaw, Cost = cost, Parent = current.Index, Leg = new Leg(length, curvature) });
                }
            }
            Failed = open.Count == 0 || nodes.Count >= 8500;
        }
    }
}
