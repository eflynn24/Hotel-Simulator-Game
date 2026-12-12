using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private PlayerCar playerCar;
        private NativeForestEnvironment forestGround;
        private const int MinimapTextureWidth = 256;
        private const int MinimapTextureHeight = 192;
        private float minimapZoom = 1f;
        private float MapMetersPerPixel => 1.25f / Mathf.Clamp(minimapZoom, .7f, 1.6f);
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
        private Texture2D playerArrow;
        private Color32[] mapPixels;
        private float nextMapPaint;
        private string vehicleHint;
        private float vehicleHintUntil;
        private GUIStyle vehicleHudCaptionStyle;
        private GUIStyle navigationTitleStyle, navigationCompassStyle, navigationSectionStyle;
        private GUIStyle navigationObjectiveStyle, navigationInstructionStyle;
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
            playerArrow = new Texture2D(16, 18, TextureFormat.RGBA32, false, true)
            {
                name = "Minimap player marker", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            Color32[] arrow = new Color32[16 * 18];
            for (int y = 0; y < 18; y++)
            for (int x = 0; x < 16; x++)
            {
                bool filled = y > 2 && y < 16 && Mathf.Abs(x - 7.5f) <= (y < 8 ? (y + 1) * .78f : (16 - y) * .30f);
                arrow[y * 16 + x] = filled ? new Color32(250, 230, 169, 255) : new Color32(0, 0, 0, 0);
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

            float uiScale = Mathf.Clamp(scale * .79f, .67f, 1.22f);
            float padding = 8 * uiScale;
            float panelWidth = Mathf.Min(302 * uiScale * minimapSize, screen.width - 2 * margin);
            float headerHeight = 23 * uiScale;
            float mapWidth = panelWidth - padding * 2;
            float mapHeight = mapWidth * (MinimapTextureHeight / (float)MinimapTextureWidth);
            float buttonHeight = Mathf.Max(20, 22 * uiScale);
            float gap = 5 * uiScale;

            PrepareNavigationStyles(uiScale);
            MotelService service = Service;
            RegionalLocation waypoint = default;
            bool hasWaypoint = HasWaypoint && RegionalWorldLocations.TryGet(Campaign.WaypointId, out waypoint);
            bool hasObjective = hasWaypoint || service.GuidedFirstDay;
            string objective = hasWaypoint ? waypoint.Name : service.GuidedFirstDay ? FirstDayObjective(service.FirstDayStep) : "No active objective";
            string instruction = hasWaypoint ? $"{WaypointDistance():N0} m remaining · follow the gold route" :
                service.GuidedFirstDay ? FirstDayInstruction(service) : "";
            float sectionHeight = navigationSectionStyle.CalcHeight(new GUIContent(hasWaypoint ? "WAYPOINT" : "CURRENT OBJECTIVE"), mapWidth);
            float objectiveHeight = navigationObjectiveStyle.CalcHeight(new GUIContent(objective), mapWidth);
            float instructionHeight = instruction.Length == 0 ? 0 : navigationInstructionStyle.CalcHeight(
                new GUIContent(instruction), mapWidth);
            float bodyHeight = padding + mapHeight + gap + buttonHeight + gap +
                (hasWaypoint ? buttonHeight + gap : 0) + 1 + gap +
                sectionHeight + 2 * uiScale + objectiveHeight +
                (instructionHeight > 0 ? gap * .55f + instructionHeight : 0) + padding;
            float panelHeight = headerHeight + (navigationCollapsed ? padding * .5f : bodyHeight);
            Rect panel = new Rect(screen.xMin + margin, screen.yMin + margin, panelWidth, panelHeight);
            navigationPanel = panel;
            DrawPanelFill(panel, new Color(0.62f, .53f, .35f, .66f));
            Rect inner = new Rect(panel.x + 1, panel.y + 1, panel.width - 2, panel.height - 2);
            DrawPanelFill(inner, new Color32(30, 42, 34, 242));

            Rect header = new Rect(inner.x + padding, inner.y + 1, inner.width - padding * 2, headerHeight - 2);
            float collapseWidth = 14 * uiScale;
            float compassWidth = 34 * uiScale;
            GUI.Label(new Rect(header.x, header.y, header.width - compassWidth - collapseWidth,
                header.height), "FOREST COUNTY", navigationTitleStyle);
            GUI.Label(new Rect(header.xMax - compassWidth - collapseWidth, header.y, compassWidth,
                header.height), "N ↑", navigationCompassStyle);
            GUI.Label(new Rect(header.xMax - collapseWidth, header.y, collapseWidth, header.height),
                navigationCollapsed ? "▾" : "▴", navigationCompassStyle);
            if (GUI.Button(header, GUIContent.none, GUIStyle.none))
                navigationCollapsed = !navigationCollapsed;

            if (navigationCollapsed)
                return;

            float y = header.yMax + padding * .5f;
            Rect mapRect = new Rect(inner.x + padding, y, mapWidth, mapHeight);
            DrawPanelFill(mapRect, new Color32(39, 56, 42, 255));
            GUI.DrawTexture(mapRect, minimap, ScaleMode.ScaleToFit, false);
            DrawWaypointHudRoute(mapRect, uiScale);
            DrawPlayerArrow(mapRect, uiScale);
            DrawCarMarker(mapRect, uiScale);
            if (lan == null)
            {
                DrawNearbyBusinessMarkers(mapRect, uiScale);
                DrawRegionalMapMarker(mapRect, uiScale, ForestRegion.OverlookDrive[^1], "Cedar Overlook",
                    new Color32(178, 203, 168, 255));
            }
            y = mapRect.yMax + gap;
            float buttonGap = 5 * uiScale;
            float buttonWidth = (inner.width - padding * 2 - buttonGap) * .5f;
            if (MotelHudButton(new Rect(inner.x + padding, y, buttonWidth, buttonHeight),
                "World Map", uiScale, HudIcon.Map)) LeaveProperty();
            if (MotelHudButton(new Rect(inner.x + padding + buttonWidth + buttonGap, y,
                buttonWidth, buttonHeight), "Menu", uiScale, HudIcon.Menu)) SetPauseVisible(true);

            y += buttonHeight + gap;
            if (hasWaypoint)
            {
                if (MotelHudButton(new Rect(inner.x + padding, y, mapWidth, buttonHeight),
                    "Clear waypoint", uiScale))
                    ClearWaypointNavigation();
                y += buttonHeight + gap;
            }
            DrawPanelFill(new Rect(inner.x + padding, y, mapWidth, 1), new Color(.70f, .61f, .43f, .55f));
            y += gap;
            GUI.Label(new Rect(inner.x + padding, y, mapWidth, sectionHeight),
                hasWaypoint ? "WAYPOINT" : "CURRENT OBJECTIVE", navigationSectionStyle);
            y += sectionHeight + 2 * uiScale;
            GUI.Label(new Rect(inner.x + padding, y, mapWidth, objectiveHeight), objective, navigationObjectiveStyle);
            y += objectiveHeight;
            if (instructionHeight > 0)
            {
                y += gap * .55f;
                Rect instructionRect = new Rect(inner.x + padding, y, mapWidth, instructionHeight);
                if (instructionRect.Contains(Event.current.mousePosition))
                    DrawPanelFill(instructionRect, new Color(.70f, .61f, .43f, .10f));
                GUI.Label(instructionRect, instruction, navigationInstructionStyle);
                if (GUI.Button(instructionRect, GUIContent.none, GUIStyle.none))
                    FollowFirstDay(service.FirstDayStep, service);
            }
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
            navigationTitleStyle.fontSize = Mathf.Max(10, Mathf.RoundToInt(12 * scale));
            navigationCompassStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10 * scale));
            navigationSectionStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(9 * scale));
            navigationObjectiveStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(11 * scale));
            navigationInstructionStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(10 * scale));
            navigationTitleStyle.normal.textColor = new Color32(239, 219, 177, 255);
            navigationCompassStyle.normal.textColor = new Color32(206, 187, 143, 255);
            navigationSectionStyle.normal.textColor = new Color32(190, 168, 117, 255);
            navigationObjectiveStyle.normal.textColor = new Color32(246, 239, 217, 255);
            navigationInstructionStyle.normal.textColor = new Color32(209, 216, 201, 255);
            navigationInstructionStyle.hover.textColor = Color.white;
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
                if (Mathf.Abs(wx - 3) < 33 && Mathf.Abs(wz - 1) < 19)
                    mapPixels[y * width + x] = new Color32(80, 84, 69, 255);
                if (Mathf.Abs(wx) < 17.1f && wz > -15 && wz < 10)
                    mapPixels[y * width + x] = new Color32(71, 73, 65, 255);
            }
            DrawMapRoute(MotelRoadSamples, 10.2f, new Color32(104, 108, 99, 255), center, metersPerPixel);
            DrawMapRoute(MotelRoadSamples, 7.2f, new Color32(46, 49, 46, 255), center, metersPerPixel);
            DrawMapRoute(MotelDriveSamples, 9.2f, new Color32(104, 108, 99, 255), center, metersPerPixel);
            DrawMapRoute(MotelDriveSamples, 6.2f, new Color32(46, 49, 46, 255), center, metersPerPixel);
            if (lan == null)
            {
                DrawMapRoute(EastRoadSamples, 10.2f, new Color32(104, 108, 99, 255), center, metersPerPixel);
                DrawMapRoute(EastRoadSamples, 7.2f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                DrawMapRoute(EvergreenDriveSamples, 6f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                DrawMapRoute(HotelDriveSamples, 6f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                DrawMapRoute(OverlookSamples, 5.5f, new Color32(112, 102, 81, 255), center, metersPerPixel);
                DrawMapRoute(UpscaleDriveSamples, 7.5f, new Color32(46, 49, 46, 255), center, metersPerPixel);
                for (int road = 0; road < CityRoadSamples.Length; road++)
                    DrawMapRoute(CityRoadSamples[road], road == 0 ? 8.4f : 6.2f,
                        new Color32(46, 49, 46, 255), center, metersPerPixel);
            }
            minimap.SetPixels32(mapPixels);
            minimap.Apply(false, false);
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

        private void DrawPlayerArrow(Rect map, float scale)
        {
            float x = map.center.x, y = map.center.y;
            float size = 15 * scale;
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(-caretaker.Orientation.eulerAngles.y, new Vector2(x, y));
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
                if (map.Contains(new Vector2(x, y)))
                    DrawPanelFill(new Rect(x - 2.3f * scale, y - 2.3f * scale, 4.6f * scale, 4.6f * scale),
                        car.Record.room >= 0 ? new Color32(230, 190, 111, 255) : new Color32(115, 203, 218, 255));
            }
        }

        private void DrawRegionalMapMarker(Rect map, float scale, Vector3 waypoint, string name, Color tint)
        {
            Vector3 offset = waypoint - (Driving ? playerCar.Position : caretaker.Position);
            Vector2 position = map.center + new Vector2(offset.x * map.width / (MinimapTextureWidth * MapMetersPerPixel),
                -offset.z * map.height / (MinimapTextureHeight * MapMetersPerPixel));
            if (!map.Contains(position))
                return;
            DrawPanelFill(new Rect(position.x - 2.5f * scale, position.y - 2.5f * scale,
                5 * scale, 5 * scale), tint);
            var labelRect = new Rect(Mathf.Min(position.x + 5 * scale, map.xMax - 84 * scale),
                Mathf.Clamp(position.y - 18 * scale, map.y, map.yMax - 16 * scale), 84 * scale, 16 * scale);
            GUI.Label(labelRect, name, navigationSectionStyle);
        }

        private void DrawNearbyBusinessMarkers(Rect map, float scale)
        {
            Vector3 center = Driving && playerCar != null ? playerCar.Position : caretaker.Position;
            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                if ((location.Position - center).sqrMagnitude > 105 * 105) continue;
                Color tint = location.Hotel ? new Color32(231, 191, 109, 255) : location.PublicFacility
                    ? new Color32(115, 176, 210, 255) : Campaign.CityOwned(location.Id)
                        ? new Color32(106, 181, 118, 255) : CityBusinessLayout.TryGet(location.Id, out CityBusinessSite site)
                            ? site.SignColor : new Color32(178, 203, 168, 255);
                DrawRegionalMapMarker(map, scale, location.Position, location.Name, tint);
            }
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
            if (playerArrow != null) Object.Destroy(playerArrow);
        }
    }
}
