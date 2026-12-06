using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace MistWayFinder
{
    /// <summary>
    /// Points at the correct exit(s) of The Mist maze, so the Needolin is not needed
    /// to make the moths show the way. Reads the answer straight from the game's
    /// <see cref="MazeController"/>, which picks the correct doors when a room loads.
    /// </summary>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class MistWayFinderPlugin : BaseUnityPlugin
    {
        private const float RefreshInterval = 0.25f;
        private const float EdgeMargin = 48f;

        private ConfigEntry<bool> _enabled;
        private ConfigEntry<bool> _showStatus;
        private ConfigEntry<KeyboardShortcut> _toggleKey;

        private readonly List<Transform> _correctDoors = new List<Transform>();
        private MazeController _maze;
        private float _nextRefresh;
        private bool _keyInputBroken;
        private GUIStyle _markerStyle;
        private GUIStyle _statusStyle;

        private void Awake()
        {
            _enabled = Config.Bind("General", "Enabled", true, "Show the way out in The Mist.");
            _showStatus = Config.Bind("General", "ShowStatus", true, "Show a status line with how many correct doors are left.");
            _toggleKey = Config.Bind("General", "ToggleKey", new KeyboardShortcut(KeyCode.F8), "Key that turns the guide on and off.");
            Logger.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded.");
        }

        private void Update()
        {
            HandleToggleKey();

            if (Time.unscaledTime < _nextRefresh)
                return;
            _nextRefresh = Time.unscaledTime + RefreshInterval;
            RefreshDoors();
        }

        private void HandleToggleKey()
        {
            if (_keyInputBroken)
                return;
            try
            {
                if (_toggleKey.Value.IsDown())
                {
                    _enabled.Value = !_enabled.Value;
                    Logger.LogInfo($"Guide {(_enabled.Value ? "on" : "off")}.");
                }
            }
            catch (Exception e)
            {
                // The legacy Input API can be unavailable; fall back to the config toggle only.
                _keyInputBroken = true;
                Logger.LogWarning($"Toggle key disabled, keyboard input not available: {e.Message}");
            }
        }

        private void RefreshDoors()
        {
            _correctDoors.Clear();
            _maze = null;

            MazeController maze = MazeController.NewestInstance;
            if (maze == null || !maze.isActiveAndEnabled || !maze.IsDoorLinkComplete)
                return;

            _maze = maze;
            foreach (TransitionPoint door in maze.EnumerateCorrectDoors())
            {
                if (door != null)
                    _correctDoors.Add(door.transform);
            }
        }

        private void OnGUI()
        {
            if (!_enabled.Value || _maze == null)
                return;

            EnsureStyles();

            if (_showStatus.Value)
            {
                string status = $"The Mist  |  correct doors left: {_maze.CorrectDoorsLeft}";
                GUI.Label(new Rect(16, 16, 600, 30), status, _statusStyle);
            }

            Camera cam = Camera.main;
            if (cam == null)
                return;

            foreach (Transform door in _correctDoors)
            {
                if (door != null)
                    DrawMarker(cam, door.position);
            }
        }

        private void DrawMarker(Camera cam, Vector3 worldPos)
        {
            Vector3 sp = cam.WorldToScreenPoint(worldPos);
            bool behind = sp.z < 0f;
            // GUI space has y pointing down.
            Vector2 gui = new Vector2(sp.x, Screen.height - sp.y);
            if (behind)
                gui = new Vector2(Screen.width - gui.x, Screen.height - gui.y);

            bool onScreen = !behind
                && gui.x >= 0 && gui.x <= Screen.width
                && gui.y >= 0 && gui.y <= Screen.height;

            string text;
            if (onScreen)
            {
                text = "EXIT\n▼";
                gui.y -= 40f;
            }
            else
            {
                Vector2 center = new Vector2(Screen.width / 2f, Screen.height / 2f);
                Vector2 dir = (gui - center).normalized;
                gui = ClampToEdge(center, dir);
                text = ArrowFor(dir) + " EXIT";
            }

            var rect = new Rect(gui.x - 80f, gui.y - 30f, 160f, 60f);
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, ShadowOf(_markerStyle));
            GUI.Label(rect, text, _markerStyle);
        }

        private static Vector2 ClampToEdge(Vector2 center, Vector2 dir)
        {
            float halfW = Screen.width / 2f - EdgeMargin;
            float halfH = Screen.height / 2f - EdgeMargin;
            float tx = Mathf.Abs(dir.x) > 1e-4f ? halfW / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 1e-4f ? halfH / Mathf.Abs(dir.y) : float.MaxValue;
            return center + dir * Mathf.Min(tx, ty);
        }

        private static string ArrowFor(Vector2 guiDir)
        {
            // guiDir.y > 0 means down on screen.
            float angle = Mathf.Atan2(-guiDir.y, guiDir.x) * Mathf.Rad2Deg;
            if (angle < 0f) angle += 360f;
            string[] arrows = { "→", "↗", "↑", "↖", "←", "↙", "↓", "↘" };
            int i = Mathf.RoundToInt(angle / 45f) % 8;
            return arrows[i];
        }

        private GUIStyle _shadowStyle;

        private GUIStyle ShadowOf(GUIStyle style)
        {
            if (_shadowStyle == null)
            {
                _shadowStyle = new GUIStyle(style);
                _shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
            }
            return _shadowStyle;
        }

        private void EnsureStyles()
        {
            if (_markerStyle != null)
                return;

            _markerStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 28,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
            };
            _markerStyle.normal.textColor = new Color(1f, 0.85f, 0.3f);

            _statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
            };
            _statusStyle.normal.textColor = Color.white;
        }
    }
}
