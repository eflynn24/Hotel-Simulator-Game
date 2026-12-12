using UnityEngine;
using UnityEngine.SceneManagement;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private readonly Terrain[] regionTiles = new Terrain[ForestRegion.TileCount];
        private AsyncOperation regionalLoad;
        private int loadingTile = -1;
        private bool arriveAtBudgetHotel;
        private Vector3? arriveAtOpenWorldPosition;
        private bool wasAtRegionalProperty;
        private Renderer hotelFacade;
        private int shownRenovation = -1;
        private MaterialPropertyBlock facadeProperties;
        private Terrain regionalTerrain => regionTiles[ForestRegion.TileAt(ForestRegion.Hotel.x)];

        private void UpdateRegionalTravel()
        {
            if (lan != null || playerCar == null || caretaker == null)
                return;

            float x = arriveAtOpenWorldPosition?.x ?? (arriveAtUpscaleHotel ? UpscaleHotelLayout.Origin.x : arriveAtEvergreen ? EvergreenLayout.Origin.x :
                arriveAtBudgetHotel ? ForestRegion.Hotel.x : caretaker.Position.x);
            if (regionalLoad != null)
            {
                if (!regionalLoad.isDone)
                    return;
                if (loadingTile >= 0)
                    AttachRegionalTile(loadingTile);
                regionalLoad = null;
                loadingTile = -1;
            }

            if (arriveAtBudgetHotel && regionalTerrain != null)
            {
                arriveAtBudgetHotel = false;
                caretaker.Warp(ForestRegion.Hotel + RiversideHotelLayout.Spawn);
                caretaker.SetHeading(Quaternion.identity);
                yaw = 0;

                PlaceCamera(1);
                StartWaypointRoute();
            }

            if (arriveAtEvergreen && evergreenBuilding != null)
            {
                arriveAtEvergreen = false;
                caretaker.Warp(EvergreenLayout.Origin + EvergreenLayout.Spawn);
                caretaker.SetHeading(Quaternion.identity);
                yaw = 0;
                PlaceCamera(1);
                StartWaypointRoute();
            }
            if (arriveAtUpscaleHotel && upscaleBuilding != null)
            {
                arriveAtUpscaleHotel = false;
                caretaker.Warp(UpscaleHotelLayout.Origin + UpscaleHotelLayout.Spawn);
                caretaker.SetHeading(Quaternion.identity);
                yaw = 0;
                PlaceCamera(1);
                StartWaypointRoute();
            }
            if (arriveAtOpenWorldPosition is Vector3 openWorldPosition)
            {
                int tile = ForestRegion.TileAt(openWorldPosition.x);
                if (openWorldPosition.x <= ForestRegion.Seam || regionTiles[tile] != null)
                {
                    arriveAtOpenWorldPosition = null;
                    caretaker.Warp(openWorldPosition);
                    caretaker.SetHeading(regionalMapHeading);
                    yaw = regionalMapHeading.eulerAngles.y;
                    PlaceCamera(1);
                    StartWaypointRoute();
                }
            }
            bool nearLodge = IsAtEvergreenSite;
            bool nearHotel = IsAtRiversideSite;
            bool nearUpscale = IsAtUpscaleSite;
            var lastVisited = Campaign.LastVisitedProperty;
            if (nearLodge && lastVisited != PropertyId.BusinessHotel && Campaign.Owned(EvergreenSlot))
                Campaign.Visit(EvergreenSlot);
            if (nearHotel && (!wasAtRegionalProperty || lastVisited != PropertyId.BudgetHotel) && Campaign.Owned(BudgetSlot))
                Campaign.Visit(BudgetSlot);
            if (nearUpscale && lastVisited != PropertyId.LuxuryHotel && Campaign.Owned(UpscaleSlot))
                Campaign.Visit(UpscaleSlot);
            else if (lastVisited is PropertyId.BudgetHotel or PropertyId.BusinessHotel && Mathf.Abs(x) < 37 && Mathf.Abs(caretaker.Position.z) < 20)
                Campaign.Visit(CountyPortfolio.MapSlot(PropertyId.RoadsideMotel));
            wasAtRegionalProperty = nearHotel;
            UpdateHotelFacade();

            for (int index = 0; index < regionTiles.Length; index++)
            {
                float start = ForestRegion.TileStart(index);
                bool nearPlayer = x >= start - 180 && x <= start + ForestRegion.TileWidth + 180;
                bool needsPoliceWorld = PoliceWorldAnchor(out float policeX) &&
                    policeX >= start - 180 && policeX <= start + ForestRegion.TileWidth + 180;
                if (regionTiles[index] == null && (nearPlayer || needsPoliceWorld))
                {
                    loadingTile = index;
                    regionalLoad = SceneManager.LoadSceneAsync(ForestRegion.TileScene(index), LoadSceneMode.Additive);
                    return;
                }
            }
            for (int index = 0; index < regionTiles.Length; index++)
            {
                float start = ForestRegion.TileStart(index);
                bool nearPlayer = x >= start - 240 && x <= start + ForestRegion.TileWidth + 240;
                bool nearPolice = PoliceWorldAnchor(out float policeX) &&
                    policeX >= start - 240 && policeX <= start + ForestRegion.TileWidth + 240;
                if (regionTiles[index] == null || nearPlayer || nearPolice)
                    continue;
                if (regionTiles[index] == regionalTerrain)
                    ReleaseRiversidePresentation();
                if (regionTiles[index] == evergreenTerrain) ReleaseEvergreen();
                if (regionTiles[index] == upscaleTerrain) ReleaseUpscale();
                Transform tileRoot = regionTiles[index].transform.parent;
                cityEntrances.RemoveAll(entrance => entrance == null || entrance.transform.IsChildOf(tileRoot));
                world.ReleaseRegionalRoadNetwork(regionTiles[index]);
                regionTiles[index] = null;
                ConnectRegionalTiles();
                regionalLoad = SceneManager.UnloadSceneAsync(ForestRegion.TileScene(index));
                return;
            }
        }

        private void AttachRegionalTile(int index)
        {
            Scene region = SceneManager.GetSceneByName(ForestRegion.TileScene(index));
            foreach (GameObject root in region.GetRootGameObjects())
            {
                regionTiles[index] = root.GetComponentInChildren<Terrain>();
                if (regionTiles[index] != null)
                    break;
            }
            Terrain terrain = regionTiles[index];
            if (terrain == null)
                throw new System.InvalidOperationException($"{region.name} needs a terrain tile.");
            ConnectRegionalTiles();
            world.BuildRegionalRoadNetwork(terrain);
            world.BuildRegionalCity(terrain);
            cityEntrances.AddRange(terrain.GetComponentsInChildren<CityBusinessEntrance>(true));
            if (policeCruiser == null && CityBusinessLayout.TryGet("regional-police", out CityBusinessSite policeSite) &&
                policeSite.Position.x >= terrain.transform.position.x &&
                policeSite.Position.x < terrain.transform.position.x + terrain.terrainData.size.x)
            {
                Vector3 patrol = new(1512, terrain.SampleHeight(new Vector3(1512, 0, 95)) + terrain.transform.position.y, 95);
                policeCruiser = world.CreateRegionalVehicle(patrol, Quaternion.Euler(0, 180, 0),
                    "Evergreen County patrol cruiser", new Color32(34, 58, 78, 255));
                AddFleetVehicle("county-patrol-cruiser", policeCruiser, PropertyId.None);
                AddPoliceLightbar(policeCruiser);
                policeCruiser.gameObject.SetActive(true);
            }
            if (terrain == regionalTerrain)
            {
                InitializeRiversideFleet();
                riversideBuilding = new GameObject(RiversideHotelLayout.Name).transform;
                riversideBuilding.SetParent(terrain.transform.parent, false);
                riversideBuilding.position = ForestRegion.Hotel;
                hotelFacade = world.BuildRiversideHotel(riversideBuilding, forestGround.asphalt, riversideDoors, riversideFurnishings);
                shownRenovation = -1;
                UpdateHotelFacade();
            }
            if (terrain == evergreenTerrain) LoadEvergreen(terrain);
            if (terrain == upscaleTerrain) LoadUpscale(terrain);
            BuildRegionalSigns(terrain);
            world.BuildRegionalRoadFurniture(terrain);
            Physics.SyncTransforms();
        }

        private void UpdateHotelFacade()
        {
            if (hotelFacade == null)
                return;
            int level = Campaign.Business(BudgetSlot).suiteLevel;
            if (level == shownRenovation)
                return;
            shownRenovation = level;
            var finish = level == 0 ? new Color32(71, 86, 75, 255) :
                level == 1 ? new Color32(94, 102, 84, 255) : new Color32(125, 118, 92, 255);
            facadeProperties ??= new MaterialPropertyBlock();
            facadeProperties.SetColor("_Color", finish);
            hotelFacade.SetPropertyBlock(facadeProperties);
        }

        private void ConnectRegionalTiles()
        {
            forestGround.terrain.SetNeighbors(null, null, regionTiles[0], null);
            for (int index = 0; index < regionTiles.Length; index++)
            {
                if (regionTiles[index] == null)
                    continue;
                Terrain west = index == 0 ? forestGround.terrain : regionTiles[index - 1];
                Terrain east = index + 1 < regionTiles.Length ? regionTiles[index + 1] : null;
                regionTiles[index].SetNeighbors(west, null, east, null);
            }
        }

        private void BuildRegionalSigns(Terrain terrain)
        {
            Transform parent = terrain.transform.parent;
            Color letters = new Color32(248, 225, 171, 255);
            Place("RIVERSIDE HOTEL   LEFT", 485, -43, 5.5f, 89f);
            Place("RIVERSIDE HOTEL   RIGHT", 565, -57, 5.7f, -89f);
            Place("RIVERSIDE SCENIC ROUTE", 811, -23, 6.3f, 75f);
            Place("DESERT LANTERN MOTEL  ↑", 1489, -26, 7, -89);
            Place("DESERT LANTERN MOTEL  ↑", 178, -40, 7.0f, -89f);
            Place("CEDAR OVERLOOK  →", 270, -69, 5.0f, 91f);
            Place("RIVERSIDE HOTEL", ForestRegion.Hotel.x - 8.2f, ForestRegion.Hotel.z - 34.7f, 5.6f, 0);
            Place("EVERGREEN LODGE   LEFT", 825, 12, 5.6f, 88f);
            Place("EVERGREEN LODGE   RIGHT", 889, 18, 5.6f, -88f);
            Place("EVERGREEN LODGE", 869, 48, 5.6f, 0);
            Place("CEDAR OVERLOOK", 254, -117.5f, 4.7f, 0);
            Place("RIVERSIDE SCENIC ROUTE", 2057, -83, 6.3f, 83f);
            Place("RURAL OUTSKIRTS", 287, -57, 7.8f, 90f);
            Place("SUBURBAN DISTRICT", 620, -65, 8.4f, 90f);
            Place("MAIN STREET", 1018, -23, 7.3f, 90f);
            Place("CITY CENTER", 1402, -34, 7.0f, 90f);
            Place("COMMERCIAL PARK", 1760, -39, 8.1f, 90f);
            Place("LAKESIDE DISTRICT", 1970, -35, 8.0f, 90f);

            void Place(string caption, float x, float z, float width, float yaw)
            {
                if (x < terrain.transform.position.x || x >= terrain.transform.position.x + ForestRegion.TileWidth)
                    return;
                var post = new GameObject(caption + " sign").transform;
                post.SetParent(parent, false);
                var ground = new Vector3(x, 0, z);
                ground.y = terrain.SampleHeight(ground) + terrain.transform.position.y;
                post.SetPositionAndRotation(ground, Quaternion.Euler(0, yaw, 0));
                for (int side = -1; side <= 1; side += 2)
                {
                    var support = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    support.name = "Roadside sign post";
                    support.SetParent(post, false);
                    support.localPosition = new Vector3(side * width * .36f, .77f, 0);
                    support.localScale = new Vector3(.14f, 1.54f, .14f);
                }
                world.BuildRegionalSign(post, caption, new Vector3(0, 1.55f, -.02f), width, .56f, letters);
            }
        }
    }
}
