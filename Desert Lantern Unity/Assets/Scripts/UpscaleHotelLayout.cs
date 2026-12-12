using UnityEngine;

namespace DesertLantern
{
    /// <summary>Physical plan for the Grand Evergreen upscale hotel.</summary>
    public static class UpscaleHotelLayout
    {
        public const string Name = "Grand Evergreen Hotel";
        public const int RoomCount = 72;
        public const int FloorCount = 4;
        public const float FloorHeight = 3.65f;
        public static readonly Vector3 Origin = new(875, 1.45f, 394);
        public static readonly Vector3 Spawn = new(0, 0, -15.6f);
        public static readonly Vector3 DriveApproach = new(872, 0, 365);
        public static readonly Vector3 Reception = new(-9.2f, 0, -22f);
        public static readonly Vector3 Elevator = new(18.8f, 0, 1.6f);
        public const float West = -25.2f, East = 25.2f, Front = -28f, Rear = 13.5f;
        public const float Hall = 1.45f;

        public static float SiteEdge(float x, float z)
        {
            Vector3 local = new(x - Origin.x, 0, z - Origin.z);
            return Mathf.Max(Mathf.Abs(local.x) - 48f, Mathf.Abs(local.z) - 47f);
        }

        public static bool Contains(Vector3 position) => SiteEdge(position.x, position.z) <= 0;

        public static bool OnStairs(Vector3 position)
        {
            Vector3 local = position - Origin;
            if (local.y < -.12f || local.y > FloorHeight * (FloorCount - 1) + .18f ||
                Mathf.Abs(local.x - 26.2f) > 1.55f) return false;
            int flight = Mathf.Clamp(Mathf.FloorToInt(Mathf.Max(0, local.y) / FloorHeight), 0, FloorCount - 2);
            bool risesNorth = flight % 2 == 0;
            return risesNorth ? local.z >= -8.35f && local.z <= .55f : local.z >= -.55f && local.z <= 8.35f;
        }

        public static int Floor(int room) => room / 18;
        public static int Bay(int room) => room % 9;
        public static bool North(int room) => room % 18 < 9;
        public static int Number(int room) => 100 * (Floor(room) + 1) + Bay(room) + 1 + (North(room) ? 0 : 9);
        public static int Tier(int room)
        {
            int bay = Bay(room);
            if (bay == 0 || bay == 8) return 3;
            if (bay == 1 || bay == 7) return 2;
            return bay % 2 == 0 ? 0 : 1;
        }
        public static int Rate(int room) => Tier(room) switch { 3 => 365, 2 => 285, 1 => 225, _ => 185 };
        public static string Category(int category) => category switch
        {
            1 => "Standard king", 2 => "Double queen", 3 => "Executive deluxe", 4 => "Premium suite", _ => "Any room"
        };

        public static Vector3 Door(int room)
        {
            float width = (East - West) / 9f;
            float x = West + (Bay(room) + .5f) * width;
            return new Vector3(x, Floor(room) * FloorHeight, North(room) ? 2.65f : -2.75f);
        }
        public static Quaternion Heading(int room) => North(room) ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        public static Vector3 Approach(int room) => Door(room) - Heading(room) * Vector3.forward * 1.05f;
        public static Vector3 Interior(int room) => Door(room) + Heading(room) * Vector3.forward * 2.35f;
        public static Vector3 RoomLocal(int room, Vector3 local) => Quaternion.Inverse(Heading(room)) * (local - Door(room));
    }
}
