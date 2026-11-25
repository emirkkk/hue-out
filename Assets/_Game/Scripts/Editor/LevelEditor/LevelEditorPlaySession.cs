using _Game.Scripts.Loader.Managers;
using UnityEditor;

namespace _Game.Scripts.Editor.LevelEditor
{
    [InitializeOnLoad]
    public static class LevelEditorPlaySession
    {
        static LevelEditorPlaySession()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        public static void Begin(string levelPath)
        {
            SessionState.SetString(LevelManager.EditorPlayLevelKey, levelPath);
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(LevelManager.EditorPlayLevelKey);
            }
        }
    }
}
