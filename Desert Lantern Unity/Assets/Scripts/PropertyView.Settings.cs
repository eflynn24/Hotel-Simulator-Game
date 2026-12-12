using System.Collections.Generic;
using UnityEngine;

namespace DesertLantern
{
    public sealed partial class PropertyView
    {
        private enum Control { Forward, Back, Left, Right, Sprint, Interact, Door, Perspective, Brake, Headlights }
        private static readonly KeyCode[] DefaultBindings =
        {
            KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.LeftShift, KeyCode.E, KeyCode.F, KeyCode.V, KeyCode.Space, KeyCode.H
        };
        private static readonly string[] ControlNames =
        {
            "Move forward / accelerate", "Move back / reverse", "Move left / steer left", "Move right / steer right",
            "Sprint", "Interact / enter vehicle", "Door / sit", "Switch camera", "Handbrake", "Headlights"
        };
        private static readonly string[] SettingsTabs = { "Gameplay", "Graphics", "Audio", "Controls", "Accessibility" };
        private static readonly string[] CameraModes = { "Third person", "First person" };
        private static readonly Color SettingsBackground = new Color32(24, 29, 28, 255);
        private static readonly Color SettingsNav = new Color32(31, 41, 36, 255);
        private static readonly Color SettingsActive = new Color32(57, 75, 61, 255);
        private static readonly Color SettingsLine = new Color32(67, 77, 70, 255);
        private static readonly Color SettingsGold = new Color32(219, 190, 129, 255);
        private readonly KeyCode[] bindings = new KeyCode[DefaultBindings.Length];
        private int settingsTab, rebindControl = -1;
        private Vector2 settingsScroll;
        private string settingsDropdown;
        private float cameraSensitivity, cameraFieldOfView, hudScale, minimapSize, masterVolume, ambienceVolume, effectsVolume;
        private bool muteAudio, interactionHints, shadows, antiAliasing, ambientOcclusion, highContrast, minimapHeadingUp;
        private bool showPause, confirmExit;
        private string pauseStatus;
        private float pauseOpenedAt;
        private readonly Dictionary<string, float> draftNumbers = new();
        private readonly Dictionary<string, int> draftChoices = new();
        private GUIStyle settingsTitleStyle, settingsLabelStyle, settingsButtonStyle, settingsValueStyle, settingsSliderThumb;

        private KeyCode Binding(Control action) => bindings[(int)action];

        private void LoadSettings(bool defaults = false)
        {
            float Number(string key, float fallback, float min, float max)
            {
                float value = Mathf.Clamp(defaults ? fallback : PlayerPrefs.GetFloat(key, fallback), min, max);
                if (defaults) draftNumbers[key] = value;
                return value;
            }
            int Choice(string key, int fallback)
            {
                int value = defaults ? fallback : PlayerPrefs.GetInt(key, fallback);
                if (defaults) draftChoices[key] = value;
                return value;
            }

            cameraSensitivity = Number("camera.sensitivity", 1, .25f, 2.5f);
            cameraFieldOfView = Number("camera.fov", 62, 45, 90);
            orbitDistance = Number("camera.distance", 4.8f, 1.65f, 10);
            minimapZoom = Number("display.minimapZoom", 1f, .7f, 1.6f);
            brightness = Number(BrightnessKey, 1, .6f, 1f);
            hudScale = Number("display.hudScale", 1, .8f, 1.25f);
            minimapSize = Number("display.minimapSize", 1, .8f, 1.35f);
            masterVolume = Number("audio.master", 1, 0, 1);
            ambienceVolume = Number("audio.ambience", 1, 0, 1);
            effectsVolume = Number("audio.effects", 1, 0, 1);
            firstPerson = Choice(CameraPreference, 0) != 0;
            graphicsQuality = Mathf.Clamp(Choice(QualityPreference, 1), 0, GraphicsModes.Length - 1);
            largeText = Choice(LargeTextKey, 0) != 0;
            muteAudio = Choice("audio.mute", 0) != 0;
            interactionHints = Choice("gameplay.hints", 1) != 0;
            shadows = Choice("graphics.shadows", 1) != 0;
            antiAliasing = Choice("graphics.aa", 1) != 0;
            ambientOcclusion = Choice("graphics.ao", 1) != 0;
            highContrast = Choice("display.contrast", 0) != 0;
            minimapHeadingUp = Choice("display.minimapHeadingUp", 0) != 0;
            AudioListener.volume = muteAudio ? 0 : masterVolume;
            for (int i = 0; i < bindings.Length; i++)
            {
                KeyCode key = (KeyCode)Choice("controls." + (Control)i, (int)DefaultBindings[i]);
                bindings[i] = UsableBinding(key) ? key : DefaultBindings[i];
            }
            ApplyGraphicsQuality();
        }

        private void ApplySettings()
        {
            foreach (var item in draftNumbers) PlayerPrefs.SetFloat(item.Key, item.Value);
            foreach (var item in draftChoices) PlayerPrefs.SetInt(item.Key, item.Value);
            PlayerPrefs.Save();
            SetSettingsVisible(false);
        }

        private bool EditToggle(ref Rect row, string text, string key, ref bool value, float scale)
        {
            if (!SettingToggle(ref row, text, ref value, scale))
                return false;
            draftChoices[key] = value ? 1 : 0;
            return true;
        }

        private static bool UsableBinding(KeyCode key) => (int)key > 0 && (int)key < (int)KeyCode.Mouse0 &&
            key != KeyCode.Escape && key != KeyCode.UpArrow && key != KeyCode.DownArrow &&
            key != KeyCode.LeftArrow && key != KeyCode.RightArrow && key != KeyCode.RightShift &&
            key != KeyCode.R && key != KeyCode.I;

        private void CaptureSettingKey(Event input)
        {
            if (rebindControl < 0 || input.type != EventType.KeyDown)
                return;
            KeyCode key = input.keyCode;
            if (UsableBinding(key))
            {
                int previous = System.Array.IndexOf(bindings, key);
                if (previous >= 0 && previous != rebindControl)
                    SaveBinding(previous, bindings[rebindControl]);
                SaveBinding(rebindControl, key);
                rebindControl = -1;
            }
            else if (key == KeyCode.Escape)
                rebindControl = -1;
            input.Use();
        }

        private void SaveBinding(int index, KeyCode key)
        {
            bindings[index] = key;
            draftChoices["controls." + (Control)index] = (int)key;
        }

        private void DrawSettings(Rect screen, float scale)
        {
            PrepareSettingsStyles(scale);
            Fill(screen, new Color(.03f, .05f, .04f, .78f));
            float width = Mathf.Min(830 * scale, screen.width - 24 * scale);
            float height = Mathf.Min(495 * scale, screen.height - 24 * scale);
            var panel = new Rect((screen.width - width) / 2, (screen.height - height) / 2, width, height);
            DeskRound(panel, SettingsBackground, 10 * scale, 0);
            DeskRound(new Rect(panel.x + 20 * scale, panel.y + 74 * scale, width - 40 * scale, 1), SettingsLine, 0, 0);
            float pad = 20 * scale;
            GUI.Label(new Rect(panel.x + pad, panel.y + 9 * scale, width - 2 * pad, 22 * scale),
                "DESERT LANTERN MOTEL", settingsValueStyle);
            GUI.Label(new Rect(panel.x + pad, panel.y + 27 * scale, width - 2 * pad, 44 * scale),
                "Settings", settingsTitleStyle);
            if (SettingsButton(new Rect(panel.xMax - pad - 31 * scale, panel.y + 20 * scale,
                31 * scale, 31 * scale), "×"))
                SetSettingsVisible(false);

            float navWidth = Mathf.Min(200 * scale, width * .32f);
            float top = panel.y + 83 * scale;
            float footer = panel.yMax - 54 * scale;
            var nav = new Rect(panel.x + pad, top, navWidth - pad, footer - top);
            HudIcon[] icons = { HudIcon.Play, HudIcon.Room, HudIcon.Warning, HudIcon.Menu, HudIcon.Map };
            for (int i = 0; i < SettingsTabs.Length; i++)
            {
                var tab = new Rect(nav.x, nav.y + i * 40 * scale, nav.width, 35 * scale);
                if (SettingsButton(tab, SettingsTabs[i], i == settingsTab))
                {
                    settingsTab = i;
                    settingsDropdown = null;
                    rebindControl = -1;
                    settingsScroll = Vector2.zero;
                }
                if (nav.width > 108 * scale)
                    DrawHudIcon(new Rect(tab.x + 7 * scale, tab.y, 16 * scale, tab.height), icons[i], scale * .8f);
            }

            Fill(new Rect(panel.x + pad, footer, width - 2 * pad, 1), SettingsLine);
            if (SettingsButton(new Rect(panel.x + pad, footer + 10 * scale, 126 * scale, 33 * scale), "Restore defaults"))
            {
                settingsDropdown = null;
                rebindControl = -1;
                LoadSettings(true);
            }
            if (SettingsButton(new Rect(panel.xMax - pad - 193 * scale, footer + 10 * scale, 65 * scale, 33 * scale), "Cancel"))
                SetSettingsVisible(false);
            if (SettingsButton(new Rect(panel.xMax - pad - 120 * scale, footer + 10 * scale, 120 * scale, 33 * scale),
                "Apply settings", primary: true))
                ApplySettings();

            var body = new Rect(nav.xMax + pad, top, width - navWidth - 2 * pad, footer - top - 6 * scale);
            GUI.Label(new Rect(body.x, body.y, body.width, 31 * scale), SettingsTabs[settingsTab], settingsValueStyle);
            var viewport = new Rect(body.x, body.y + 33 * scale, body.width, body.height - 33 * scale);
            float contentHeight = settingsTab == 3 ? 576 * scale : settingsTab == 1 ? 290 * scale : 190 * scale;
            settingsScroll = GUI.BeginScrollView(viewport, settingsScroll,
                new Rect(0, 0, body.width - 16 * scale, Mathf.Max(viewport.height, contentHeight)));
            var row = new Rect(0, 0, body.width - 18 * scale, 41 * scale);
            Rect dropdown = default;
            switch (settingsTab)
            {
                case 0:
                    dropdown = SettingChoice(ref row, "Preferred view", CameraModes, firstPerson ? 1 : 0, scale);
                    EditToggle(ref row, "Interaction hints", "gameplay.hints", ref interactionHints, scale);
                    break;
                case 1:
                    dropdown = SettingChoice(ref row, "Quality preset", GraphicsModes, graphicsQuality, scale);
                    SettingSlider(ref row, "Brightness", BrightnessKey, ref brightness, .6f, 1f, scale);
                    SettingSlider(ref row, "Field of view", "camera.fov", ref cameraFieldOfView, 45, 90, scale, "°");
                    bool graphicsChanged = EditToggle(ref row, "Shadows", "graphics.shadows", ref shadows, scale);
                    graphicsChanged |= EditToggle(ref row, "Anti-aliasing", "graphics.aa", ref antiAliasing, scale);
                    if (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline == null)
                        graphicsChanged |= EditToggle(ref row, "Interior ambient occlusion", "graphics.ao", ref ambientOcclusion, scale);
                    if (graphicsChanged) ApplyGraphicsQuality();
                    break;
                case 2:
                    EditToggle(ref row, "Mute audio", "audio.mute", ref muteAudio, scale);
                    SettingSlider(ref row, "Master", "audio.master", ref masterVolume, 0, 1, scale);
                    SettingSlider(ref row, "Ambience", "audio.ambience", ref ambienceVolume, 0, 1, scale);
                    SettingSlider(ref row, "Sound effects", "audio.effects", ref effectsVolume, 0, 1, scale);
                    AudioListener.volume = muteAudio ? 0 : masterVolume;
                    break;
                case 3:
                    SettingSlider(ref row, "Mouse sensitivity", "camera.sensitivity", ref cameraSensitivity, .25f, 2.5f, scale);
                    SettingSlider(ref row, "Camera zoom distance", "camera.distance", ref orbitDistance, 1.65f, 10f, scale, " m");
                    for (int i = 0; i < bindings.Length; i++)
                    {
                        Rect control = SettingRow(ref row, ControlNames[i], scale);
                        if (SettingsButton(control, rebindControl == i ? "Press a key" : bindings[i].ToString(), rebindControl == i))
                            rebindControl = i;
                    }
                    GUI.Label(new Rect(row.x, row.y, row.width, row.height),
                        "Drag to orbit. Scroll to zoom. Escape cancels rebinding.", settingsLabelStyle);
                    row.y += row.height;
                    if (SettingsButton(new Rect(row.x, row.y, 145 * scale, 32 * scale), "Restore keys"))
                    {
                        for (int i = 0; i < bindings.Length; i++)
                            SaveBinding(i, DefaultBindings[i]);
                        rebindControl = -1;
                    }
                    break;
                case 4:
                    EditToggle(ref row, "Large text", LargeTextKey, ref largeText, scale);
                    EditToggle(ref row, "High contrast HUD", "display.contrast", ref highContrast, scale);
                    SettingSlider(ref row, "HUD scale", "display.hudScale", ref hudScale, .8f, 1.25f, scale);
                    SettingSlider(ref row, "Mini-map size", "display.minimapSize", ref minimapSize, .8f, 1.35f, scale, "×");
                    SettingSlider(ref row, "Mini-map zoom", "display.minimapZoom", ref minimapZoom, .7f, 1.6f, scale, "×");
                    EditToggle(ref row, "Rotate mini-map with player", "display.minimapHeadingUp", ref minimapHeadingUp, scale);
                    break;
            }
            if (dropdown.width > 0)
                DrawSettingsChoices(dropdown, scale);
            GUI.EndScrollView();
        }

        private Rect SettingRow(ref Rect row, string caption, float scale)
        {
            float controlWidth = Mathf.Min(190 * scale, row.width * .46f);
            GUI.Label(new Rect(row.x, row.y, row.width - controlWidth - 6 * scale, row.height),
                caption, settingsLabelStyle);
            Fill(new Rect(row.x, row.yMax - 1, row.width, 1), SettingsLine);
            var area = new Rect(row.xMax - controlWidth, row.y + 6 * scale, controlWidth, row.height - 12 * scale);
            row.y += row.height;
            return area;
        }

        private bool SettingSlider(ref Rect row, string caption, string preference, ref float value,
            float minimum, float maximum, float scale, string unit = null, bool persist = true)
        {
            Rect area = SettingRow(ref row, caption, scale);
            float valueWidth = 53 * scale;
            string display = unit == null ? $"{Mathf.RoundToInt(value * 100)}%" : $"{value:0.#}{unit}";
            GUI.Label(new Rect(area.xMax - valueWidth + 7 * scale, area.y, valueWidth, area.height), display, settingsLabelStyle);
            bool previous = GUI.enabled;
            GUI.enabled &= settingsDropdown == null;
            var slider = new Rect(area.x, area.center.y - 8 * scale, Mathf.Max(20, area.width - valueWidth), 16 * scale);
            float next = GUI.HorizontalSlider(slider, value, minimum, maximum, GUIStyle.none, settingsSliderThumb);
            GUI.enabled = previous;
            float fill = Mathf.Lerp(4 * scale, slider.width - 4 * scale, Mathf.InverseLerp(minimum, maximum, next));
            Rect track = new Rect(slider.x, area.center.y - 2 * scale, slider.width, 4 * scale);
            DeskRound(track, SettingsLine, 2 * scale, 0);
            track.width = fill;
            DeskRound(track, SettingsGold, 2 * scale, 0);
            DeskRound(new Rect(slider.x + fill - 4 * scale, area.center.y - 4 * scale, 8 * scale, 8 * scale),
                SettingsGold, 4 * scale, 0);
            if (Mathf.Approximately(value, next))
                return false;
            value = next;
            if (persist) draftNumbers[preference] = next;
            return true;
        }

        private bool SettingToggle(ref Rect row, string caption, ref bool value, float scale)
        {
            Rect area = SettingRow(ref row, caption, scale);
            Rect track = new Rect(area.x, area.center.y - 9 * scale, 33 * scale, 18 * scale);
            DeskRound(track, value ? SettingsActive : SettingsLine, 9 * scale, 0);
            float x = value ? track.xMax - 16 * scale : track.x + 2 * scale;
            DeskRound(new Rect(x, track.y + 2 * scale, 14 * scale, 14 * scale), value ? SettingsGold : Color.white, 7 * scale, 0);
            GUI.Label(new Rect(track.xMax + 7 * scale, area.y, area.width - track.width - 7 * scale, area.height),
                value ? "On" : "Off", settingsLabelStyle);
            if (settingsDropdown != null || !GUI.Button(area, GUIContent.none, GUIStyle.none))
                return false;
            value = !value;
            return true;
        }

        private Rect SettingChoice(ref Rect row, string caption, string[] options, int value, float scale)
        {
            Rect area = SettingRow(ref row, caption, scale);
            if (SettingsButton(area, options[value] + "  ˅", settingsDropdown == caption))
                settingsDropdown = settingsDropdown == caption ? null : caption;
            return settingsDropdown == caption ? area : default;
        }

        private void DrawSettingsChoices(Rect area, float scale)
        {
            bool camera = settingsTab == 0;
            string[] options = camera ? CameraModes : GraphicsModes;
            area.y += area.height + 2 * scale;
            Fill(new Rect(area.x - 1, area.y - 1, area.width + 2, area.height * options.Length + 2), SettingsGold);
            for (int i = 0; i < options.Length; i++)
            {
                int selected = camera ? (firstPerson ? 1 : 0) : graphicsQuality;
                if (SettingsButton(area, options[i], selected == i))
                {
                    if (camera)
                    {
                        firstPerson = i == 1;
                        draftChoices[CameraPreference] = i;
                    }
                    else
                    {
                        graphicsQuality = i;
                        draftChoices[QualityPreference] = i;
                        ApplyGraphicsQuality();
                    }
                    settingsDropdown = null;
                }
                area.y += area.height;
            }
        }

        private void PrepareSettingsStyles(float scale)
        {
            settingsLabelStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };
            settingsTitleStyle ??= new GUIStyle(settingsLabelStyle) { fontStyle = FontStyle.Bold };
            settingsValueStyle ??= new GUIStyle(settingsLabelStyle) { fontStyle = FontStyle.Bold };
            settingsButtonStyle ??= new GUIStyle(settingsLabelStyle) { alignment = TextAnchor.MiddleCenter };
            settingsSliderThumb ??= new GUIStyle(GUIStyle.none);
            settingsSliderThumb.fixedWidth = settingsSliderThumb.fixedHeight = 12 * scale;
            settingsTitleStyle.fontSize = Mathf.RoundToInt(32 * scale);
            settingsValueStyle.fontSize = Mathf.RoundToInt(17 * scale);
            settingsButtonStyle.fontSize = settingsLabelStyle.fontSize = Mathf.RoundToInt((largeText ? 16 : 14) * scale);
            settingsLabelStyle.normal.textColor = new Color32(221, 229, 221, 255);
            settingsButtonStyle.normal.textColor = new Color32(244, 247, 239, 255);
            settingsTitleStyle.normal.textColor = new Color32(244, 247, 239, 255);
            settingsValueStyle.normal.textColor = SettingsGold;
        }

        private bool SettingsButton(Rect rect, string text, bool selected = false, bool primary = false)
        {
            Color surface = primary ? SettingsGold : selected ? SettingsActive : rect.Contains(Event.current.mousePosition) ? SettingsLine : SettingsNav;
            DeskRound(rect, surface, 5, 0);
            settingsButtonStyle.normal.textColor = primary ? SettingsBackground : selected ? SettingsGold : new Color32(244, 247, 239, 255);
            return GUI.Button(rect, text, settingsButtonStyle);
        }

        private void DrawPause(Rect screen, float scale)
        {
            PrepareSettingsStyles(scale);
            float fade = Mathf.SmoothStep(0, 1, Mathf.Clamp01((Time.unscaledTime - pauseOpenedAt) / .18f));
            Fill(screen, new Color(.03f, .05f, .04f, .74f * fade));
            float width = Mathf.Min(370 * scale, screen.width - 24 * scale);
            float height = Mathf.Min(344 * scale, screen.height - 24 * scale);
            var panel = new Rect((screen.width - width) / 2, (screen.height - height) / 2, width, height);
            DeskRound(panel, SettingsBackground, 10 * scale, 0);
            float pad = 20 * scale;
            var heading = new Rect(panel.x + pad, panel.y + 12 * scale, width - 2 * pad, 42 * scale);
            GUI.Label(heading, confirmReset ? "Reset campaign?" : confirmExit ? "Save and exit?" : "Paused", settingsTitleStyle);
            float rowHeight = Mathf.Min(40 * scale, (height - 84 * scale) / 6);
            var row = new Rect(heading.x, heading.yMax + 6 * scale, heading.width, rowHeight);
            if (confirmReset || confirmExit)
            {
                GUI.Label(row, confirmReset ? "This replaces all single-player progress." : "Your current progress will be saved.", settingsLabelStyle);
                if (Action("Cancel")) confirmReset = confirmExit = false;
                if (Action(confirmReset ? "Reset and start new game" : "Save and exit", true))
                {
                    if (confirmReset)
                    {
                        campaign = CountyPortfolio.ResetCampaign();
                        sessionEnded = false;
                        PlayerPrefs.Save();
                        PropertyTravelManager.Visit(PropertyId.RoadsideMotel);
                    }
                    else
                        EndPlaySession();
                }
                return;
            }

            row.y -= rowHeight + 4 * scale;
            if (Action("Resume game", true)) SetPauseVisible(false);
            if (Action("Settings")) SetSettingsVisible(true);
            if (Action("Save game"))
            {
                if (lan != null) SaveLanMotel();
                else
                {
                    CheckpointFleet();
                    Campaign.Save();
                }
                PlayerPrefs.Save();
                pauseStatus = "Game saved";
            }
            if (Action("Save and exit")) confirmExit = true;
            if (lan == null && Action("Reset campaign")) confirmReset = true;
            GUI.Label(row, pauseStatus ?? "", settingsLabelStyle);

            bool Action(string label, bool primary = false)
            {
                row.y += rowHeight + 4 * scale;
                return SettingsButton(row, label, primary: primary);
            }
        }
    }
}
