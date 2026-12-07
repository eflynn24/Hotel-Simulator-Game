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
        private GUIStyle minimapLabel;

        private void InitializeForestTravel()
        {
            if (isMap || lan != null || world == null ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "ForestMotel") return;
            forestGround = Object.FindFirstObjectByType<NativeForestEnvironment>();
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
                playerCar.Drive(acceleration, steering, Input.GetKey(KeyCode.Space), delta, forestGround);
                Vector3 seat = playerCar.Position + playerCar.Heading * new Vector3(-.34f, .91f, .22f);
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
            Vector3 seat = playerCar.Position + playerCar.Heading * new Vector3(-.34f, .91f, .22f);
            caretaker.SetVehiclePose(playerCar.Position + Vector3.up * .15f, playerCar.Heading, seat, .25f);
        }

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
                caretaker.LeaveVehicle(point, heading);
                yaw = heading.eulerAngles.y;
                walkRoute.Clear();
                return;
            }
            ShowVehicleHint("There isn't room to get out here.");
        }

        private void PlaceDrivingCamera(float blend)
        {
            if (playerCar == null || view == null) return;
            Vector3 focus = playerCar.Position + Vector3.up * 2.0f + playerCar.Heading * Vector3.forward * 2.4f;
            Vector3 desired = playerCar.Position - playerCar.Heading * Vector3.forward * 6.4f + Vector3.up * 3.45f;
            Vector3 offset = desired - focus;
            if (Physics.SphereCast(focus, .22f, offset.normalized, out RaycastHit hit,
                offset.magnitude, 1 << MotelWorld.SolidLayer))
                desired = focus + offset.normalized * Mathf.Max(1.1f, hit.distance - .25f);
            view.transform.position = Vector3.Lerp(view.transform.position, desired, blend);
            view.transform.rotation = Quaternion.Slerp(view.transform.rotation,
                Quaternion.LookRotation(focus - view.transform.position), blend);
            view.fieldOfView = Mathf.Lerp(view.fieldOfView, 64f, blend);
            caretaker.HideForCloseCamera(true);
        }

        private void ShowVehicleHint(string hint)
        {
            vehicleHint = hint;
            vehicleHintUntil = Time.unscaledTime + 2.5f;
        }

        private void DrawForestMinimap(float margin, float scale)
        {
            if (minimap == null || caretaker == null) return;
            if (Time.unscaledTime >= nextMapPaint)
            {
                RepaintMinimap();
                nextMapPaint = Time.unscaledTime + .22f;
            }
            const float width = 176, height = 132;
            Rect panel = new Rect(margin, margin + 42 * scale, width * scale, height * scale);
            DrawPanelFill(panel, new Color32(29, 38, 31, 242));
            Rect mapRect = new Rect(panel.x + 3 * scale, panel.y + 3 * scale,
                panel.width - 6 * scale, panel.height - 22 * scale);
            GUI.DrawTexture(mapRect, minimap, ScaleMode.StretchToFill, false);
            DrawPanelFill(new Rect(mapRect.x, mapRect.y, mapRect.width, 16 * scale), new Color(0.10f, .16f, .12f, .88f));
            DrawMapCaption(new Rect(mapRect.x + 6 * scale, mapRect.y, 120 * scale, 16 * scale), "FOREST  ·  N", scale);
            DrawPlayerArrow(mapRect, scale);
            DrawCarMarker(mapRect, scale);
            DrawPanelFill(new Rect(panel.x + 3 * scale, panel.yMax - 17 * scale,
                panel.width - 6 * scale, 14 * scale), new Color(0, 0, 0, .72f));
            DrawMapCaption(new Rect(panel.x + 8 * scale, panel.yMax - 17 * scale,
                panel.width - 16 * scale, 14 * scale), Driving ? "WASD drive  ·  Space brake  ·  E exit" :
                MotelWalker.Distance(caretaker.Position, playerCar.Position) < 2.35f ? "E enter  ·  Forest road" : "Motel  ·  Forest road", scale * .75f);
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

        private void DrawVehiclePrompt(float scale)
        {
            if (caretaker == null || playerCar == null || Modal) return;
            string text = Time.unscaledTime < vehicleHintUntil ? vehicleHint : null;
            if (string.IsNullOrEmpty(text) && Driving)
                text = $"WASD drive  ·  Space brake  ·  E exit  ·  {Mathf.RoundToInt(Mathf.Abs(playerCar.Speed) * 3.6f)} km/h";
            else if (string.IsNullOrEmpty(text) && MotelWalker.Distance(caretaker.Position, playerCar.Position) < 2.35f)
                text = "E  Enter vehicle";
            if (string.IsNullOrEmpty(text)) return;
            float width = 270 * scale;
            Rect prompt = new Rect((Screen.width - width) * .5f, Screen.height - 94 * scale, width, 34 * scale);
            DrawPanelFill(prompt, new Color(0.10f, .14f, .12f, .91f));
            DrawMapCaption(prompt, text, scale);
        }

        private void DrawMapCaption(Rect rect, string text, float scale)
        {
            minimapLabel ??= new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip
            };
            minimapLabel.fontSize = Mathf.Max(9, Mathf.RoundToInt((largeText ? 16 : 13) * scale));
            minimapLabel.normal.textColor = new Color32(253, 233, 195, 255);
            GUI.Label(rect, text, minimapLabel);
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
