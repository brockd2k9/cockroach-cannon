using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CockroachCannon.EditorTools
{
    /// <summary>Convenience menu: Tools > Cockroach Cannon.</summary>
    public static class CockroachCannonMenu
    {
        const string MainScene = "Assets/Scenes/Main.unity";

        [MenuItem("Tools/Cockroach Cannon/Open Main Scene", priority = 0)]
        static void OpenMain()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(MainScene);
        }

        [MenuItem("Tools/Cockroach Cannon/Play From Main Scene", priority = 1)]
        static void PlayMain()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(MainScene);
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Tools/Cockroach Cannon/Reset Saved Progress", priority = 20)]
        static void ResetSave()
        {
            SaveManager.KeyPrefix = SaveManager.DefaultPrefix;
            SaveManager.DeleteAll();
            Debug.Log("[Cockroach Cannon] Saved progress and settings cleared.");
        }
    }
}
