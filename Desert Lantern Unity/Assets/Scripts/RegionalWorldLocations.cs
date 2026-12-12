using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    internal readonly struct RegionalLocation
    {
        public readonly string Id, Name, Classification;
        public readonly Vector3 Position, AccessPoint, EntrancePoint, ParkingPoint;
        public readonly Vector2 Footprint;
        public readonly CityDistrict District;
        public readonly bool Hotel, PublicFacility;

        public RegionalLocation(string id, string name, string classification, Vector3 position,
            Vector3 accessPoint, Vector2 footprint, CityDistrict district, bool hotel, bool publicFacility,
            Vector3? entrancePoint = null, Vector3? parkingPoint = null)
        {
            Id = id;
            Name = name;
            Classification = classification;
            Position = position;
            AccessPoint = accessPoint;
            EntrancePoint = entrancePoint ?? accessPoint;
            ParkingPoint = parkingPoint ?? accessPoint;
            Footprint = footprint;
            District = district;
            Hotel = hotel;
            PublicFacility = publicFacility;
        }
    }

    /// <summary>Authoritative locations for county markers, district extents, and road waypoints.</summary>
    internal static class RegionalWorldLocations
    {
        private sealed class RouteNode
        {
            public Vector3 Position;
            public readonly List<int> Links = new();
        }

        private static List<RouteNode> roadGraph;
        private static readonly CityDistrict[] districts = (CityDistrict[])Enum.GetValues(typeof(CityDistrict));
        private static readonly IReadOnlyList<IReadOnlyList<Vector3>> roadRoutes = BuildRoadRoutes();

        // These are the traversable regional bounds used by ForestRegion.Clamp and the road tiles.
        // Keep the county map in the same X/Z orientation as the live minimap (X east, Z north).
        public static readonly Vector2 CountyWorldMinimum = new(-160f, ForestRegion.MinZ);
        public static readonly Vector2 CountyWorldMaximum = new(ForestRegion.End, ForestRegion.MaxZ);

        public static IReadOnlyList<CityDistrict> Districts => districts;
        public static IReadOnlyList<IReadOnlyList<Vector3>> RoadRoutes => roadRoutes;

        public static bool TryGetProperty(PropertyId property, out RegionalLocation location)
        {
            Vector3 position, access;
            Vector2 footprint;
            switch (property)
            {
                case PropertyId.RoadsideMotel:
                    position = new Vector3(6, 0, 9.9f);
                    access = ForestLayout.Driveway[0];
                    footprint = new Vector2(43.2f, 10.8f);
                    break;
                case PropertyId.BudgetHotel:
                    position = ForestRegion.Hotel + new Vector3(0, 0, (RiversideHotelLayout.Front + RiversideHotelLayout.Rear) * .5f);
                    access = ForestRegion.Hotel + new Vector3(0, 0, RiversideHotelLayout.Front - 2.2f);
                    footprint = new Vector2(RiversideHotelLayout.East - RiversideHotelLayout.West,
                        RiversideHotelLayout.Rear - RiversideHotelLayout.Front);
                    break;
                case PropertyId.BusinessHotel:
                    position = EvergreenLayout.Origin + new Vector3(0, 0, (EvergreenLayout.Front + EvergreenLayout.Rear) * .5f);
                    access = EvergreenLayout.Origin + new Vector3(0, 0, EvergreenLayout.Front - 2.2f);
                    footprint = new Vector2(EvergreenLayout.East - EvergreenLayout.West,
                        EvergreenLayout.Rear - EvergreenLayout.Front);
                    break;
                case PropertyId.LuxuryHotel:
                    position = UpscaleHotelLayout.Origin + new Vector3(0, 0,
                        (UpscaleHotelLayout.Front + UpscaleHotelLayout.Rear) * .5f);
                    access = UpscaleHotelLayout.Origin + new Vector3(0, 0, UpscaleHotelLayout.Front - 2.2f);
                    footprint = new Vector2(UpscaleHotelLayout.East - UpscaleHotelLayout.West,
                        UpscaleHotelLayout.Rear - UpscaleHotelLayout.Front);
                    break;
                default:
                    location = default;
                    return false;
            }

            location = new RegionalLocation(PropertyIdKey(property), CountyPortfolio.PropertyName(property),
                "Hotel", position, access, footprint, DistrictAt(position), true, false);
            return true;
        }

        public static bool TryGet(string id, out RegionalLocation location)
        {
            if (string.IsNullOrEmpty(id))
            {
                location = default;
                return false;
            }
            if (id.StartsWith("property:", StringComparison.Ordinal) &&
                Enum.TryParse(id.Substring("property:".Length), out PropertyId property))
                return TryGetProperty(property, out location);
            if (!CityBusinessLayout.TryGet(id, out CityBusinessSite site))
            {
                location = default;
                return false;
            }

            Vector3 entrance = site.Position + Vector3.back * (site.Footprint.y * .5f + .12f);
            Vector3 parking = site.Position + Vector3.back * (site.Footprint.y * .5f + 7f);
            Vector3 access = site.Position + Vector3.back * (site.Footprint.y * .5f + 2.2f);
            location = new RegionalLocation(site.Id, site.Name, site.Classification, site.Position,
                access, site.Footprint, site.District, false, site.PublicFacility, entrance, parking);
            return true;
        }

        public static CityDistrict DistrictAt(Vector3 world)
        {
            CityDistrict closest = CityDistrict.RuralOutskirts;
            float best = float.PositiveInfinity;
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
            {
                Vector2 half = site.Footprint * .5f + Vector2.one * 24f;
                float dx = Mathf.Max(0, Mathf.Abs(world.x - site.Position.x) - half.x);
                float dz = Mathf.Max(0, Mathf.Abs(world.z - site.Position.z) - half.y);
                float distance = dx * dx + dz * dz;
                if (distance >= best) continue;
                best = distance;
                closest = site.District;
            }
            return closest;
        }

        public static string DistrictLabel(RegionalLocation location) => location.Hotel
            ? location.District == CityDistrict.RuralOutskirts ? "Forest County" : CityBusinessLayout.DistrictName(location.District)
            : CityBusinessLayout.DistrictName(location.District);

        public static string PropertyIdKey(PropertyId id) => "property:" + id;

        public static IEnumerable<RegionalLocation> All()
        {
            foreach (PropertyId id in new[] { PropertyId.RoadsideMotel, PropertyId.BudgetHotel,
                         PropertyId.BusinessHotel, PropertyId.LuxuryHotel })
                if (TryGetProperty(id, out RegionalLocation hotel))
                    yield return hotel;
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
                if (TryGet(site.Id, out RegionalLocation business))
                    yield return business;
        }

        public static bool TryDistrictBounds(CityDistrict district, out Vector2 minimum, out Vector2 maximum)
        {
            minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            bool found = false;
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
            {
                if (site.District != district) continue;
                Vector2 half = site.Footprint * .5f + Vector2.one * 13f;
                minimum = Vector2.Min(minimum, new Vector2(site.Position.x - half.x, site.Position.z - half.y));
                maximum = Vector2.Max(maximum, new Vector2(site.Position.x + half.x, site.Position.z + half.y));
                found = true;
            }
            foreach (CountyPortfolio.PropertyOffer offer in CountyPortfolio.Offers)
            {
                if (!TryGetProperty(offer.Id, out RegionalLocation property) || property.District != district)
                    continue;
                Vector2 half = property.Footprint * .5f + Vector2.one * 13f;
                minimum = Vector2.Min(minimum, new Vector2(property.Position.x - half.x, property.Position.z - half.y));
                maximum = Vector2.Max(maximum, new Vector2(property.Position.x + half.x, property.Position.z + half.y));
                found = true;
            }
            return found;
        }

        public static Vector2 CountyPoint(Vector3 world)
        {
            float x = Mathf.InverseLerp(CountyWorldMinimum.x, CountyWorldMaximum.x, world.x);
            float z = Mathf.InverseLerp(CountyWorldMinimum.y, CountyWorldMaximum.y, world.z);
            return new Vector2(x, 1f - z);
        }

        public static bool MatchesFilter(RegionalLocation location, int filter, CountyPortfolio portfolio)
        {
            if (filter == 0) return true;
            if (filter == 1) return location.Hotel;
            if (filter == 2) return location.Classification.IndexOf("restaurant", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("bar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("cafe", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("dining", StringComparison.OrdinalIgnoreCase) >= 0;
            if (filter == 3) return location.Classification.IndexOf("fuel", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("gas", StringComparison.OrdinalIgnoreCase) >= 0;
            if (filter == 4) return location.Classification.IndexOf("retail", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("mall", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("shopping", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("supermarket", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("grocery", StringComparison.OrdinalIgnoreCase) >= 0;
            if (filter == 5) return location.PublicFacility || location.Classification.IndexOf("service", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("automotive", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("warehouse", StringComparison.OrdinalIgnoreCase) >= 0;
            if (filter == 6) return location.Classification.IndexOf("real estate", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("property", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("insurance", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("office", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("brokerage", StringComparison.OrdinalIgnoreCase) >= 0 ||
                location.Classification.IndexOf("investment", StringComparison.OrdinalIgnoreCase) >= 0;
            if (filter == 7)
            {
                if (location.Hotel)
                {
                    int slot = CountyPortfolio.MapSlot(Enum.Parse<PropertyId>(location.Id.Substring("property:".Length)));
                    return slot >= 0 && portfolio.Owned(slot);
                }
                return portfolio.CityOwned(location.Id);
            }
            return false;
        }

        public static List<Vector3> BuildRoadRoute(Vector3 start, Vector3 destination)
        {
            EnsureRoadGraph();
            if (roadGraph.Count == 0)
                return new List<Vector3> { start, destination };

            int source = Nearest(start), target = Nearest(destination);
            if (source == target)
                return new List<Vector3> { start, destination };

            int count = roadGraph.Count;
            var distance = new float[count];
            var previous = new int[count];
            var visited = new bool[count];
            Array.Fill(distance, float.PositiveInfinity);
            Array.Fill(previous, -1);
            distance[source] = 0;

            for (int step = 0; step < count; step++)
            {
                int current = -1;
                float best = float.PositiveInfinity;
                for (int node = 0; node < count; node++)
                    if (!visited[node] && distance[node] < best)
                    {
                        best = distance[node];
                        current = node;
                    }
                if (current < 0 || current == target)
                    break;
                visited[current] = true;
                foreach (int next in roadGraph[current].Links)
                {
                    float candidate = best + Vector3.Distance(roadGraph[current].Position, roadGraph[next].Position);
                    if (candidate >= distance[next]) continue;
                    distance[next] = candidate;
                    previous[next] = current;
                }
            }

            if (previous[target] < 0)
                return new List<Vector3> { start, roadGraph[source].Position, roadGraph[target].Position, destination };

            var reverse = new List<Vector3>();
            for (int cursor = target; cursor >= 0; cursor = previous[cursor])
            {
                reverse.Add(roadGraph[cursor].Position);
                if (cursor == source) break;
            }
            reverse.Reverse();
            return SimplifyRoute(start, reverse, destination);
        }

        private static List<Vector3> SimplifyRoute(Vector3 start, List<Vector3> road, Vector3 destination)
        {
            var result = new List<Vector3> { start };
            for (int i = 0; i < road.Count; i++)
            {
                Vector3 point = road[i];
                Vector3 previous = result[^1];
                float fromPrevious = Vector2.Distance(new Vector2(previous.x, previous.z), new Vector2(point.x, point.z));
                bool turn = false;
                if (i + 1 < road.Count)
                {
                    Vector2 into = new(point.x - previous.x, point.z - previous.z);
                    Vector2 outOf = new(road[i + 1].x - point.x, road[i + 1].z - point.z);
                    if (into.sqrMagnitude > .01f && outOf.sqrMagnitude > .01f)
                    {
                        float angle = Vector2.Angle(into, outOf);
                        turn = angle >= 14f;
                        if (!turn && fromPrevious < 22f && i != road.Count - 1)
                            continue;
                    }
                }
                if (fromPrevious < 7f && !turn && i != road.Count - 1) continue;
                result.Add(point);
            }
            if (Vector2.Distance(new Vector2(result[^1].x, result[^1].z),
                new Vector2(destination.x, destination.z)) > .25f)
                result.Add(destination);
            return result;
        }

        private static int Nearest(Vector3 point)
        {
            int best = 0;
            float distance = float.PositiveInfinity;
            for (int i = 0; i < roadGraph.Count; i++)
            {
                Vector3 candidate = roadGraph[i].Position;
                float sqr = (candidate.x - point.x) * (candidate.x - point.x) +
                            (candidate.z - point.z) * (candidate.z - point.z);
                if (sqr >= distance) continue;
                distance = sqr;
                best = i;
            }
            return best;
        }

        private static void EnsureRoadGraph()
        {
            if (roadGraph != null) return;
            roadGraph = new List<RouteNode>();
            foreach (IReadOnlyList<Vector3> route in roadRoutes)
            {
                List<Vector3> samples = ForestLayout.Sample(route, 8f);
                for (int i = 0; i < samples.Count; i++)
                {
                    roadGraph.Add(new RouteNode { Position = samples[i] });
                    if (i > 0) Connect(roadGraph.Count - 2, roadGraph.Count - 1);
                }
            }

            // Join roads only where their sampled centerlines physically meet.
            for (int i = 0; i < roadGraph.Count; i++)
            for (int j = i + 1; j < roadGraph.Count; j++)
            {
                Vector3 a = roadGraph[i].Position, b = roadGraph[j].Position;
                if (Mathf.Abs(a.x - b.x) > 2.2f || Mathf.Abs(a.z - b.z) > 2.2f) continue;
                if (Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z)) <= 2.2f)
                    Connect(i, j);
            }
        }

        private static IReadOnlyList<IReadOnlyList<Vector3>> BuildRoadRoutes()
        {
            var routes = new List<IReadOnlyList<Vector3>>
            {
                ForestLayout.Road, ForestRegion.Highway, ForestLayout.Driveway, ForestRegion.HotelDrive,
                ForestRegion.OverlookDrive, ForestRegion.UpscaleDrive, EvergreenLayout.Drive
            };
            foreach (Vector3[] road in ForestRegion.CityRoads) routes.Add(road);
            return routes;
        }

        private static void Connect(int a, int b)
        {
            if (!roadGraph[a].Links.Contains(b)) roadGraph[a].Links.Add(b);
            if (!roadGraph[b].Links.Contains(a)) roadGraph[b].Links.Add(a);
        }
    }
}
