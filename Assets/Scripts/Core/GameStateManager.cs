using System;
using UnityEngine;

namespace CockroachCannon
{
    public enum GameState
    {
        MainMenu,
        Aiming,
        Flying,
        Paused,
        GameOver
    }

    /// <summary>
    /// Pure state machine with an explicit transition table, so illegal transitions
    /// (double fire, double game over, ...) are rejected in one place.
    /// </summary>
    public sealed class GameStateManager
    {
        public GameState Current { get; private set; } = GameState.MainMenu;

        /// <summary>The state that was active when Paused was entered.</summary>
        public GameState StateBeforePause { get; private set; } = GameState.Aiming;

        /// <summary>(from, to)</summary>
        public event Action<GameState, GameState> Changed;

        public static bool IsValidTransition(GameState from, GameState to)
        {
            switch (from)
            {
                case GameState.MainMenu:
                    return to == GameState.Aiming;
                case GameState.Aiming:
                    return to == GameState.Flying || to == GameState.Paused || to == GameState.MainMenu;
                case GameState.Flying:
                    return to == GameState.Paused || to == GameState.GameOver;
                case GameState.Paused:
                    return to == GameState.Aiming || to == GameState.Flying || to == GameState.MainMenu;
                case GameState.GameOver:
                    return to == GameState.Aiming || to == GameState.MainMenu;
                default:
                    return false;
            }
        }

        public bool TryChange(GameState to)
        {
            if (to == Current) return false;
            if (!IsValidTransition(Current, to))
            {
                Debug.LogWarning($"[GameState] Rejected transition {Current} -> {to}");
                return false;
            }
            // Resuming must go back to whatever was paused.
            if (Current == GameState.Paused && (to == GameState.Flying || to == GameState.Aiming) && to != StateBeforePause)
            {
                // Paused -> Aiming is also used by Restart, which is always allowed.
                if (to == GameState.Flying)
                {
                    Debug.LogWarning("[GameState] Cannot resume into Flying: game was paused while aiming.");
                    return false;
                }
            }
            GameState from = Current;
            if (to == GameState.Paused) StateBeforePause = from;
            Current = to;
            Changed?.Invoke(from, to);
            return true;
        }

        /// <summary>Hard reset used when (re)starting a session; always fires Changed.</summary>
        public void Force(GameState to)
        {
            GameState from = Current;
            Current = to;
            Changed?.Invoke(from, to);
        }
    }
}
