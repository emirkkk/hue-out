using System;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Level;
using Cysharp.Threading.Tasks;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace _Game.Scripts.Loader.Managers
{
    public class LevelManager : IManager
    {
        private const string CatalogResourcePath = "LevelCatalog";

        private LevelCatalog catalog;

#if UNITY_EDITOR
        public const string EditorPlayLevelKey = "LevelEditor.PlayLevelPath";

        private LevelData editorLevel;
#endif

        public event Action OnCurrentLevelChanged;

        public int CurrentLevelIndex => App.PersistenceManager.Progress.CurrentLevelIndex;
        public int CurrentLevelNumber => CurrentLevelIndex + 1;

        public LevelData CurrentLevel
        {
            get
            {
#if UNITY_EDITOR
                if (editorLevel != null)
                {
                    return editorLevel;
                }
#endif
                return catalog != null ? catalog.GetLevel(CurrentLevelIndex) : null;
            }
        }

        public bool HasCurrentLevel => CurrentLevel != null;

        public void CompleteCurrentLevel()
        {
#if UNITY_EDITOR
            if (editorLevel != null)
            {
                return;
            }
#endif
            SetCurrentLevelIndex(CurrentLevelIndex + 1);
        }

        public void SelectLevel(int index)
        {
#if UNITY_EDITOR
            editorLevel = null;
#endif
            SetCurrentLevelIndex(index);
        }

        private void SetCurrentLevelIndex(int index)
        {
            App.PersistenceManager.Progress.CurrentLevelIndex = Mathf.Max(0, index);
            OnCurrentLevelChanged?.Invoke();
        }

        public UniTask Initialize()
        {
            catalog = Resources.Load<LevelCatalog>(CatalogResourcePath);
#if UNITY_EDITOR
            var editorLevelPath = SessionState.GetString(EditorPlayLevelKey, string.Empty);
            if (!string.IsNullOrEmpty(editorLevelPath))
            {
                editorLevel = AssetDatabase.LoadAssetAtPath<LevelData>(editorLevelPath);
            }
#endif
            return UniTask.CompletedTask;
        }
    }
}
