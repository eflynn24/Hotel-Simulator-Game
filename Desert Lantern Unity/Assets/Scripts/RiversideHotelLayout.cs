using UnityEngine;

namespace DesertLantern
{
    public static class RiversideHotelLayout
    {
        public const string Name = "Riverside Hotel";
        public const int RoomCount = 20;
        public const float UpperFloor = 3.25f;
        public const float West = -19.25f, East = 19.25f, Front = -6.5f, Rear = 15.6f;
        public const float SouthHall = 6.05f, NorthHall = 9.1f, Hall = 7.55f;
        public static readonly Vector3 StairFoot = new(0, 0, .05f);
        public static readonly Vector3 StairHead = new(0, UpperFloor, SouthHall + .018f);
        public static bool OnStairs(Vector3 position)
        {
            Vector3 local = position - ForestRegion.Hotel;
            return Mathf.Abs(local.x) < 1.7f && local.z >= StairFoot.z - .18f &&
                local.z <= StairHead.z + .35f && local.y >= -.12f && local.y <= UpperFloor + .18f;
        }
        public static readonly Vector3 Spawn = new(0, 0, -4.7f);
        public static readonly Vector3 Computer = new(6.1f, 1.06f, -.84f);
        public static readonly Vector3 DeskApproach = new(6.1f, 0, -1.91f);
        public static readonly Vector3 Housekeeping = new(7.7f, 0, 4.5f);
        public static readonly Vector3 Laundry = new(5.3f, 0, 2.55f);
        public static readonly Vector3 Inventory = new(14.8f, 0, 4.55f);
        public static readonly Vector3 Maintenance = new(12.45f, 0, 2.75f);
        public static readonly Vector3 Breakfast = new(-14.6f, 0, -2.5f);
        public static readonly Vector3 Dining = new(-10.2f, 0, -3.2f);
        public static readonly Vector3 Vending = new(17.25f, 0, 7.9f);
        public static readonly Vector3 GuestQueue = new(4.8f, 0, -2.8f);

        internal readonly struct Room
        {
            public readonly int Number;
            public readonly Vector3 Door;
            public readonly float Width, Depth;
            public readonly bool North;
            public Room(int number, float x, float floor, bool north, float width, float depth)
            {
                Number = number;
                North = north;
                Width = width;
                Depth = depth;
                Door = new Vector3(x, floor, north ? NorthHall : SouthHall);
            }
        }

        // Index order preserves the rooms and categories stored in existing campaigns.
        private static readonly Room[] Rooms =
        {
            LowerNorth(101, 0), LowerNorth(102, 1), LowerNorth(103, 2),
            UpperSouth(209, 1), UpperSouth(210, 2),
            LowerNorth(104, 3), LowerNorth(105, 4), UpperNorth(205, 4),
            UpperNorth(201, 0), UpperNorth(207, 6),
            new(106, -16.5f, 0, false, 5.5f, 5.95f),
            new(107, -11f, 0, false, 5.5f, 5.95f),
            UpperNorth(202, 1), UpperNorth(203, 2), UpperNorth(204, 3),
            UpperNorth(206, 5), UpperSouth(212, 3), UpperSouth(213, 4),
            UpperSouth(208, 0), UpperSouth(214, 5)
        };

        internal static readonly int[] DisplayOrder =
            { 0, 1, 2, 5, 6, 10, 11, 8, 12, 13, 14, 7, 15, 9, 18, 3, 4, 16, 17, 19 };

        private static Room LowerNorth(int number, int bay) => new(number, West + (bay + .5f) * 7.7f, 0, true, 7.7f, Rear - NorthHall);
        private static Room UpperNorth(int number, int bay)
        {
            // Family rooms take the corners and give more floor area to the second bed.
            float[] widths = { 6.75f, 5, 5, 5, 5, 5, 6.75f };
            float x = West;
            for (int i = 0; i < bay; i++) x += widths[i];
            return new Room(number, x + widths[bay] * .5f, UpperFloor, true, widths[bay], Rear - NorthHall);
        }

        private static Room UpperSouth(int number, int bay)
        {
            int wing = bay < 3 ? -1 : 1;
            int strand = bay % 3;
            float[] widths = wing < 0 ? new float[] { 6.5f, 5, 5 } : new float[] { 5, 5, 6.5f };
            float x = wing < 0 ? West : 2.75f;
            for (int i = 0; i < strand; i++) x += widths[i];
            return new Room(number, x + widths[strand] * .5f, UpperFloor, false, widths[strand], SouthHall - Front);
        }

        public static float SiteEdge(float x, float z)
        {
            Vector3 relative = new Vector3(x, 0, z) - ForestRegion.Hotel;
            return Mathf.Max(Mathf.Abs(relative.x) - 32, Mathf.Abs(relative.z - 8) - 46);
        }

        public static bool Contains(Vector3 point) => SiteEdge(point.x, point.z) <= 0;
        internal static Room GetRoom(int room) => Rooms[room];
        public static int Number(int room) => Rooms[room].Number;
        public static Vector3 Door(int room) => Rooms[room].Door;
        public static Quaternion RoomHeading(int room) => Rooms[room].North ? Quaternion.identity : Quaternion.Euler(0, 180, 0);
        public static Vector3 Approach(int room) => Door(room) - RoomHeading(room) * Vector3.forward * .84f;
        public static Vector3 Interior(int room) => Door(room) + RoomHeading(room) * Vector3.forward * 2.15f;
        public static Vector3 RoomLocal(int room, Vector3 local) => Quaternion.Inverse(RoomHeading(room)) * (local - Door(room));
        public static int Tier(int room) => room % 10 >= 8 ? 2 : room % 10 >= 5 ? 1 : 0;
        public static string Category(int room) => CategoryName(Tier(room) + 1);
        public static string CategoryName(int category) => category switch { 3 => "Family", 2 => "Double", 1 => "Standard", _ => "Any" };
        public static int CategoryCapacity(int category) => category switch { 3 => 4, 2 => 6, 1 => 10, _ => RoomCount };
        public static int NightlyRate(int room) => Tier(room) switch { 2 => 136, 1 => 108, _ => 85 };

        internal static bool IsInside(int room, Vector3 point)
        {
            Vector3 at = RoomLocal(room, point);
            return Mathf.Abs(at.y) < .72f && at.z > .06f && at.z < Rooms[room].Depth &&
                Mathf.Abs(at.x) < Rooms[room].Width * .5f;
        }

        public static bool TryRoom(Vector3 point, out int room)
        {
            Vector3 local = point - ForestRegion.Hotel;
            for (int i = 0; i < Rooms.Length; i++)
            {
                Vector3 at = RoomLocal(i, local);
                if (IsInside(i, local) || Mathf.Abs(at.y) < .72f && at.z >= -1.25f && at.z <= .06f && Mathf.Abs(at.x) < .9f)
                {
                    room = i;
                    return true;
                }
            }
            room = -1;
            return false;
        }
    }
}
