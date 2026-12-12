using UnityEngine;

namespace DesertLantern
{
    public static class EvergreenLayout
    {
        public const string Name = "Evergreen Lodge & Suites";
        public const int RoomCount = 44;
        public const float FloorHeight = 3.35f, West = -27, East = 27, Front = -13, Rear = 14, Hall = 3.65f;
        public static readonly Vector3 Origin = new(655, 1.35f, 225);
        public static readonly Vector3[] Drive = { new(640, 0, 146), new(646, 0, 168), new(654, 0, 190), new(655, 0, 209.8f) };
        public static readonly Vector3 Spawn = new(0, 0, -10.8f);
        internal static readonly Vector3 Desk = new(4.8f, 0, -5.7f), Lift = new(29, 0, 3.65f);
        internal static float StairCenter(int flight) => flight == 0 ? -29.96f : -28.03f;
        internal static bool OnStairs(Vector3 position)
        {
            Vector3 local = position - Origin;
            if (local.y < -.12f || local.y > FloorHeight * 2 + .18f) return false;
            int flight = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0, local.y) / FloorHeight), 0, 1);
            return Mathf.Abs(local.x - StairCenter(flight)) < 1.55f && local.z >= -8.1f && local.z <= 1.0f;
        }
        internal static readonly Vector3[] Stations =
        {
            new(19.2f, 0, 1.7f), new(21, 0, 1.7f), new(22.8f, 0, 1.7f), new(24.7f, 0, 1.7f),
            new(21.5f, 0, -9.5f), new(13, 0, -7), new(24.5f, 0, -3.35f),
            new(-20.2f, 0, -6.33f), new(-22, 0, -1.9f), new(-8.3f, 0, -.1f), new(.5f, 0, -.15f),
            new(9.8f, 0, -.15f), new(12.5f, 0, -.15f), new(32.2f, 0, -7)
        };
        internal static readonly string[] StationNames = { "Supply store", "Laundry", "Housekeeping", "Maintenance", "Breakfast buffet",
            "Clean public areas", "Refreshments", "Pool and towels", "Fitness equipment", "Conference room", "Business center",
            "Management office", "Staff break room", "Terrace" };
        internal static readonly int[] StationActions = { 0, 24, 1, 21, 25, 26, 27, 28, 29, 30, 36, 37, 38, 39 };

        public static float SiteEdge(float x, float z) =>
            Mathf.Max(Mathf.Abs(x - Origin.x) - 42, Mathf.Abs(z - Origin.z + 11) - 38);

        public static bool Contains(Vector3 world) => SiteEdge(world.x, world.z) <= 0;
        internal static int Floor(int room) => room < 8 ? 0 : 1 + (room - 8) / 18;
        internal static int Number(int room) => 100 * (Floor(room) + 1) + (room < 8 ? room + 1 : (room - 8) % 18 + 1);
        internal static bool RearRoom(int room) => room < 8 || (room - 8) % 18 < 9;
        internal static float Width(int room) => room < 8 ? 6.75f : 6f;
        internal static Quaternion Heading(int room) => RearRoom(room) ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        internal static float Depth(int room) => RearRoom(room) ? Rear - 5.05f : 2.25f - Front;
        internal static Vector3 Door(int room)
        {
            int bay = room < 8 ? room : (room - 8) % 9;
            return new Vector3(West + (bay + .5f) * Width(room), Floor(room) * FloorHeight, RearRoom(room) ? 5.05f : 2.25f);
        }
        internal static Vector3 Approach(int room) => Door(room) - Heading(room) * Vector3.forward * 1.4f;
        internal static Vector3 Inside(int room) => Door(room) + Heading(room) * Vector3.forward * 2.95f;
        internal static Vector3 RoomLocal(int room, Vector3 point) => Quaternion.Inverse(Heading(room)) * (point - Door(room));
        internal static int Tier(int room)
        {
            if (room < 8) return room < 5 ? 0 : 1;
            int bay = (room - 8) % 9;
            return bay == 0 || bay == 8 ? 3 : bay == 1 || bay == 7 ? 2 : bay % 2 == 0 ? 0 : 1;
        }
        internal static int Rate(int room) => Tier(room) switch { 1 => 149, 2 => 175, 3 => 219, _ => 129 };
        internal static string Category(int category) => category switch
        {
            1 => "Standard king", 2 => "Double queen", 3 => "Deluxe", 4 => "Studio suite", _ => "Any"
        };
        internal static bool FindRoom(Vector3 local, out int room)
        {
            for (room = 0; room < RoomCount; room++)
            {
                Vector3 at = RoomLocal(room, local);
                if (Mathf.Abs(at.y) < .75f && at.z <= Depth(room) && at.z >= -1.35f &&
                    Mathf.Abs(at.x) <= (at.z > .15f ? Width(room) * .5f : 1.25f)) return true;
            }
            room = -1;
            return false;
        }
    }
}
