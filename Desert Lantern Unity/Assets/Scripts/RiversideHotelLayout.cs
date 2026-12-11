using UnityEngine;

namespace DesertLantern
{
    public static class RiversideHotelLayout
    {
        public const string Name = "Riverside Hotel";
        public const int RoomsPerWing = 10;
        public const int RoomCount = RoomsPerWing * 2;
        public const float RoomWidth = 4.4f;
        public const float RoomDepth = 7.25f;
        public const float HallHalfWidth = 3.3f;
        public const float WingStart = 7.8f;
        public const float WingEnd = WingStart + RoomsPerWing * RoomWidth;
        public static readonly Vector3 Spawn = new(0, 0, -4.5f);
        public static readonly Vector3 Computer = new(6.4f, 1.10f, 2.1f);
        public static readonly Vector3 DeskApproach = new(6.4f, 0, 1.05f);
        public static readonly Vector3 Housekeeping = new(-12.7f, 0, 1f);
        public static readonly Vector3 Laundry = new(-13.9f, 0, 5.2f);
        public static readonly Vector3 Inventory = new(12.4f, 0, 3.6f);
        public static readonly Vector3 Maintenance = new(14.0f, 0, -1.45f);
        public static readonly Vector3 GuestQueue = new(5f, 0, -.9f);

        public static float SiteEdge(float x, float z)
        {
            Vector3 relative = new Vector3(x, 0, z) - ForestRegion.Hotel;
            return Mathf.Max(Mathf.Abs(relative.x) - 32, Mathf.Abs(relative.z - 8) - 46);
        }

        public static bool Contains(Vector3 point) => SiteEdge(point.x, point.z) <= 0;
        public static int Side(int room) => room < RoomsPerWing ? -1 : 1;
        public static int Number(int room) => room + 101;
        public static Vector3 Door(int room) =>
            new(Side(room) * HallHalfWidth, 0, WingStart + (room % RoomsPerWing + .5f) * RoomWidth);
        public static Quaternion RoomHeading(int room) => Quaternion.Euler(0, Side(room) * 90, 0);
        public static Vector3 Approach(int room) => Door(room) - Vector3.right * (Side(room) * .85f);
        public static Vector3 Interior(int room) => Door(room) + Vector3.right * (Side(room) * 2.6f);
        public static int Tier(int room) => room % RoomsPerWing >= 8 ? 2 : room % RoomsPerWing >= 5 ? 1 : 0;
        public static string Category(int room) => CategoryName(Tier(room) + 1);
        public static string CategoryName(int category) => category switch { 3 => "Premium", 2 => "Deluxe", 1 => "Standard", _ => "Any" };
        public static int CategoryCapacity(int category) => category switch { 3 => 4, 2 => 6, 1 => 10, _ => RoomCount };
        public static int NightlyRate(int room) => Tier(room) switch { 2 => 136, 1 => 108, _ => 85 };

        public static bool TryRoom(Vector3 point, out int room)
        {
            Vector3 local = point - ForestRegion.Hotel;
            int bay = Mathf.FloorToInt((local.z - WingStart) / RoomWidth);
            room = bay + (local.x > 0 ? RoomsPerWing : 0);
            float x = Mathf.Abs(local.x);
            return bay >= 0 && bay < RoomsPerWing && x >= HallHalfWidth - 1.25f && x < HallHalfWidth + RoomDepth &&
                (x > HallHalfWidth || Mathf.Abs(local.z - Door(room).z) < .85f);
        }
    }
}
