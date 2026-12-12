using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesertLantern
{
    public static class ForestRegion
    {
        public const string SceneName = "RiversideEast";
        public const float Seam = 160;
        public const float TileWidth = 320;
        public const int TileCount = 6;
        public const float End = Seam + TileWidth * TileCount;
        public static string TileScene(int index) => index == 0 ? SceneName : $"RiversideEast{index + 1}";
        public static float TileStart(int index) => Seam + TileWidth * index;
        public static int TileAt(float x) => Mathf.Clamp(Mathf.FloorToInt((x - Seam) / TileWidth), 0, TileCount - 1);
        public static readonly Vector3 Hotel = new(532, 1.15f, 6);
        public static readonly Vector3[] Highway =
        {
            ForestLayout.Road[^1], new(194, 0, -43),
            new(239, 0, -55), new(278, 0, -78), new(325, 0, -82), new(369, 0, -67),
            new(417, 0, -44), new(476, 0, -37), new(565, 0, -65), new(660, 0, -93),
            new(746, 0, -60), new(842, 0, 10), new(935, 0, 42), new(1030, 0, 31),
            new(1129, 0, -33), new(1230, 0, -79), new(1335, 0, -70), new(1420, 0, -29),
            new(1525, 0, -14), new(1625, 0, -55), new(1683, 0, -81), new(1728, 0, -83),
            new(1773, 0, -66), new(1850, 0, -33), new(1931, 0, -51), new(2079, 0, -75)
        };
        public static readonly Vector3[] HotelDrive =
        {
            new(526, 0, -51), new(529, 0, -45), new(532, 0, -37), new(532, 0, -28)
        };
        public static readonly Vector3[] OverlookDrive =
        {
            new(280, 0, -79), new(279, 0, -100), new(267, 0, -115), new(254, 0, -119)
        };

        private static readonly System.Collections.Generic.List<Vector3> HotelApproach = ForestLayout.Sample(HotelDrive, 2);
        private static readonly System.Collections.Generic.List<Vector3> LodgeApproach = ForestLayout.Sample(EvergreenLayout.Drive, 2);
        private static readonly System.Collections.Generic.List<Vector3> OverlookApproach = ForestLayout.Sample(OverlookDrive, 2);

        public static bool NearJunction(Vector3 p) => ForestLayout.Distance(HotelApproach, p.x, p.z) < 5 ||
            ForestLayout.Distance(OverlookApproach, p.x, p.z) < 5 || ForestLayout.Distance(LodgeApproach, p.x, p.z) < 5;

        public static Vector3 Clamp(Vector3 position, Vector3 origin)
        {
            int tile = TileAt(position.x);
            if (position.x > Seam && !SceneManager.GetSceneByName(TileScene(tile)).isLoaded)
                position.x = origin.x < position.x ? TileStart(tile) - .02f : TileStart(tile + 1) + .02f;
            position.x = Mathf.Clamp(position.x, -154, End - 9);
            position.z = Mathf.Clamp(position.z, -151, 151);
            return position;
        }
    }
}
