using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private PlayerCar playerCar;
        private NativeForestEnvironment forestGround;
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
                playerCar = world.CreatePlayerCar();
            minimap = new Texture2D(192, 144, TextureFormat.RGBA32, false, true)
            {
                name = "Forest motel minimap", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            mapPixels = new Color32[192 * 144];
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
        }

        private bool Driving => playerCar != null && playerCar.Occupied;

        private bool UpdateDrivingInput(float delta)
        {
            if (playerCar == null || caretaker == null) return false;
            bool wasDriving = Driving;
            if (Input.GetKeyDown(KeyCode.E) && !Modal)
            {
                if (wasDriving)
                    ExitPlayerCar();
                else if (MotelWalker.Distance(caretaker.Position, playerCar.Position) < 2.35f &&
                    Mathf.Abs(caretaker.Position.y - playerCar.Position.y) < 1.1f)
                    EnterPlayerCar();
            }
            if (Driving)
            {
                float acceleration = Modal ? 0 : Axis(KeyCode.W, KeyCode.UpArrow, KeyCode.S, KeyCode.DownArrow);
                float steering = Modal ? 0 : Axis(KeyCode.D, KeyCode.RightArrow, KeyCode.A, KeyCode.LeftArrow);
                playerCar.SetControls(caretaker.SeatBlend < .99f ? 0 : acceleration, steering, Input.GetKey(KeyCode.Space));
                Vector3 seat = PlayerDriverSeat();
                caretaker.SetVehiclePose(playerCar.Position + Vector3.up * .15f, playerCar.Heading, seat, delta);
            }
            return wasDriving || Driving;
        }

        private void EnterPlayerCar()
        {
            if (playerCar == null || caretaker == null) return;
            walkRoute.Clear();
            playerCar.Occupied = true;
            firstPerson = false;
            yaw = playerCar.Heading.eulerAngles.y;
            pitch = 12;
            playerCar.OpenDoor(true);
            caretaker.BeginBoarding();
            caretaker.SetVehiclePose(playerCar.Position + Vector3.up * .15f, playerCar.Heading, PlayerDriverSeat(), 0);
        }

        private Vector3 PlayerDriverSeat() =>
            playerCar.Position + playerCar.Heading * new Vector3(-.32f, .16f, -.24f);

        private void ExitPlayerCar()
        {
            if (playerCar == null || caretaker == null) return;
            if (Mathf.Abs(playerCar.Speed) > .2f)
            {
                ShowVehicleHint("Stop the car before getting out.");
                return;
            }
            Quaternion heading = playerCar.Heading;
            Vector3[] exits = { playerCar.Position + heading * Vector3.left * 1.48f,
                playerCar.Position + heading * Vector3.right * 1.48f };
            foreach (Vector3 exit in exits)
            {
                Vector3 point = exit;
                point.y = forestGround != null ? forestGround.Ground(point.x, point.z) : playerCar.Position.y;
                if (!playerCar.ClearExit(point)) continue;
                playerCar.Occupied = false;
                playerCar.OpenDoor(Vector3.Dot(heading * Vector3.left, point - playerCar.Position) > 0);
                caretaker.LeaveVehicle(point, Quaternion.LookRotation(Vector3.ProjectOnPlane(point - playerCar.Position, Vector3.up)));
                yaw = heading.eulerAngles.y;
                walkRoute.Clear();
                return;
            }
            ShowVehicleHint("There isn't room to get out here.");
        }

        private void PlaceDrivingCamera(float blend)
        {
            if (playerCar == null || view == null) return;
            Vector3 focus = playerCar.Position + Vector3.up * 1.45f;
            Quaternion orbit = Quaternion.Euler(Mathf.Clamp(pitch, 8f, 48f), yaw, 0f);
            Vector3 offset = orbit * Vector3.back * 6.4f;
            Vector3 desired = focus + offset;
            if (Physics.SphereCast(focus, .22f, offset.normalized, out RaycastHit hit,
                offset.magnitude, (1 << MotelWorld.SolidLayer) | (1 << MotelWorld.GroundLayer)))
                desired = focus + offset.normalized * Mathf.Max(1.1f, hit.distance - .25f);
            view.transform.position = Vector3.Lerp(view.transform.position, desired, blend);
            view.transform.rotation = Quaternion.Slerp(view.transform.rotation,
                Quaternion.LookRotation(focus - view.transform.position), blend);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 62f, blend);
            caretaker.HideForCloseCamera(false);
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
            float panelWidth = Mathf.Min(224 * uiScale, screen.width - 2 * margin);
            float headerHeight = 23 * uiScale;
            float mapWidth = panelWidth - padding * 2;
            float mapHeight = mapWidth * (144f / 192f);
            float buttonHeight = Mathf.Max(20, 22 * uiScale);
            float gap = 5 * uiScale;

            PrepareNavigationStyles(uiScale);
            MotelService service = Service;
            bool hasObjective = service.GuidedFirstDay;
            string objective = hasObjective ? FirstDayObjective(service.FirstDayStep) : "No active objective";
            string instruction = hasObjective ? FirstDayInstruction(service) : "";
            float sectionHeight = navigationSectionStyle.CalcHeight(new GUIContent("CURRENT OBJECTIVE"), mapWidth);
            float objectiveHeight = navigationObjectiveStyle.CalcHeight(new GUIContent(objective), mapWidth);
            float instructionHeight = instruction.Length == 0 ? 0 : navigationInstructionStyle.CalcHeight(
                new GUIContent(instruction), mapWidth);
            float bodyHeight = padding + mapHeight + gap + buttonHeight + gap + 1 + gap +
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
            DrawPlayerArrow(mapRect, uiScale);
            DrawCarMarker(mapRect, uiScale);
            y = mapRect.yMax + gap;
            float buttonGap = 5 * uiScale;
            float buttonWidth = (inner.width - padding * 2 - buttonGap) * .5f;
            if (MotelHudButton(new Rect(inner.x + padding, y, buttonWidth, buttonHeight),
                "World Map", uiScale, HudIcon.Map)) LeaveProperty();
            if (MotelHudButton(new Rect(inner.x + padding + buttonWidth + buttonGap, y,
                buttonWidth, buttonHeight), "Menu", uiScale, HudIcon.Menu)) SetSettingsVisible(true);

            y += buttonHeight + gap;
            DrawPanelFill(new Rect(inner.x + padding, y, mapWidth, 1), new Color(.70f, .61f, .43f, .55f));
            y += gap;
            GUI.Label(new Rect(inner.x + padding, y, mapWidth, sectionHeight),
                "CURRENT OBJECTIVE", navigationSectionStyle);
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
            const int width = 192, height = 144;
            const float metersPerPixel = 1.25f;
            Vector3 center = Driving && playerCar != null ? playerCar.Position : caretaker.Position;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float wx = center.x + (x - width * .5f) * metersPerPixel;
                float wz = center.z + (y - height * .5f) * metersPerPixel;
                float variation = Mathf.PerlinNoise((wx + 370) * .042f, (wz + 250) * .042f);
                mapPixels[y * width + x] = variation > .53f
                    ? new Color32(47, 66, 48, 255) : new Color32(39, 57, 42, 255);
                if (Mathf.Abs(wx - 3) < 33 && Mathf.Abs(wz - 1) < 19)
                    mapPixels[y * width + x] = new Color32(80, 84, 69, 255);
                if (Mathf.Abs(wx) < 17.1f && wz > -15 && wz < 10)
                    mapPixels[y * width + x] = new Color32(71, 73, 65, 255);
            }
            DrawMapRoute(ForestLayout.Road, 10.2f, new Color32(104, 108, 99, 255), center, metersPerPixel);
            DrawMapRoute(ForestLayout.Road, 7.2f, new Color32(46, 49, 46, 255), center, metersPerPixel);
            DrawMapRoute(ForestLayout.Driveway, 9.2f, new Color32(104, 108, 99, 255), center, metersPerPixel);
            DrawMapRoute(ForestLayout.Driveway, 6.2f, new Color32(46, 49, 46, 255), center, metersPerPixel);
            minimap.SetPixels32(mapPixels);
            minimap.Apply(false, false);
        }

        private void DrawMapRoute(IReadOnlyList<Vector3> route, float worldWidth, Color32 color,
            Vector3 center, float metersPerPixel)
        {
            List<Vector3> samples = ForestLayout.Sample(route, 1.4f);
            for (int i = 1; i < samples.Count; i++)
            {
                int x0 = Mathf.RoundToInt(96 + (samples[i - 1].x - center.x) / metersPerPixel);
                int y0 = Mathf.RoundToInt(72 + (samples[i - 1].z - center.z) / metersPerPixel);
                int x1 = Mathf.RoundToInt(96 + (samples[i].x - center.x) / metersPerPixel);
                int y1 = Mathf.RoundToInt(72 + (samples[i].z - center.z) / metersPerPixel);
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
                            if (px >= 0 && px < 192 && py >= 0 && py < 144) mapPixels[py * 192 + px] = color;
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
            if (playerCar == null || Driving) return;
            Vector3 center = caretaker.Position;
            float x = map.center.x + (playerCar.Position.x - center.x) / 1.25f * map.width / 192f;
            float y = map.center.y - (playerCar.Position.z - center.z) / 1.25f * map.height / 144f;
            if (map.Contains(new Vector2(x, y)))
                DrawPanelFill(new Rect(x - 3.2f * scale, y - 3.2f * scale, 6.4f * scale, 6.4f * scale), new Color32(115, 203, 218, 255));
        }

        private void DrawVehiclePrompt(Rect screen, float margin, float scale)
        {
            if (caretaker == null || playerCar == null || Modal || !Driving) return;
            float width = 228 * scale, height = 72 * scale;
            Rect prompt = new Rect(screen.xMax - margin - width, screen.height - margin - 34 * scale - height - 8 * scale,
                width, height);
            DrawPanelFill(prompt, new Color32(32, 43, 35, 245));
            string gear = playerCar.Speed > .18f ? "D" : playerCar.Speed < -.18f ? "R" : "P";
            DrawVehicleCaption(new Rect(prompt.x + 10 * scale, prompt.y + 4 * scale, prompt.width - 20 * scale, 26 * scale),
                $"{Mathf.RoundToInt(Mathf.Abs(playerCar.Speed) * 3.6f)} km/h   ·   {gear}   ·   E exit", scale * 1.02f);
            DrawVehicleCaption(new Rect(prompt.x + 10 * scale, prompt.y + 33 * scale, prompt.width - 20 * scale, 32 * scale),
                "W accelerate · S brake/reverse\nA/D steer · Space handbrake", scale * .78f);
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
                Campaign.Save();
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
