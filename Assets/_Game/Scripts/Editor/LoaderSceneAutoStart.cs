using _Game.Scripts.Loader.Managers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace _Game.Scripts.Editor
{
    [InitializeOnLoad]
    public static class LoaderSceneAutoStart
    {
        private const string LoaderScenePath = "Assets/_Game/Scenes/Loader.unity";

        static LoaderSceneAutoStart()
        {
            EditorApplication.delayCall += AssignStartScene;
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void AssignStartScene()
        {
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(LoaderScenePath);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.ExitingEditMode)
            {
                return;
            }

            AssignStartScene();
            SessionState.SetString(LoaderManager.EditorStartSceneKey, SceneManager.GetActiveScene().name);
        }
    }
}
