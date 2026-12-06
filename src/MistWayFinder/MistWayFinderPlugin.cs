using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

namespace MistWayFinder
{
    /// <summary>
    /// Points at the correct exit(s) of The Mist maze, so the Needolin is not needed
    /// to make the moths show the way. The answer comes from the game's MazeController
    /// (see <see cref="GameBridge"/>), which picks the correct doors when a room loads.
    /// </summary>
    /// <remarks>
    /// This class must not mention any game type (MazeController, HeroController, ...)
    /// in its fields or signatures. If a game update removes one of them, only the
    /// <see cref="GameBridge"/> calls fail, and the plugin can catch that and switch
    /// itself off instead of failing to load or throwing every frame.
    /// </remarks>
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class MistWayFinderPlugin : BaseUnityPlugin
    {
        private const float RefreshInterval = 0.25f;
        private const float EdgeMargin = 48f;

        private ConfigEntry<bool> _enabled;
        private ConfigEntry<bool> _showStatus;
        private ConfigEntry<bool> _hideWhenNotPlaying;
        private ConfigEntry<KeyboardShortcut> _toggleKey;

        private readonly List<Transform> _correctDoors = new List<Transform>();
        private bool _inMaze;
        private int _correctDoorsLeft;
        private bool _gameplayActive;
        private float _nextRefresh;

        private bool _keyInputBroken;
        private bool _apiBroken;
        private bool _runtimeErrorLogged;

        private GUIStyle _markerStyle;
        private GUIStyle _shadowStyle;
        private GUIStyle _statusStyle;

        private void Awake()
        {
            _enabled = Config.Bind("General", "Enabled", true, "Show the way out in The Mist.");
            _showStatus = Config.Bind("General", "ShowStatus", true, "Show a status line with how many correct doors are left.");
            _hideWhenNotPlaying = Config.Bind("General", "HideWhenNotPlaying", true,
                "Hide the markers while the game is paused, changing rooms, in a cutscene, " +
                "or while your controls are locked (map, inventory, dialogue).");
            _toggleKey = Config.Bind("General", "ToggleKey", new KeyboardShortcut(KeyCode.F8), "Key that turns the guide on and off.");
            Logger.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded.");
        }

        private void Update()
        {
            HandleToggleKey();

            if (_apiBroken || !_enabled.Value)
                return;

            try
            {
                _gameplayActive = !_hideWhenNotPlaying.Value || GameBridge.IsGameplayActive();

                if (Time.unscaledTime >= _nextRefresh)
                {
                    _nextRefresh = Time.unscaledTime + RefreshInterval;
                    _inMaze = GameBridge.TryReadMaze(_correctDoors, out _correctDoorsLeft);
                }

                _runtimeErrorLogged = false;
            }
            catch (Exception e) when (IsApiMismatch(e))
            {
                _apiBroken = true;
                ClearState();
                Logger.LogError(
                    "The game's maze code has changed (probably a game update), so the guide is now off. " +
                    $"Check for a newer version of {MyPluginInfo.PLUGIN_NAME}. Details: {e.GetType().Name}: {e.Message}");
            }
            catch (Exception e)
            {
                ClearState();
                if (!_runtimeErrorLogged)
                {
                    _runtimeErrorLogged = true;
                    Logger.LogWarning($"Could not read the maze state, will keep trying: {e}");
                }
            }
        }

        private static bool IsApiMismatch(Exception e)
        {
            return e is MissingMemberException // MissingMethodException, MissingFieldException
                || e is TypeLoadException
                || e is System.IO.FileNotFoundException;
        }

        private void ClearState()
        {
            _inMaze = false;
            _gameplayActive = false;
            _correctDoors.Clear();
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
                    if (!_enabled.Value)
                        ClearState();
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

        private void OnGUI()
        {
            if (!_enabled.Value || _apiBroken || !_inMaze || !_gameplayActive)
                return;

            EnsureStyles();

            if (_showStatus.Value)
            {
                string status = $"The Mist  |  correct doors left: {_correctDoorsLeft}";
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
            GUI.Label(new Rect(rect.x + 2, rect.y + 2, rect.width, rect.height), text, _shadowStyle);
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

            _shadowStyle = new GUIStyle(_markerStyle);
            _shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.8f);

            _statusStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 18,
                fontStyle = FontStyle.Bold,
            };
            _statusStyle.normal.textColor = Color.white;
        }
    }
}
