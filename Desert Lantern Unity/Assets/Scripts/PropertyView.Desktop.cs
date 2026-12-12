using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private const int DesktopWidth = 1000, DesktopHeight = 750, TaskbarHeight = 44;
        private const int DesktopMargin = 12, WindowMenuHeight = 30;
        private static readonly Color DesktopTeal = new Color32(35, 111, 113, 255);
        private static readonly Color DesktopFace = new Color32(212, 212, 204, 255);
        private static readonly Color DesktopPaper = new Color32(245, 246, 239, 255);
        private static readonly Color DesktopInk = new Color32(24, 27, 29, 255);
        private static readonly Color DesktopShadow = new Color32(105, 111, 107, 255);
        private static readonly Color DesktopBlue = new Color32(20, 49, 112, 255);
        private static readonly string[] DesktopApps =
        {
            "Front Desk Manager", "Reservations", "Supply Orders", "Employee Manager",
            "Accounting", "Property Management"
        };
        private static readonly string[] DesktopTaskLabels =
        {
            "Front Desk", "Reservations", "Supplies", "Employees", "Accounting", "Property"
        };
        private static readonly int[] DesktopIcons = { 5, 1, 0, 2, 3, 4 };

        private sealed class DesktopWindow
        {
            public Rect Bounds;
            public bool Minimized;
            public bool Maximized;
        }

        private readonly DesktopWindow[] desktopWindows = new DesktopWindow[DesktopApps.Length];
        private readonly List<int> desktopStack = new List<int>();
        private int computerTab = OverviewTab;
        private bool startMenu, fileMenu, desktopHelp, draggingWindow;
        private Vector2 dragOffset;
        private Vector2 desktopPointer;
        private bool cursorHiddenForMonitor;
        private bool previousCursorVisibility;
        private RenderTexture desktopTarget;
        private PanelSettings desktopPanel;
        private UIDocument desktopDocument;
        private VisualElement desktopCanvas;
        private readonly List<DesktopItem> desktopElements = new List<DesktopItem>();
        private readonly List<DesktopDraw> desktopDraws = new List<DesktopDraw>();
        private bool desktopDrawsReady;
        private Rect desktopClickTarget;
        private Rect desktopClip, desktopScrollViewport, desktopScrollDrag;
        private Vector2 desktopScrollOffset;
        private float nextIdleDesktopRefresh;
        private Texture2D desktopCursor, desktopTitleGradient;
        private GUIStyle desktopText, desktopBold, desktopButtonStyle, desktopCentered, desktopShortcut;
        private float leavingComputer;

        private void CreateReceptionDesktop()
        {
            desktopTarget = new RenderTexture(DesktopWidth, DesktopHeight, 24, RenderTextureFormat.ARGB32)
            {
                name = "Reception CRT Desktop",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = true,
                autoGenerateMips = true
            };
            PanelSettings template = Resources.Load<PanelSettings>("Lobby/ReceptionDesktopPanel");
            desktopPanel = template != null ? Instantiate(template) : ScriptableObject.CreateInstance<PanelSettings>();
            desktopPanel.name = "Reception CRT Panel";
            desktopPanel.targetTexture = desktopTarget;
            desktopPanel.scaleMode = PanelScaleMode.ConstantPixelSize;
            desktopPanel.scale = 1;
            desktopPanel.clearColor = true;
            desktopPanel.clearDepthStencil = true;
            desktopPanel.colorClearValue = DesktopTeal;

            var document = new GameObject("Reception desktop panel");
            document.transform.SetParent(transform, false);
            desktopDocument = document.AddComponent<UIDocument>();
            desktopDocument.panelSettings = desktopPanel;
            desktopCanvas = new VisualElement { name = "Motel workstation", pickingMode = PickingMode.Ignore };
            desktopCanvas.StretchToParentSize();
            desktopCanvas.style.overflow = Overflow.Hidden;
            desktopDocument.rootVisualElement.pickingMode = PickingMode.Ignore;
            desktopDocument.rootVisualElement.Add(desktopCanvas);
            desktopCursor = CreateDesktopCursor();
            desktopTitleGradient = CreateDesktopTitleGradient();
            ActivateDesktopApp(OverviewTab);
            world.SetReceptionDesktop(desktopTarget);
        }

        private void DisposeReceptionDesktop()
        {
            RestoreMonitorCursor();
            if (desktopDocument != null)
                desktopDocument.panelSettings = null;
            if (desktopPanel != null)
                Destroy(desktopPanel);
            if (desktopTarget != null)
            {
                desktopTarget.Release();
                Destroy(desktopTarget);
            }
            if (desktopCursor != null)
                Destroy(desktopCursor);
            if (desktopTitleGradient != null)
                Destroy(desktopTitleGradient);
        }

        private Vector2 DesktopPointerFromScreen(Vector2 screen)
        {
            if (!computerOpen || view == null || screen.x < 0 || screen.y < 0 ||
                screen.x >= Screen.width || screen.y >= Screen.height)
                return new Vector2(-10000, -10000);
            Ray ray = view.ScreenPointToRay(new Vector3(screen.x, Screen.height - screen.y));
            if (world.ReceptionScreen.Raycast(ray, out RaycastHit hit, 5) &&
                world.TryReceptionDesktopUv(hit.textureCoord, out Vector2 uv))
                return new Vector2(uv.x * DesktopWidth, (1 - uv.y) * DesktopHeight);
            return new Vector2(-10000, -10000);
        }

        private void UpdateReceptionDesktop()
        {
            if (desktopCanvas == null)
                return;
            Vector3 mouse = Input.mousePosition;
            desktopPointer = DesktopPointerFromScreen(new Vector2(mouse.x, Screen.height - mouse.y));
            if (desktopPointer.x >= 0 && desktopPointer.y >= 0)
            {
                if (!cursorHiddenForMonitor)
                {
                    previousCursorVisibility = Cursor.visible;
                    cursorHiddenForMonitor = true;
                }
                Cursor.visible = false;
            }
            else
                RestoreMonitorCursor();
            if (!Input.GetMouseButton(0))
                draggingWindow = false;
            ApplyDesktopDraws();

        }

        private void RestoreMonitorCursor()
        {
            if (cursorHiddenForMonitor)
                Cursor.visible = previousCursorVisibility;
            cursorHiddenForMonitor = false;
        }

        private void ActivateDesktopApp(int app)
        {
            if (desktopWindows[app] == null)
            {
                float offset = app == OverviewTab ? 0 : ((app - 1) % 3) * 7;
                Rect workArea = DesktopWorkArea;
                var bounds = new Rect(workArea.x + 114 + offset, workArea.y + 7 + offset,
                    workArea.width - 133, workArea.height - 28);
                desktopWindows[app] = new DesktopWindow { Bounds = ConstrainDesktopWindow(bounds) };
            }
            desktopWindows[app].Minimized = false;
            desktopStack.Remove(app);
            desktopStack.Add(app);
            computerTab = app;
            startMenu = fileMenu = desktopHelp = draggingWindow = false;
        }

        private void CloseDesktopWindow(int app, bool minimize)
        {
            if (minimize)
                desktopWindows[app].Minimized = true;
            else
            {
                desktopWindows[app] = null;
                desktopStack.Remove(app);
            }
            computerTab = -1;
            for (int index = desktopStack.Count - 1; index >= 0; index--)
            {
                int candidate = desktopStack[index];
                if (!desktopWindows[candidate].Minimized)
                {
                    computerTab = candidate;
                    break;
                }
            }
            fileMenu = desktopHelp = draggingWindow = false;
        }

        private static Rect DesktopWorkArea => new Rect(DesktopMargin, DesktopMargin,
            DesktopWidth - 2 * DesktopMargin, DesktopHeight - TaskbarHeight - 2 * DesktopMargin);

        private static Rect ConstrainDesktopWindow(Rect bounds)
        {
            Rect workArea = DesktopWorkArea;
            bounds.size = Vector2.Min(bounds.size, workArea.size);
            bounds.x = Mathf.Clamp(bounds.x, workArea.xMin, workArea.xMax - bounds.width);
            bounds.y = Mathf.Clamp(bounds.y, workArea.yMin, workArea.yMax - bounds.height);
            return bounds;
        }

        private Rect DesktopWindowBounds(int app) => desktopWindows[app].Maximized
            ? DesktopWorkArea : ConstrainDesktopWindow(desktopWindows[app].Bounds);

        private void PrepareDesktopStyles()
        {
            if (desktopText != null)
                return;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            desktopText = new GUIStyle(GUIStyle.none)
            {
                font = font, fontSize = 19, alignment = TextAnchor.MiddleLeft,
                clipping = TextClipping.Clip, padding = new RectOffset(3, 3, 0, 0)
            };
            desktopText.normal.textColor = DesktopInk;
            desktopBold = new GUIStyle(desktopText) { fontStyle = FontStyle.Bold };
            desktopCentered = new GUIStyle(desktopText) { alignment = TextAnchor.MiddleCenter };
            desktopButtonStyle = new GUIStyle(desktopCentered);
            desktopShortcut = new GUIStyle(desktopCentered) { fontSize = 15, wordWrap = true };
            desktopShortcut.normal.textColor = Color.white;
        }

        private void DrawReceptionDesktop()
        {
            Event input = Event.current;
            bool repaint = input.type == EventType.Repaint;
            bool handlePointer = computerOpen && (input.isMouse || input.isScrollWheel);
            if (desktopCanvas == null || (!repaint && !handlePointer))
                return;
            if (repaint && !computerOpen && Time.unscaledTime < nextIdleDesktopRefresh)
                return;
            if (repaint)
            {
                nextIdleDesktopRefresh = Time.unscaledTime + .25f;
                desktopDraws.Clear();
            }

            PrepareDesktopStyles();
            Vector2 previousPointer = input.mousePosition;
            input.mousePosition = repaint ? desktopPointer : DesktopPointerFromScreen(previousPointer);
            if (input.type == EventType.MouseDown)
                desktopClickTarget = default;
            bool release = input.type == EventType.MouseUp;
            desktopClip = new Rect(0, 0, DesktopWidth, DesktopHeight);
            desktopScrollViewport = default;
            desktopScrollOffset = default;
            GUIStyle previousLabel = label, previousDetail = detail;
            label = desktopText;
            detail = desktopBold;
            computerTheme = true;
            try
            {
                DrawDesktop();
            }
            finally
            {
                computerTheme = false;
                label = previousLabel;
                detail = previousDetail;
                input.mousePosition = previousPointer;
                if (release)
                {
                    desktopClickTarget = default;
                    desktopScrollDrag = default;
                }
                desktopDrawsReady |= repaint;
            }
        }

        private void DrawDesktop()
        {
            Event input = Event.current;
            bool repaint = input.type == EventType.Repaint;
            Vector2 pointer = input.mousePosition;
            Rect start = new Rect(24, DesktopHeight - TaskbarHeight + 5, 104, 34);
            Rect menu = new Rect(start.x, start.y - 329, 306, 324);
            Vector2 helpSize = new Vector2(410, 182);
            Rect help = new Rect(DesktopWorkArea.center - helpSize / 2, helpSize);
            Rect windowBounds = computerTab >= 0 ? DesktopWindowBounds(computerTab) : default;
            var fileButton = new Rect(windowBounds.x + 8, windowBounds.y + 35, 58, WindowMenuHeight);
            var fileDropdown = new Rect(fileButton.x, fileButton.yMax, 223, 77);

            if (!repaint && !computerOpen && input.isMouse)
                input.Use();
            if (computerOpen && input.type == EventType.MouseDown)
            {
                if (desktopHelp)
                {
                    if (!help.Contains(pointer))
                        input.Use();
                }
                else if (startMenu && !menu.Contains(pointer) && !start.Contains(pointer))
                {
                    startMenu = false;
                    input.Use();
                }
                else if (fileMenu && !fileDropdown.Contains(pointer) && !fileButton.Contains(pointer))
                {
                    fileMenu = false;
                    input.Use();
                }
                else if (!startMenu && !fileMenu && pointer.y < DesktopHeight - TaskbarHeight)
                {
                    for (int index = desktopStack.Count - 1; index >= 0; index--)
                    {
                        int app = desktopStack[index];
                        if (desktopWindows[app].Minimized || !DesktopWindowBounds(app).Contains(pointer))
                            continue;
                        if (app != computerTab)
                        {
                            ActivateDesktopApp(app);
                            input.Use();
                        }
                        break;
                    }
                }
            }

            Fill(new Rect(0, 0, DesktopWidth, DesktopHeight), DesktopTeal);
            for (int app = 0; app < DesktopApps.Length; app++)
            {
                var shortcut = new Rect(12, 18 + app * 81, 113, 74);
                DrawDesktopIcon(new Rect(shortcut.center.x - 17, shortcut.y + 4, 34, 34), DesktopIcons[app]);
                DrawFittedText(new Rect(shortcut.x, shortcut.y + 39, shortcut.width, 32), DesktopApps[app], desktopShortcut);
                if (DesktopAppAvailable(app) && DesktopInputAvailable(shortcut, menu, help) &&
                    DesktopHit(shortcut))
                    ActivateDesktopApp(app);
            }

            if (repaint)
                foreach (int app in desktopStack)
                    if (app != computerTab && !desktopWindows[app].Minimized)
                        DrawWindowFrame(app, DesktopWindowBounds(app), false);

            if (computerTab >= 0)
            {
                int app = computerTab;
                bool blockWindow = !repaint && (startMenu && menu.Contains(pointer) || desktopHelp ||
                    fileMenu && fileDropdown.Contains(pointer));
                if (!blockWindow)
                    DrawActiveWindow(app);
            }

            Fill(new Rect(0, DesktopHeight - TaskbarHeight, DesktopWidth, TaskbarHeight), DesktopFace);
            Fill(new Rect(0, DesktopHeight - TaskbarHeight, DesktopWidth, 2), Color.white);
            if (DesktopButton(start, "Start", startMenu ? DeskPriority : DeskSurface, 4))
            {
                fileMenu = false;
                startMenu = !startMenu;
            }
            var tray = new Rect(DesktopWidth - 156, start.y, 132, start.height);
            float taskX = start.xMax + 6;
            float taskWidth = Mathf.Min(210, (tray.x - taskX - 7) / Mathf.Max(1, desktopStack.Count) - 3);
            for (int app = 0; app < DesktopApps.Length; app++)
            {
                if (desktopWindows[app] == null)
                    continue;
                var task = new Rect(taskX, start.y, taskWidth, start.height);
                taskX += task.width + 3;
                int icon = taskWidth >= 140 ? DesktopIcons[app] : -1;
                if (DesktopButton(task, DesktopTaskLabels[app], app == computerTab ? DeskPriority : DeskSurface, icon))
                {
                    if (app == computerTab)
                        CloseDesktopWindow(app, true);
                    else
                        ActivateDesktopApp(app);
                }
            }
            DesktopEdge(tray, true);
            DrawFittedText(tray, DesktopClock(Service.ClockMinute), desktopCentered);

            if (startMenu)
                DrawDesktopStartMenu(menu);
            if (fileMenu && computerTab >= 0)
                DrawDesktopFileMenu(fileDropdown);
            if (desktopHelp)
                DrawDesktopHelp(help);
            if (repaint && computerOpen && desktopPointer.x >= 0 && desktopPointer.y >= 0)
                DesktopImage(new Rect(desktopPointer.x, desktopPointer.y, 18, 24), desktopCursor);
        }

        private bool DesktopInputAvailable(Rect bounds, Rect menu, Rect help)
        {
            Event input = Event.current;
            if (!input.isMouse)
                return true;
            Vector2 mouse = input.mousePosition;
            if (!bounds.Contains(mouse) || (startMenu && menu.Contains(mouse)) || (desktopHelp && help.Contains(mouse)))
                return false;
            foreach (int app in desktopStack)
                if (!desktopWindows[app].Minimized && DesktopWindowBounds(app).Contains(mouse))
                    return false;
            return true;
        }

        private void DrawWindowFrame(int app, Rect rect, bool active)
        {
            Fill(new Rect(rect.x + 5, rect.y + 6, rect.width, rect.height), new Color(0, 0, 0, .22f));
            Fill(rect, DesktopFace);
            DesktopEdge(rect, false);
            DesktopEdge(InsetDesk(rect, 1), false);
            Rect titleBar = new Rect(rect.x + 4, rect.y + 4, rect.width - 8, 28);
            if (active && Event.current.type == EventType.Repaint)
                DesktopImage(titleBar, desktopTitleGradient);
            else if (!active)
                Fill(titleBar, DesktopShadow);
            DrawDesktopIcon(new Rect(titleBar.x + 5, titleBar.y + 5, 18, 18), DesktopIcons[app]);
            desktopBold.normal.textColor = Color.white;
            DrawFittedText(new Rect(titleBar.x + 29, titleBar.y, titleBar.width - 112, titleBar.height),
                "Desert Lantern Motel — " + DesktopApps[app], desktopBold);
            desktopBold.normal.textColor = DesktopInk;
        }

        private void DrawActiveWindow(int app)
        {
            DesktopWindow window = desktopWindows[app];
            Rect rect = DesktopWindowBounds(app);
            DrawWindowFrame(app, rect, true);
            var caption = new Rect(rect.x + 4, rect.y + 4, rect.width - 101, 28);
            Event input = Event.current;
            if (input.type == EventType.MouseDown && input.button == 0 && caption.Contains(input.mousePosition))
            {
                if (input.clickCount == 2)
                    window.Maximized = !window.Maximized;
                else if (!window.Maximized)
                {
                    draggingWindow = true;
                    dragOffset = input.mousePosition - rect.position;
                }
                input.Use();
            }
            if (draggingWindow && !window.Maximized && input.type == EventType.MouseDrag &&
                input.mousePosition.x >= 0 && input.mousePosition.y >= 0)
            {
                rect.position = input.mousePosition - dragOffset;
                window.Bounds = ConstrainDesktopWindow(rect);
                input.Use();
            }

            float x = rect.xMax - 93;
            float y = rect.y + 7;
            if (DesktopButton(new Rect(x, y, 27, 22), "–", DeskSurface))
            {
                CloseDesktopWindow(app, true);
                return;
            }
            if (DesktopMaximizeButton(new Rect(x + 28, y, 27, 22), window.Maximized))
                window.Maximized = !window.Maximized;
            if (DesktopButton(new Rect(x + 56, y, 27, 22), "×", DeskSurface))
            {
                CloseDesktopWindow(app, false);
                return;
            }

            float menuX = rect.x + 8;
            y = rect.y + 35;
            if (DesktopMenuItem(ref menuX, y, 58, "File"))
            {
                startMenu = false;
                fileMenu = !fileMenu;
            }
            if (DesktopMenuItem(ref menuX, y, 133, "Reservations"))
                OpenOverviewBookings(ReservationView.Calendar);
            if (DesktopMenuItem(ref menuX, y, 99, "Inventory"))
                OpenComputer(SuppliesTab);
            if (DesktopMenuItem(ref menuX, y, 88, "Reports"))
                OpenComputer(ReportsTab);
            if (DesktopMenuItem(ref menuX, y, 59, "Help"))
                desktopHelp = true;
            Fill(new Rect(rect.x + 7, y + WindowMenuHeight + 2, rect.width - 14, 1), DesktopShadow);
            var body = new Rect(rect.x + 12, y + 41, rect.width - 24, rect.height - 119);
            Rect previousClip = desktopClip;
            desktopClip = body;
            DrawDesktopApp(app, body);
            desktopClip = previousClip;

            MotelService service = Service;
            var status = new Rect(rect.x + 7, rect.yMax - 33, rect.width - 14, 26);
            DesktopEdge(status, true);
            DrawFittedText(new Rect(status.x + 6, status.y, 208, status.height),
                $"Occupancy  {service.ActiveRoomCount} / {service.RoomCapacity}", desktopText);
            DrawFittedText(new Rect(status.x + 219, status.y, 244, status.height), $"Cash balance  ${service.Cash:N2}", desktopText);
            DrawFittedText(new Rect(status.xMax - 84, status.y, 80, status.height), "Ready", desktopCentered);
        }

        private void DrawDesktopApp(int app, Rect body)
        {
            if (app == OverviewTab)
                DrawOperationsOverview(body, 1);
            else if (app == ReservationsTab)
                DrawReservationWorkspace(body, 1);
            else
            {
                Rect anchor = new Rect(body.x, body.y - 99, body.width, body.height);
                switch (app)
                {
                    case SuppliesTab: DrawSupplyRows(anchor, body.x, body.width, 1); break;
                    case StaffTab: DrawStaff(anchor, body.x, body.width, 1); break;
                    case ReportsTab: DrawFinancialReport(anchor, body.x, body.width, 1); break;
                    case ExpansionTab: DrawExpansionOffice(anchor, body.x, body.width, 1); break;
                }
            }
        }

        private bool DesktopMenuItem(ref float x, float y, float width, string caption)
        {
            var bounds = new Rect(x, y, width, WindowMenuHeight);
            x += width;
            if (bounds.Contains(Event.current.mousePosition))
                Fill(bounds, DesktopPaper);
            DrawFittedText(bounds, caption, desktopCentered);
            return DesktopHit(bounds);
        }

        private void DrawDesktopFileMenu(Rect bounds)
        {
            Fill(bounds, DesktopFace);
            DesktopEdge(bounds, false);
            if (DesktopButton(new Rect(bounds.x + 4, bounds.y + 4, bounds.width - 8, 32), "Close window", DeskSurface))
                CloseDesktopWindow(computerTab, false);
            if (DesktopButton(new Rect(bounds.x + 4, bounds.y + 40, bounds.width - 8, 32),
                "Leave workstation", DeskSurface))
                SetComputerVisible(false);
        }

        private void DrawDesktopStartMenu(Rect menu)
        {
            Fill(menu, DesktopFace);
            DesktopEdge(menu, false);
            var strip = new Rect(menu.x + 4, menu.y + 4, 32, menu.height - 8);
            Fill(strip, DesktopBlue);
            for (int letter = 0; letter < "DESERT".Length; letter++)
            {
                var mark = new Rect(strip.x, strip.y + 11 + letter * 17, strip.width, 17);
                DrawFittedText(mark, "DESERT"[letter].ToString(), desktopShortcut);
            }
            for (int app = 0; app < DesktopApps.Length; app++)
            {
                var item = new Rect(menu.x + 41, menu.y + 6 + app * 43, menu.width - 47, 38);
                if (DrawAppShortcut(item, app))
                    OpenComputer(app);
            }
            Fill(new Rect(menu.x + 41, menu.yMax - 49, menu.width - 47, 1), DesktopShadow);
            if (DesktopButton(new Rect(menu.x + 42, menu.yMax - 43, menu.width - 50, 35),
                "Leave workstation", DeskSurface))
                SetComputerVisible(false);
        }

        private bool DrawAppShortcut(Rect bounds, int app)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && DesktopAppAvailable(app);
            bool clicked = DesktopButton(bounds, DesktopApps[app], DeskSurface, DesktopIcons[app]);
            GUI.enabled = enabled;
            return clicked;
        }

        private bool DesktopAppAvailable(int app)
        {
            MotelService service = Service;
            if (!service.GuidedFirstDay || app <= SuppliesTab || app == ReportsTab)
                return true;
            return app == StaffTab && (service.FirstDayStep is FirstDay.HireBellhop or FirstDay.HireHousekeeper or FirstDay.TurnOver);
        }

        private void DrawDesktopHelp(Rect help)
        {
            Fill(help, DesktopFace);
            DesktopEdge(help, false);
            Fill(new Rect(help.x + 4, help.y + 4, help.width - 8, 29), DesktopBlue);
            desktopBold.normal.textColor = Color.white;
            DrawFittedText(new Rect(help.x + 11, help.y + 4, help.width - 23, 29), "Front Desk Help", desktopBold);
            desktopBold.normal.textColor = DesktopInk;
            DrawFittedText(new Rect(help.x + 17, help.y + 46, help.width - 34, 26), "Use Start to open motel applications.", desktopText);
            DrawFittedText(new Rect(help.x + 17, help.y + 77, help.width - 34, 26), "Press Esc to leave the workstation.", desktopText);
            if (DesktopButton(new Rect(help.center.x - 46, help.yMax - 48, 92, 29), "OK", DeskSurface))
                desktopHelp = false;
        }

        private bool DesktopButton(Rect rect, string caption, Color surface, int icon = -1)
        {
            Event input = Event.current;
            bool hovered = GUI.enabled && DesktopContainsPointer(rect);
            bool selected = surface == DeskPriority;
            bool down = hovered && Input.GetMouseButton(0);
            Color fill = surface == DeskAvailable || surface == DeskReserved || surface == DeskOccupied ||
                surface == DeskMaintenance || surface == DeskDanger ? Color.Lerp(DesktopPaper, surface, .27f) :
                selected ? new Color32(180, 190, 196, 255) : DesktopFace;
            Fill(rect, hovered ? Color.Lerp(fill, Color.white, .19f) : fill);
            DesktopEdge(rect, selected || down);
            int iconSize = icon < 0 ? 0 : Mathf.Min(21, Mathf.RoundToInt(rect.height - 7));
            if (icon >= 0)
                DrawDesktopIcon(new Rect(rect.x + 5, rect.center.y - iconSize * .5f, iconSize, iconSize), icon);
            desktopButtonStyle.alignment = icon < 0 ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            desktopButtonStyle.padding.left = icon < 0 ? 3 : iconSize + 9;
            desktopButtonStyle.fontSize = rect.height < 18 ? 12 : 19;
            Color ink = GUI.enabled ? DesktopInk : DesktopShadow;
            desktopButtonStyle.normal.textColor = desktopButtonStyle.hover.textColor = desktopButtonStyle.active.textColor =
                desktopButtonStyle.focused.textColor = ink;
            DrawFittedText(rect, caption, desktopButtonStyle);
            return DesktopHit(rect);
        }

        private bool DesktopMaximizeButton(Rect bounds, bool maximized)
        {
            bool clicked = DesktopButton(bounds, "", DeskSurface);
            Rect glyph = new Rect(bounds.center.x - 5, bounds.center.y - 4, 10, 8);
            if (maximized)
            {
                Outline(new Rect(glyph.x + 3, glyph.y - 2, glyph.width, glyph.height));
                Fill(glyph, DesktopFace);
            }
            Outline(glyph);
            return clicked;

            void Outline(Rect rect)
            {
                Fill(new Rect(rect.x, rect.y, rect.width, 2), DesktopInk);
                Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), DesktopInk);
                Fill(new Rect(rect.x, rect.y + 2, 1, rect.height - 3), DesktopInk);
                Fill(new Rect(rect.xMax - 1, rect.y + 2, 1, rect.height - 3), DesktopInk);
            }
        }

        private void DesktopEdge(Rect rect, bool recessed)
        {
            Color top = recessed ? DesktopShadow : new Color32(250, 250, 245, 255);
            Color bottom = recessed ? Color.white : DesktopShadow;
            Fill(new Rect(rect.x, rect.y, rect.width, 1), top);
            Fill(new Rect(rect.x, rect.y, 1, rect.height), top);
            Fill(new Rect(rect.x + 1, rect.yMax - 1, rect.width - 1, 1), bottom);
            Fill(new Rect(rect.xMax - 1, rect.y + 1, 1, rect.height - 1), bottom);
        }

        private static string DesktopClock(int minute)
        {
            int hour = minute / 60 % 24;
            return $"{(hour + 11) % 12 + 1}:{minute % 60:00} {(hour < 12 ? "AM" : "PM")}";
        }

        private void DrawDesktopIcon(Rect bounds, int icon)
        {
            if (Event.current.type != EventType.Repaint)
                return;
            float unit = bounds.width / 16;
            var outline = new Color32(54, 60, 62, 255);
            var paper = new Color32(250, 243, 208, 255);
            var blue = new Color32(57, 114, 167, 255);
            var red = new Color32(161, 63, 46, 255);
            var ochre = new Color32(198, 148, 74, 255);
            void Pixel(int x, int y, int w, int h, Color color) =>
                Fill(new Rect(bounds.x + unit * x, bounds.y + unit * y, unit * w, unit * h), color);

            switch (icon)
            {
                case 0:
                    Pixel(1, 5, 14, 10, outline);
                    Pixel(2, 6, 12, 8, ochre);
                    Pixel(2, 4, 12, 3, paper);
                    Pixel(5, 2, 6, 2, ochre);
                    Pixel(7, 7, 2, 7, new Color32(155, 102, 53, 255));
                    break;
                case 2:
                    Pixel(3, 1, 5, 7, outline);
                    Pixel(9, 3, 5, 7, outline);
                    Pixel(4, 2, 3, 5, paper);
                    Pixel(10, 4, 3, 5, ochre);
                    Pixel(1, 8, 8, 6, blue);
                    Pixel(9, 10, 6, 5, red);
                    break;
                case 4:
                    Pixel(1, 3, 14, 11, outline);
                    Pixel(2, 4, 12, 9, DesktopFace);
                    Pixel(3, 5, 10, 6, blue);
                    Pixel(5, 14, 6, 2, DesktopFace);
                    break;
                default:
                    Pixel(2, 1, 12, 14, outline);
                    Pixel(3, 2, 10, 12, paper);
                    Pixel(3, 2, 10, 4, icon == 1 ? red : blue);
                    if (icon == 1)
                    {
                        Pixel(6, 7, 1, 6, DesktopShadow);
                        Pixel(9, 7, 1, 6, DesktopShadow);
                        Pixel(4, 9, 8, 1, DesktopShadow);
                        Pixel(4, 11, 8, 1, DesktopShadow);
                    }
                    else if (icon == 3)
                    {
                        Pixel(4, 10, 2, 3, ochre);
                        Pixel(7, 8, 2, 5, red);
                        Pixel(10, 7, 2, 6, blue);
                    }
                    else
                        for (int line = 7; line <= 11; line += 2)
                            Pixel(4, line, 8, 1, DesktopShadow);
                    break;
            }
        }

        private static Texture2D CreateDesktopTitleGradient()
        {
            var texture = new Texture2D(128, 1, TextureFormat.RGBA32, false)
            {
                name = "Workstation title bar", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var end = new Color32(48, 115, 183, 255);
            var pixels = new Color32[texture.width];
            for (int x = 0; x < pixels.Length; x++)
                pixels[x] = Color.Lerp(DesktopBlue, end, x / (pixels.Length - 1f));
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private static Texture2D CreateDesktopCursor()
        {
            string[] rows =
            {
                "X", "XX", "XWX", "XWWX", "XWWWX", "XWWWWX", "XWWWWWX", "XWWWWWWX",
                "XWWWWWWWX", "XWWWWXXXXX", "XWWXWWX", "XWX XWWX", "XX  XWWX", "X    XWWX",
                "     XWWX", "      XX"
            };
            var texture = new Texture2D(12, 16, TextureFormat.RGBA32, false)
            {
                name = "Workstation arrow", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[texture.width * texture.height];
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    pixels[(texture.height - y - 1) * texture.width + x] =
                        rows[y][x] == 'X' ? Color.black : rows[y][x] == 'W' ? Color.white : Color.clear;
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
