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
        private bool wasAtRegionalProperty;
        private Renderer hotelFacade;
        private int shownRenovation = -1;
        private MaterialPropertyBlock facadeProperties;
        private Terrain regionalTerrain => regionTiles[ForestRegion.TileAt(ForestRegion.Hotel.x)];

        private void UpdateRegionalTravel()
        {
            if (lan != null || playerCar == null || caretaker == null)
                return;

            float x = arriveAtBudgetHotel ? ForestRegion.Hotel.x : caretaker.Position.x;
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
                caretaker.Warp(ForestRegion.Hotel + BudgetTestLobby.Spawn);
                caretaker.SetHeading(Quaternion.identity);
                yaw = 0;
                playerCar.Relocate(ForestRegion.Hotel + new Vector3(-6, 0, -12), Quaternion.Euler(0, 180, 0));
                PlaceCamera(1);
            }

            bool nearHotel = Mathf.Abs(caretaker.Position.x - ForestRegion.Hotel.x) < 20 &&
                Mathf.Abs(caretaker.Position.z - ForestRegion.Hotel.z + 11) < 23;
            if (nearHotel && !wasAtRegionalProperty && Campaign.Owned(BudgetSlot))
                Campaign.Visit(BudgetSlot);
            else if (wasAtRegionalProperty && Mathf.Abs(x) < 37 && Mathf.Abs(caretaker.Position.z) < 20)
            {
                Campaign.Visit(CountyPortfolio.MapSlot(PropertyId.RoadsideMotel));
                wasAtRegionalProperty = false;
            }
            wasAtRegionalProperty |= nearHotel;
            UpdateHotelFacade();

            for (int index = 0; index < regionTiles.Length; index++)
            {
                float start = ForestRegion.TileStart(index);
                if (regionTiles[index] == null && x >= start - 180 && x <= start + ForestRegion.TileWidth + 180)
                {
                    loadingTile = index;
                    regionalLoad = SceneManager.LoadSceneAsync(ForestRegion.TileScene(index), LoadSceneMode.Additive);
                    return;
                }
            }
            for (int index = 0; index < regionTiles.Length; index++)
            {
                float start = ForestRegion.TileStart(index);
                if (regionTiles[index] == null || x >= start - 240 && x <= start + ForestRegion.TileWidth + 240)
                    continue;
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
            if (terrain == regionalTerrain)
            {
                var lobby = new GameObject("Riverside Budget Hotel").transform;
                lobby.SetParent(terrain.transform.parent, false);
                lobby.position = ForestRegion.Hotel;
                BudgetTestLobby.Build(lobby, forestGround.asphalt);
                hotelFacade = lobby.Find("Guest wing").GetComponent<Renderer>();
                shownRenovation = -1;
                UpdateHotelFacade();
            }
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
            var finish = level == 0 ? new Color32(163, 163, 146, 255) :
                level == 1 ? new Color32(185, 188, 175, 255) : new Color32(218, 217, 196, 255);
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
            Color board = new Color32(38, 68, 57, 255);
            Color letters = new Color32(248, 225, 171, 255);
            Place("RIVERSIDE HOTEL  ↑", 1692, -91, 5f, 89f);
            Place("RIVERSIDE SCENIC ROUTE", 811, -23, 6.3f, 75f);
            Place("DESERT LANTERN MOTEL  ↑", 1489, -26, 7, -89);
            Place("DESERT LANTERN MOTEL  ↑", 178, -40, 7.0f, -89f);
            Place("CEDAR OVERLOOK  →", 270, -69, 5.0f, 91f);
            Place("RIVERSIDE BUDGET HOTEL", 1731, -52, 6.2f, 0);
            Place("CEDAR OVERLOOK", 254, -117.5f, 4.7f, 0);
            Place("RIVERSIDE SCENIC ROUTE", 2057, -83, 6.3f, 83f);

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
                BudgetTestLobby.Sign(post, caption, new Vector3(0, 1.55f, -.02f), width, .56f, board, letters);
            }
        }
    }
}
