using UnityEngine;
using UnityEngine.Rendering;

namespace DesertLantern
{
    internal sealed partial class MotelWorld
    {
        private Material cityStone, cityTimber, cityGlass, cityRoof, cityCarpet, cityGold, cityBoard,
            cityRestaurantBoard, cityBarBoard, cityRetailBoard, cityFuelBoard, cityServiceBoard, cityLamp;
        private Material upscaleStone, upscaleTimber, upscalePale, upscaleLobby, upscaleBrass, upscaleWater;
        private Material cityLake, cityAsphalt;

        public void BuildRegionalCity(Terrain terrain)
        {
            Transform parent = terrain.transform.parent;
            PrepareCityFinishes();
            foreach (CityBusinessSite business in CityBusinessLayout.Sites)
            {
                if (business.Position.x < terrain.transform.position.x ||
                    business.Position.x >= terrain.transform.position.x + terrain.terrainData.size.x)
                    continue;
                var position = business.Position;
                position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
                Transform site = HotelNode(parent, business.Name, position);
                BuildCityBusiness(site, business);
            }
            BuildShoppingCenterParking(terrain, parent);
            BuildDistrictWayfinding(terrain, parent);
            if (ForestRegion.LakeCenter.x - 94 >= terrain.transform.position.x &&
                ForestRegion.LakeCenter.x + 94 < terrain.transform.position.x + terrain.terrainData.size.x)
            {
                cityLake ??= Surface(new Color32(75, 137, 151, 224), .02f, 8, .84f, .04f);
                var center = ForestRegion.LakeCenter;
                center.y = terrain.SampleHeight(center) + terrain.transform.position.y + .12f;
                RiversideBox(parent, "Evergreen Lake", center.x, center.y, center.z, 182, .16f, 48, cityLake);
                RiversideBox(parent, "Evergreen Lake shore promenade", center.x, center.y - .03f, center.z - 27.8f,
                    180, .12f, 5.2f, cityStone, GroundLayer);
                BuildRegionalSign(parent, "EVERGREEN LAKE", new Vector3(center.x - 38, center.y + 2.2f, center.z - 31), 14, 1.2f,
                    new Color32(246, 228, 190, 255));
            }
        }

        private void BuildCityBusiness(Transform site, CityBusinessSite business)
        {
            PrepareCityFinishes();
            float width = business.Footprint.x, depth = business.Footprint.y;
            bool mall = business.Classification == "Shopping mall";
            bool office = business.PublicFacility || business.Classification.IndexOf("office", System.StringComparison.OrdinalIgnoreCase) >= 0;
            float height = mall ? 8.2f : business.Classification == "Commercial services" || office ? 5.2f : 4.1f;
            float half = width * .5f, front = -depth * .5f, rear = depth * .5f;
            Material sign = business.Classification switch
            {
                "Restaurant" => cityRestaurantBoard,
                "Bar" => cityBarBoard,
                "Retail" => cityRetailBoard,
                "Fuel station" or "Fuel and convenience" => cityFuelBoard,
                _ => cityServiceBoard
            };

            RiversideBox(site, "Commercial premises · concrete floor", 0, -.065f, 0, width, .13f, depth, cityStone, GroundLayer);
            RiversideBox(site, "Rear masonry wall", 0, height * .5f, rear, width, height, .28f, cityStone, SolidLayer);
            RiversideBox(site, "West masonry wall", -half, height * .5f, 0, .28f, height, depth, cityStone, SolidLayer);
            RiversideBox(site, "East masonry wall", half, height * .5f, 0, .28f, height, depth, cityStone, SolidLayer);
            RiversideBox(site, "Front left pier", -half * .5f - .52f, height * .5f, front, half - 1.04f, height, .28f, cityStone, SolidLayer);
            RiversideBox(site, "Front right pier", half * .5f + .52f, height * .5f, front, half - 1.04f, height, .28f, cityStone, SolidLayer);
            RiversideBox(site, "Storefront lintel", 0, height - .18f, front, width, .36f, .30f, cityTimber, SolidLayer);
            RiversideBox(site, mall ? "Galleria glazed facade" : "Continuous storefront glazing", 0,
                mall ? 3.05f : 1.65f, front + .025f, width - 2.2f, mall ? 5.05f : 2.55f, .10f, cityGlass);
            RiversideBox(site, "Parapet roof", 0, height + .04f, 0, width + .42f, .26f, depth + .42f, cityRoof, SolidLayer);
            RiversideBox(site, "Entrance apron", 0, -.074f, front - 4.7f, Mathf.Min(width + 8, 29), .11f, 9.5f, cityStone, GroundLayer);
            RiversideBox(site, "Front walk", 0, -.026f, front - 1.4f, width + 1.8f, .09f, 2.2f, cityGold, GroundLayer);

            Transform entry = HotelNode(site, business.Name + " entrance", new Vector3(0, 0, front - .12f));
            float doorWidth = mall ? 2.25f : 1.18f;
            Transform hinge = HotelNode(entry, "Entrance door hinge", new Vector3(-doorWidth * .5f, 0, 0));
            RiversideBox(hinge, "Solid glass entrance door", doorWidth * .5f, 1.10f, 0, doorWidth, 2.2f, .12f, cityTimber, SolidLayer);
            var entrance = entry.gameObject.AddComponent<CityBusinessEntrance>();
            entrance.Configure(business.Id, business.Name, hinge);
            RiversideBox(site, "Entrance canopy", 0, height + .62f, front - 1.55f,
                mall ? 15f : 6.2f, .18f, mall ? 4.6f : 3.3f, cityTimber, SolidLayer);
            float signWidth = Mathf.Min(width - 1, mall ? 30f : 15f);
            RiversideBox(site, "Business identity panel", 0, height - .74f, front - .18f, signWidth, .82f, .20f, sign);
            TextMesh letters = Sign(business.Name.ToUpperInvariant(), new Vector3(0, height - .74f, front - .291f),
                mall ? .42f : .32f, new Color32(247, 235, 212, 255));
            letters.transform.SetParent(site, false);
            letters.transform.localPosition = new Vector3(0, height - .74f, front - .291f);
            letters.fontStyle = FontStyle.Bold;
            letters.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            // A sparse road-facing lot, so the district blocks read as useful businesses rather than scenery.
            for (int stall = -1; stall <= 1; stall++)
            {
                float x = stall * 3.15f;
                RiversideBox(site, "Parking stall end line", x, -.012f, front - 7.0f, .07f, .022f, 3.6f, cityGold);
            }
            AddCityInterior(site, business, width, depth);
            if (business.Classification == "Fuel station" || business.Classification == "Fuel and convenience")
                BuildFuelPumps(site, front, width);
            if (business.Classification == "Automotive")
                BuildServiceBay(site, front, width, height);
        }

        private void AddCityInterior(Transform site, CityBusinessSite business, float width, float depth)
        {
            float half = width * .5f;
            if (business.Classification == "Shopping mall")
            {
                BuildMallInterior(site, width, depth);
                return;
            }
            bool food = business.Classification == "Restaurant" || business.Classification == "Bar";
            if (business.PublicFacility)
            {
                BuildCivicFacilityInterior(site, business, width, depth);
                return;
            }
            if (food)
            {
                RiversideBox(site, "Service counter base", 0, .56f, depth * .30f, width * .66f, 1.12f, .85f, cityTimber, SolidLayer);
                RiversideBox(site, "Service counter stone top", 0, 1.16f, depth * .30f, width * .68f, .11f, .96f, cityGold);
                int tables = Mathf.Clamp(Mathf.FloorToInt(width / 5f), 2, 5);
                for (int i = 0; i < tables; i++)
                {
                    float x = (i - (tables - 1) * .5f) * (width / (tables + 1));
                    float z = -depth * .16f;
                    RiversideBox(site, "Dining table", x, .77f, z, 1.65f, .10f, 1.10f, cityTimber);
                    RiversideBox(site, "Table pedestal", x, .38f, z, .12f, .72f, .12f, cityRoof);
                    for (int side = -1; side <= 1; side += 2)
                        RiversideBox(site, "Dining seat", x + side * .86f, .46f, z, .42f, .92f, .44f, cityCarpet);
                }
                if (business.Classification == "Restaurant")
                    RiversideBox(site, "Kitchen pass and food service", 0, 1.35f, depth * .43f, width * .52f, 1.2f, .42f, cityGold, SolidLayer);
            }
            else if (business.Classification.Contains("Fuel") || business.Classification == "Retail")
            {
                int shelves = Mathf.Clamp(Mathf.FloorToInt(width / 5.4f), 2, 5);
                for (int row = 0; row < shelves; row++)
                {
                    float x = (row - (shelves - 1) * .5f) * 3.25f;
                    RiversideBox(site, "Retail aisle shelf", x, 1.14f, depth * .08f, .86f, 2.2f, depth * .52f, cityTimber, SolidLayer);
                    for (int level = 0; level < 3; level++)
                        RiversideBox(site, "Stock shelf", x, .56f + level * .58f, depth * .08f, 1.00f, .09f, depth * .48f, cityGold);
                }
                RiversideBox(site, "Checkout counter", -half * .60f, .63f, -depth * .38f, 2.6f, 1.26f, .68f, cityTimber, SolidLayer);
            }
            else if (business.Classification == "Automotive")
            {
                RiversideBox(site, "Service desk", -half * .55f, .58f, -depth * .34f, 3.0f, 1.16f, .75f, cityTimber, SolidLayer);
                RiversideBox(site, "Vehicle service bay divider", half * .18f, 1.8f, depth * .23f, .20f, 3.6f, depth * .8f, cityStone, SolidLayer);
                for (int bay = 0; bay < 2; bay++)
                {
                    float x = half * .40f + bay * 3.5f;
                    RiversideBox(site, "Vehicle lift platform", x, .18f, depth * .20f, 2.0f, .20f, depth * .48f, cityRoof, SolidLayer);
                    for (int side = -1; side <= 1; side += 2)
                        RiversideBox(site, "Lift post", x + side * .8f, 1.28f, depth * .20f, .12f, 2.5f, .12f, cityRoof, SolidLayer);
                }
            }
            else
            {
                RiversideBox(site, "Reception desk", 0, .60f, -depth * .34f, Mathf.Min(5.5f, width * .42f), 1.2f, .75f, cityTimber, SolidLayer);
                int stations = Mathf.Clamp(Mathf.FloorToInt(width / 5.5f), 2, 5);
                for (int i = 0; i < stations; i++)
                {
                    float x = (i - (stations - 1) * .5f) * 3.5f;
                    RiversideBox(site, "Workspace table", x, .75f, depth * .08f, 1.9f, .12f, 1.15f, cityTimber, SolidLayer);
                    RiversideBox(site, "Workspace chair", x, .48f, depth * .08f - .90f, .52f, .96f, .50f, cityCarpet);
                    RiversideBox(site, "Commercial storage rack", x, 1.25f, depth * .36f, 2.3f, 2.5f, .24f, cityRoof);
                }
            }
        }

        private void BuildCivicFacilityInterior(Transform site, CityBusinessSite business, float width, float depth)
        {
            float front = -depth * .5f;
            RiversideBox(site, "Public service reception counter", 0, .58f, front + depth * .28f,
                Mathf.Min(7.2f, width * .42f), 1.16f, .72f, cityTimber, SolidLayer);
            RiversideBox(site, "Accessible service desk", -width * .27f, .38f, front + depth * .28f,
                2.6f, .76f, .78f, cityGold, SolidLayer);
            for (int desk = 0; desk < 3; desk++)
            {
                float x = (desk - 1) * width * .25f;
                RiversideBox(site, "Public service workstation", x, .74f, 0, 2.25f, .12f, 1.05f, cityTimber, SolidLayer);
                RiversideBox(site, "Workstation monitor", x, 1.16f, -.12f, .56f, .48f, .10f, cityGlass);
            }

            if (business.Id == "regional-police")
            {
                RiversideBox(site, "Police report interview table", width * .28f, .43f, depth * .24f,
                    2.6f, .12f, 1.0f, cityTimber, SolidLayer);
                RiversideBox(site, "Interview room privacy partition", width * .18f, 1.45f, depth * .17f,
                    .14f, 2.9f, depth * .31f, cityStone, SolidLayer);
                RiversideBox(site, "Police dispatch radio desk", -width * .23f, .66f, depth * .28f,
                    3.5f, 1.32f, .78f, cityRoof, SolidLayer);
                RiversideBox(site, "Dispatch incident board", -width * .22f, 2.0f, depth * .45f,
                    4.8f, 1.1f, .10f, cityServiceBoard);
                BuildRegionalSign(site, "INCIDENT REPORTING · DISPATCH", new Vector3(0, 3.1f, front + .38f), 10.5f, .52f,
                    new Color32(246, 228, 190, 255));
            }
            else if (business.Id == "security-operations")
            {
                RiversideBox(site, "Central camera wall", 0, 2.15f, depth * .46f, width * .70f, 2.35f, .14f, cityRoof);
                for (int row = 0; row < 2; row++)
                for (int column = 0; column < 4; column++)
                    RiversideBox(site, "Security camera monitor", (column - 1.5f) * 2.8f, 2.55f - row * .92f,
                        depth * .46f - .09f, 2.55f, .72f, .055f,
                        row == 0 && column == 0 ? cityLamp : cityGlass);
                RiversideBox(site, "Security dispatch console", 0, .56f, depth * .13f, width * .68f,
                    1.12f, .92f, cityTimber, SolidLayer);
                BuildRegionalSign(site, "LIVE CAMERA MONITORING · COUNTY PATROL", new Vector3(0, 4.7f, depth * .46f), 13f, .42f,
                    new Color32(246, 228, 190, 255));
            }
            else if (business.Id == "county-courthouse")
            {
                RiversideBox(site, "Municipal service waiting benches", -width * .25f, .36f, 0, 2.8f, .72f, .46f, cityCarpet);
                RiversideBox(site, "Permit and licensing counter", width * .25f, .62f, depth * .22f, 3.4f, 1.24f, .75f, cityTimber, SolidLayer);
            }
            else if (business.Id == "county-insurance")
            {
                RiversideBox(site, "Insurance claim desk", -width * .24f, .62f, depth * .15f, 3.1f, 1.24f, .78f, cityTimber, SolidLayer);
                RiversideBox(site, "Policy and risk display", width * .22f, 1.18f, depth * .34f, 3.3f, 2.36f, .20f, cityGold);
                RiversideBox(site, "Insurance office meeting table", 0, .42f, -depth * .25f, 2.6f, .10f, .95f, cityCarpet);
            }
        }

        private void BuildMallInterior(Transform site, float width, float depth)
        {
            RiversideBox(site, "Galleria central concourse", 0, .012f, 0, width - 4, .035f, 7.4f, cityCarpet, GroundLayer);
            string[] shops = { "APPAREL", "ELECTRONICS", "HOME & LIVING", "BOOKS", "GIFTS", "OUTDOOR" };
            for (int row = -1; row <= 1; row += 2)
            for (int i = 0; i < shops.Length; i++)
            {
                float x = (i - (shops.Length - 1) * .5f) * 12.2f;
                float z = row * depth * .28f;
                RiversideBox(site, "Mall shop glass frontage", x, 1.65f, z, 8.7f, 3.3f, .10f, cityGlass);
                RiversideBox(site, "Mall shop side pier", x - 4.45f, 1.65f, z, .18f, 3.3f, .22f, cityTimber);
                RiversideBox(site, "Mall shop side pier", x + 4.45f, 1.65f, z, .18f, 3.3f, .22f, cityTimber);
                RiversideBox(site, "Mall storefront sign", x, 3.52f, z - row * .08f, 7.7f, .55f, .28f, cityRetailBoard);
                TextMesh sign = Sign(shops[i], new Vector3(x, 3.50f, z - row * .25f), .22f,
                    new Color32(247, 235, 212, 255));
                sign.transform.SetParent(site, false);
                sign.transform.localPosition = new Vector3(x, 3.50f, z - row * .25f);
                sign.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            RiversideBox(site, "Food court service counter", 0, .62f, depth * .40f, width * .56f, 1.24f, .78f, cityTimber, SolidLayer);
            RiversideBox(site, "Food court counter top", 0, 1.30f, depth * .40f, width * .58f, .10f, .88f, cityGold);
            for (int table = 0; table < 6; table++)
            {
                float x = (table - 2.5f) * 10.2f;
                float z = depth * .12f;
                RiversideBox(site, "Food court table", x, .78f, z, 2.2f, .10f, 1.25f, cityTimber);
                RiversideBox(site, "Food court table pedestal", x, .39f, z, .14f, .72f, .14f, cityRoof);
                for (int side = -1; side <= 1; side += 2)
                    RiversideBox(site, "Food court seat", x + side * 1.15f, .48f, z, .48f, .92f, .48f, cityCarpet);
            }
            RiversideBox(site, "Galleria directory plinth", 0, .64f, -depth * .22f, 1.55f, 1.28f, 1.1f, cityTimber, SolidLayer);
            BuildRegionalSign(site, "EVERGREEN GALLERIA · FOOD COURT", new Vector3(0, 4.6f, depth * .46f), 22, 1.0f,
                new Color32(246, 228, 190, 255));
        }

        private void BuildShoppingCenterParking(Terrain terrain, Transform parent)
        {
            float tileStart = terrain.transform.position.x;
            float tileEnd = tileStart + terrain.terrainData.size.x;
            float start = Mathf.Max(1580, tileStart), end = Mathf.Min(1860, tileEnd);
            if (end <= start) return;
            cityAsphalt ??= Surface(new Color32(67, 73, 69, 255), .16f, 18, .12f);
            float centerX = (start + end) * .5f;
            float ground = terrain.SampleHeight(new Vector3(centerX, 0, 91)) + terrain.transform.position.y;
            RiversideBox(parent, "Galleria shared parking field", centerX, ground + .035f, 91, end - start, .07f, 84, cityAsphalt, GroundLayer);
            for (float x = start + 3; x < end - 2; x += 6)
            {
                bool mallBay = x >= 1665 && x <= 1755;
                bool westStoreBay = x >= 1614 && x <= 1642;
                bool eastStoreBay = x >= 1798 && x <= 1826;
                if (mallBay || westStoreBay || eastStoreBay) continue;
                RiversideBox(parent, "Galleria parking stall line", x, ground + .085f, 53, .065f, .025f, 4.4f, cityGold);
                RiversideBox(parent, "Galleria parking stall line", x, ground + .085f, 124, .065f, .025f, 4.4f, cityGold);
            }
        }

        private void BuildDistrictWayfinding(Terrain terrain, Transform parent)
        {
            (string name, Vector3 position, float width)[] signs =
            {
                ("REAL ESTATE DISTRICT", new Vector3(1084, 0, -56), 14f),
                ("COMMERCIAL PARK", new Vector3(1638, 0, -59), 13f),
                ("SHOPPING DISTRICT", new Vector3(1590, 0, 39), 13f)
            };
            foreach (var sign in signs)
            {
                if (sign.position.x < terrain.transform.position.x ||
                    sign.position.x >= terrain.transform.position.x + terrain.terrainData.size.x) continue;
                Vector3 position = sign.position;
                float ground = terrain.SampleHeight(position) + terrain.transform.position.y;
                position.y = ground + 2.3f;
                for (int side = -1; side <= 1; side += 2)
                    RiversideBox(parent, sign.name + " roadside sign support", position.x + side * sign.width * .42f,
                        ground + 1.15f, position.z, .16f, 2.3f, .16f, cityTimber, SolidLayer);
                BuildRegionalSign(parent, sign.name, position, sign.width, 1.25f,
                    new Color32(246, 228, 190, 255));
            }
        }

        private void BuildFuelPumps(Transform site, float front, float width)
        {
            RiversideBox(site, "Fuel canopy", 0, 4.45f, front - 7.2f, Mathf.Min(width + 9, 29), .24f, 8.2f, cityRoof, SolidLayer);
            for (int pump = -1; pump <= 1; pump++)
            {
                float x = pump * 4.1f, z = front - 7.2f;
                RiversideBox(site, "Fuel pump pedestal", x, .75f, z, .78f, 1.5f, .72f, cityTimber, SolidLayer);
                RiversideBox(site, "Fuel pump display", x, 1.13f, z - .38f, .52f, .38f, .08f, cityGlass);
                RiversideBox(site, "Fuel pump hose", x + .48f, .73f, z, .08f, .86f, .08f, cityRoof);
            }
        }

        private void BuildServiceBay(Transform site, float front, float width, float height)
        {
            RiversideBox(site, "Workshop service sign", 0, height + .55f, front - .17f, Mathf.Min(width - 1, 15), .65f, .20f, cityServiceBoard);
            TextMesh title = Sign("SERVICE  ·  WASH  ·  REPAIR", new Vector3(0, height + .55f, front - .281f), .24f,
                new Color32(247, 235, 212, 255));
            title.transform.SetParent(site, false);
            title.transform.localPosition = new Vector3(0, height + .55f, front - .281f);
            title.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        private void PrepareCityFinishes()
        {
            if (cityStone != null) return;
            PrepareRiversideFinishes();
            cityStone = Surface(new Color32(166, 158, 143, 255), .35f, 24, .16f);
            cityTimber = Surface(new Color32(89, 66, 46, 255), .20f, 20, .22f);
            cityGlass = Surface(new Color32(92, 126, 132, 192), .04f, 16, .77f);
            cityRoof = Surface(new Color32(48, 55, 52, 255), .28f, 18, .24f);
            cityCarpet = Surface(new Color32(112, 85, 74, 255), .12f, 18, .2f);
            cityGold = Surface(new Color32(198, 173, 113, 255), .16f, 14, .25f);
            cityRestaurantBoard = Surface(new Color32(119, 71, 43, 255), .16f, 12);
            cityBarBoard = Surface(new Color32(86, 64, 78, 255), .16f, 12);
            cityRetailBoard = Surface(new Color32(58, 82, 108, 255), .16f, 12);
            cityFuelBoard = Surface(new Color32(130, 105, 53, 255), .16f, 12);
            cityServiceBoard = Surface(new Color32(62, 76, 72, 255), .16f, 12);
            cityBoard = Surface(new Color32(43, 63, 57, 255), .12f, 12);
            cityLamp = Surface(new Color32(248, 224, 176, 255), .04f, 10, .5f, .1f);
        }

        public void BuildUpscaleHotel(Transform site, Transform[] doors, GameObject[] furnishings,
            out Transform leftEntry, out Transform rightEntry, out Transform lift, out Transform[] liftGates)
        {
            PrepareCityFinishes();
            const float floors = UpscaleHotelLayout.FloorHeight;
            float width = UpscaleHotelLayout.East - UpscaleHotelLayout.West;
            float towerDepth = 27f;
            upscaleStone ??= Surface(new Color32(174, 164, 145, 255), .22f, 27, .14f);
            upscaleTimber ??= Surface(new Color32(83, 59, 41, 255), .15f, 19, .20f);
            upscalePale ??= Surface(new Color32(225, 216, 196, 255), .10f, 22, .16f);
            upscaleLobby ??= Surface(new Color32(111, 82, 65, 255), .10f, 20, .24f);
            upscaleBrass ??= Surface(new Color32(183, 148, 83, 255), .11f, 16, .36f, .22f);
            upscaleWater ??= Surface(new Color32(71, 151, 170, 210), .02f, 8, .82f, .06f);
            var stone = upscaleStone; var timber = upscaleTimber; var pale = upscalePale;
            var lobby = upscaleLobby; var brass = upscaleBrass; var water = upscaleWater;

            RiversideBox(site, "Grand Evergreen arrival court", 0, -.11f, -37f, 70, .22f, 18, cityStone, GroundLayer);
            RiversideBox(site, "Porte cochere pavers", 0, -.015f, -32.4f, 24, .15f, 11.2f, stone, GroundLayer);
            RiversideBox(site, "Covered porte cochere roof", 0, 4.30f, -32.6f, 24, .48f, 11.8f, timber, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
            {
                RiversideBox(site, "Stone porte cochere pier", side * 10.3f, 2.12f, -35.7f, 1.05f, 4.2f, 1.12f, stone, SolidLayer);
                RiversideBox(site, "Valet canopy sconce", side * 7.4f, 4.02f, -29.6f, .46f, .09f, .24f, cityLamp);
                RiversideBox(site, "Valet parking bay", side * 20.3f, -.03f, -38.6f, 3.2f, .08f, 10, cityStone, GroundLayer);
            }
            // Four-story guest tower: continuous corridor, twelve rooms per side on each level.
            for (int floor = 0; floor < UpscaleHotelLayout.FloorCount; floor++)
            {
                float y = floor * floors;
                float floorDepth = floor == 0 ? UpscaleHotelLayout.Rear - UpscaleHotelLayout.Front : towerDepth;
                float floorCenter = floor == 0 ? (UpscaleHotelLayout.Rear + UpscaleHotelLayout.Front) * .5f : .5f;
                RiversideBox(site, $"Guest tower floor {floor + 1}", 0, y - .06f, floorCenter, width, .14f, floorDepth, pale, GroundLayer);
                if (floor > 0)
                    RiversideBox(site, $"Guest tower ceiling {floor + 1}", 0, y + 3.35f, .5f, width, .16f, towerDepth, pale, SolidLayer);
                RiversideBox(site, $"West end wall {floor + 1}", UpscaleHotelLayout.West, y + 1.62f, .5f, .24f, 3.24f, towerDepth, stone, SolidLayer);
                RiversideBox(site, $"East stair enclosure north wall {floor + 1}", UpscaleHotelLayout.East, y + 1.62f, 8.4f,
                    .24f, 3.24f, 10.2f, stone, SolidLayer);
                RiversideBox(site, $"East stair enclosure south wall {floor + 1}", UpscaleHotelLayout.East, y + 1.62f, -8.4f,
                    .24f, 3.24f, 10.2f, stone, SolidLayer);
                RiversideBox(site, $"Main guest corridor {floor + 1}", 0, y + .07f, 0, width - 1.6f, .028f, 4.5f, lobby);
                for (int side = -1; side <= 1; side += 2)
                {
                    float exterior = side * 12.9f;
                    RiversideBox(site, $"Masonry end elevation {floor + 1}", 0, y + 2.14f, exterior,
                        width - 1.0f, 1.12f, .26f, stone, SolidLayer);
                    RiversideBox(site, $"Window ribbon {floor + 1}", 0, y + 2.11f, exterior - side * .025f,
                        width - 2.0f, 1.78f, .08f, cityGlass);
                    RiversideBox(site, $"Timber belt {floor + 1}", 0, y + 3.13f, exterior, width + .14f, .24f, .42f, timber);
                }
            }
            for (int room = 0; room < doors.Length; room++)
            {
                Transform suite = HotelNode(site, $"Room {UpscaleHotelLayout.Number(room)} · {UpscaleHotelLayout.Category(UpscaleHotelLayout.Tier(room) + 1)}",
                    UpscaleHotelLayout.Door(room));
                suite.localRotation = UpscaleHotelLayout.Heading(room);
                doors[room] = BuildUpscaleSuite(suite, room, out furnishings[room], stone, timber, pale, brass, lobby);
            }

            // Lobby, restaurant, bar, event suite, pool and fitness wings occupy the ground floor.
            BuildUpscaleLobby(site, stone, timber, pale, brass, lobby);
            BuildUpscaleAmenities(site, stone, timber, pale, brass, water, lobby);
            RiversideBox(site, "Lobby glazed front · west", -13.65f, 1.6f, UpscaleHotelLayout.Front,
                23.1f, 3.2f, .15f, cityGlass);
            RiversideBox(site, "Lobby glazed front · east", 13.65f, 1.6f, UpscaleHotelLayout.Front,
                23.1f, 3.2f, .15f, cityGlass);
            RiversideBox(site, "Lobby entrance header", 0, 3.26f, UpscaleHotelLayout.Front, 5.0f, .28f, .32f, timber, SolidLayer);
            for (int side = -1; side <= 1; side += 2)
                RiversideBox(site, "Lobby entrance stone jamb", side * 2.35f, 1.61f, UpscaleHotelLayout.Front,
                    .30f, 3.22f, .38f, stone, SolidLayer);
            RiversideBox(site, "Guest wing covered connector floor", 27.55f, .015f, -10.2f, 4.6f, .10f, 25.6f, stone, GroundLayer);
            RiversideBox(site, "Guest wing covered connector canopy", 27.55f, 3.58f, -10.2f, 4.6f, .25f, 25.6f, timber, SolidLayer);
            for (int post = 0; post < 5; post++)
                RiversideBox(site, "Guest wing covered connector post", 29.63f, 1.76f, -21.1f + post * 5.45f,
                    .18f, 3.45f, .18f, brass, SolidLayer);
            RiversideBox(site, "Grand Evergreen crest panel", 0, 3.02f, UpscaleHotelLayout.Front - .18f, 16, 1.02f, .30f, cityBoard);
            TextMesh crest = Sign("GRAND  EVERGREEN", new Vector3(0, 3.02f, UpscaleHotelLayout.Front - .351f), .40f,
                new Color32(245, 229, 190, 255));
            crest.transform.SetParent(site, false);
            crest.transform.localPosition = new Vector3(0, 3.02f, UpscaleHotelLayout.Front - .351f);
            crest.fontStyle = FontStyle.Bold;
            crest.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var vestibule = HotelNode(site, "Automatic entrance", new Vector3(0, 0, UpscaleHotelLayout.Front));
            leftEntry = HotelNode(vestibule, "Grand Evergreen left automatic slider", Vector3.zero);
            rightEntry = HotelNode(vestibule, "Grand Evergreen right automatic slider", Vector3.zero);
            RiversideBox(leftEntry, "Automatic glass door", -.55f, 1.15f, 0, 1.10f, 2.30f, .10f, cityGlass, SolidLayer);
            RiversideBox(rightEntry, "Automatic glass door", .55f, 1.15f, 0, 1.10f, 2.30f, .10f, cityGlass, SolidLayer);

            liftGates = new Transform[UpscaleHotelLayout.FloorCount];
            Transform shaft = HotelNode(site, "Grand Evergreen elevator shaft", new Vector3(UpscaleHotelLayout.Elevator.x, 0, UpscaleHotelLayout.Elevator.z));
            RiversideBox(shaft, "Elevator rear wall", 0, floors * 2, .86f, 2.65f, floors * 4, .18f, stone, SolidLayer);
            RiversideBox(shaft, "Elevator west wall", -1.32f, floors * 2, 0, .16f, floors * 4, 1.8f, stone, SolidLayer);
            RiversideBox(shaft, "Elevator east wall", 1.32f, floors * 2, 0, .16f, floors * 4, 1.8f, stone, SolidLayer);
            for (int floor = 0; floor < liftGates.Length; floor++)
            {
                liftGates[floor] = HotelNode(shaft, $"Grand Evergreen lift landing {floor + 1}", new Vector3(0, floor * floors + 1.15f, -.72f));
                RiversideBox(liftGates[floor], "Lift call panel", 1.55f, 0, 0, .20f, .85f, .14f, brass);
            }
            lift = HotelNode(shaft, "Grand Evergreen elevator cabin", Vector3.zero);
            RiversideBox(lift, "Elevator cabin floor", 0, -.055f, 0, 2.45f, .11f, 1.55f, brass, GroundLayer);
            RiversideBox(lift, "Elevator cabin rear", 0, 1.38f, .70f, 2.45f, 2.7f, .12f, timber, SolidLayer);
            RiversideBox(lift, "Elevator cabin west", -1.18f, 1.38f, 0, .12f, 2.7f, 1.4f, timber, SolidLayer);
            RiversideBox(lift, "Elevator cabin east", 1.18f, 1.38f, 0, .12f, 2.7f, 1.4f, timber, SolidLayer);
            BuildUpscaleStair(site, 1, timber, brass);
            _ = water;
        }

        private Transform BuildUpscaleSuite(Transform suite, int room, out GameObject furnishings,
            Material stone, Material timber, Material pale, Material brass, Material carpet)
        {
            const float roomWidth = 5.5f, roomDepth = 10.45f;
            RiversideBox(suite, "Suite floor", 0, .02f, roomDepth * .48f, roomWidth, .06f, roomDepth, carpet, GroundLayer);
            RiversideBox(suite, "Suite left partition", -roomWidth * .5f, 1.58f, roomDepth * .5f, .12f, 3.05f, roomDepth, pale, SolidLayer);
            RiversideBox(suite, "Suite right partition", roomWidth * .5f, 1.58f, roomDepth * .5f, .12f, 3.05f, roomDepth, pale, SolidLayer);
            RiversideBox(suite, "Suite exterior wall", 0, 1.62f, roomDepth, roomWidth, 3.18f, .20f, stone, SolidLayer);
            RiversideBox(suite, "Room divider", 0, 1.45f, 2.10f, roomWidth - .18f, 2.85f, .12f, pale, SolidLayer);
            RiversideBox(suite, "Room window", 0, 2.0f, roomDepth - .12f, 3.95f, 1.38f, .07f, cityGlass);
            var hinge = HotelNode(suite, "Suite entry hinge", new Vector3(-.66f, 0, 0));
            RiversideBox(hinge, "Suite entry door", .66f, 1.12f, 0, 1.28f, 2.24f, .11f, timber, SolidLayer);
            furnishings = HotelNode(suite, "Suite furniture and fixtures", Vector3.zero).gameObject;
            int tier = UpscaleHotelLayout.Tier(room);
            RiversideBox(furnishings.transform, tier == 1 ? "Twin queen bed left" : "King bed", -1.12f, .41f, 4.38f,
                tier == 1 ? 1.70f : 2.12f, .78f, 2.20f, pale, SolidLayer);
            RiversideBox(furnishings.transform, "Layered duvet", -1.12f, .82f, 4.37f,
                tier == 1 ? 1.65f : 2.05f, .12f, 1.90f, stone);
            RiversideBox(furnishings.transform, "Walnut headboard", -1.12f, 1.0f, 5.46f, 2.4f, 1.04f, .16f, timber);
            RiversideBox(furnishings.transform, "Nightstand", .65f, .48f, 4.35f, .62f, .96f, .59f, timber);
            RiversideBox(furnishings.transform, "Writing desk", 1.54f, .78f, 2.05f, 1.45f, .12f, .67f, timber, SolidLayer);
            RiversideBox(furnishings.transform, "Desk chair", 1.54f, .46f, 1.27f, .52f, .92f, .50f, carpet);
            RiversideBox(furnishings.transform, "Television", 0, 1.65f, 2.0f, 1.10f, .68f, .09f, cityBoard);
            RiversideBox(furnishings.transform, "Bathroom wall", 1.63f, 1.43f, 7.95f, .14f, 2.86f, 4.55f, stone, SolidLayer);
            RiversideBox(furnishings.transform, "Vanity", 1.93f, .55f, 9.52f, .82f, .94f, .58f, timber);
            RiversideBox(furnishings.transform, "Marble vanity top", 1.93f, 1.04f, 9.52f, .95f, .08f, .69f, pale);
            RiversideBox(furnishings.transform, "Shower enclosure", .35f, 1.04f, 9.57f, .12f, 1.95f, 1.46f, cityGlass);
            RiversideBox(furnishings.transform, tier == 3 ? "Suite kitchenette" : "Luggage bench", -.4f, .55f, 7.45f,
                1.85f, .95f, .58f, tier == 3 ? brass : timber, SolidLayer);
            if (tier >= 2)
            {
                RiversideBox(furnishings.transform, "Suite lounge chair", .95f, .48f, 6.3f, .82f, .93f, .80f, carpet);
                RiversideBox(furnishings.transform, "Lounge table", -.08f, .46f, 6.15f, .78f, .11f, .58f, timber);
            }
            furnishings.SetActive(false);
            return hinge;
        }

        private void BuildUpscaleLobby(Transform site, Material stone, Material timber, Material pale, Material brass, Material carpet)
        {
            RiversideBox(site, "Lobby floor finish", 0, .015f, -20.2f, 45, .05f, 13.0f, carpet, GroundLayer);
            RiversideBox(site, "Reception desk stone base", -9.2f, .62f, -22.0f, 8.2f, 1.24f, 1.06f, stone, SolidLayer);
            RiversideBox(site, "Reception desk brass worktop", -9.2f, 1.28f, -22.0f, 8.45f, .12f, 1.18f, brass);
            RiversideBox(site, "Concierge writing desk", 8.3f, .62f, -22.0f, 5.4f, 1.24f, .92f, timber, SolidLayer);
            RiversideBox(site, "Lobby fireplace surround", 0, 1.65f, -18.3f, 4.5f, 3.3f, .62f, stone, SolidLayer);
            RiversideBox(site, "Fireplace dark inset", 0, 1.18f, -17.96f, 2.35f, 1.58f, .10f, cityRoof);
            RiversideBox(site, "Lobby lounge sofa", 0, .53f, -21.5f, 6.0f, .92f, .94f, carpet, SolidLayer);
            RiversideBox(site, "Lobby coffee table", 0, .41f, -19.3f, 2.55f, .10f, 1.10f, timber);
            RiversideBox(site, "Grand piano", 13.1f, .57f, -22.2f, 2.8f, .74f, 1.9f, cityBoard, SolidLayer);
            RiversideBox(site, "Lobby feature ceiling", 0, 3.46f, -20.2f, 36, .20f, 13.0f, pale, SolidLayer);
            RiversideBox(site, "Hotel dining room carpet", -17.3f, .012f, -20.1f, 14, .04f, 13.0f, carpet, GroundLayer);
            RiversideBox(site, "Restaurant host station", -21.5f, .58f, -24.0f, 4.2f, 1.16f, .72f, timber, SolidLayer);
            RiversideBox(site, "Restaurant service counter", -16.9f, 1.28f, -14.8f, 11.8f, 1.42f, 1.04f, timber, SolidLayer);
            for (int i = 0; i < 6; i++)
            {
                float x = -21.7f + (i % 3) * 4.2f;
                float z = -23.5f + (i / 3) * 4.5f;
                RiversideBox(site, "Restaurant table", x, .76f, z, 1.72f, .12f, 1.12f, brass);
                for (int side = -1; side <= 1; side += 2)
                    RiversideBox(site, "Restaurant chair", x + side * 1.05f, .48f, z, .46f, .96f, .48f, carpet);
            }
            RiversideBox(site, "Cocktail lounge bar", 17.2f, .66f, -20.4f, 12.8f, 1.32f, 1.12f, timber, SolidLayer);
            RiversideBox(site, "Cocktail bar brass rail", 17.2f, 1.34f, -20.4f, 13.0f, .10f, 1.2f, brass);
            for (int stool = 0; stool < 6; stool++)
                RiversideBox(site, "Cocktail bar stool", 12.2f + stool * 2f, .49f, -18.9f, .58f, .98f, .58f, carpet);
        }

        private void BuildUpscaleAmenities(Transform site, Material stone, Material timber, Material pale,
            Material brass, Material water, Material carpet)
        {
            RiversideBox(site, "Indoor pool hall foundation", 33.2f, -.08f, 0, 15, .20f, 27, stone, GroundLayer);
            RiversideBox(site, "Indoor swimming pool", 33.2f, .13f, 1.2f, 9.2f, .18f, 18, water);
            RiversideBox(site, "Pool glass north wall", 33.2f, 2.7f, 13.5f, 15, 5.4f, .22f, cityGlass, SolidLayer);
            RiversideBox(site, "Pool glass south wall", 33.2f, 2.7f, -13.4f, 15, 5.4f, .22f, cityGlass, SolidLayer);
            RiversideBox(site, "Spa and changing rooms", 33.2f, 1.55f, -15.8f, 15, 3.1f, 5.0f, pale, SolidLayer);
            RiversideBox(site, "Towel station", 37.8f, .88f, -15.4f, 2.1f, 1.76f, .58f, timber, SolidLayer);
            RiversideBox(site, "Fitness center floor", -34.0f, .02f, 2.6f, 13, .08f, 20, carpet, GroundLayer);
            RiversideBox(site, "Fitness treadmill one", -37.5f, .72f, 3.6f, 1.1f, 1.44f, 2.0f, cityRoof, SolidLayer);
            RiversideBox(site, "Fitness treadmill two", -34.0f, .72f, 3.6f, 1.1f, 1.44f, 2.0f, cityRoof, SolidLayer);
            RiversideBox(site, "Fitness weights rack", -30.2f, 1.00f, 5.4f, 2.3f, 2.0f, .72f, timber, SolidLayer);
            RiversideBox(site, "Conference room", -33.5f, 1.58f, -13.6f, 14, 3.16f, 6.3f, pale, SolidLayer);
            RiversideBox(site, "Conference boardroom table", -33.5f, .78f, -13.7f, 8.6f, .16f, 2.1f, timber, SolidLayer);
            for (int chair = 0; chair < 8; chair++)
            {
                float x = -37.0f + (chair % 4) * 2.3f;
                float z = chair / 4 == 0 ? -11.6f : -15.9f;
                RiversideBox(site, "Meeting room chair", x, .48f, z, .62f, .95f, .62f, carpet);
            }
            RiversideBox(site, "Business center worktop", -31.6f, .76f, -6.4f, 8.0f, .12f, 1.1f, timber);
            RiversideBox(site, "Business center monitor", -31.6f, 1.30f, -6.4f, 1.08f, .85f, .12f, cityBoard);
            RiversideBox(site, "Event and spa annex roof", 33.2f, 5.6f, 0, 15.8f, .26f, 28.6f, timber, SolidLayer);
            RiversideBox(site, "Landscaped hotel terrace", 0, -.06f, 22.6f, 40, .12f, 7, cityStone, GroundLayer);
            for (int bench = 0; bench < 4; bench++)
            {
                float x = -14.4f + bench * 9.6f;
                RiversideBox(site, "Terrace timber seat", x, .30f, 22.6f, 2.3f, .6f, .54f, timber, SolidLayer);
                RiversideBox(site, "Terrace cushion", x, .65f, 22.6f, 2.25f, .14f, .52f, carpet);
            }
            for (int side = -1; side <= 1; side += 2)
                RiversideBox(site, "Lobby wall sconce", side * 15f, 2.7f, -11.7f, .48f, .62f, .20f, brass);
        }

        private void BuildUpscaleStair(Transform site, int side, Material timber, Material brass)
        {
            float angle = 24.5f;
            const int treadCount = 20;
            float treadRise = UpscaleHotelLayout.FloorHeight / treadCount;
            const float run = 8.4f;
            for (int floor = 0; floor < UpscaleHotelLayout.FloorCount - 1; floor++)
            {
                bool risesNorth = (floor % 2) == 0;
                float z = risesNorth ? -4.0f : 4.0f;
                float y = floor * UpscaleHotelLayout.FloorHeight + UpscaleHotelLayout.FloorHeight * .5f;
                var stair = RiversideBox(site, $"Stair flight visual {floor + 1}", side * 26.2f, y, z,
                    2.45f, .22f, run, timber);
                stair.transform.localRotation = Quaternion.Euler(risesNorth ? -angle : angle, 0, 0);
                float direction = risesNorth ? 1f : -1f;
                float bottom = risesNorth ? z - run * .5f : z + run * .5f;
                for (int step = 0; step < treadCount; step++)
                {
                    float treadZ = bottom + direction * (step + .5f) * run / treadCount;
                    float treadTop = floor * UpscaleHotelLayout.FloorHeight + (step + 1) * treadRise;
                    RiversideBox(site, "Stair tread walking surface", side * 26.2f, treadTop - .075f,
                        treadZ, 2.45f, .15f, .455f, timber, GroundLayer);
                }
                RiversideBox(site, $"Stair landing {floor + 1}", side * 26.2f, (floor + 1) * UpscaleHotelLayout.FloorHeight - .07f,
                    risesNorth ? 5.1f : -5.1f, 2.7f, .16f, 2.5f, timber, GroundLayer);
                RiversideBox(site, $"Stair handrail {floor + 1}", side * 24.9f,
                    y + .88f, z, .08f, .12f, 8.1f, brass);
            }
        }
    }
}
