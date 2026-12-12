using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private string activeWaypointId;
        private readonly List<Vector3> waypointDisplayRoute = new();
        private Vector3 lastWaypointRouteOrigin;
        private float waypointStallTime;
        private bool waypointNeedsRepath;
        private bool waypointRouteDriving;

        private bool HasWaypoint => !string.IsNullOrEmpty(Campaign.WaypointId);

        private void StartWaypointRoute()
        {
            if (caretaker == null || !HasWaypoint || !RegionalWorldLocations.TryGet(Campaign.WaypointId,
                out RegionalLocation location))
            {
                activeWaypointId = null;
                waypointDisplayRoute.Clear();
                return;
            }

            activeWaypointId = location.Id;
            waypointDisplayRoute.Clear();
            waypointRouteDriving = Driving;
            waypointDisplayRoute.AddRange(RegionalWorldLocations.BuildRoadRoute(caretaker.Position, WaypointTarget(location)));
            lastWaypointRouteOrigin = caretaker.Position;
            waypointNeedsRepath = false;
            waypointStallTime = 0;
            if (Driving) return;
            walkRoute.Clear();
            for (int i = 1; i < waypointDisplayRoute.Count; i++)
                walkRoute.Enqueue(waypointDisplayRoute[i]);
        }

        private void TickWaypointNavigation(float delta)
        {
            if (!HasWaypoint)
            {
                if (activeWaypointId != null)
                {
                    activeWaypointId = null;
                    waypointDisplayRoute.Clear();
                    walkRoute.Clear();
                }
                return;
            }
            if (!RegionalWorldLocations.TryGet(Campaign.WaypointId, out RegionalLocation location))
            {
                Campaign.ClearWaypoint();
                return;
            }
            if (activeWaypointId != location.Id)
                StartWaypointRoute();
            else if (waypointRouteDriving != Driving)
                StartWaypointRoute();

            float distance = MotelWalker.Distance(caretaker.Position, WaypointTarget(location));
            if (distance <= 7.5f)
            {
                Campaign.ClearWaypoint();
                activeWaypointId = null;
                waypointDisplayRoute.Clear();
                walkRoute.Clear();
                return;
            }

            if (!Driving && manualWalking)
            {
                if (walkRoute.Count > 0) walkRoute.Clear();
                waypointNeedsRepath = true;
                waypointStallTime = 0;
                return;
            }

            if (!Driving && walkRoute.Count > 0 && caretaker.Pose.Speed < .08f)
                waypointStallTime += delta;
            else
                waypointStallTime = 0;

            bool deviated = waypointDisplayRoute.Count > 1 && DistanceToWaypointRoute(caretaker.Position) > 10f;
            bool refreshVehicleRoute = Driving && MotelWalker.Distance(caretaker.Position, lastWaypointRouteOrigin) > 24f;
            if (waypointNeedsRepath || deviated || waypointStallTime > 1.15f || refreshVehicleRoute)
            {
                if (Driving)
                {
                    waypointDisplayRoute.Clear();
                    waypointDisplayRoute.AddRange(RegionalWorldLocations.BuildRoadRoute(caretaker.Position, WaypointTarget(location)));
                    lastWaypointRouteOrigin = caretaker.Position;
                    waypointStallTime = 0;
                    return;
                }
                StartWaypointRoute();
            }
        }

        private void ClearWaypointNavigation()
        {
            Campaign.ClearWaypoint();
            activeWaypointId = null;
            waypointDisplayRoute.Clear();
            walkRoute.Clear();
            waypointNeedsRepath = false;
        }

        private float WaypointDistance()
        {
            if (!HasWaypoint || !RegionalWorldLocations.TryGet(Campaign.WaypointId, out RegionalLocation location))
                return 0;
            if (waypointDisplayRoute.Count < 2)
                return MotelWalker.Distance(caretaker.Position, WaypointTarget(location));
            Vector2 player = new(caretaker.Position.x, caretaker.Position.z);
            int segment = 1;
            Vector3 nearest = waypointDisplayRoute[0];
            float nearestDistance = float.PositiveInfinity;
            for (int i = 1; i < waypointDisplayRoute.Count; i++)
            {
                Vector3 a3 = waypointDisplayRoute[i - 1], b3 = waypointDisplayRoute[i];
                Vector2 a = new(a3.x, a3.z), b = new(b3.x, b3.z), ab = b - a;
                Vector2 point = a + ab * Mathf.Clamp01(Vector2.Dot(player - a, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                float segmentDistance = Vector2.Distance(player, point);
                if (segmentDistance >= nearestDistance) continue;
                nearestDistance = segmentDistance;
                nearest = new Vector3(point.x, Mathf.Lerp(a3.y, b3.y, .5f), point.y);
                segment = i;
            }
            float routeDistance = MotelWalker.Distance(caretaker.Position, nearest) +
                MotelWalker.Distance(nearest, waypointDisplayRoute[segment]);
            for (int i = segment + 1; i < waypointDisplayRoute.Count; i++)
                routeDistance += MotelWalker.Distance(waypointDisplayRoute[i - 1], waypointDisplayRoute[i]);
            return routeDistance;
        }

        private float DistanceToWaypointRoute(Vector3 point)
        {
            Vector2 position = new(point.x, point.z);
            float best = float.PositiveInfinity;
            for (int i = 1; i < waypointDisplayRoute.Count; i++)
            {
                Vector3 a3 = waypointDisplayRoute[i - 1], b3 = waypointDisplayRoute[i];
                Vector2 a = new(a3.x, a3.z), b = new(b3.x, b3.z), ab = b - a;
                Vector2 nearest = a + ab * Mathf.Clamp01(Vector2.Dot(position - a, ab) / Mathf.Max(.001f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(position, nearest));
            }
            return best;
        }

        private void DrawWaypointHudRoute(Rect map, float scale)
        {
            if (!HasWaypoint || caretaker == null || !RegionalWorldLocations.TryGet(Campaign.WaypointId,
                out RegionalLocation location)) return;

            Vector3 center = Driving && playerCar != null ? playerCar.Position : caretaker.Position;
            if (waypointDisplayRoute.Count < 2 ||
                MotelWalker.Distance(center, lastWaypointRouteOrigin) > 24f)
            {
                waypointDisplayRoute.Clear();
                waypointRouteDriving = Driving;
                waypointDisplayRoute.AddRange(RegionalWorldLocations.BuildRoadRoute(center, WaypointTarget(location)));
                lastWaypointRouteOrigin = center;
            }

            Vector2 previous = MinimapPoint(map, center, waypointDisplayRoute[0]);
            for (int i = 1; i < waypointDisplayRoute.Count; i++)
            {
                Vector2 next = MinimapPoint(map, center, waypointDisplayRoute[i]);
                DrawHudLine(previous, next, map, 6.2f * scale, new Color32(14, 35, 37, 220), true);
                DrawHudLine(previous, next, map, 3.5f * scale, new Color32(86, 221, 231, 255), true);
                previous = next;
            }
            Vector2 destination = MinimapPoint(map, center, WaypointTarget(location));
            if (InsideMinimapCircle(map, destination, 10 * scale))
            {
                DrawPanelFill(new Rect(destination.x - 9.5f * scale, destination.y - 9.5f * scale,
                    19f * scale, 19f * scale), new Color32(235, 189, 102, 70));
                DrawPanelFill(new Rect(destination.x - 5.4f * scale, destination.y - 5.4f * scale,
                    10.8f * scale, 10.8f * scale), new Color32(255, 220, 145, 255));
                DrawPanelFill(new Rect(destination.x - 2.5f * scale, destination.y - 2.5f * scale,
                    5f * scale, 5f * scale), new Color32(75, 57, 29, 255));
                GUI.Label(new Rect(Mathf.Min(destination.x + 5 * scale, map.xMax - 78 * scale),
                    Mathf.Clamp(destination.y - 18 * scale, map.y, map.yMax - 15 * scale),
                    78 * scale, 15 * scale), location.Name, navigationSectionStyle);
            }
        }

        private Vector3 WaypointTarget(RegionalLocation location) => Driving ? location.ParkingPoint : location.EntrancePoint;

        private Vector2 MinimapPoint(Rect map, Vector3 center, Vector3 world)
        {
            float x = map.center.x + (world.x - center.x) * map.width / (MinimapTextureWidth * MapMetersPerPixel);
            float y = map.center.y - (world.z - center.z) * map.height / (MinimapTextureHeight * MapMetersPerPixel);
            return new Vector2(x, y);
        }

        private static void DrawHudLine(Vector2 from, Vector2 to, Rect clip, float width, Color color, bool circular = false)
        {
            float span = Vector2.Distance(from, to);
            int steps = Mathf.Max(1, Mathf.CeilToInt(span));
            for (int i = 0; i <= steps; i++)
            {
                Vector2 point = Vector2.Lerp(from, to, i / (float)steps);
                if (!circular || InsideMinimapCircle(clip, point, width * .55f))
                    DrawPanelFill(new Rect(point.x - width * .5f, point.y - width * .5f, width, width), color);
            }
        }
    }
}
