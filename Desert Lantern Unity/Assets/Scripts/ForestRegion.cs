using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesertLantern
{
    /// <summary>
    /// Coordinate layout for the streamed county terrain. Six existing terrain scenes are
    /// arranged as a 3 by 2 grid; scene content and terrain data are reused without copies.
    /// </summary>
    public static class ForestRegion
    {
        public const string SceneName = "RiversideEast";
        public const float Seam = 160;
        public const float TileWidth = 320;
        public const int Columns = 3, Rows = 2, TileCount = Columns * Rows;
        public const float MinZ = -160;
        public const float End = Seam + TileWidth * Columns;
        public const float MaxZ = MinZ + TileWidth * Rows;

        public static string TileScene(int index) => index == 0 ? SceneName : $"RiversideEast{index + 1}";
        public static float TileStart(int index) => Seam + TileWidth * (index % Columns);
        public static float TileStartZ(int index) => MinZ + TileWidth * (index / Columns);
        public static int TileAt(float x) => Mathf.Clamp(Mathf.FloorToInt((x - Seam) / TileWidth), 0, Columns - 1);
        public static int TileAt(Vector3 point)
        {
            int column = Mathf.Clamp(Mathf.FloorToInt((point.x - Seam) / TileWidth), 0, Columns - 1);
            int row = Mathf.Clamp(Mathf.FloorToInt((point.z - MinZ) / TileWidth), 0, Rows - 1);
            return row * Columns + column;
        }

        public static Vector3 TilePosition(int index) => new(TileStart(index), -3, TileStartZ(index));
        public static Bounds TileBounds(int index) => new(
            new Vector3(TileStart(index) + TileWidth * .5f, 0, TileStartZ(index) + TileWidth * .5f),
            new Vector3(TileWidth, 1000, TileWidth));

        public static float DistanceToTile(int index, Vector3 point)
        {
            Bounds bounds = TileBounds(index);
            float dx = Mathf.Max(bounds.min.x - point.x, 0, point.x - bounds.max.x);
            float dz = Mathf.Max(bounds.min.z - point.z, 0, point.z - bounds.max.z);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public static readonly Vector3 Hotel = new(400, 1.15f, -22);
        public static readonly Vector3[] Highway =
        {
            ForestLayout.Road[^1], new(194, 0, -43), new(239, 0, -55), new(278, 0, -78),
            new(325, 0, -82), new(369, 0, -67), new(417, 0, -44), new(476, 0, -37),
            new(565, 0, -65), new(642, 0, -94), new(721, 0, -78), new(800, 0, -38),
            new(868, 0, 12), new(936, 0, 42), new(1004, 0, 35), new(1075, 0, 0),
            new(1090, 0, -40), new(1054, 0, -78), new(990, 0, -103), new(920, 0, -112),
            new(842, 0, -112), new(765, 0, -97), new(687, 0, -74), new(610, 0, -49),
            new(530, 0, -37), new(450, 0, -45), new(370, 0, -68), new(290, 0, -101),
            new(225, 0, -110), new(180, 0, -85), new(160, 0, -49)
        };
        public static readonly Vector3[] HotelDrive =
        {
            new(369, 0, -67), new(378, 0, -51), new(388, 0, -38), new(397.8f, 0, -28.7f)
        };
        public static readonly Vector3[] OverlookDrive =
        {
            new(278, 0, -78), new(263, 0, -95), new(244, 0, -112), new(236, 0, -128)
        };
        public static readonly Vector3[] UpscaleDrive =
        {
            new(812, 0, 316), new(832, 0, 333), new(853, 0, 350), new(872, 0, 365)
        };

        // Interconnected arterials and neighborhood blocks use the same coordinate data for
        // physical road meshes, the world-location route graph, county map, and HUD map.
        public static readonly Vector3[] CityBoulevard =
        {
            new(278, 0, -78), new(288, 0, -49), new(320, 0, -18), new(365, 0, 8),
            new(425, 0, 34), new(495, 0, 61), new(570, 0, 84), new(640, 0, 100),
            new(730, 0, 110), new(830, 0, 112), new(930, 0, 110), new(1030, 0, 108), new(1100, 0, 102)
        };
        public static readonly Vector3[] CityNorthSouth =
        {
            new(640, 0, -150), new(640, 0, -100), new(640, 0, -50), new(640, 0, 0),
            new(640, 0, 50), new(640, 0, 100), new(640, 0, 150), new(640, 0, 200),
            new(640, 0, 260), new(640, 0, 320), new(640, 0, 390), new(640, 0, 470)
        };
        public static readonly Vector3[] RuralStreet = { new(190, 0, -135), new(270, 0, -135), new(345, 0, -135) };
        public static readonly Vector3[] RuralShopfront = { new(190, 0, -90), new(270, 0, -90), new(345, 0, -90) };
        public static readonly Vector3[] RuralConnector = { new(239, 0, -55), new(240, 0, -70), new(240, 0, -90), new(240, 0, -135), new(240, 0, -150) };
        public static readonly Vector3[] SuburbanStreet = { new(350, 0, 8), new(425, 0, 8), new(500, 0, 8) };
        public static readonly Vector3[] SuburbanFrontStreet = { new(350, 0, 52), new(425, 0, 52), new(500, 0, 52) };
        public static readonly Vector3[] SuburbanRearStreet = { new(350, 0, 107), new(425, 0, 107), new(500, 0, 107) };
        public static readonly Vector3[] SuburbanConnector = { new(425, 0, 34), new(425, 0, 18), new(425, 0, 8), new(425, 0, -15), new(425, 0, -45) };
        public static readonly Vector3[] MainStreet = { new(515, 0, 16), new(575, 0, 16), new(630, 0, 16) };
        public static readonly Vector3[] MainStreetFront = { new(515, 0, 61), new(575, 0, 61), new(630, 0, 61) };
        public static readonly Vector3[] MainStreetRear = { new(515, 0, 118), new(575, 0, 118), new(630, 0, 118) };
        public static readonly Vector3[] MainStreetConnector = { new(570, 0, 84), new(570, 0, 70), new(570, 0, 25) };
        public static readonly Vector3[] RealEstateStreet = { new(330, 0, 216), new(405, 0, 216), new(480, 0, 216) };
        public static readonly Vector3[] RealEstateRearStreet = { new(330, 0, 270), new(405, 0, 270), new(480, 0, 270) };
        public static readonly Vector3[] RealEstateConnector = { new(425, 0, 62), new(425, 0, 118), new(425, 0, 170), new(425, 0, 216) };
        public static readonly Vector3[] CommercialStreet = { new(185, 0, 220), new(270, 0, 220), new(355, 0, 220) };
        public static readonly Vector3[] CommercialSouthStreet = { new(185, 0, 284), new(270, 0, 284), new(355, 0, 284) };
        public static readonly Vector3[] CommercialConnector = { new(278, 0, -78), new(278, 0, 5), new(270, 0, 100), new(270, 0, 180), new(270, 0, 230) };
        public static readonly Vector3[] CityStreet = { new(650, 0, 166), new(720, 0, 166), new(790, 0, 166) };
        public static readonly Vector3[] CitySouthStreet = { new(650, 0, 220), new(720, 0, 220), new(790, 0, 220) };
        public static readonly Vector3[] CityNorthStreet = { new(650, 0, 290), new(720, 0, 290), new(790, 0, 290) };
        public static readonly Vector3[] CityCenterConnector = { new(640, 0, 150), new(640, 0, 175), new(640, 0, 230), new(640, 0, 290), new(640, 0, 350) };
        public static readonly Vector3[] ShoppingStreet = { new(820, 0, 264), new(920, 0, 264), new(1020, 0, 264), new(1090, 0, 264) };
        public static readonly Vector3[] ShoppingRearStreet = { new(820, 0, 350), new(920, 0, 350), new(1020, 0, 350), new(1090, 0, 350) };
        public static readonly Vector3[] ShoppingConnector = { new(812, 0, 316), new(830, 0, 300), new(860, 0, 270) };
        public static readonly Vector3[] LakesideStreet = { new(910, 0, 65), new(1000, 0, 65), new(1090, 0, 65) };
        public static readonly Vector3[] LakesideNorthStreet = { new(910, 0, 205), new(1000, 0, 205), new(1090, 0, 205) };
        public static readonly Vector3[] LakesideConnector = { new(1030, 0, 108), new(1030, 0, 140), new(1030, 0, 205) };
        public static readonly Vector3[] PoliceStationAccess = { new(640, 0, 290), new(680, 0, 290), new(700, 0, 285) };
        public static readonly Vector3[] SecurityCenterAccess = { new(1020, 0, 350), new(1060, 0, 350), new(1060, 0, 380) };
        public static readonly Vector3[][] CityRoads =
        {
            CityBoulevard, CityNorthSouth, RuralStreet, RuralShopfront, RuralConnector,
            SuburbanStreet, SuburbanFrontStreet, SuburbanRearStreet, SuburbanConnector,
            MainStreet, MainStreetFront, MainStreetRear, MainStreetConnector,
            RealEstateStreet, RealEstateRearStreet, RealEstateConnector,
            CommercialStreet, CommercialSouthStreet, CommercialConnector,
            CityStreet, CitySouthStreet, CityNorthStreet, CityCenterConnector,
            ShoppingStreet, ShoppingRearStreet, ShoppingConnector,
            LakesideStreet, LakesideNorthStreet, LakesideConnector,
            PoliceStationAccess, SecurityCenterAccess
        };

        public static readonly Vector3 LakeCenter = new(1005, 1.32f, 160);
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
            position.x = Mathf.Clamp(position.x, -154, End - 9);
            position.z = Mathf.Clamp(position.z, MinZ + 9, MaxZ - 9);

            if (origin.x < Seam)
            {
                position.z = Mathf.Clamp(position.z, -151, 151);
                if (position.x >= Seam && !SceneManager.GetSceneByName(TileScene(TileAt(position))).isLoaded)
                    position.x = Seam - .02f;
                return position;
            }

            int originTile = TileAt(origin), targetTile = TileAt(position);
            if (originTile == targetTile || SceneManager.GetSceneByName(TileScene(targetTile)).isLoaded)
                return position;

            Bounds bounds = TileBounds(originTile);
            if (position.x < bounds.min.x) position.x = bounds.min.x + .02f;
            else if (position.x > bounds.max.x) position.x = bounds.max.x - .02f;
            if (position.z < bounds.min.z) position.z = bounds.min.z + .02f;
            else if (position.z > bounds.max.z) position.z = bounds.max.z - .02f;
            return position;
        }
    }
}
