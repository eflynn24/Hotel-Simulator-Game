using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    internal static class ValetWalkRoute
    {
        private const float Step = .6f, Radius = .30f;
        private const int Mask = 1 << MotelWorld.SolidLayer;
        private static readonly Vector2Int[] Directions =
            { Vector2Int.right, Vector2Int.up, Vector2Int.left, Vector2Int.down };

        public static bool Build(Queue<Vector3> route, Vector3 origin, Vector3 destination)
        {
            route.Clear();
            destination.y = origin.y;
            if (Clear(origin, destination))
            {
                route.Enqueue(destination);
                return true;
            }

            var start = Vector2Int.zero;
            var cost = new Dictionary<Vector2Int, int> { [start] = 0 };
            var previous = new Dictionary<Vector2Int, Vector2Int>();
            var open = new SortedSet<(float Score, int Order, int X, int Y)> { (0, 0, 0, 0) };
            int order = 0;
            for (int attempts = 0; attempts < 1400 && open.Count > 0; attempts++)
            {
                var best = open.Min;
                open.Remove(best);
                var cell = new Vector2Int(best.X, best.Y);
                Vector3 at = Point(cell);
                if (MotelWalker.Distance(at, destination) < 4f && Clear(at, destination))
                {
                    var points = new List<Vector3> { destination };
                    while (cell != start)
                    {
                        points.Add(Point(cell));
                        cell = previous[cell];
                    }

                    Vector3 cursor = origin;
                    int index = points.Count;
                    while (index > 0)
                    {
                        int next = 0;
                        while (next < index - 1 && !Clear(cursor, points[next]))
                            next++;
                        cursor = points[next];
                        route.Enqueue(cursor);
                        index = next;
                    }
                    return true;
                }

                foreach (Vector2Int direction in Directions)
                {
                    Vector2Int next = cell + direction;
                    Vector3 point = Point(next);
                    if (point.x < Mathf.Min(origin.x, destination.x) - 9 || point.x > Mathf.Max(origin.x, destination.x) + 9 ||
                        point.z < Mathf.Min(origin.z, destination.z) - 9 || point.z > Mathf.Max(origin.z, destination.z) + 9)
                        continue;
                    int travelled = cost[cell] + 1;
                    if (cost.TryGetValue(next, out int found) && travelled >= found || !Clear(at, point))
                        continue;
                    cost[next] = travelled;
                    previous[next] = cell;
                    open.Add((travelled * Step + MotelWalker.Distance(point, destination), ++order, next.x, next.y));
                }
            }
            return false;

            Vector3 Point(Vector2Int cell) => origin + new Vector3(cell.x * Step, 0, cell.y * Step);
        }

        private static bool Clear(Vector3 from, Vector3 to)
        {
            Vector3 lower = to + Vector3.up * .40f;
            Vector3 upper = to + Vector3.up * 1.36f;
            if (Physics.CheckCapsule(lower, upper, Radius, Mask, QueryTriggerInteraction.Ignore))
                return false;
            Vector3 travel = to - from;
            return travel.sqrMagnitude < .001f || !Physics.CapsuleCast(from + Vector3.up * .4f, from + Vector3.up * 1.36f,
                Radius, travel.normalized, travel.magnitude, Mask, QueryTriggerInteraction.Ignore);
        }
    }
}
