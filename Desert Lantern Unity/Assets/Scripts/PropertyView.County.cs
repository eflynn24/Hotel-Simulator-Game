using System;
using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private static CountyPortfolio campaign;
        private static CountyPortfolio Campaign => campaign ??= CountyPortfolio.Load();

        private static readonly Color CountyGold = new Color32(227, 190, 119, 255);
        private static readonly Color CountyInk = new Color32(18, 29, 28, 247);
        private static readonly Color CountyPaper = new Color32(232, 228, 207, 255);
        private static readonly Color CountyGreen = new Color32(86, 153, 112, 255);
        private static readonly Color CountyBlue = new Color32(87, 177, 193, 255);
        private static readonly Color CountyGray = new Color32(111, 120, 116, 255);
        private static readonly Color CountyUnderDevelopment = new Color32(157, 133, 190, 255);
        private static readonly Color CountyGround = new Color32(29, 48, 40, 255);
        private static readonly Color CountyWater = new Color32(52, 111, 127, 255);
        private static readonly string[] CountyTabs = { "County Map", "My Properties", "City Businesses", "Finances", "Staff", "Upgrades", "Security" };
        private static readonly string[] LuxuryDepartments = { "Restaurant and bar", "Concierge and villas", "Pool and recreation", "Spa", "Entertainment", "VIP lounge" };
        private int countyTab;
        private int countySelection = -1;
        private string countyCitySelection;
        private int countyProperty = CountyPortfolio.MapSlot(PropertyId.RoadsideMotel);
        private int countySpeed = 1;
        private int countyMapFilter;
        private int countyOwnershipFilter;
        private int countyDistrictFilter = -1;
        private bool countyDistrictDropdownOpen;
        private string countyMapSearch = string.Empty;
        private float countyClockFraction;
        private float countyMapZoom = 1f;
        private Vector2 countyMapPan;
        private bool countyMapDragging;
        private bool countyMapPendingPan;
        private bool countyLegendExpanded = true;
        private Vector2 countyMapDragPosition;
        private readonly List<Vector3> countyMapWaypointRoute = new();
        private string countyMapWaypointId;
        private Vector3 countyMapRouteOrigin;
        private Vector2 countyScroll;
        private Vector2 inboxScroll;
        private GUIStyle countyNameStyle, countyStatusStyle, countyTitleStyle, countyPinStyle, countyBodyStyle, countyDistrictStyle;
        private GUIStyle countyHoverStyle, countyPlayerStyle, countyDistrictButtonStyle;
        private static Texture2D countyPinDisc;
        private Texture2D countyGroundMap;
        private static readonly string[] CountyMapFilters =
            { "All", "Hotels", "Dining", "Fuel", "Retail", "Services", "Property", "Owned" };
        private static readonly string[] CountyOwnershipFilters = { "All status", "Owned", "Available", "Locked", "In development" };

        private readonly struct CountyMapMarker
        {
            public readonly RegionalLocation Location;
            public readonly int PropertySlot;
            public readonly Vector2 Point;
            public readonly Color Status, Category;
            public readonly string Glyph;

            public CountyMapMarker(RegionalLocation location, int propertySlot, Vector2 point,
                Color status, Color category, string glyph)
            {
                Location = location;
                PropertySlot = propertySlot;
                Point = point;
                Status = status;
                Category = category;
                Glyph = glyph;
            }
        }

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
            countyHoverStyle ??= new GUIStyle(countyStatusStyle)
            {
                alignment = TextAnchor.MiddleLeft,
                fontStyle = FontStyle.Bold,
                clipping = TextClipping.Clip
            };
            countyPlayerStyle ??= new GUIStyle(countyPinStyle)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            countyDistrictButtonStyle ??= new GUIStyle(GUI.skin.button)
            {
                alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip,
                padding = new RectOffset(4, 2, 0, 0),
                border = new RectOffset(0, 0, 0, 0)
            };
            countyDistrictButtonStyle.normal.background = null;
            countyDistrictButtonStyle.hover.background = null;
            countyDistrictButtonStyle.active.background = null;
            countyDistrictButtonStyle.focused.background = null;
            countyDistrictButtonStyle.normal.textColor = CountyPaper;
            countyDistrictButtonStyle.hover.textColor = CountyGold;
            countyDistrictButtonStyle.active.textColor = Color.white;
            countyDistrictButtonStyle.fontSize = Mathf.RoundToInt(11 * scale);
            countyDistrictStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(10 * scale));
        }

        private void DrawMap(Rect screen, float margin, float scale)
        {
            PrepareCountyStyles(scale);
            button.fontSize = Mathf.RoundToInt(13 * scale);
            float toolbarHeight = 57 * scale;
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
                Rect worldMap = CountyWorldViewport(screen, toolbarHeight, scale);
                HandleCountyMapNavigation(worldMap, screen, toolbarHeight, scale);
                DrawCountyMapGround(map);
                DrawCountyWorldLayer(worldMap, scale);
                DrawCountyOverview(map, worldMap, scale);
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

        private static Rect CountyWorldViewport(Rect screen, float toolbarHeight, float scale)
        {
            // Reserve the left overlay for search, filters and districts so that western
            // locations stay visible instead of being hidden beneath the control panel.
            float left = 244 * scale;
            return new Rect(left, toolbarHeight, Mathf.Max(150 * scale, screen.width - left - 14 * scale),
                screen.height - toolbarHeight);
        }

        private void DrawCountyOverview(Rect map, Rect worldMap, float scale)
        {
            float x = 14 * scale;
            float y = map.y + 14 * scale;
            float panelHeight = Mathf.Min(500 * scale, map.height - 24 * scale);
            var overview = new Rect(x, y, 218 * scale, panelHeight);
            DrawCountyPanel(overview, scale);
            GUI.Label(new Rect(x + 10 * scale, y + 7 * scale, 195 * scale, 26 * scale), "Evergreen County", countyTitleStyle);
            GUI.Label(new Rect(x + 12 * scale, y + 32 * scale, 190 * scale, 20 * scale),
                $"World map · {CityBusinessLayout.Sites.Length} business sites", countyBodyStyle);
            countyMapSearch = GUI.TextField(new Rect(x + 10 * scale, y + 57 * scale, 198 * scale, 24 * scale), countyMapSearch ?? string.Empty);
            if (string.IsNullOrEmpty(countyMapSearch))
                GUI.Label(new Rect(x + 17 * scale, y + 59 * scale, 185 * scale, 20 * scale), "Search locations", countyStatusStyle);
            if (DrawButton(new Rect(x + 10 * scale, y + 86 * scale, 198 * scale, 25 * scale),
                $"Category · {CountyMapFilters[countyMapFilter]}  ▾"))
                countyMapFilter = (countyMapFilter + 1) % CountyMapFilters.Length;
            if (DrawButton(new Rect(x + 10 * scale, y + 114 * scale, 198 * scale, 25 * scale),
                $"Ownership · {CountyOwnershipFilters[countyOwnershipFilter]}  ▾"))
                countyOwnershipFilter = (countyOwnershipFilter + 1) % CountyOwnershipFilters.Length;
            string districtName = countyDistrictFilter < 0 ? "All districts" :
                CityBusinessLayout.DistrictName((CityDistrict)countyDistrictFilter);
            if (DrawButton(new Rect(x + 10 * scale, y + 143 * scale, 198 * scale, 25 * scale),
                $"District · {districtName}  ▾"))
                countyDistrictDropdownOpen = !countyDistrictDropdownOpen;
            if (countyDistrictDropdownOpen)
            {
                // Keep the full district list inside the map viewport. Expanding below
                // the filter overlaps the fixed time, centering and legend controls.
                float dropdownX = overview.xMax + 6 * scale;
                float dropdownWidth = Mathf.Min(198 * scale, map.width - dropdownX - 12 * scale);
                Rect dropdown = new(dropdownX, y + 143 * scale, dropdownWidth, 181 * scale);
                DrawCountyPanel(dropdown, scale);
                Rect allRow = new(dropdown.x + 3 * scale, dropdown.y + 3 * scale,
                    dropdown.width - 6 * scale, 18 * scale);
                if (GUI.Button(allRow, "All districts", countyDistrictButtonStyle))
                {
                    countyDistrictFilter = -1;
                    countyDistrictDropdownOpen = false;
                }
                for (int index = 0; index < RegionalWorldLocations.Districts.Count; index++)
                {
                    CityDistrict district = RegionalWorldLocations.Districts[index];
                    float rowY = dropdown.y + (23 + index * 19) * scale;
                    Rect districtRow = new(dropdown.x + 3 * scale, rowY, dropdown.width - 6 * scale, 18 * scale);
                    if ((int)district == countyDistrictFilter)
                        Fill(districtRow, new Color32(63, 91, 76, 180));
                    if (GUI.Button(districtRow, CityBusinessLayout.DistrictName(district), countyDistrictButtonStyle))
                    {
                        countyDistrictFilter = (int)district;
                        FocusCountyDistrict(district, new Rect(0, 0, worldMap.width, worldMap.height), scale);
                        countySelection = -1;
                        countyCitySelection = null;
                        countyDistrictDropdownOpen = false;
                    }
                }
            }
            float footerY = y + panelHeight - 190 * scale;
            if (DrawButton(new Rect(x + 10 * scale, footerY, 94 * scale, 25 * scale), $"Time ×{countySpeed}"))
                countySpeed = countySpeed == 8 ? 1 : countySpeed * 2;
            if (DrawButton(new Rect(x + 108 * scale, footerY, 100 * scale, 25 * scale), quickJoinLan ? "Join LAN" : "LAN co-op"))
            {
                if (quickJoinLan)
                    JoinConfiguredLan();
                else
                    lanMenu = true;
            }
            if (DrawButton(new Rect(x + 10 * scale, footerY + 29 * scale, 94 * scale, 25 * scale), "Center on player"))
                CenterCountyMapOnPlayer(worldMap, scale);
            if (regionalMapPosition.HasValue && DrawButton(new Rect(x + 108 * scale, footerY + 29 * scale, 100 * scale, 25 * scale),
                "Return to location"))
                ResumeOpenWorld();

            if (DrawButton(new Rect(x + 10 * scale, footerY + 58 * scale, 198 * scale, 22 * scale),
                countyLegendExpanded ? "Legend  ▾" : "Legend  ▸"))
                countyLegendExpanded = !countyLegendExpanded;
            if (countyLegendExpanded)
            {
                float row = footerY + 81 * scale;
                DrawCountyLegend(x + 12 * scale, row, "Owned", CountyGreen, scale);
                DrawCountyLegend(x + 105 * scale, row, "Available", CountyGold, scale);
                DrawCountyLegend(x + 12 * scale, row + 18 * scale, "Locked", CountyGray, scale);
                DrawCountyLegend(x + 105 * scale, row + 18 * scale, "Planned", CountyUnderDevelopment, scale);
                DrawCountyCategoryLegend(x + 12 * scale, row + 38 * scale, "H", "Hotels", scale);
                DrawCountyCategoryLegend(x + 105 * scale, row + 38 * scale, "D", "Dining", scale);
                DrawCountyCategoryLegend(x + 12 * scale, row + 56 * scale, "F", "Fuel", scale);
                DrawCountyCategoryLegend(x + 105 * scale, row + 56 * scale, "R", "Retail", scale);
                DrawCountyCategoryLegend(x + 12 * scale, row + 74 * scale, "$", "Property", scale);
                DrawCountyCategoryLegend(x + 105 * scale, row + 74 * scale, "P", "Services", scale);
            }
        }

        private void FocusCountyDistrict(CityDistrict district, Rect map, float scale)
        {
            if (!RegionalWorldLocations.TryDistrictBounds(district, out Vector2 min, out Vector2 max)) return;
            Vector3 center = new((min.x + max.x) * .5f, 0, (min.y + max.y) * .5f);
            Vector2 point = ProjectCountyRoute(center, map, scale);
            float areaWidth = Mathf.Max(1, (max.x - min.x) * CountyPixelsPerMeter(map));
            float areaHeight = Mathf.Max(1, (max.y - min.y) * CountyPixelsPerMeter(map));
            countyMapZoom = Mathf.Clamp(Mathf.Min(map.width * .68f / areaWidth, map.height * .62f / areaHeight), .72f, 8f);
            countyMapPan = -(point - map.center) * countyMapZoom;
        }

        private void CenterCountyMapOnPlayer(Rect map, float scale)
        {
            if (regionalMapPosition is not Vector3 position) return;
            Vector2 point = ProjectCountyRoute(position, new Rect(0, 0, map.width, map.height), scale);
            countyMapPan = -(point - map.size * .5f) * countyMapZoom;
        }

        private void DrawCountyLegend(float x, float y, string text, Color color, float scale)
        {
            Fill(new Rect(x, y + 4 * scale, 8 * scale, 8 * scale), color);
            GUI.Label(new Rect(x + 12 * scale, y - 2 * scale, 82 * scale, 18 * scale), text, countyStatusStyle);
        }

        private void DrawCountyCategoryLegend(float x, float y, string glyph, string text, float scale)
        {
            Rect icon = new(x, y, 13 * scale, 13 * scale);
            DrawCountyBadge(icon, new Color32(91, 121, 102, 255));
            countyPinStyle.fontSize = Mathf.Max(7, Mathf.RoundToInt(8 * scale));
            GUI.Label(icon, glyph, countyPinStyle);
            GUI.Label(new Rect(x + 17 * scale, y - 2 * scale, 76 * scale, 18 * scale), text, countyStatusStyle);
        }

        private static Vector3? regionalMapPosition;
        private static Quaternion regionalMapHeading = Quaternion.identity;
        private Texture2D countyRoadOverlay;

        private Vector2 ProjectCountyRoute(Vector3 position, Rect screen, float scale)
        {
            Vector2 minimum = RegionalWorldLocations.CountyWorldMinimum;
            Vector2 maximum = RegionalWorldLocations.CountyWorldMaximum;
            float pixelsPerMeter = CountyPixelsPerMeter(screen);
            float worldWidth = maximum.x - minimum.x;
            float worldHeight = maximum.y - minimum.y;
            float mapWidth = worldWidth * pixelsPerMeter;
            float mapHeight = worldHeight * pixelsPerMeter;
            Vector2 normalized = RegionalWorldLocations.CountyPoint(position);
            return new Vector2(screen.center.x - mapWidth * .5f + normalized.x * mapWidth,
                screen.center.y - mapHeight * .5f + normalized.y * mapHeight);
        }

        private static float CountyPixelsPerMeter(Rect screen)
        {
            Vector2 minimum = RegionalWorldLocations.CountyWorldMinimum;
            Vector2 maximum = RegionalWorldLocations.CountyWorldMaximum;
            return Mathf.Min(screen.width / (maximum.x - minimum.x), screen.height / (maximum.y - minimum.y));
        }

        private void DrawCountyMapGround(Rect map)
        {
            Fill(map, CountyGround);
            Fill(new Rect(map.x, map.y, map.width, 1), new Color32(112, 142, 120, 210));
            Fill(new Rect(map.x, map.yMax - 1, map.width, 1), new Color32(112, 142, 120, 210));
        }

        private void BuildCountyGroundMap()
        {
            const int width = 1024;
            Vector2 minimum = RegionalWorldLocations.CountyWorldMinimum;
            Vector2 maximum = RegionalWorldLocations.CountyWorldMaximum;
            int height = Mathf.Max(64, Mathf.RoundToInt(width * (maximum.y - minimum.y) / (maximum.x - minimum.x)));
            countyGroundMap = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Regional woodland map",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float worldX = Mathf.Lerp(minimum.x, maximum.x, x / (float)(width - 1));
                float worldZ = Mathf.Lerp(minimum.y, maximum.y, y / (float)(height - 1));
                float variation = Mathf.PerlinNoise((worldX + 370) * .042f, (worldZ + 250) * .042f);
                Color32 color = variation > .53f
                    ? new Color32(47, 66, 48, 255) : new Color32(39, 57, 42, 255);
                if (ForestRegion.LakeSiteEdge(worldX, worldZ) < 0)
                    color = new Color32(61, 111, 126, 255);
                pixels[y * width + x] = color;
            }
            countyGroundMap.SetPixels32(pixels);
            countyGroundMap.Apply(false, true);
        }

        private Matrix4x4 CountyWorldMatrix(Rect map)
        {
            Vector2 center = map.center;
            Vector3 translation = new(center.x + countyMapPan.x - center.x * countyMapZoom,
                center.y + countyMapPan.y - center.y * countyMapZoom, 0);
            return Matrix4x4.TRS(translation, Quaternion.identity, new Vector3(countyMapZoom, countyMapZoom, 1));
        }

        private void DrawCountyWorldLayer(Rect map, float scale)
        {
            GUI.BeginGroup(map);
            Rect localMap = new(0, 0, map.width, map.height);
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = CountyWorldMatrix(localMap) * previous;
            if (countyGroundMap == null)
                BuildCountyGroundMap();
            Vector2 minimum = RegionalWorldLocations.CountyWorldMinimum;
            Vector2 maximum = RegionalWorldLocations.CountyWorldMaximum;
            Vector3 worldCenter = new((minimum.x + maximum.x) * .5f, 0, (minimum.y + maximum.y) * .5f);
            GUI.DrawTexture(CountyWorldRect(localMap, worldCenter, maximum - minimum),
                countyGroundMap, ScaleMode.StretchToFill, false);
            DrawCountyLandmarks(localMap, scale);
            DrawCountyDistrictBoundaries(localMap, scale);
            DrawConnectedCountyRoad(localMap, scale);
            DrawCountyWaypointRoute(localMap, scale);
            DrawCountyPins(localMap, scale);
            DrawCountyPlayerMarker(localMap, scale);
            GUI.matrix = previous;
            GUI.EndGroup();
        }

        private void DrawCountyDistrictBoundaries(Rect map, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (CityDistrict district in RegionalWorldLocations.Districts)
            {
                if (!RegionalWorldLocations.TryDistrictBounds(district, out Vector2 min, out Vector2 max)) continue;
                Vector2 topLeft = ProjectCountyRoute(new Vector3(min.x, 0, max.y), map, scale);
                Vector2 bottomRight = ProjectCountyRoute(new Vector3(max.x, 0, min.y), map, scale);
                float x = Mathf.Min(topLeft.x, bottomRight.x), y = Mathf.Min(topLeft.y, bottomRight.y);
                float width = Mathf.Abs(bottomRight.x - topLeft.x), height = Mathf.Abs(bottomRight.y - topLeft.y);
                Rect region = new(x, y, width, height);
                Color border = district is CityDistrict.RealEstate or CityDistrict.Shopping
                    ? new Color32(219, 188, 121, 192) : new Color32(133, 169, 142, 140);
                Color fill = district is CityDistrict.RealEstate or CityDistrict.Shopping
                    ? new Color32(175, 143, 90, 24) : new Color32(83, 132, 103, 21);
                bool focused = countyDistrictFilter == (int)district;
                if (focused)
                {
                    border = CountyGold;
                    fill = new Color32(195, 157, 92, 38);
                }
                DrawPanelFill(region, fill);
                float thickness = Mathf.Max(.6f, 1.2f * scale / countyMapZoom);
                DrawPanelFill(new Rect(x, y, width, thickness), border);
                DrawPanelFill(new Rect(x, region.yMax - thickness, width, thickness), border);
                DrawPanelFill(new Rect(x, y, thickness, height), border);
                DrawPanelFill(new Rect(region.xMax - thickness, y, thickness, height), border);
                Rect labelRect = new(x + 2 * scale / countyMapZoom, y + 2 * scale / countyMapZoom,
                    Mathf.Max(20 * scale / countyMapZoom, width - 4 * scale / countyMapZoom),
                    Mathf.Min(18 * scale / countyMapZoom, Mathf.Max(12 * scale / countyMapZoom, height - 4 * scale / countyMapZoom)));
                countyDistrictStyle.fontSize = Mathf.Max(7, Mathf.RoundToInt(10 * scale / countyMapZoom));
                countyDistrictStyle.normal.textColor = CountyPaper;
                GUI.Label(labelRect, CountyDistrictMapLabel(district).ToUpperInvariant(), countyDistrictStyle);
            }
        }

        private string CountyDistrictMapLabel(CityDistrict district)
        {
            if (countyMapZoom >= 1.55f)
                return CityBusinessLayout.DistrictName(district);
            return district switch
            {
                CityDistrict.RuralOutskirts => "RURAL",
                CityDistrict.Suburban => "SUB.",
                CityDistrict.RealEstate => "REAL",
                CityDistrict.MainStreet => "MAIN",
                CityDistrict.CommercialPark => "COMM",
                CityDistrict.CityCenter => "CITY",
                CityDistrict.Shopping => "SHOP",
                _ => "LAKE"
            };
        }

        private void DrawCountyLandmarks(Rect map, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            Vector3 lake = ForestRegion.LakeCenter;
            Rect lakeRect = CountyWorldRect(map, lake, new Vector2(182, 48));
            DrawPanelFill(lakeRect, CountyWater);
            float shore = Mathf.Max(1, CountyPixelsPerMeter(map) * .7f);
            Color shoreTint = new Color32(137, 187, 187, 205);
            DrawPanelFill(new Rect(lakeRect.x, lakeRect.y, lakeRect.width, shore), shoreTint);
            DrawPanelFill(new Rect(lakeRect.x, lakeRect.yMax - shore, lakeRect.width, shore), shoreTint);
            DrawPanelFill(new Rect(lakeRect.x, lakeRect.y, shore, lakeRect.height), shoreTint);
            DrawPanelFill(new Rect(lakeRect.xMax - shore, lakeRect.y, shore, lakeRect.height), shoreTint);

            if (CityBusinessLayout.TryGet("evergreen-mall", out CityBusinessSite mall))
            {
                Vector3 mallLot = mall.Position + Vector3.back * (mall.Footprint.y * .5f + 25);
                DrawPanelFill(CountyWorldRect(map, mallLot, new Vector2(280, 50)), new Color32(21, 30, 29, 130));
            }

            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                if (!location.Hotel && CityBusinessLayout.TryGet(location.Id, out _))
                {
                    Rect parcel = CountyWorldRect(map, location.Position, location.Footprint + Vector2.one * 26f);
                    Rect building = CountyWorldRect(map, location.Position, location.Footprint);
                    DrawPanelFill(parcel, new Color32(21, 30, 29, 205));
                    DrawPanelFill(building, new Color32(147, 154, 139, 255));
                    DrawPanelFill(new Rect(building.x, building.y, building.width, Mathf.Max(1, scale)), CityBusinessColor(location.Id));
                }
                else if (location.Hotel)
                {
                    if (TryHotelGround(location, out Vector3 groundsCenter, out Vector2 groundsSize))
                        DrawPanelFill(CountyWorldRect(map, groundsCenter, groundsSize), new Color32(21, 30, 29, 185));
                    Rect building = CountyWorldRect(map, location.Position, location.Footprint);
                    DrawPanelFill(building, new Color32(178, 183, 163, 255));
                    DrawPanelFill(new Rect(building.x, building.y, building.width, Mathf.Max(1, scale)), CountyGold);
                }
            }

        }

        private static bool TryHotelGround(RegionalLocation location, out Vector3 center, out Vector2 size)
        {
            if (!location.Id.StartsWith("property:", StringComparison.Ordinal) ||
                !Enum.TryParse(location.Id.Substring("property:".Length), out PropertyId property))
            {
                center = default;
                size = default;
                return false;
            }
            switch (property)
            {
                case PropertyId.RoadsideMotel:
                    center = new Vector3(6, 0, 1);
                    size = new Vector2(60, 36);
                    return true;
                case PropertyId.BudgetHotel:
                    center = ForestRegion.Hotel + new Vector3(0, 0, 8);
                    size = new Vector2(64, 92);
                    return true;
                case PropertyId.BusinessHotel:
                    center = EvergreenLayout.Origin + new Vector3(0, 0, -11);
                    size = new Vector2(84, 76);
                    return true;
                case PropertyId.LuxuryHotel:
                    center = UpscaleHotelLayout.Origin;
                    size = new Vector2(96, 94);
                    return true;
                default:
                    center = default;
                    size = default;
                    return false;
            }
        }

        private Rect CountyWorldRect(Rect map, Vector3 center, Vector2 size)
        {
            Vector2 point = ProjectCountyRoute(center, map, 1);
            float meterScale = CountyPixelsPerMeter(map);
            float width = size.x * meterScale;
            float height = size.y * meterScale;
            return new Rect(point.x - width * .5f, point.y - height * .5f, width, height);
        }

        private void DrawCountyWaypointRoute(Rect map, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            string id = Campaign.WaypointId;
            if (!RegionalWorldLocations.TryGet(id, out RegionalLocation destination))
            {
                countyMapWaypointId = null;
                countyMapWaypointRoute.Clear();
                return;
            }
            Vector3 origin = regionalMapPosition ??
                (RegionalWorldLocations.TryGetProperty(PropertyId.RoadsideMotel, out RegionalLocation motel)
                    ? motel.AccessPoint : Vector3.zero);
            if (countyMapWaypointId != id || countyMapWaypointRoute.Count < 2 ||
                MotelWalker.Distance(origin, countyMapRouteOrigin) > 24f)
            {
                countyMapWaypointId = id;
                countyMapRouteOrigin = origin;
                countyMapWaypointRoute.Clear();
                countyMapWaypointRoute.AddRange(RegionalWorldLocations.BuildRoadRoute(origin, destination.ParkingPoint));
            }
            for (int index = 1; index < countyMapWaypointRoute.Count; index++)
            {
                Vector2 from = ProjectCountyRoute(countyMapWaypointRoute[index - 1], map, scale);
                Vector2 to = ProjectCountyRoute(countyMapWaypointRoute[index], map, scale);
                DrawHudLine(from, to, map, 5.4f * scale / countyMapZoom, new Color32(26, 38, 34, 235));
                DrawHudLine(from, to, map, 2.8f * scale / countyMapZoom, new Color32(99, 221, 225, 255));
            }
        }

        private void HandleCountyMapNavigation(Rect mapViewport, Rect screen, float toolbarHeight, float scale)
        {
            Rect viewport = mapViewport;
            Rect overview = new(14 * scale, viewport.y + 14 * scale, 218 * scale, Mathf.Min(500 * scale, viewport.height - 24 * scale));
            Rect details = new(screen.width - 366 * scale, 103 * scale, 352 * scale, Mathf.Min(338 * scale, screen.height - 115 * scale));
            bool hasDetails = countySelection >= 0 || !string.IsNullOrEmpty(countyCitySelection);
            Event input = Event.current;
            if (input.type == EventType.ScrollWheel && viewport.Contains(input.mousePosition) &&
                !overview.Contains(input.mousePosition) && (!hasDetails || !details.Contains(input.mousePosition)))
            {
                Vector2 pointer = input.mousePosition - viewport.position;
                ZoomCountyMapAt(pointer, Mathf.Exp(-input.delta.y * .075f), viewport.size);
                input.Use();
            }

            bool overMap = viewport.Contains(input.mousePosition) && !overview.Contains(input.mousePosition) &&
                (!hasDetails || !details.Contains(input.mousePosition));
            if (input.type == EventType.MouseDown && input.button == 0 && overMap)
            {
                countyMapPendingPan = true;
                countyMapDragging = false;
                countyMapDragPosition = input.mousePosition;
            }
            else if (input.type == EventType.MouseDown && input.button is 1 or 2 && overMap)
            {
                countyMapDragging = true;
                countyMapPendingPan = false;
                countyMapDragPosition = input.mousePosition;
                input.Use();
            }
            else if (input.type == EventType.MouseDrag && countyMapPendingPan)
            {
                Vector2 movement = input.mousePosition - countyMapDragPosition;
                if (!countyMapDragging && (input.mousePosition - countyMapDragPosition).sqrMagnitude > 30)
                {
                    countyMapDragging = true;
                    GUIUtility.hotControl = 0;
                }
                if (countyMapDragging)
                    countyMapPan += movement;
                countyMapDragPosition = input.mousePosition;
                if (countyMapDragging) input.Use();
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
                countyMapPendingPan = false;
                input.Use();
            }
            else if (input.type == EventType.MouseUp && countyMapPendingPan)
                countyMapPendingPan = false;
        }

        private void ZoomCountyMapAt(Vector2 pointer, float multiplier, Vector2 mapSize)
        {
            Vector2 center = mapSize * .5f;
            Vector2 worldPoint = center + (pointer - center - countyMapPan) / countyMapZoom;
            countyMapZoom = Mathf.Clamp(countyMapZoom * multiplier, .72f, 8f);
            countyMapPan = -(worldPoint - center) * countyMapZoom;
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
                "Pan · wheel zoom", countyStatusStyle);
        }

        private void ZoomCountyMap(float multiplier)
        {
            float previousZoom = countyMapZoom;
            countyMapZoom = Mathf.Clamp(countyMapZoom * multiplier, .72f, 8f);
            countyMapPan *= countyMapZoom / previousZoom;
        }

        private void DrawConnectedCountyRoad(Rect screen, float scale)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (countyRoadOverlay == null || countyRoadOverlay.width != (int)screen.width ||
                countyRoadOverlay.height != (int)screen.height)
                BuildCountyRouteOverlay(screen, scale);

            GUI.DrawTexture(new Rect(0, 0, screen.width, screen.height), countyRoadOverlay);
        }

        private void DrawCountyPlayerMarker(Rect screen, float scale)
        {
            if (regionalMapPosition is not Vector3 last) return;
            Vector2 point = ProjectCountyRoute(last, screen, scale);
            float size = 21 * scale / countyMapZoom;
            DrawCountyBadge(new Rect(point.x - size * .5f, point.y - size * .5f, size, size), CountyBlue);
            Matrix4x4 previous = GUI.matrix;
            GUIUtility.RotateAroundPivot(regionalMapHeading.eulerAngles.y, point);
            countyPlayerStyle.fontSize = Mathf.Max(9, Mathf.RoundToInt(14 * scale / countyMapZoom));
            GUI.Label(new Rect(point.x - size * .5f, point.y - size * .5f, size, size), "▲", countyPlayerStyle);
            GUI.matrix = previous;
            countyHoverStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(10 * scale / countyMapZoom));
            GUI.Label(new Rect(point.x + 10 * scale / countyMapZoom, point.y - 16 * scale / countyMapZoom,
                68 * scale / countyMapZoom, 19 * scale / countyMapZoom), "Player", countyHoverStyle);
        }

        private void BuildCountyRouteOverlay(Rect screen, float scale)
        {
            if (countyRoadOverlay != null)
                Destroy(countyRoadOverlay);
            int width = (int)screen.width, height = (int)screen.height;
            countyRoadOverlay = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = "County road network" };
            var pixels = new Color32[width * height];
            IReadOnlyList<IReadOnlyList<Vector3>> routes = RegionalWorldLocations.RoadRoutes;
            var shoulder = new Color32(143, 153, 135, 255);
            var pavement = new Color32(48, 58, 54, 255);
            var center = new Color32(204, 170, 105, 240);
            float pxPerMeter = CountyPixelsPerMeter(screen);
            float arterialWidth = Mathf.Max(2.8f, pxPerMeter * 10.5f);
            float localWidth = Mathf.Max(1.8f, pxPerMeter * 7f);
            for (int route = 0; route < routes.Count; route++)
            {
                float strokeWidth = route <= 1 ? arterialWidth : localWidth;
                Draw(routes[route], strokeWidth * .5f + Mathf.Max(1, pxPerMeter), shoulder);
                Draw(routes[route], strokeWidth * .5f, pavement);
            }
            Draw(ForestLayout.Road, Mathf.Max(1, pxPerMeter * 1.1f), center, true);
            Draw(ForestRegion.Highway, Mathf.Max(1, pxPerMeter * 1.1f), center, true);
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
            var markers = new List<CountyMapMarker>();
            foreach (RegionalLocation location in RegionalWorldLocations.All())
            {
                if (!RegionalWorldLocations.MatchesFilter(location, countyMapFilter, Campaign) ||
                    (countyDistrictFilter >= 0 && (int)location.District != countyDistrictFilter) ||
                    (!string.IsNullOrWhiteSpace(countyMapSearch) &&
                     location.Name.IndexOf(countyMapSearch.Trim(), StringComparison.OrdinalIgnoreCase) < 0 &&
                     location.Classification.IndexOf(countyMapSearch.Trim(), StringComparison.OrdinalIgnoreCase) < 0))
                    continue;

                int property = -1;
                bool owned, available, inDevelopment;
                Color status;
                if (location.Hotel && location.Id.StartsWith("property:", StringComparison.Ordinal) &&
                    Enum.TryParse(location.Id.Substring("property:".Length), out PropertyId propertyId))
                {
                    property = CountyPortfolio.MapSlot(propertyId);
                    owned = property >= 0 && Campaign.Owned(property);
                    available = property >= 0 && Campaign.Available(property);
                    inDevelopment = property >= 0 && CountyPortfolio.Offers[property].Layout == PropertyLayout.Dashboard;
                    bool active = owned && property == Campaign.LastVisited;
                    status = inDevelopment ? CountyUnderDevelopment : active ? CountyBlue : owned ? CountyGreen : available ? CountyGold : CountyGray;
                }
                else
                {
                    owned = Campaign.CityOwned(location.Id);
                    available = !location.PublicFacility && Campaign.CanAcquireCityBusiness(location.Id);
                    inDevelopment = owned;
                    status = location.PublicFacility ? CountyBlue : inDevelopment ? CountyUnderDevelopment : available ? CountyGold : CountyGray;
                }

                bool ownershipMatch = countyOwnershipFilter switch
                {
                    1 => owned,
                    2 => available,
                    3 => !owned && !available && !inDevelopment && !location.PublicFacility,
                    4 => inDevelopment,
                    _ => true
                };
                if (!ownershipMatch) continue;

                markers.Add(new CountyMapMarker(location, property,
                    ProjectCountyRoute(location.Position, screen, scale), status,
                    location.Hotel ? new Color32(137, 160, 130, 255) : CityBusinessColor(location.Id),
                    CountyGlyph(location)));
            }

            var grouped = new bool[markers.Count];
            float clusterRadius = 26 * scale / countyMapZoom;
            for (int i = 0; i < markers.Count; i++)
            {
                if (grouped[i]) continue;
                var cluster = new List<int> { i };
                grouped[i] = true;
                for (int j = i + 1; j < markers.Count; j++)
                {
                    if (grouped[j] || Vector2.Distance(markers[i].Point, markers[j].Point) > clusterRadius)
                        continue;
                    grouped[j] = true;
                    cluster.Add(j);
                }

                Vector2 point = Vector2.zero;
                bool mixedStatus = false;
                for (int item = 0; item < cluster.Count; item++)
                {
                    CountyMapMarker marker = markers[cluster[item]];
                    point += marker.Point;
                    mixedStatus |= marker.Status != markers[i].Status;
                }
                point /= cluster.Count;

                bool clustered = cluster.Count > 1 && countyMapZoom < 4.1f;
                float diameter = (clustered ? 27 : 20) * scale / countyMapZoom;
                Rect badge = new(point.x - diameter * .5f, point.y - diameter * .5f, diameter, diameter);
                DrawCountyBadge(new Rect(badge.x - scale, badge.y - scale, badge.width + 2 * scale, badge.height + 2 * scale),
                    mixedStatus ? CountyPaper : markers[i].Status);
                DrawCountyBadge(badge, clustered ? new Color32(54, 76, 65, 255) : markers[i].Category);
                countyPinStyle.normal.textColor = Color.white;
                countyPinStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt((clustered ? 14 : 12) * scale / countyMapZoom));
                GUI.Label(badge, clustered ? cluster.Count.ToString() : markers[i].Glyph, countyPinStyle);

                float hitSize = 30 * scale / countyMapZoom;
                Rect hit = new(point.x - hitSize * .5f, point.y - hitSize * .5f, hitSize, hitSize);
                if (GUI.Button(hit, GUIContent.none, GUIStyle.none))
                {
                    if (clustered)
                    {
                        Vector2 center = screen.center;
                        Vector2 screenPoint = center + countyMapPan + (point - center) * countyMapZoom;
                        ZoomCountyMapAt(screenPoint, 1.8f, screen.size);
                    }
                    else
                    {
                        RegionalLocation selected = markers[i].Location;
                        if (selected.Hotel)
                        {
                            countyCitySelection = null;
                            countySelection = markers[i].PropertySlot;
                        }
                        else
                        {
                            countyCitySelection = selected.Id;
                            countySelection = -1;
                        }
                    }
                }

                if (!clustered && hit.Contains(Event.current.mousePosition) && Event.current.type == EventType.Repaint)
                {
                    float labelWidth = Mathf.Max(112 * scale / countyMapZoom, markers[i].Location.Name.Length * 7 * scale / countyMapZoom);
                    Rect tip = new(Mathf.Clamp(point.x + 13 * scale / countyMapZoom, 4 * scale / countyMapZoom, screen.width - labelWidth - 8 * scale / countyMapZoom),
                        Mathf.Clamp(point.y - 29 * scale / countyMapZoom, 4 * scale / countyMapZoom, screen.height - 28 * scale / countyMapZoom),
                        labelWidth, 23 * scale / countyMapZoom);
                    DrawCountyPanel(tip, scale / countyMapZoom);
                    countyHoverStyle.fontSize = Mathf.Max(8, Mathf.RoundToInt(11 * scale / countyMapZoom));
                    GUI.Label(new Rect(tip.x + 6 * scale / countyMapZoom, tip.y + 2 * scale / countyMapZoom,
                        tip.width - 12 * scale / countyMapZoom, tip.height - 4 * scale / countyMapZoom),
                        markers[i].Location.Name, countyHoverStyle);
                }
            }
        }

        private static string CountyGlyph(RegionalLocation location)
        {
            if (location.Hotel) return "H";
            string type = location.Classification.ToLowerInvariant();
            if (type.Contains("mall") || type.Contains("shopping")) return "M";
            if (type.Contains("restaurant")) return "D";
            if (type.Contains("cafe")) return "C";
            if (type.Contains("bar")) return "B";
            if (type.Contains("fuel") || type.Contains("gas")) return "F";
            if (type.Contains("supermarket") || type.Contains("grocery")) return "G";
            if (type.Contains("retail")) return "R";
            if (type.Contains("warehouse")) return "W";
            if (type.Contains("automotive")) return "A";
            if (type.Contains("real estate") || type.Contains("property") || type.Contains("brokerage") ||
                type.Contains("investment") || type.Contains("insurance")) return "$";
            return location.PublicFacility ? "P" : "S";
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

        private Rect DrawCountySidebar(Rect screen, float height, float scale)
        {
            float width = Mathf.Min(352 * scale, screen.width - 28 * scale);
            height = Mathf.Min(height * scale, screen.height - 115 * scale);
            Rect panel = new(screen.xMax - width - 14 * scale, 103 * scale, width, height);
            DrawCountyPanel(panel, scale);
            return panel;
        }

        private void DrawAcquisition(Rect screen, float scale)
        {
            Rect panel = DrawCountySidebar(screen, 338, scale);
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
            Rect panel = DrawCountySidebar(screen, 306, scale);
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
