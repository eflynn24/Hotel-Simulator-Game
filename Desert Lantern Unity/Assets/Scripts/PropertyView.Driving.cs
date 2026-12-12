using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private PlayerCar playerCar;
        private NativeForestEnvironment forestGround;
        private const int MinimapTextureWidth = 320;
        private const int MinimapTextureHeight = 320;
        private float minimapZoom = 1f;
        private float MapMetersPerPixel => (Driving ? 1.62f : 1.22f) / Mathf.Clamp(minimapZoom, .7f, 1.6f);
        private static readonly List<Vector3> MotelRoadSamples = ForestLayout.Sample(ForestLayout.Road, 1.4f);
        private static readonly List<Vector3> MotelDriveSamples = ForestLayout.Sample(ForestLayout.Driveway, 1.4f);
        private static readonly List<Vector3> EastRoadSamples = ForestLayout.Sample(ForestRegion.Highway, 1.4f);
        private static readonly List<Vector3> HotelDriveSamples = ForestLayout.Sample(ForestRegion.HotelDrive, 1.4f);
        private static readonly List<Vector3> EvergreenDriveSamples = ForestLayout.Sample(EvergreenLayout.Drive, 1.4f);
        private static readonly List<Vector3> OverlookSamples = ForestLayout.Sample(ForestRegion.OverlookDrive, 1.4f);
        private static readonly List<Vector3> UpscaleDriveSamples = ForestLayout.Sample(ForestRegion.UpscaleDrive, 1.4f);
        private static readonly List<Vector3>[] CityRoadSamples =
            System.Array.ConvertAll(ForestRegion.CityRoads, route => ForestLayout.Sample(route, 2f));
        private Texture2D minimap;
        private Texture2D minimapDisc, minimapRim;
        private Texture2D playerArrow;
        private Color32[] mapPixels;
        private float nextMapPaint;
        private string vehicleHint;
        private float vehicleHintUntil;
        private GUIStyle vehicleHudCaptionStyle;
        private GUIStyle navigationTitleStyle, navigationCompassStyle, navigationSectionStyle;
        private GUIStyle navigationObjectiveStyle, navigationInstructionStyle;
        private GUIStyle navigationDistrictStyle, navigationButtonStyle;
        private Rect navigationPanel;
        private bool navigationCollapsed;

        private void InitializeForestTravel()
        {
            if (isMap || world == null || minimap != null ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ForestMotel") return;
            forestGround = Object.FindFirstObjectByType<NativeForestEnvironment>();
            if (lan == null)
                InitializeFleet();
            minimap = new Texture2D(MinimapTextureWidth, MinimapTextureHeight, TextureFormat.RGBA32, false, true)
            {
                name = "Forest motel minimap", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            mapPixels = new Color32[MinimapTextureWidth * MinimapTextureHeight];
            minimapDisc = BuildMinimapDisc(false);
            minimapRim = BuildMinimapDisc(true);
            playerArrow = new Texture2D(16, 18, TextureFormat.RGBA32, false, true)
            {
                name = "Minimap player marker", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            Color32[] arrow = new Color32[16 * 18];
            for (int y = 0; y < 18; y++)
            for (int x = 0; x < 16; x++)
            {
                bool filled = y > 2 && y < 16 && Mathf.Abs(x - 7.5f) <= (y < 8 ? (y + 1) * .78f : (16 - y) * .30f);
                arrow[y * 16 + x] = filled ? new Color32(111, 224, 230, 255) : new Color32(0, 0, 0, 0);
            }
            playerArrow.SetPixels32(arrow);
            playerArrow.Apply(false, false);
            StartWaypointRoute();
        }

        private bool Driving => playerCar != null && playerCar.Occupied;

        private PlayerCar NearbyVehicle()
        {
            if (caretaker == null) return null;
            PlayerCar best = null;
            float nearest = 1.65f;
            foreach (PlayerCar candidate in fleet)
            {
                if (!candidate.Ready || (candidate.Position - caretaker.Position).sqrMagnitude > 15) continue;
                float distance = Vector3.Distance(caretaker.Position, candidate.Doorway);
                if (distance >= nearest) continue;
                nearest = distance;
                best = candidate;
            }
            return best;
        }

        private bool UpdateDrivingInput(float delta)
        {
            if (playerCar == null || caretaker == null) return false;
            bool wasDriving = Driving;
            if (Input.GetKeyDown(Binding(Control.Interact)) && !Modal)
            {
                if (wasDriving)
                    ExitPlayerCar();
                else if (caretaker.SeatBlend <= 0 && NearbyVehicle() is PlayerCar nearby)
                {
                    playerCar = nearby;
                    EnterPlayerCar();
                }
            }
            if (Driving)
            {
                if (!Modal && Input.GetKeyDown(Binding(Control.Headlights)))
                    playerCar.Headlights = !playerCar.Headlights;
                float acceleration = Modal ? 0 : Axis(Binding(Control.Forward), KeyCode.UpArrow, Binding(Control.Back), KeyCode.DownArrow);
                float steering = Modal ? 0 : Axis(Binding(Control.Right), KeyCode.RightArrow, Binding(Control.Left), KeyCode.LeftArrow);
                playerCar.SetControls(caretaker.SeatBlend < .99f ? 0 : acceleration, steering,
                    Modal || Input.GetKey(Binding(Control.Brake)));
                caretaker.SetVehiclePose(playerCar, delta);
            }
            return wasDriving || Driving;
        }

        private void EnterPlayerCar()
        {
            if (playerCar == null || caretaker == null || !playerCar.Ready) return;
            walkRoute.Clear();
            playerCar.Occupied = true;
            playerCar.Record.bay = -1;
            if (playerCar.Record.status == ParkingStatus.DropOff && LotFor(playerCar) is ValetLot lot)
                ReserveBay(playerCar, lot);
            vehicleFirstPerson = false;
            orbitRecenterAt = 0;
            pitch = 12;
            playerCar.OpenDoor(true);
            caretaker.BeginBoarding();
            caretaker.SetVehiclePose(playerCar, 0);
        }

        private void ExitPlayerCar()
        {
            if (playerCar == null || caretaker == null) return;
            if (Mathf.Abs(playerCar.Speed) > .2f)
            {
                ShowVehicleHint("Stop the car before getting out.");
                return;
            }
            for (int side = 0; side < 2; side++)
            {
                bool driverSide = side == 0;
                Vector3 point = playerCar.ExitPoint(driverSide);
                if (!playerCar.ClearExit(point)) continue;
                playerCar.Occupied = false;
                playerCar.OpenDoor(driverSide);
                playerCar.SetControls(0, 0, true);
                caretaker.LeaveVehicle(point, Quaternion.LookRotation(Vector3.ProjectOnPlane(point - playerCar.Position, Vector3.up)));
                orbitRecenterAt = 0;
                walkRoute.Clear();
                FinishManualValet(playerCar);
                CheckpointFleet();
                Campaign.Save();
                return;
            }
            ShowVehicleHint("There isn't room to get out here.");
        }

        private void ShowVehicleHint(string hint)
        {
            vehicleHint = hint;
            vehicleHintUntil = Time.unscaledTime + 2.5f;
        }

        private void DrawForestMinimap(Rect screen, float margin, float scale)
        {
            navigationPanel = default;
            if (minimap == null || caretaker == null) return;
            if (Time.unscaledTime >= nextMapPaint)
            {
                RepaintMinimap();
                nextMapPaint = Time.unscaledTime + .22f;
            }

            float uiScale = Mathf.Clamp(scale * .88f, .65f, 1.12f);
            float diameter = Mathf.Min(190 * uiScale * minimapSize, screen.width * .34f);
            diameter = Mathf.Max(112 * uiScale, diameter);
            float gap = 5 * uiScale;
            float buttonHeight = 25 * uiScale;
            PrepareNavigationStyles(uiScale);
            MotelService service = Service;
            RegionalLocation waypoint = default;
            bool hasWaypoint = HasWaypoint && RegionalWorldLocations.TryGet(Campaign.WaypointId, out waypoint);
            Vector3 current = Driving && playerCar != null ? playerCar.Position : caretaker.Position;
            string district = hasWaypoint ? RegionalWorldLocations.DistrictLabel(waypoint) :
                CityBusinessLayout.DistrictName(RegionalWorldLocations.DistrictAt(current));
            float mapWidth = diameter;
            float mapHeight = diameter;
            float panelWidth = diameter;
            float panelHeight = diameter + gap + 31 * uiScale + gap + buttonHeight;
            Rect panel = new Rect(screen.xMin + margin, screen.yMin + margin, panelWidth, panelHeight);
            navigationPanel = panel;
            Rect mapRect = new Rect(panel.x, panel.y, mapWidth, mapHeight);
            GUI.DrawTexture(mapRect, minimapDisc, ScaleMode.StretchToFill, true);
            float heading = (Driving && playerCar != null ? playerCar.Heading : caretaker.Orientation).eulerAngles.y;
            Matrix4x4 mapMatrix = GUI.matrix;
            if (minimapHeadingUp)
                GUIUtility.RotateAroundPivot(-heading, mapRect.center);
            GUI.DrawTexture(mapRect, minimap, ScaleMode.ScaleToFit, true);
            DrawWaypointHudRoute(mapRect, uiScale);
            DrawCarMarker(mapRect, uiScale);
            if (lan == null)
            {
                DrawNearbyBusinessMarkers(mapRect, uiScale);
                DrawRegionalMapMarker(mapRect, uiScale, ForestRegion.OverlookDrive[^1], "Cedar Overlook",
                    new Color32(178, 203, 168, 255));
            }
            GUI.matrix = mapMatrix;
            DrawPlayerArrow(mapRect, uiScale, minimapHeadingUp);
            GUI.DrawTexture(mapRect, minimapRim, ScaleMode.StretchToFill, true);

            Rect compass = new(mapRect.center.x - 18 * uiScale, mapRect.y + 7 * uiScale,
                36 * uiScale, 18 * uiScale);
            DrawPanelFill(compass, new Color32(21, 32, 29, 218));
            GUI.Label(compass, minimapHeadingUp ? $"HDG {Mathf.RoundToInt(heading):000}°" : "N  ↑", navigationCompassStyle);
            float zoomButton = 23 * uiScale, zoomGap = 4 * uiScale;
            Rect zoomPlus = new Rect(mapRect.center.x + diameter * .18f,
                mapRect.center.y + diameter * .08f, zoomButton, zoomButton);
            Rect zoomMinus = new Rect(zoomPlus.x, zoomPlus.yMax + zoomGap, zoomButton, zoomButton);
            if (NavigationButton(zoomPlus, "+", uiScale)) SetMinimapZoom(minimapZoom + .15f);
            if (NavigationButton(zoomMinus, "−", uiScale)) SetMinimapZoom(minimapZoom - .15f);

            float y = mapRect.yMax + gap;
            Rect destination = new(panel.x, y, panel.width, 31 * uiScale);
            DrawPanelFill(destination, new Color32(21, 31, 28, 239));
            DrawPanelFill(new Rect(destination.x, destination.y, 2 * uiScale, destination.height),
                hasWaypoint ? new Color32(222, 185, 112, 255) : new Color32(94, 126, 102, 255));
            string destinationName = hasWaypoint ? waypoint.Name : district;
            DrawFittedText(new Rect(destination.x + 8 * uiScale, destination.y + 2 * uiScale,
                destination.width - 58 * uiScale, 14 * uiScale), destinationName, navigationTitleStyle);
            DrawFittedText(new Rect(destination.x + 8 * uiScale, destination.y + 15 * uiScale,
                destination.width - 58 * uiScale, 13 * uiScale),
                hasWaypoint ? $"{district} · {WaypointDistance():N0} m" : (Driving ? "DRIVING" : "ON FOOT"),
                navigationInstructionStyle);
            if (hasWaypoint && NavigationButton(new Rect(destination.xMax - 24 * uiScale, destination.y + 3 * uiScale,
                20 * uiScale, destination.height - 6 * uiScale), "×", uiScale))
                ClearWaypointNavigation();

            y = destination.yMax + gap;
            float buttonGap = 5 * uiScale;
            float buttonWidth = (panel.width - buttonGap) * .5f;
            if (NavigationButton(new Rect(panel.x, y, buttonWidth, buttonHeight), "⌖  Map", uiScale)) LeaveProperty();
            if (NavigationButton(new Rect(panel.x + buttonWidth + buttonGap, y,
                buttonWidth, buttonHeight), "☰  Menu", uiScale)) SetPauseVisible(true);
        }

        private static Texture2D BuildMinimapDisc(bool rim)
        {
            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false, true)
            {
                name = rim ? "Minimap circular rim" : "Minimap circular ground",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            float center = (size - 1) * .5f;
            float radius = center - 1.4f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                if (rim)
                {
                    byte alpha = distance > radius - 1.7f && distance <= radius + .5f ? (byte)220 : (byte)0;
                    pixels[y * size + x] = new Color32(199, 170, 111, alpha);
                }
                else
                {
                    byte alpha = distance < radius ? (byte)255 : (byte)0;
                    pixels[y * size + x] = new Color32(28, 42, 35, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static bool InsideMinimapCircle(Rect map, Vector2 point, float padding = 0)
        {
            float radius = Mathf.Min(map.width, map.height) * .5f - padding;
            return (point - map.center).sqrMagnitude <= radius * radius;
        }

        private void SetMinimapZoom(float value)
        {
            minimapZoom = Mathf.Clamp(value, .7f, 1.6f);
            PlayerPrefs.SetFloat("display.minimapZoom", minimapZoom);
            PlayerPrefs.Save();
            nextMapPaint = 0;
        }

        private static float RouteLength(IReadOnlyList<Vector3> route)
        {
            float distance = 0;
            for (int i = 1; i < route.Count; i++) distance += MotelWalker.Distance(route[i - 1], route[i]);
            return distance;
        }

        private string NavigationTurnHint()
        {
            if (waypointDisplayRoute.Count < 2) return "Follow the highlighted route";
            int turnAt = -1;
            float turnAngle = 0;
            for (int i = 1; i + 1 < waypointDisplayRoute.Count; i++)
            {
                Vector2 incoming = new(waypointDisplayRoute[i].x - waypointDisplayRoute[i - 1].x,
                    waypointDisplayRoute[i].z - waypointDisplayRoute[i - 1].z);
                Vector2 outgoing = new(waypointDisplayRoute[i + 1].x - waypointDisplayRoute[i].x,
                    waypointDisplayRoute[i + 1].z - waypointDisplayRoute[i].z);
                float angle = Vector2.SignedAngle(incoming, outgoing);
                if (Mathf.Abs(angle) < 18f) continue;
                turnAt = i;
                turnAngle = angle;
                break;
            }
            if (turnAt < 0) return "Continue on the highlighted road";
            float distance = MotelWalker.Distance(caretaker.Position, waypointDisplayRoute[turnAt]);
            return $"Turn {(turnAngle > 0 ? "right" : "left")} in {distance:N0} m";
        }

        private bool NavigationButton(Rect rect, string text, float scale)
        {
            DrawPanelFill(rect, new Color32(49, 72, 61, 245));
            DrawPanelFill(new Rect(rect.x, rect.y, rect.width, 1.25f * scale), new Color32(112, 144, 123, 210));
            navigationButtonStyle ??= new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            navigationButtonStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(12 * scale));
            navigationButtonStyle.normal.textColor = new Color32(233, 239, 226, 255);
            navigationButtonStyle.hover.textColor = new Color32(255, 224, 159, 255);
            navigationButtonStyle.active.textColor = Color.white;
            return GUI.Button(rect, text, navigationButtonStyle);
        }

        private void PrepareNavigationStyles(float scale)
        {
            navigationTitleStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            navigationCompassStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleRight,
                fontStyle = FontStyle.Bold
            };
            navigationSectionStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            navigationObjectiveStyle ??= new GUIStyle(GUI.skin.label) { wordWrap = true, fontStyle = FontStyle.Bold };
            navigationInstructionStyle ??= new GUIStyle(GUI.skin.label)
            {
                wordWrap = true,
                alignment = TextAnchor.UpperLeft
            };
            navigationDistrictStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            navigationTitleStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(12 * scale));
            navigationCompassStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10 * scale));
            navigationSectionStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9 * scale));
            navigationObjectiveStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(11 * scale));
            navigationInstructionStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10 * scale));
            navigationDistrictStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9 * scale));
            navigationTitleStyle.normal.textColor = new Color32(239, 219, 177, 255);
            navigationCompassStyle.normal.textColor = new Color32(206, 187, 143, 255);
            navigationSectionStyle.normal.textColor = new Color32(190, 168, 117, 255);
            navigationObjectiveStyle.normal.textColor = new Color32(246, 239, 217, 255);
            navigationInstructionStyle.normal.textColor = new Color32(209, 216, 201, 255);
            navigationInstructionStyle.hover.textColor = Color.white;
            navigationDistrictStyle.normal.textColor = new Color32(158, 181, 163, 255);
        }

        private void RepaintMinimap()
        {
            int width = MinimapTextureWidth, height = MinimapTextureHeight;
            float metersPerPixel = MapMetersPerPixel;
            Vector3 center = Driving && playerCar != null ? playerCar.Position : caretaker.Position;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float wx = center.x + (x - width * .5f) * metersPerPixel;
                float wz = center.z + (y - height * .5f) * metersPerPixel;
                float variation = Mathf.PerlinNoise((wx + 370) * .042f, (wz + 250) * .042f);
                mapPixels[y * width + x] = variation > .53f
                    ? new Color32(47, 66, 48, 255) : new Color32(39, 57, 42, 255);
                if (ForestRegion.LakeSiteEdge(wx, wz) < 0)
                    mapPixels[y * width + x] = new Color32(61, 111, 126, 255);
            }
            DrawMapRectangle(center, new Vector3(0, 0, -2.4f), new Vector2(34, 25),
                new Color32(75, 82, 73, 255), new Color32(109, 119, 103, 255), metersPerPixel);
            if (lan == null)
                DrawRegionalParkingLots(center, metersPerPixel);
            DrawMapRoute(MotelRoadSamples, 12.2f, new Color32(133, 146, 125, 255), center, metersPerPixel);
            DrawMapRoute(MotelRoadSamples, 8.2f, new Color32(71, 78, 73, 255), center, metersPerPixel);
            DrawMapRoute(MotelDriveSamples, 10.6f, new Color32(129, 140, 121, 255), center, metersPerPixel);
            DrawMapRoute(MotelDriveSamples, 6.6f, new Color32(65, 72, 68, 255), center, metersPerPixel);
            if (lan == null)
            {
                DrawMapRoute(EastRoadSamples, 12.4f, new Color32(132, 144, 124, 255), center, metersPerPixel);
                DrawMapRoute(EastRoadSamples, 8.4f, new Color32(68, 75, 70, 255), center, metersPerPixel);
                DrawMapRoute(EvergreenDriveSamples, 6f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                DrawMapRoute(HotelDriveSamples, 6f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                DrawMapRoute(OverlookSamples, 5.5f, new Color32(112, 102, 81, 255), center, metersPerPixel);
                DrawMapRoute(UpscaleDriveSamples, 7.5f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                for (int road = 0; road < CityRoadSamples.Length; road++)
                {
                    DrawMapRoute(CityRoadSamples[road], road == 0 ? 12f : 9f,
                        new Color32(125, 138, 119, 255), center, metersPerPixel);
                    DrawMapRoute(CityRoadSamples[road], road == 0 ? 7.6f : 5.5f,
                        new Color32(63, 71, 66, 255), center, metersPerPixel);
                }
                DrawRegionalBuildings(center, metersPerPixel);
            }
            float circleCenter = (width - 1) * .5f;
            float circleRadius = circleCenter - 1.2f;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                float distance = Vector2.Distance(new Vector2(x, y), new Vector2(circleCenter, circleCenter));
                byte alpha = distance <= circleRadius - 1 ? (byte)255 :
                    distance >= circleRadius ? (byte)0 : (byte)Mathf.RoundToInt((circleRadius - distance) * 255);
                Color32 pixel = mapPixels[index];
                pixel.a = alpha;
                mapPixels[index] = pixel;
            }
            minimap.SetPixels32(mapPixels);
            minimap.Apply(false, false);
        }

        private void DrawRegionalParkingLots(Vector3 center, float metersPerPixel)
        {
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
            {
                if (MotelWalker.Distance(center, site.Position) > 260f) continue;
                Vector3 lot = site.Position + Vector3.back * (site.Footprint.y * .5f + 5.2f);
                Vector2 lotSize = new(site.Footprint.x + 8.5f, 10.4f);
                DrawMapRectangle(center, lot, lotSize, new Color32(58, 67, 62, 255),
                    new Color32(122, 137, 119, 255), metersPerPixel);
            }
            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                if (!location.Hotel || MotelWalker.Distance(center, location.Position) > 260f) continue;
                Vector2 lotSize = location.Footprint + new Vector2(18, 17);
                Vector3 lotCenter = location.Position + Vector3.back * (location.Footprint.y * .5f + 4.5f);
                DrawMapRectangle(center, lotCenter, lotSize, new Color32(58, 67, 62, 255),
                    new Color32(122, 137, 119, 255), metersPerPixel);
            }
        }

        private void DrawRegionalBuildings(Vector3 center, float metersPerPixel)
        {
            foreach (CityBusinessSite site in CityBusinessLayout.Sites)
            {
                if (MotelWalker.Distance(center, site.Position) > 260f) continue;
                Color32 tint = site.PublicFacility ? new Color32(90, 147, 164, 255) :
                    Campaign.CityOwned(site.Id) ? new Color32(180, 157, 103, 255) :
                    new Color32((byte)Mathf.Lerp(site.SignColor.r * 255, 147, .58f),
                        (byte)Mathf.Lerp(site.SignColor.g * 255, 157, .58f),
                        (byte)Mathf.Lerp(site.SignColor.b * 255, 145, .58f), 255);
                DrawMapRectangle(center, site.Position, site.Footprint + Vector2.one * 1.3f,
                    new Color32(180, 192, 166, 255), new Color32(210, 218, 193, 255), metersPerPixel);
                DrawMapRectangle(center, site.Position, site.Footprint, tint,
                    new Color32(36, 50, 43, 255), metersPerPixel);
                if (site.Classification == "Shopping mall")
                {
                    DrawMapRectangle(center, site.Position,
                        new Vector2(site.Footprint.x * .88f, site.Footprint.y * .82f),
                        new Color32(176, 185, 164, 255), new Color32(47, 61, 52, 255), metersPerPixel);
                }
            }

            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                if (!location.Hotel || MotelWalker.Distance(center, location.Position) > 260f) continue;
                Color32 building = Campaign.Owned(CountyPortfolio.MapSlot(ParsePropertyId(location.Id)))
                    ? new Color32(197, 168, 108, 255) : new Color32(155, 167, 146, 255);
                DrawMapRectangle(center, location.Position, location.Footprint + Vector2.one * 1.8f,
                    new Color32(210, 218, 193, 255), new Color32(216, 222, 200, 255), metersPerPixel);
                DrawMapRectangle(center, location.Position, location.Footprint, building,
                    new Color32(39, 53, 45, 255), metersPerPixel);
            }
        }

        private static PropertyId ParsePropertyId(string key) =>
            key != null && key.StartsWith("property:") &&
            System.Enum.TryParse(key.Substring("property:".Length), out PropertyId property)
                ? property : PropertyId.None;

        private void DrawMapRectangle(Vector3 center, Vector3 worldCenter, Vector2 worldSize,
            Color32 fill, Color32 border, float metersPerPixel)
        {
            int left = Mathf.RoundToInt(MinimapTextureWidth * .5f +
                (worldCenter.x - worldSize.x * .5f - center.x) / metersPerPixel);
            int right = Mathf.RoundToInt(MinimapTextureWidth * .5f +
                (worldCenter.x + worldSize.x * .5f - center.x) / metersPerPixel);
            int bottom = Mathf.RoundToInt(MinimapTextureHeight * .5f +
                (worldCenter.z - worldSize.y * .5f - center.z) / metersPerPixel);
            int top = Mathf.RoundToInt(MinimapTextureHeight * .5f +
                (worldCenter.z + worldSize.y * .5f - center.z) / metersPerPixel);
            if (right < 0 || left >= MinimapTextureWidth || top < 0 || bottom >= MinimapTextureHeight)
                return;
            left = Mathf.Clamp(left, 0, MinimapTextureWidth - 1);
            right = Mathf.Clamp(right, 0, MinimapTextureWidth - 1);
            bottom = Mathf.Clamp(bottom, 0, MinimapTextureHeight - 1);
            top = Mathf.Clamp(top, 0, MinimapTextureHeight - 1);
            if (right < left || top < bottom) return;
            for (int y = bottom; y <= top; y++)
            for (int x = left; x <= right; x++)
                mapPixels[y * MinimapTextureWidth + x] = x == left || x == right || y == bottom || y == top ? border : fill;
        }

        private void DrawMapRoute(IReadOnlyList<Vector3> samples, float worldWidth, Color32 color,
            Vector3 center, float metersPerPixel)
        {
            for (int i = 1; i < samples.Count; i++)
            {
                int x0 = Mathf.RoundToInt(MinimapTextureWidth * .5f + (samples[i - 1].x - center.x) / metersPerPixel);
                int y0 = Mathf.RoundToInt(MinimapTextureHeight * .5f + (samples[i - 1].z - center.z) / metersPerPixel);
                int x1 = Mathf.RoundToInt(MinimapTextureWidth * .5f + (samples[i].x - center.x) / metersPerPixel);
                int y1 = Mathf.RoundToInt(MinimapTextureHeight * .5f + (samples[i].z - center.z) / metersPerPixel);
                int radius = Mathf.CeilToInt(worldWidth / metersPerPixel * .5f);
                int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
                for (int step = 0; step <= steps; step++)
                {
                    float t = steps == 0 ? 0 : step / (float)steps;
                    int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                    for (int oy = -radius; oy <= radius; oy++)
                    for (int ox = -radius; ox <= radius; ox++)
                        if (ox * ox + oy * oy <= radius * radius)
                        {
                            int px = cx + ox, py = cy + oy;
                            if (px >= 0 && px < MinimapTextureWidth && py >= 0 && py < MinimapTextureHeight)
                                mapPixels[py * MinimapTextureWidth + px] = color;
                        }
                }
            }
        }

        private void DrawPlayerArrow(Rect map, float scale, bool headingUp)
        {
            float x = map.center.x, y = map.center.y;
            float size = 15 * scale;
            DrawHudDisc(new Vector2(x, y), 10 * scale, new Color32(67, 204, 216, 56));
            Matrix4x4 previous = GUI.matrix;
            if (!headingUp)
            {
                float heading = (Driving && playerCar != null ? playerCar.Heading : caretaker.Orientation).eulerAngles.y;
                GUIUtility.RotateAroundPivot(-heading, new Vector2(x, y));
            }
            GUI.DrawTexture(new Rect(x - size * .5f, y - size * .5f, size, size), playerArrow);
            GUI.matrix = previous;
        }

        private void DrawCarMarker(Rect map, float scale)
        {
            foreach (PlayerCar car in fleet)
            {
                if (!car.gameObject.activeSelf || car.Occupied) continue;
                Vector3 offset = car.Position - caretaker.Position;
                float x = map.center.x + offset.x * map.width / (MinimapTextureWidth * MapMetersPerPixel);
                float y = map.center.y - offset.z * map.height / (MinimapTextureHeight * MapMetersPerPixel);
                if (InsideMinimapCircle(map, new Vector2(x, y), 3 * scale))
                    DrawPanelFill(new Rect(x - 2.3f * scale, y - 2.3f * scale, 4.6f * scale, 4.6f * scale),
                        car.Record.room >= 0 ? new Color32(230, 190, 111, 255) : new Color32(115, 203, 218, 255));
            }
        }

        private void DrawRegionalMapMarker(Rect map, float scale, Vector3 waypoint, string name, Color tint,
            bool showLabel = true)
        {
            Vector3 offset = waypoint - (Driving ? playerCar.Position : caretaker.Position);
            Vector2 position = map.center + new Vector2(offset.x * map.width / (MinimapTextureWidth * MapMetersPerPixel),
                -offset.z * map.height / (MinimapTextureHeight * MapMetersPerPixel));
            if (!InsideMinimapCircle(map, position, 5 * scale))
                return;
            DrawPanelFill(new Rect(position.x - 4 * scale, position.y - 4 * scale,
                8 * scale, 8 * scale), new Color32(19, 33, 29, 225));
            DrawPanelFill(new Rect(position.x - 2.7f * scale, position.y - 2.7f * scale,
                5.4f * scale, 5.4f * scale), tint);
            if (showLabel)
            {
                var labelRect = new Rect(Mathf.Min(position.x + 6 * scale, map.xMax - 90 * scale),
                    Mathf.Clamp(position.y - 18 * scale, map.y, map.yMax - 16 * scale), 90 * scale, 16 * scale);
                if (InsideMinimapCircle(map, labelRect.center, labelRect.width * .48f))
                    GUI.Label(labelRect, name, navigationSectionStyle);
            }
        }

        private void DrawNearbyBusinessMarkers(Rect map, float scale)
        {
            Vector3 center = Driving && playerCar != null ? playerCar.Position : caretaker.Position;
            RegionalLocation nearest = default;
            float nearestDistance = 55f * 55f;
            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                Vector3 access = Driving ? location.ParkingPoint : location.EntrancePoint;
                float distance = (access - center).sqrMagnitude;
                if (distance >= nearestDistance) continue;
                nearest = location;
                nearestDistance = distance;
            }
            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                Vector3 access = Driving ? location.ParkingPoint : location.EntrancePoint;
                if ((access - center).sqrMagnitude > 105 * 105) continue;
                Color tint = location.Hotel ? new Color32(231, 191, 109, 255) : location.PublicFacility
                    ? new Color32(115, 176, 210, 255) : Campaign.CityOwned(location.Id)
                        ? new Color32(106, 181, 118, 255) : CityBusinessLayout.TryGet(location.Id, out CityBusinessSite site)
                            ? site.SignColor : new Color32(178, 203, 168, 255);
                DrawRegionalMapMarker(map, scale, access, location.Name, tint,
                    location.Id == nearest.Id && nearestDistance < 55f * 55f);
            }
        }

        private static void DrawHudDisc(Vector2 center, float radius, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(new Rect(center.x - radius, center.y - radius, radius * 2, radius * 2), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawVehiclePrompt(Rect screen, float margin, float scale)
        {
            if (caretaker == null || playerCar == null || Modal) return;
            string interact = Binding(Control.Interact).ToString();
            bool hint = Time.unscaledTime < vehicleHintUntil;
            float width = 244 * scale, height = (Driving ? 72 : 30) * scale;
            Rect prompt = new Rect(screen.xMax - margin - width, screen.height - margin - 34 * scale - height - 8 * scale,
                width, height);
            if (!Driving)
            {
                PlayerCar nearby = NearbyVehicle();
                if (!hint && nearby == null)
                    return;
                DrawPanelFill(prompt, new Color32(32, 43, 35, 245));
                DrawVehicleCaption(new Rect(prompt.x + 10 * scale, prompt.y, prompt.width - 20 * scale, height),
                    hint ? vehicleHint : $"{interact}  ·  Enter {nearby.DisplayName}", scale);
                return;
            }
            if (LotFor(playerCar) is ValetLot lot)
            {
                VehicleRecord request = playerCar.Record;
                if (request.status == ParkingStatus.DropOff && request.bay >= 0)
                    DrawWorldButton(lot.Bays[request.bay] + Vector3.up * 1.65f, $"Park · P{request.bay + 1:00}", 95 * scale, scale);
                else if (request.status == ParkingStatus.RetrievalRequested)
                    DrawWorldButton(lot.Pickup + Vector3.up * 1.65f, "Guest pickup", 105 * scale, scale);
            }
            DrawPanelFill(prompt, new Color32(32, 43, 35, 245));
            string gear = playerCar.Speed > .18f ? "D" : playerCar.Speed < -.18f ? "R" : "P";
            DrawVehicleCaption(new Rect(prompt.x + 10 * scale, prompt.y + 4 * scale, prompt.width - 20 * scale, 26 * scale),
                $"{Mathf.RoundToInt(Mathf.Abs(playerCar.Speed) * 3.6f)} km/h   ·   {gear}   ·   {interact} exit", scale);
            DrawVehicleCaption(new Rect(prompt.x + 10 * scale, prompt.y + 33 * scale, prompt.width - 20 * scale, 32 * scale),
                hint ? vehicleHint : $"{Binding(Control.Forward)} accelerate · {Binding(Control.Back)} reverse\n" +
                $"{Binding(Control.Left)}/{Binding(Control.Right)} steer · {Binding(Control.Brake)} brake · {Binding(Control.Headlights)} lights", scale * .76f);
        }

        private void DrawVehicleCaption(Rect rect, string text, float scale)
        {
            vehicleHudCaptionStyle ??= new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };
            vehicleHudCaptionStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt((largeText ? 16 : 13) * scale));
            vehicleHudCaptionStyle.normal.textColor = new Color32(253, 233, 195, 255);
            GUI.Label(rect, text, vehicleHudCaptionStyle);
        }

        private void LeaveProperty()
        {
            if (lan == null)
            {
                Campaign.Motel.RecoverHousekeepingCart(LocalWorker);
                Campaign.Motel.ReleaseGuestTasks(LocalWorker);
                Campaign.Motel.ReleaseOperations(LocalWorker);
                Campaign.Motel.RecoverBag(LocalWorker);
                Campaign.Motel.RecoverSupply(LocalWorker);
                CheckpointFleet();
                Campaign.Save();
                regionalMapPosition = caretaker?.Position;
                regionalMapHeading = caretaker?.Orientation ?? Quaternion.identity;
                PropertyTravelManager.ReturnToCounty();
            }
            else
            {
                SaveLanMotel();
                lan.Stop("Left the LAN motel.");
            }
        }

        private static void DrawPanelFill(Rect rect, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DisposeForestTravel()
        {
            if (minimap != null) Object.Destroy(minimap);
            if (minimapDisc != null) Object.Destroy(minimapDisc);
            if (minimapRim != null) Object.Destroy(minimapRim);
            if (playerArrow != null) Object.Destroy(playerArrow);
        }
    }
}
