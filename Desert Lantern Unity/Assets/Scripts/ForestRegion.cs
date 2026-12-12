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

        public static readonly Vector3[] UpscaleDrive =
        {
            new(1350, 0, -1), new(1350, 0, 12), new(1350, 0, 25), new(1350, 0, 38)
        };

        // A compact local road grid connects the county districts to the existing scenic highway.
        public static readonly Vector3[] CityBoulevard =
        {
            new(278, 0, -78), new(291, 0, -55), new(311, 0, -30), new(338, 0, -10),
            new(420, 0, 1), new(540, 0, 4), new(690, 0, 4), new(850, 0, 3),
            new(1010, 0, 2), new(1170, 0, 0), new(1330, 0, -1), new(1500, 0, -3),
            new(1665, 0, -7), new(1825, 0, -13), new(1975, 0, -24), new(2070, 0, -42)
        };
        public static readonly Vector3[] RuralStreet = { new(240, 0, 38), new(620, 0, 38) };
        public static readonly Vector3[] RuralShopfront = { new(236, 0, 3), new(420, 0, 3) };
        public static readonly Vector3[] SuburbanStreet = { new(440, 0, 76), new(785, 0, 76) };
        public static readonly Vector3[] SuburbanFrontStreet = { new(570, 0, 46), new(785, 0, 46) };
        public static readonly Vector3[] SuburbanRearStreet = { new(570, 0, 96), new(785, 0, 96) };
        public static readonly Vector3[] MainStreet = { new(800, 0, 58), new(1135, 0, 58) };
        public static readonly Vector3[] MainStreetFront = { new(800, 0, 20), new(1135, 0, 20) };
        public static readonly Vector3[] CityStreet = { new(1190, 0, 27), new(1610, 0, 27) };
        public static readonly Vector3[] CitySouthStreet = { new(1190, 0, 78), new(1610, 0, 78) };
        public static readonly Vector3[] CommercialStreet = { new(1620, 0, -47), new(1740, 0, -47) };
        public static readonly Vector3[] CommercialSouthStreet = { new(1620, 0, 3), new(1740, 0, 3) };
        public static readonly Vector3[] LakesideStreet = { new(1850, 0, 23), new(2070, 0, 23) };
        public static readonly Vector3[] LakesideSouthStreet = { new(1850, 0, 82), new(2070, 0, 82) };
        public static readonly Vector3[] RuralConnector = { new(369, 0, -67), new(376, 0, -35), new(385, 0, -5), new(385, 0, 3), new(385, 0, 38), new(385, 0, 76) };
        public static readonly Vector3[] SuburbanConnector = { new(565, 0, -65), new(575, 0, -36), new(603, 0, 4), new(603, 0, 46), new(603, 0, 96) };
        public static readonly Vector3[] RealEstateStreet = { new(1070, 0, -47), new(1240, 0, -47) };
        public static readonly Vector3[] RealEstateConnector = { new(1129, 0, -33), new(1129, 0, -40), new(1129, 0, -47) };
        public static readonly Vector3[] MainStreetConnector = { new(842, 0, 10), new(850, 0, 28), new(850, 0, 58) };
        public static readonly Vector3[] CityWestConnector = { new(1230, 0, -79), new(1250, 0, -43), new(1250, 0, -1), new(1250, 0, 27), new(1250, 0, 78) };
        public static readonly Vector3[] CommercialConnector = { new(1625, 0, -55), new(1620, 0, -47), new(1620, 0, -20), new(1620, 0, 3) };
        public static readonly Vector3[] CityCenterConnector = { new(1420, 0, -29), new(1430, 0, -1), new(1430, 0, 27), new(1430, 0, 78) };
        public static readonly Vector3[] PoliceStationAccess = { new(1430, 0, 78), new(1490, 0, 78), new(1512, 0, 95) };
        public static readonly Vector3[] ShoppingStreet = { new(1570, 0, 45), new(1885, 0, 45) };
        public static readonly Vector3[] ShoppingRearStreet = { new(1570, 0, 137), new(1885, 0, 137) };
        public static readonly Vector3[] SecurityCenterAccess = { new(1812, 0, 137), new(1812, 0, 125) };
        public static readonly Vector3[] ShoppingConnector = { new(1773, 0, -66), new(1770, 0, -34), new(1780, 0, -7), new(1780, 0, 15), new(1780, 0, 45), new(1780, 0, 96), new(1780, 0, 137) };
        public static readonly Vector3[] LakesideConnector = { new(1931, 0, -51), new(1935, 0, -24), new(1940, 0, -13), new(1940, 0, 13), new(1940, 0, 23), new(1940, 0, 82) };
        public static readonly Vector3[][] CityRoads =
        {
            CityBoulevard, RuralStreet, RuralShopfront, SuburbanStreet, SuburbanFrontStreet, SuburbanRearStreet,
            MainStreet, MainStreetFront, CityStreet, CitySouthStreet,
            CommercialStreet, CommercialSouthStreet, LakesideStreet, LakesideSouthStreet,
            RuralConnector, SuburbanConnector, RealEstateStreet, RealEstateConnector,
            new[] { new Vector3(690, 0, 4), new Vector3(690, 0, 46), new Vector3(690, 0, 90), new Vector3(690, 0, 104) },
            MainStreetConnector, CityWestConnector, CommercialConnector,
            CityCenterConnector, PoliceStationAccess, ShoppingStreet, ShoppingRearStreet, SecurityCenterAccess,
            ShoppingConnector, LakesideConnector
        };
        public static readonly Vector3 LakeCenter = new(1982, 1.32f, 134);
        public static float LakeSiteEdge(float x, float z) =>
            Mathf.Max(Mathf.Abs(x - LakeCenter.x) - 91f, Mathf.Abs(z - LakeCenter.z) - 25f);

        private static readonly System.Collections.Generic.List<Vector3> HotelApproach = ForestLayout.Sample(HotelDrive, 2);
        private static readonly System.Collections.Generic.List<Vector3> LodgeApproach = ForestLayout.Sample(EvergreenLayout.Drive, 2);
        private static readonly System.Collections.Generic.List<Vector3> OverlookApproach = ForestLayout.Sample(OverlookDrive, 2);
        private static readonly System.Collections.Generic.List<Vector3> UpscaleApproach = ForestLayout.Sample(UpscaleDrive, 2);

        public static bool NearJunction(Vector3 p) => ForestLayout.Distance(HotelApproach, p.x, p.z) < 5 ||
            ForestLayout.Distance(OverlookApproach, p.x, p.z) < 5 || ForestLayout.Distance(LodgeApproach, p.x, p.z) < 5 ||
            ForestLayout.Distance(UpscaleApproach, p.x, p.z) < 5;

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
