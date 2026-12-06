using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace MistWayFinder
{
    /// <summary>
    /// The only place that touches Silksong's own types. Every method is NoInlining so a
    /// missing game type or member fails when that method is called (and can be caught),
    /// not when the plugin class itself loads.
    /// </summary>
    internal static class GameBridge
    {
        /// <summary>
        /// Fills <paramref name="doors"/> with the correct exits of the current maze room.
        /// Returns false when the player isn't in a maze room or the doors aren't linked yet.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool TryReadMaze(List<Transform> doors, out int correctDoorsLeft)
        {
            doors.Clear();
            correctDoorsLeft = 0;

            MazeController maze = MazeController.NewestInstance;
            if (maze == null || !maze.isActiveAndEnabled || !maze.IsDoorLinkComplete)
                return false;

            foreach (TransitionPoint door in maze.EnumerateCorrectDoors())
            {
                if (door != null)
                    doors.Add(door.transform);
            }
            correctDoorsLeft = maze.CorrectDoorsLeft;
            return true;
        }

        /// <summary>
        /// True while the player is actually playing: not paused, not changing rooms,
        /// not in a cutscene, and with controls not locked. The game locks controls while
        /// the map, the inventory or a dialogue is open, so this also covers those.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        public static bool IsGameplayActive()
        {
            GameManager gm = GameManager.SilentInstance;
            if (gm == null || gm.isPaused || gm.IsInSceneTransition || gm.GameState != GlobalEnums.GameState.PLAYING)
                return false;

            HeroController hero = HeroController.SilentInstance;
            if (hero == null || hero.controlReqlinquished || !hero.acceptingInput)
                return false;

            HeroControllerStates state = hero.cState;
            return state == null || (!state.transitioning && !state.dead);
        }
    }
}
