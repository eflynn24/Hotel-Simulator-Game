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
        private Terrain regionalTerrain => regionTiles[ForestRegion.TileAt(ForestRegion.Hotel)];

        private void UpdateRegionalTravel()
        {
            if (lan != null || playerCar == null || caretaker == null)
                return;

            Vector3 travelPoint = arriveAtOpenWorldPosition ?? (arriveAtUpscaleHotel ? UpscaleHotelLayout.Origin : arriveAtEvergreen ? EvergreenLayout.Origin :
                arriveAtBudgetHotel ? ForestRegion.Hotel : caretaker.Position);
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
                int tile = ForestRegion.TileAt(openWorldPosition);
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
            else if (lastVisited is PropertyId.BudgetHotel or PropertyId.BusinessHotel && Mathf.Abs(caretaker.Position.x) < 37 && Mathf.Abs(caretaker.Position.z) < 20)
                Campaign.Visit(CountyPortfolio.MapSlot(PropertyId.RoadsideMotel));
            wasAtRegionalProperty = nearHotel;
            UpdateHotelFacade();

            for (int index = 0; index < regionTiles.Length; index++)
            {
                bool nearPlayer = ForestRegion.DistanceToTile(index, travelPoint) <= 180;
                bool needsPoliceWorld = PoliceWorldAnchor(out Vector3 policePosition) &&
                    ForestRegion.DistanceToTile(index, policePosition) <= 180;
                if (regionTiles[index] == null && (nearPlayer || needsPoliceWorld))
                {
                    loadingTile = index;
                    regionalLoad = SceneManager.LoadSceneAsync(ForestRegion.TileScene(index), LoadSceneMode.Additive);
                    return;
                }
            }
            for (int index = 0; index < regionTiles.Length; index++)
            {
                bool nearPlayer = ForestRegion.DistanceToTile(index, travelPoint) <= 240;
                bool nearPolice = PoliceWorldAnchor(out Vector3 policePosition) &&
                    ForestRegion.DistanceToTile(index, policePosition) <= 240;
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
            Transform tileRoot = terrain.transform.parent;
            Vector3 shift = ForestRegion.TilePosition(index) - terrain.transform.position;
            tileRoot.position += shift;
            ConnectRegionalTiles();
            world.BuildRegionalRoadNetwork(terrain);
            world.BuildRegionalCity(terrain);
            cityEntrances.AddRange(terrain.GetComponentsInChildren<CityBusinessEntrance>(true));
            if (policeCruiser == null && CityBusinessLayout.TryGet("regional-police", out CityBusinessSite policeSite) &&
                ForestRegion.TileBounds(index).Contains(policeSite.Position))
            {
                Vector3 patrol = CountyPortfolio.PoliceStation;
                patrol.y = terrain.SampleHeight(patrol) + terrain.transform.position.y;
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
                int column = index % ForestRegion.Columns;
                int row = index / ForestRegion.Columns;
                Terrain west = column > 0 ? regionTiles[index - 1] : index == 0 ? forestGround.terrain : null;
                Terrain east = column + 1 < ForestRegion.Columns ? regionTiles[index + 1] : null;
                Terrain north = row + 1 < ForestRegion.Rows ? regionTiles[index + ForestRegion.Columns] : null;
                Terrain south = row > 0 ? regionTiles[index - ForestRegion.Columns] : null;
                regionTiles[index].SetNeighbors(west, north, east, south);
            }
        }

        private void BuildRegionalSigns(Terrain terrain)
        {
            Transform parent = terrain.transform.parent;
            Color letters = new Color32(248, 225, 171, 255);
            Place("RIVERSIDE HOTEL   LEFT", 380, -47, 5.5f, 89f);
            Place("RIVERSIDE HOTEL   RIGHT", 425, -64, 5.7f, -89f);
            Place("RIVERSIDE SCENIC ROUTE", 810, -27, 6.3f, 75f);
            Place("DESERT LANTERN MOTEL  ↑", 178, -40, 7.0f, -89f);
            Place("CEDAR OVERLOOK  →", 252, -92, 5.0f, 91f);
            Place("RIVERSIDE HOTEL", ForestRegion.Hotel.x - 8.2f, ForestRegion.Hotel.z - 34.7f, 5.6f, 0);
            Place("EVERGREEN LODGE   LEFT", 637, 203, 5.6f, 88f);
            Place("EVERGREEN LODGE   RIGHT", 672, 203, 5.6f, -88f);
            Place("EVERGREEN LODGE", 655, 259, 5.6f, 0);
            Place("GRAND EVERGREEN HOTEL", 875, 354, 6.2f, 0);
            Place("CEDAR OVERLOOK", 236, -136, 4.7f, 0);
            Place("RIVERSIDE SCENIC ROUTE", 1070, -36, 6.3f, 83f);
            Place("RURAL OUTSKIRTS", 270, -90, 7.8f, 90f);
            Place("SUBURBAN DISTRICT", 425, 0, 8.4f, 90f);
            Place("MAIN STREET", 570, 10, 7.3f, 90f);
            Place("CITY CENTER", 720, 145, 7.0f, 90f);
            Place("COMMERCIAL PARK", 270, 208, 8.1f, 90f);
            Place("REAL ESTATE DISTRICT", 405, 198, 8.1f, 90f);
            Place("SHOPPING DISTRICT", 920, 242, 8.1f, 90f);
            Place("LAKESIDE DISTRICT", 1005, 44, 8.0f, 90f);

            void Place(string caption, float x, float z, float width, float yaw)
            {
                Vector3 worldPoint = new(x, 0, z);
                if (!ForestRegion.TileBounds(ForestRegion.TileAt(worldPoint)).Contains(worldPoint) ||
                    ForestRegion.TileAt(worldPoint) != ForestRegion.TileAt(terrain.transform.position))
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
