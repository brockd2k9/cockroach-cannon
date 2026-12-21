using UnityEngine;

namespace CockroachCannon
{
    /// <summary>
    /// Safety net: if the active scene has no GameManager (e.g. you pressed Play in an empty scene),
    /// one is created automatically so the game always boots. The shipped Main scene already contains one.
    /// </summary>
    public static class GameBootstrap
    {
        /// <summary>Set to false (e.g. from an editor script) to stop auto-creation.</summary>
        public static bool AutoCreate = true;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void EnsureGame()
        {
            if (!AutoCreate || GameManager.Instance != null) return;
            new GameObject("Game").AddComponent<GameManager>();
        }
    }
}
