using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static CountyPortfolio campaign;
        private static CountyPortfolio Campaign => campaign ??= CountyPortfolio.Load();

        private static readonly Color CountyGold = new Color32(227, 190, 119, 255);
        private static readonly Color CountyInk = new Color32(20, 28, 30, 244);
        private static readonly Color CountyPaper = new Color32(245, 228, 194, 255);
        private static readonly Color CountyGreen = new Color32(36, 125, 72, 255);
        private static readonly Color CountyBlue = new Color32(40, 89, 198, 255);
        private static readonly Color CountyGray = new Color32(82, 83, 82, 255);
        private static readonly string[] CountyTabs = { "County Map", "My Properties", "City Businesses", "Finances", "Staff", "Upgrades", "Security" };
        private static readonly string[] LuxuryDepartments = { "Restaurant and bar", "Concierge and villas", "Pool and recreation", "Spa", "Entertainment", "VIP lounge" };
        private Texture2D countyBackdrop;
        private int countyTab;
        private int countySelection = -1;
        private string countyCitySelection;
        private int countyProperty = CountyPortfolio.MapSlot(PropertyId.RoadsideMotel);
        private int countySpeed = 1;
        private int countyMapFilter;
        private float countyClockFraction;
        private float countyMapZoom = 1f;
        private Vector2 countyMapPan;
        private bool countyMapDragging;
        private Vector2 countyMapDragPosition;
        private Vector2 countyScroll;
        private Vector2 inboxScroll;
        private GUIStyle countyNameStyle, countyStatusStyle, countyTitleStyle, countyPinStyle, countyBodyStyle, countyDistrictStyle;
        private static Texture2D countyPinDisc;
        private static readonly string[] CountyMapFilters = { "All", "Hotels", "Retail", "Food", "Services", "Owned" };

        private void TickCounty(float delta, PropertyId foreground = PropertyId.None)
        {
            if (LanSession.Active != null || showPause || showSettings || lanMenu || !Campaign.Started)
                return;
            if (Campaign.TutorialInProgress)
                return;
            countyClockFraction += delta * countySpeed;
            int elapsed = (int)countyClockFraction;
            if (elapsed == 0)
                return;
            countyClockFraction -= elapsed;
            Campaign.Advance(Campaign.ClockMinute + elapsed, foreground, default);
        }

        private void PrepareCountyStyles(float scale)
        {
            if (countyNameStyle == null)
            {
                countyNameStyle = new GUIStyle(detail) { fontStyle = FontStyle.Bold };
                countyNameStyle.normal.textColor = new Color32(30, 31, 25, 255);
                countyStatusStyle = new GUIStyle(label);
                countyStatusStyle.normal.textColor = new Color32(196, 188, 163, 255);
                countyBodyStyle = new GUIStyle(label) { wordWrap = true };
                countyTitleStyle = new GUIStyle(title) { fontStyle = FontStyle.BoldAndItalic, wordWrap = false };
                countyTitleStyle.normal.textColor = CountyGold;
                countyPinStyle = new GUIStyle(detail) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                countyPinStyle.normal.textColor = Color.white;
            }
            countyNameStyle.fontSize = Mathf.RoundToInt(14 * scale);
            countyStatusStyle.fontSize = Mathf.RoundToInt(11 * scale);
            countyBodyStyle.fontSize = Mathf.RoundToInt(12 * scale);
            countyTitleStyle.fontSize = Mathf.RoundToInt(17 * scale);
            countyPinStyle.fontSize = Mathf.RoundToInt(17 * scale);
            countyDistrictStyle ??= new GUIStyle(countyStatusStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            countyDistrictStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(10 * scale));
        }

        private void DrawMap(Rect screen, float margin, float scale)
        {
            PrepareCountyStyles(scale);
            button.fontSize = Mathf.RoundToInt(13 * scale);
            float toolbarHeight = 57 * scale;
            DrawCountyBackdrop(screen, toolbarHeight);
            Fill(screen, new Color(0, 0, 0, 1 - brightness));
            Fill(new Rect(0, 0, screen.width, toolbarHeight), CountyInk);
            Fill(new Rect(0, toolbarHeight - 2 * scale, screen.width, 2 * scale), CountyGold);
            GUI.Label(new Rect(13 * scale, 4 * scale, 134 * scale, 46 * scale), "Desert Lantern\nHospitality Group", countyBodyStyle);

            float left = 151 * scale;
            float rightWidth = 181 * scale;
            float tabWidth = (screen.width - left - rightWidth) / CountyTabs.Length;
            for (int tab = 0; tab < CountyTabs.Length; tab++)
            {
                var rect = new Rect(left + tab * tabWidth, 9 * scale, tabWidth - 5 * scale, 37 * scale);
                if (tab == countyTab)
                    Fill(new Rect(rect.x, rect.yMax, rect.width, 3 * scale), CountyGold);
                if (DrawButton(rect, tab == 1 && tabWidth < 105 * scale ? "Properties" : CountyTabs[tab]))
                    SwitchCountyTab(tab);
            }

            float right = screen.width - rightWidth;
            GUI.Label(new Rect(right + 4 * scale, 4 * scale, 126 * scale, 23 * scale), $"Group funds  ${Campaign.Funds:N0}", countyBodyStyle);
            GUI.Label(new Rect(right + 4 * scale, 26 * scale, 126 * scale, 23 * scale), MotelService.DisplayTime(Campaign.ClockMinute), detail);
            if (DrawButton(new Rect(screen.width - 64 * scale, 9 * scale, 55 * scale, 37 * scale), "Menu"))
                SetPauseVisible(true);

            var map = new Rect(0, toolbarHeight, screen.width, screen.height - toolbarHeight);
            if (countyTab == 0)
            {
                HandleCountyMapNavigation(screen, toolbarHeight, scale);
                DrawCountyWorldLayer(screen, toolbarHeight, scale);
                DrawCountyOverview(map, scale);
                DrawCountyMapControls(screen, toolbarHeight, scale);
                if (countySelection >= 0)
                    DrawAcquisition(screen, scale);
                else if (!string.IsNullOrEmpty(countyCitySelection))
                    DrawCityBusinessAcquisition(screen, scale);
            }
            else
                DrawCountyManagement(map, scale);

            if (Campaign.TutorialInProgress)
            {
                MotelService motel = Campaign.Motel;
                if (motel.FirstDayStep == FirstDay.ExploreExpansion)
                    DrawTutorialExpansionComplete(screen, scale);
            }
        }

        private void DrawTutorialExpansionComplete(Rect screen, float scale)
        {
            float width = Mathf.Min(470 * scale, screen.width - 24 * scale);
            float height = 104 * scale;
            var panel = new Rect((screen.width - width) * .5f, screen.height - height - 15 * scale, width, height);
            DrawCountyPanel(panel, scale);
            float x = panel.x + 12 * scale;
            GUI.Label(new Rect(x, panel.y + 7 * scale, panel.width - 24 * scale, 27 * scale),
                "First day complete · your earnings and new housekeeper are saved.", countyBodyStyle);
            GUI.Label(new Rect(x, panel.y + 33 * scale, panel.width - 24 * scale, 25 * scale),
                "Business acquisitions and optional purchases unlock when you begin managing.", countyStatusStyle);
            if (DrawButton(new Rect(x, panel.y + 63 * scale, panel.width - 24 * scale, 31 * scale), "Begin managing"))
            {
                MotelService motel = Campaign.Motel;
                if (motel.CompleteFirstDayTutorial())
                {
                    Campaign.Motel = motel;
                    Campaign.Save();
                }
            }
        }

        private void SwitchCountyTab(int tab)
        {
            countyTab = tab;
            if (tab == 3)
                Campaign.ReadUpdates();
            countySelection = -1;
            countyCitySelection = null;
            countyScroll = Vector2.zero;
        }

        private void DrawCountyOverview(Rect map, float scale)
        {
            float x = 14 * scale;
            float y = map.y + 14 * scale;
            var overview = new Rect(x, y, 204 * scale, 345 * scale);
            DrawCountyPanel(overview, scale);
            GUI.Label(new Rect(x + 10 * scale, y + 7 * scale, 183 * scale, 40 * scale), "Evergreen County", countyTitleStyle);
            GUI.Label(new Rect(x + 12 * scale, y + 43 * scale, 182 * scale, 22 * scale), "Eight connected districts", countyBodyStyle);

            int owned = 0;
            int automated = 0;
            for (int property = 0; property < CountyPortfolio.Offers.Length; property++)
            {
                if (Campaign.Owned(property))
                    owned++;
                if (Campaign.Staffed(property))
                    automated++;
            }
            GUI.Label(new Rect(x + 12 * scale, y + 64 * scale, 182 * scale, 20 * scale),
                $"Hotels {owned}/5 · Sites {CityBusinessLayout.Sites.Length}", countyBodyStyle);
            GUI.Label(new Rect(x + 12 * scale, y + 85 * scale, 182 * scale, 18 * scale), "DISTRICTS", countyStatusStyle);
            for (int index = 0; index < RegionalWorldLocations.Districts.Count; index++)
            {
                float rowY = y + (103 + index * 17) * scale;
                CityDistrict district = RegionalWorldLocations.Districts[index];
                Fill(new Rect(x + 13 * scale, rowY + 5 * scale, 7 * scale, 7 * scale),
                    district is CityDistrict.RealEstate or CityDistrict.Shopping ? CountyGold : CountyGreen);
                GUI.Label(new Rect(x + 27 * scale, rowY, 163 * scale, 17 * scale),
                    $"{index + 1:00}  {CityBusinessLayout.DistrictName(district)}", countyStatusStyle);
            }
            if (DrawButton(new Rect(x + 10 * scale, y + 245 * scale, 86 * scale, 26 * scale), $"Time ×{countySpeed}"))
                countySpeed = countySpeed == 8 ? 1 : countySpeed * 2;
            if (DrawButton(new Rect(x + 101 * scale, y + 245 * scale, 92 * scale, 26 * scale), quickJoinLan ? "Join LAN" : "LAN co-op"))
            {
                if (quickJoinLan)
                    JoinConfiguredLan();
                else
                    lanMenu = true;
            }
            if (DrawButton(new Rect(x + 10 * scale, y + 276 * scale, 183 * scale, 26 * scale),
                $"Markers: {CountyMapFilters[countyMapFilter]}"))
                countyMapFilter = (countyMapFilter + 1) % CountyMapFilters.Length;
            if (regionalMapPosition.HasValue && DrawButton(new Rect(x + 10 * scale, y + 307 * scale, 183 * scale, 26 * scale),
                "Return to last location"))
                ResumeOpenWorld();

            var legend = new Rect(map.xMax - 331 * scale, map.yMax - 47 * scale, 318 * scale, 33 * scale);
            DrawCountyPanel(legend, scale);
            DrawCountyLegend(legend.x + 9 * scale, legend.y + 7 * scale, "Automated", CountyGreen, scale);
            DrawCountyLegend(legend.x + 97 * scale, legend.y + 7 * scale, "Active", CountyBlue, scale);
            DrawCountyLegend(legend.x + 165 * scale, legend.y + 7 * scale, "Available", CountyPaper, scale);
            DrawCountyLegend(legend.x + 253 * scale, legend.y + 7 * scale, "Locked", CountyGray, scale);
        }

        private void DrawCountyLegend(float x, float y, string text, Color color, float scale)
        {
            Fill(new Rect(x, y + 4 * scale, 9 * scale, 9 * scale), color);
            GUI.Label(new Rect(x + 13 * scale, y - 1 * scale, 76 * scale, 22 * scale), text, countyBodyStyle);
        }

        private static Vector3? regionalMapPosition;
        private static Quaternion regionalMapHeading = Quaternion.identity;
        private Texture2D countyRoadOverlay;

        private Vector2 ProjectCountyRoute(Vector3 position, Rect screen, float scale)
        {
            Vector2 normalized = RegionalWorldLocations.CountyPoint(position);
            return new Vector2(screen.x + normalized.x * screen.width, screen.y + normalized.y * screen.height);
        }

        private void DrawCountyBackdrop(Rect screen, float toolbarHeight)
        {
            if (countyBackdrop == null) return;
            if (countyTab != 0)
            {
                GUI.DrawTexture(screen, countyBackdrop, ScaleMode.StretchToFill);
                return;
            }
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = CountyWorldMatrix(screen, toolbarHeight) * previous;
            GUI.DrawTexture(screen, countyBackdrop, ScaleMode.StretchToFill);
            GUI.matrix = previous;
        }

        private Matrix4x4 CountyWorldMatrix(Rect screen, float toolbarHeight)
        {
            Vector2 center = new(screen.center.x, (toolbarHeight + screen.height) * .5f);
            Vector3 translation = new(center.x + countyMapPan.x - center.x * countyMapZoom,
                center.y + countyMapPan.y - center.y * countyMapZoom, 0);
            return Matrix4x4.TRS(translation, Quaternion.identity, new Vector3(countyMapZoom, countyMapZoom, 1));
        }

        private void DrawCountyWorldLayer(Rect screen, float toolbarHeight, float scale)
        {
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = CountyWorldMatrix(screen, toolbarHeight) * previous;
            DrawCountyDistrictBoundaries(screen, scale);
            DrawConnectedCountyRoad(screen, scale);
            DrawCountyPins(screen, scale);
            DrawCityBusinessPins(screen, scale);
            DrawCountyPlayerMarker(screen, scale);
            GUI.matrix = previous;
        }

        private void DrawCountyDistrictBoundaries(Rect screen, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (CityDistrict district in RegionalWorldLocations.Districts)
            {
                if (!RegionalWorldLocations.TryDistrictBounds(district, out Vector2 min, out Vector2 max)) continue;
                Vector2 topLeft = ProjectCountyRoute(new Vector3(max.x, 0, min.y), screen, scale);
                Vector2 bottomRight = ProjectCountyRoute(new Vector3(min.x, 0, max.y), screen, scale);
                float x = Mathf.Min(topLeft.x, bottomRight.x), y = Mathf.Min(topLeft.y, bottomRight.y);
                float width = Mathf.Abs(bottomRight.x - topLeft.x), height = Mathf.Abs(bottomRight.y - topLeft.y);
                Color tint = district is CityDistrict.RealEstate or CityDistrict.Shopping
                    ? new Color32(228, 195, 137, 96) : new Color32(149, 183, 151, 65);
                float thickness = 1.1f * scale;
                DrawPanelFill(new Rect(x, y, width, thickness), tint);
                DrawPanelFill(new Rect(x, y + height - thickness, width, thickness), tint);
                DrawPanelFill(new Rect(x, y, thickness, height), tint);
                DrawPanelFill(new Rect(x + width - thickness, y, thickness, height), tint);
                Rect labelRect = new(x + 2 * scale, y + 2 * scale, Mathf.Max(20 * scale, width - 4 * scale),
                    17 * scale);
                countyDistrictStyle.normal.textColor = tint;
                GUI.Label(labelRect, CityBusinessLayout.DistrictName(district).ToUpperInvariant(), countyDistrictStyle);
            }
        }

        private void HandleCountyMapNavigation(Rect screen, float toolbarHeight, float scale)
        {
            Rect viewport = new(0, toolbarHeight, screen.width, screen.height - toolbarHeight);
            Rect overview = new(14 * scale, viewport.y + 14 * scale, 204 * scale, 345 * scale);
            Event input = Event.current;
            if (input.type == EventType.ScrollWheel && viewport.Contains(input.mousePosition) &&
                !overview.Contains(input.mousePosition) && countySelection < 0 && string.IsNullOrEmpty(countyCitySelection))
            {
                Vector2 center = new(screen.center.x, (toolbarHeight + screen.height) * .5f);
                Vector2 offset = input.mousePosition - center - countyMapPan;
                float oldZoom = countyMapZoom;
                countyMapZoom = Mathf.Clamp(countyMapZoom * Mathf.Exp(-input.delta.y * .075f), .75f, 2.5f);
                countyMapPan = input.mousePosition - center - offset * (countyMapZoom / oldZoom);
                input.Use();
            }

            if (input.type == EventType.MouseDown && input.button is 1 or 2 && viewport.Contains(input.mousePosition) &&
                !overview.Contains(input.mousePosition))
            {
                countyMapDragging = true;
                countyMapDragPosition = input.mousePosition;
                input.Use();
            }
            else if (input.type == EventType.MouseDrag && countyMapDragging)
            {
                countyMapPan += input.mousePosition - countyMapDragPosition;
                countyMapDragPosition = input.mousePosition;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && countyMapDragging)
            {
                countyMapDragging = false;
                input.Use();
            }
        }

        private void DrawCountyMapControls(Rect screen, float toolbarHeight, float scale)
        {
            float y = toolbarHeight + 9 * scale;
            float right = screen.width - 13 * scale;
            if (DrawButton(new Rect(right - 32 * scale, y, 30 * scale, 27 * scale), "+"))
                ZoomCountyMap(1.18f);
            if (DrawButton(new Rect(right - 66 * scale, y, 30 * scale, 27 * scale), "−"))
                ZoomCountyMap(.84f);
            if (DrawButton(new Rect(right - 122 * scale, y, 52 * scale, 27 * scale), "Reset"))
            {
                countyMapZoom = 1;
                countyMapPan = Vector2.zero;
            }
            GUI.Label(new Rect(right - 240 * scale, y + 2 * scale, 111 * scale, 23 * scale),
                "Scroll zoom · right drag", countyStatusStyle);
        }

        private void ZoomCountyMap(float multiplier)
        {
            countyMapZoom = Mathf.Clamp(countyMapZoom * multiplier, .75f, 2.5f);
        }

        private void DrawConnectedCountyRoad(Rect screen, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (countyRoadOverlay == null || countyRoadOverlay.width != (int)screen.width ||
                countyRoadOverlay.height != (int)screen.height)
                BuildCountyRouteOverlay(screen, scale);

            GUI.DrawTexture(screen, countyRoadOverlay);
        }

        private void DrawCountyPlayerMarker(Rect screen, float scale)
        {
            if (regionalMapPosition is not Vector3 last) return;
            Vector2 point = ProjectCountyRoute(last, screen, scale);
            float size = 17 * scale;
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(-regionalMapHeading.eulerAngles.y, point);
            DrawCountyBadge(new Rect(point.x - size * .5f, point.y - size * .5f, size, size), CountyBlue);
            GUI.matrix = previous;
            GUI.Label(new Rect(point.x + 8 * scale, point.y - 16 * scale, 94 * scale, 22 * scale),
                "You are here", countyBodyStyle);
        }

        private void BuildCountyRouteOverlay(Rect screen, float scale)
        {
            if (countyRoadOverlay != null)
                Destroy(countyRoadOverlay);
            int width = (int)screen.width, height = (int)screen.height;
            countyRoadOverlay = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "County road network" };
            var pixels = new Color32[width * height];
            IReadOnlyList<IReadOnlyList<Vector3>> routes = RegionalWorldLocations.RoadRoutes;
            var shoulder = new Color32(204, 194, 164, 255);
            var pavement = new Color32(76, 84, 76, 255);
            var center = new Color32(240, 214, 148, 255);
            for (int route = 0; route < routes.Count; route++)
                Draw(routes[route], scale * (route < 2 ? 4.4f : route == 7 ? 4.0f : 3.0f), shoulder);
            for (int route = 0; route < routes.Count; route++)
                Draw(routes[route], scale * (route < 2 ? 3.3f : route == 7 ? 3.0f : 2.2f), pavement);
            Draw(ForestLayout.Road, scale * .65f, center, true);
            Draw(ForestRegion.Highway, scale * .65f, center, true);
            countyRoadOverlay.SetPixels32(pixels);
            countyRoadOverlay.Apply(false, true);

            void Draw(System.Collections.Generic.IReadOnlyList<Vector3> points, float radius, Color32 color, bool dashed = false)
            {
                float length = 0;
                for (int index = 1; index < points.Count; index++)
                {
                    Vector2 from = ProjectCountyRoute(points[index - 1], screen, scale);
                    Vector2 to = ProjectCountyRoute(points[index], screen, scale);
                    float span = Vector2.Distance(from, to);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(span * 2));
                    for (int step = 0; step <= steps; step++)
                    {
                        float t = step / (float)steps;
                        if (dashed && Mathf.Repeat(length + t * span, 9 * scale) > 4.5f * scale)
                            continue;
                        Vector2 position = Vector2.Lerp(from, to, t);
                        int range = Mathf.CeilToInt(radius);
                        int cx = Mathf.RoundToInt(position.x), cy = Mathf.RoundToInt(position.y);
                        for (int y = Mathf.Max(0, cy - range); y <= Mathf.Min(height - 1, cy + range); y++)
                        for (int x = Mathf.Max(0, cx - range); x <= Mathf.Min(width - 1, cx + range); x++)
                            if ((new Vector2(x, y) - position).sqrMagnitude <= radius * radius)
                                pixels[(height - 1 - y) * width + x] = color;
                    }
                    length += span;
                }
            }
        }

        private void DrawCountyPins(Rect screen, float scale)
        {
            for (int property = 0; property < CountyPortfolio.Offers.Length; property++)
            {
                if (!RegionalWorldLocations.TryGetProperty(CountyPortfolio.Offers[property].Id,
                    out RegionalLocation location) ||
                    !RegionalWorldLocations.MatchesFilter(location, countyMapFilter, Campaign))
                    continue;
                bool owned = Campaign.Owned(property);
                bool automated = owned && Campaign.Staffed(property);
                bool active = owned && property == Campaign.LastVisited;
                bool available = Campaign.Available(property);
                Color color = active ? CountyBlue : automated ? CountyGreen : available ? CountyGold : CountyGray;
                Vector2 point = ProjectCountyRoute(location.Position, screen, scale);
                float x = point.x, y = point.y;
                var badge = new Rect(x - 16 * scale, y - 13 * scale, 31 * scale, 30 * scale);
                DrawCountyBadge(new Rect(badge.x - 2 * scale, badge.y - 2 * scale, badge.width + 4 * scale, badge.height + 4 * scale), CountyPaper);
                DrawCountyBadge(badge, color);
                string badgeText = automated && !active ? "✓" : (property + 1).ToString();
                GUI.Label(badge, badgeText, countyPinStyle);

                if (countySelection < 0 && string.IsNullOrEmpty(countyCitySelection) &&
                    GUI.Button(badge, GUIContent.none, GUIStyle.none))
                {
                    countyCitySelection = null;
                    countySelection = property;
                }
            }
        }

        private void DrawCityBusinessPins(Rect screen, float scale)
        {
            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                if (location.Hotel || !RegionalWorldLocations.MatchesFilter(location, countyMapFilter, Campaign))
                    continue;
                Vector2 point = ProjectCountyRoute(location.Position, screen, scale);
                float size = 9 * scale;
                Color color = location.PublicFacility ? CountyBlue : Campaign.CityOwned(location.Id)
                    ? CountyGreen : CityBusinessColor(location.Id);
                Fill(new Rect(point.x - size * .5f, point.y - size * .5f, size, size), color);
                var hit = new Rect(point.x - 8 * scale, point.y - 8 * scale, 16 * scale, 16 * scale);
                if (countySelection < 0 && string.IsNullOrEmpty(countyCitySelection) && GUI.Button(hit, GUIContent.none, GUIStyle.none))
                {
                    countyCitySelection = location.Id;
                    countySelection = -1;
                }
            }
        }

        private static Color CityBusinessColor(string id) => CityBusinessLayout.TryGet(id, out CityBusinessSite site)
            ? site.SignColor : CountyPaper;

        private static void DrawCountyBadge(Rect rect, Color tint)
        {
            if (countyPinDisc == null)
            {
                const int size = 32;
                countyPinDisc = new Texture2D(size, size, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float dx = x + .5f - size / 2f;
                        float dy = y + .5f - size / 2f;
                        byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(size / 2f - Mathf.Sqrt(dx * dx + dy * dy)) * 255);
                        pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                    }
                countyPinDisc.SetPixels32(pixels);
                countyPinDisc.Apply(false, true);
            }
            Color old = GUI.color;
            GUI.color = tint;
            GUI.DrawTexture(rect, countyPinDisc);
            GUI.color = old;
        }

        private void DrawCountyPanel(Rect panel, float scale)
        {
            Fill(panel, CountyInk);
            Fill(new Rect(panel.x, panel.y, panel.width, 2 * scale), CountyGold);
        }

        private void DrawAcquisition(Rect screen, float scale)
        {
            Rect panel = DrawOverlay(screen, 338 * scale, scale);
            float x = panel.x + 16 * scale, y = panel.y + 10 * scale, width = panel.width - 32 * scale;
            int property = countySelection;
            bool future = property == CountyPortfolio.Offers.Length;
            string name = future ? "Lakeside Resort" : CountyPortfolio.Offers[property].Name;
            GUI.Label(new Rect(x, y, width, 48 * scale), name, countyTitleStyle);
            if (future)
                GUI.Label(new Rect(x, y + 62 * scale, width, 55 * scale), "Future acquisition opportunity.", detail);
            else
            {
                var offer = CountyPortfolio.Offers[property];
                bool owned = Campaign.Owned(property);
                int rooms = offer.Id == PropertyId.RoadsideMotel && owned ? Campaign.Motel.RoomCapacity : offer.Rooms;
                string series = offer.Id == PropertyId.BudgetHotel ? "Hotel No. 2 · " : offer.Id == PropertyId.BusinessHotel ? "Hotel No. 3 · " :
                    offer.Id == PropertyId.LuxuryHotel ? "Hotel No. 4 · " : "";
                GUI.Label(new Rect(x, y + 53 * scale, width, 47 * scale),
                    $"{series}{rooms} rooms  ·  {offer.Focus}", countyBodyStyle);
                if (owned)
                {
                    GUI.Label(new Rect(x, y + 105 * scale, width, 27 * scale),
                        $"Operating cash ${Campaign.Cash(property):N0} · Staff {Campaign.StaffCount(property)}/{Campaign.RoleCount(property)}", detail);
                    if (DrawButton(new Rect(x, y + 153 * scale, width * .49f, 36 * scale), "Visit property"))
                        VisitCountyProperty(property);
                    if (DrawButton(new Rect(x + width * .51f, y + 153 * scale, width * .49f, 36 * scale), "Manage staff"))
                    {
                        countyProperty = property;
                        SwitchCountyTab(4);
                    }
                }
                else
                {
                    bool available = Campaign.Available(property);
                    string status = Campaign.TutorialInProgress ? "Unavailable after tutorial · visit and tour are still available."
                        : available ? $"Purchase ${offer.Price:N0} · Group funds ${Campaign.Funds:N0}"
                        : offer.Layout == PropertyLayout.Dashboard ? "Physical hotel site is planned for a future development phase."
                        : offer.Requires == PropertyId.None ? $"Group funds ${Campaign.Funds:N0}"
                        : $"Staff all ten roles at {CountyPortfolio.PropertyName(offer.Requires)} to unlock.";
                    GUI.Label(new Rect(x, y + 105 * scale, width, 37 * scale), status, countyBodyStyle);
                    bool before = GUI.enabled;
                    GUI.enabled &= available && Campaign.Funds >= offer.Price && offer.Layout != PropertyLayout.Dashboard;
                    if (DrawButton(new Rect(x, y + 153 * scale, width, 36 * scale),
                        Campaign.TutorialInProgress ? "Unavailable During Tutorial" : "Acquire property"))
                        Campaign.BuyProperty(property);
                    GUI.enabled = before;
                    if (CountyPortfolio.HasPhysicalRooms(offer.Id) &&
                        DrawButton(new Rect(x, y + 192 * scale, width, 26 * scale), "Tour " + offer.Name))
                        VisitCountyProperty(property);
                }
            }
            if (!future && RegionalWorldLocations.TryGetProperty(CountyPortfolio.Offers[property].Id,
                out RegionalLocation target) &&
                DrawButton(new Rect(x, y + 220 * scale, width, 28 * scale),
                    Campaign.WaypointId == target.Id ? "Clear waypoint" : "Set waypoint"))
            {
                if (Campaign.WaypointId == target.Id)
                    Campaign.ClearWaypoint();
                else
                    Campaign.SetWaypoint(target.Id);
            }
            if (DrawButton(new Rect(x, y + 254 * scale, width, 35 * scale), "Back to county"))
                countySelection = -1;
        }

        private void ResumeOpenWorld()
        {
            if (regionalMapPosition is not Vector3 position) return;
            PropertyTravelManager.ResumeOpenWorld(position);
        }

        private void VisitCountyProperty(int property)
        {
            Campaign.Visit(property);
            if (!PropertyTravelManager.Visit(CountyPortfolio.Offers[property].Id))
            {
                countyProperty = property;
                SwitchCountyTab(5);
            }
        }

        private void DrawCountyManagement(Rect map, float scale)
        {
            float width = Mathf.Min(675 * scale, map.width - 32 * scale);
            var panel = new Rect((map.width - width) / 2, map.y + 15 * scale, width, map.height - 30 * scale);
            DrawCountyPanel(panel, scale);
            float x = panel.x + 18 * scale, y = panel.y + 10 * scale, inner = width - 36 * scale;
            GUI.Label(new Rect(x, y, inner, 43 * scale), CountyTabs[countyTab], countyTitleStyle);
            if (countyTab == 3)
            {
                DrawPortfolioFinances(new Rect(x, y + 48 * scale, inner, panel.height - 70 * scale), scale);
                return;
            }

            if (countyTab == 6)
            {
                DrawSecurityManagement(new Rect(x, y + 48 * scale, inner, panel.height - 68 * scale), scale);
                return;
            }

            if (countyTab == 1)
            {
                for (int property = 0; property < CountyPortfolio.Offers.Length; property++)
                {
                    var offer = CountyPortfolio.Offers[property];
                    if (!Campaign.Owned(property))
                        continue;
                    float row = y + (53 + property * 55) * scale;
                    GUI.Label(new Rect(x, row, inner - 195 * scale, 26 * scale), offer.Name, detail);
                    GUI.Label(new Rect(x, row + 23 * scale, inner - 195 * scale, 24 * scale),
                        $"${Campaign.Cash(property):N0} · {(Campaign.Staffed(property) ? "Automated" : "Staffing needed")}", countyBodyStyle);
                    if (DrawButton(new Rect(x + inner - 191 * scale, row, 90 * scale, 32 * scale), "Visit"))
                        VisitCountyProperty(property);
                    if (DrawButton(new Rect(x + inner - 94 * scale, row, 94 * scale, 32 * scale), "Staff"))
                    {
                        countyProperty = property;
                        SwitchCountyTab(4);
                    }
                }
                return;
            }

            if (countyTab == 2)
            {
                DrawCityBusinessPortfolio(new Rect(x, y + 49 * scale, inner, panel.height - 68 * scale), scale);
                return;
            }

            if (DrawButton(new Rect(x, y + 48 * scale, inner, 30 * scale),
                $"{CountyPortfolio.Offers[countyProperty].Name} · Change property"))
            {
                do countyProperty = (countyProperty + 1) % CountyPortfolio.Offers.Length;
                while (!Campaign.Owned(countyProperty));
                countyScroll = Vector2.zero;
            }

            GUI.Label(new Rect(x, y + 82 * scale, inner, 25 * scale),
                $"Cash ${Campaign.Cash(countyProperty):N0} · Staff {Campaign.StaffCount(countyProperty)}/{Campaign.RoleCount(countyProperty)} · Rating {Campaign.Reputation(CountyPortfolio.Offers[countyProperty].Id)}%", countyBodyStyle);
            if (countyTab == 4)
                DrawCountyStaff(new Rect(x, y + 113 * scale, inner, panel.height - 137 * scale), scale);
            else
            {
                if (DrawButton(new Rect(x, y + 111 * scale, inner, 29 * scale),
                    viewingMastery ? "Back to operations" : "View property mastery"))
                {
                    viewingMastery = !viewingMastery;
                    countyScroll = Vector2.zero;
                }
                var operations = new Rect(x, y + 146 * scale, inner, panel.height - 171 * scale);
                if (viewingMastery)
                {
                    countyScroll = GUI.BeginScrollView(operations, countyScroll, new Rect(0, 0, inner - 20 * scale, 294 * scale));
                    DrawMastery(new Rect(0, 0, inner - 20 * scale, 294 * scale), scale);
                    GUI.EndScrollView();
                }
                else
                    DrawHotelOperations(operations, scale);
            }
        }

        private void DrawCountyStaff(Rect view, float scale)
        {
            float width = view.width - 20 * scale;
            bool schedules = Campaign.SupportsHotelFacilities(countyProperty);
            int roleCount = Campaign.RoleCount(countyProperty);
            float rowHeight = (schedules ? 66 : 49) * scale;
            countyScroll = GUI.BeginScrollView(view, countyScroll, new Rect(0, 0, width, roleCount * rowHeight));
            for (int role = 0; role < roleCount; role++)
            {
                float y = role * rowHeight;
                bool employed = Campaign.HasEmployee(countyProperty, role);
                GUI.Label(new Rect(0, y, width - 110 * scale, 24 * scale),
                    Campaign.TutorialInProgress ? CountyPortfolio.RoleName(role, countyProperty) + " · Unavailable During Tutorial" :
                        CountyPortfolio.RoleName(role, countyProperty), detail);
                GUI.Label(new Rect(0, y + 21 * scale, width - 110 * scale, 24 * scale), CountyPortfolio.RoleDuty(role), countyBodyStyle);
                bool before = GUI.enabled;
                GUI.enabled &= !Campaign.TutorialInProgress && (employed || Campaign.Cash(countyProperty) >= CountyPortfolio.HireCost);
                if (DrawButton(new Rect(width - 108 * scale, y + 5 * scale, 108 * scale, 32 * scale),
                    Campaign.TutorialInProgress ? "Unavailable" : employed ? "Dismiss" : $"Hire ${CountyPortfolio.HireCost}"))
                    Campaign.ToggleEmployee(countyProperty, role);
                GUI.enabled = before;
                if (schedules && employed)
                {
                    string shift = Campaign.Shift(countyProperty, role) switch
                    {
                        CountyPortfolio.HotelShift.Morning => "06:00–14:00",
                        CountyPortfolio.HotelShift.Evening => "14:00–22:00",
                        _ => "All day"
                    };
                    GUI.enabled = !Campaign.TutorialInProgress;
                    if (DrawButton(new Rect(0, y + 43 * scale, 147 * scale, 20 * scale), $"Shift · {shift}"))
                        Campaign.ChangeShift(countyProperty, role);
                    GUI.enabled = true;
                }
            }
            GUI.EndScrollView();
        }

        private void DrawHotelOperations(Rect viewport, float scale)
        {
            float width = viewport.width - 20 * scale;
            int property = countyProperty;
            bool facilities = Campaign.SupportsHotelFacilities(property);
            countyScroll = GUI.BeginScrollView(viewport, countyScroll, new Rect(0, 0, width, (property == EvergreenSlot ? 891 : facilities ? 702 : 565) * scale));
            GUI.Label(new Rect(0, 0, width, 27 * scale), CountyPortfolio.Offers[property].Focus, countyBodyStyle);
            float half = (width - 6 * scale) / 2;
            if (DrawButton(new Rect(0, 31 * scale, half, 30 * scale), "Move up to $250 to group"))
                Campaign.Transfer(property, false);
            if (DrawButton(new Rect(half + 6 * scale, 31 * scale, half, 30 * scale), "Send up to $250 to property"))
                Campaign.Transfer(property, true);

            if (CountyPortfolio.Offers[property].Id == PropertyId.RoadsideMotel)
            {
                if (DrawButton(new Rect(0, 72 * scale, width, 33 * scale), "Visit roadside motel"))
                    VisitCountyProperty(CountyPortfolio.MapSlot(PropertyId.RoadsideMotel));
            }
            else
            {
                CountyPortfolio.Hotel hotel = property == EvergreenSlot ? Campaign.Evergreen() : Campaign.Business(property);
                GUI.Label(new Rect(0, 73 * scale, width, 25 * scale),
                    $"Occupied {hotel.occupied}/{CountyPortfolio.Offers[property].Rooms} · Arrivals {hotel.arriving} · Ready {hotel.prepared} · Stock {hotel.stock}", detail);
                if (hotel.deliveryQuantity > 0)
                {
                    bool ready = Campaign.HotelDeliveryReady(hotel.propertyId);
                    HotelAction(6, 105, width, scale, ready ? "Receive order at the supply bay"
                        : $"Delivery due {MotelService.DisplayTime(hotel.deliveryDue)}", ready);
                }
                else
                    HotelAction(0, 105, width, scale, $"Order bulk stock ×{CountyPortfolio.Offers[property].Rooms} · ${5 * (CountyPortfolio.Offers[property].Rooms / 2)}");
                HotelAction(1, 141, width, scale, "Prepare available rooms");
                HotelAction(2, 177, width, scale, "Check in waiting guests");
                if (hotel.propertyId == PropertyId.BudgetHotel)
                {
                    int level = hotel.suiteLevel;
                    HotelAction(4, 219, width, scale, level < CountyPortfolio.BudgetRenovationLevels
                        ? $"Renovate guest wing · ${CountyPortfolio.BudgetRenovationCost(level)} · Level {level}/2"
                        : "Guest wing fully renovated", level < CountyPortfolio.BudgetRenovationLevels);
                    HotelAction(21, 255, width, scale, $"Service equipment · $24 · Condition {hotel.condition}%", hotel.condition < 90);
                }
                else if (hotel.propertyId == PropertyId.BusinessHotel)
                {
                    HotelAction(32, 219, width, scale, $"Refurbish guest wings and amenities · level {hotel.suiteLevel}/2", hotel.suiteLevel < 2);
                    HotelAction(30, 255, width, scale, hotel.groupDay > 0 ? $"Meeting booked · Day {hotel.groupDay + 1}"
                        : $"Reserve meeting room · 8-room block · {hotel.eventsHosted} hosted", hotel.groupDay == 0);
                    HotelAction(31, 291, width, scale, hotel.meetingPrepared ? "Meeting room prepared" : "Prepare the meeting room",
                        !hotel.meetingPrepared && (hotel.groupDay > 0 || hotel.meetingAttending > 0));
                    HotelAction(28, 699, width, scale, $"Service indoor pool · {hotel.poolQuality}% water quality · {hotel.poolTowels} towels");
                    HotelAction(29, 736, width, scale, $"Inspect fitness equipment · {hotel.fitnessCondition}%");
                    HotelAction(36, 773, width, scale, $"Restock business center · {hotel.businessSupplies}/8");
                }
                else if (hotel.propertyId == PropertyId.BoutiqueHotel)
                {
                    HotelAction(4, 219, width, scale, $"Refit suites · $320 · Quality level {hotel.suiteLevel}/3", hotel.suiteLevel < 3);
                    HotelAction(3, 255, width, scale, $"Fulfill personalized requests · {hotel.requests} waiting");
                }
                else if (hotel.propertyId == PropertyId.LuxuryHotel)
                {
                    HotelAction(3, 218, width, scale, $"Serve VIP guests · {hotel.vip} waiting");
                    for (int department = 0; department < LuxuryDepartments.Length; department++)
                    {
                        bool open = (hotel.luxuryDepartments & (1 << department)) != 0;
                        bool paused = (hotel.pausedDepartments & (1 << department)) != 0;
                        var rect = new Rect((department % 2) * (half + 6 * scale), (258 + (department / 2) * 36) * scale, half, 30 * scale);
                        if (DrawButton(rect, open ? $"{(paused ? "Reopen" : "Pause")} {LuxuryDepartments[department].ToLowerInvariant()}"
                            : $"{LuxuryDepartments[department]} · ${230 + department * 45}"))
                            ApplyHotelAction((open ? 10 : 4) + department);
                    }
                }
                HotelAction(22, 383, width, scale, $"Deliver luggage · {hotel.luggage} waiting", hotel.luggage > 0);
                HotelAction(23, 417, width, scale, $"Serve guest requests · {hotel.serviceRequests} waiting", hotel.serviceRequests > 0);
                HotelAction(24, 451, width, scale, $"Wash linen · {hotel.dirtyLinen} dirty", hotel.dirtyLinen > 0);
                HotelAction(21, 485, width, scale, $"Service equipment · {hotel.condition}% condition · $24", hotel.condition < 90);
                HotelAction(20, 519, width, scale, hotel.incident != PropertyIncident.None
                    ? $"Respond to incident · {hotel.incident}" : $"Resolve noise complaints · {hotel.noiseReports} reported",
                    hotel.incident != PropertyIncident.None || hotel.noiseReports > 0);
                if (facilities)
                {
                    GUI.Label(new Rect(0, 554 * scale, width, 26 * scale),
                        $"Breakfast 06:00–11:00 · {hotel.breakfastServed}/{hotel.breakfastDemand} served", detail);
                    HotelAction((int)HotelFacilityAction.Breakfast, 582, width, scale,
                        $"Stock breakfast · {hotel.breakfast} portions available");
                    HotelAction((int)HotelFacilityAction.CleanPublicAreas, 619, width, scale,
                        $"Clean public areas · {hotel.publicSoil} outstanding", hotel.publicSoil > 0);
                    HotelAction((int)HotelFacilityAction.Vending, 656, width, scale,
                        $"Service vending and ice · {hotel.vendingStock} items in stock");
                }
            }
            GUI.EndScrollView();
        }

        private void HotelAction(int action, float y, float width, float scale, string text, bool enabled = true)
        {
            bool before = GUI.enabled;
            GUI.enabled &= enabled;
            if (DrawButton(new Rect(0, y * scale, width, 30 * scale), text))
                ApplyHotelAction(action);
            GUI.enabled = before;
        }

        private void ApplyHotelAction(int action)
        {
            if (Campaign.RunHotelAction(countyProperty, action))
                Campaign.Save();
        }

        private void DrawPortfolioInbox(Rect viewport, float scale)
        {
            if (countyBodyStyle == null)
                PrepareCountyStyles(scale);
            else
                countyBodyStyle.fontSize = Mathf.RoundToInt(12 * scale);
            var notes = Campaign.Inbox;
            if (notes.Count == 0)
            {
                GUI.Label(new Rect(viewport.x, viewport.y, viewport.width, 50 * scale),
                    "Staff updates and daily financial statements appear here.", countyBodyStyle);
                return;
            }
            float width = viewport.width - 20 * scale;
            inboxScroll = GUI.BeginScrollView(viewport, inboxScroll,
                new Rect(0, 0, width, notes.Count * 73 * scale));
            for (int row = 0; row < notes.Count; row++)
            {
                CountyPortfolio.UpdateNote note = notes[notes.Count - 1 - row];
                float y = row * 73 * scale;
                GUI.Label(new Rect(0, y, width, 25 * scale),
                    $"Day {note.day + 1} · {CountyPortfolio.PropertyName(note.propertyId)}{(note.statement && note.text != null ? " · Accountant" : "")}", detail);
                if (note.statement)
                {
                    GUI.Label(new Rect(0, y + 24 * scale, width, 22 * scale),
                        $"Revenue ${note.revenue:N0} · Wages ${note.payroll:N0} · Bills ${note.bills:N0}", countyBodyStyle);
                    GUI.Label(new Rect(0, y + 45 * scale, width, 22 * scale),
                        $"Expenses ${note.expenses:N0} · Net ${note.revenue - note.payroll - note.bills - note.expenses:N0} · Cash ${note.closingCash:N0}", countyBodyStyle);
                }
                else
                    GUI.Label(new Rect(0, y + 24 * scale, width, 40 * scale), note.text, countyBodyStyle);
            }
            GUI.EndScrollView();
        }

        private void DrawCityBusinessAcquisition(Rect screen, float scale)
        {
            if (!CityBusinessLayout.TryGet(countyCitySelection, out CityBusinessSite site))
            {
                countyCitySelection = null;
                return;
            }
            Rect panel = DrawOverlay(screen, 306 * scale, scale);
            float x = panel.x + 16 * scale, width = panel.width - 32 * scale;
            bool owned = Campaign.CityOwned(site.Id);
            GUI.Label(new Rect(x, panel.y + 10 * scale, width, 42 * scale), site.Name, countyTitleStyle);
            GUI.Label(new Rect(x, panel.y + 55 * scale, width, 26 * scale),
                $"{site.Classification} · {CityBusinessLayout.DistrictName(site.District)}", detail);
            GUI.Label(new Rect(x, panel.y + 84 * scale, width, 57 * scale), site.Description, countyBodyStyle);
            if (site.PublicFacility)
            {
                GUI.Label(new Rect(x, panel.y + 144 * scale, width, 42 * scale),
                    "Public service building · enter freely to report an incident or access regional services.", countyBodyStyle);
                DrawWaypointButton(new Rect(x, panel.y + 193 * scale, width, 30 * scale), site.Id);
                if (DrawButton(new Rect(x, panel.y + 233 * scale, width, 30 * scale), "Close"))
                    countyCitySelection = null;
                return;
            }
            GUI.Label(new Rect(x, panel.y + 144 * scale, width, 42 * scale), owned
                ? $"Owned · Acquisition ${site.Price:N0}\nOperating module awaiting development"
                : $"Building shell only · ${site.Price:N0}\nOperating module awaiting development", countyBodyStyle);
            bool before = GUI.enabled;
            GUI.enabled &= !owned && Campaign.CanAcquireCityBusiness(site.Id);
            if (DrawButton(new Rect(x, panel.y + 191 * scale, width, 34 * scale), "Acquire site"))
                Campaign.AcquireCityBusiness(site.Id);
            GUI.enabled = before;
            DrawWaypointButton(new Rect(x, panel.y + 231 * scale, width, 30 * scale), site.Id);
            if (DrawButton(new Rect(x, panel.y + 266 * scale, width, 30 * scale), "Close"))
                countyCitySelection = null;
        }

        private void DrawWaypointButton(Rect rect, string id)
        {
            bool selected = Campaign.WaypointId == id;
            if (!DrawButton(rect, selected ? "Clear waypoint" : "Set waypoint")) return;
            if (selected) Campaign.ClearWaypoint();
            else Campaign.SetWaypoint(id);
        }

        private void DrawCityBusinessPortfolio(Rect viewport, float scale)
        {
            float width = viewport.width - 20 * scale;
            var owned = Campaign.CityBusinesses;
            GUI.Label(new Rect(0, 0, width, 27 * scale),
                $"Owned {owned.Count} · Commercial sites remain individually saved and await their operating modules.", countyBodyStyle);
            countyScroll = GUI.BeginScrollView(viewport, countyScroll,
                new Rect(0, 0, width, Mathf.Max(viewport.height, (owned.Count + 1) * 52 * scale)));
            float y = 31 * scale;
            foreach (CityBusinessOwnership record in owned)
            {
                if (!CityBusinessLayout.TryGet(record.id, out CityBusinessSite site)) continue;
                GUI.Label(new Rect(0, y, width * .62f, 24 * scale), site.Name, detail);
                GUI.Label(new Rect(0, y + 23 * scale, width, 22 * scale),
                    $"{site.Classification} · {CityBusinessLayout.DistrictName(site.District)} · Development pending", countyBodyStyle);
                GUI.Label(new Rect(width * .63f, y, width * .37f, 30 * scale), $"${record.acquisitionCost:N0}", detail);
                y += 52 * scale;
            }
            GUI.EndScrollView();
        }
    }
}
