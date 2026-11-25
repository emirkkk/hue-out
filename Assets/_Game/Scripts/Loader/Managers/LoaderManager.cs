using System;
using _Game.Scripts.Base.Command;
using _Game.Scripts.Base.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace _Game.Scripts.Loader.Managers
{
    public class LoaderManager : IManager
    {
#if UNITY_EDITOR
        public const string EditorStartSceneKey = "Loader.EditorStartScene";
#endif

        public static bool IsSceneChanging { get; private set; }

        public event Action<string> OnSceneLoadStarted;

        public UniTask Initialize()
        {
            return UniTask.CompletedTask;
        }

        public void LoadInitialScene()
        {
            LoadScene(GetInitialScene()).Forget();
        }

        private static string GetInitialScene()
        {
#if UNITY_EDITOR
            if (SessionState.GetString(EditorStartSceneKey, string.Empty) == App.GameScene)
            {
                return App.GameScene;
            }
#endif
            return App.MainScene;
        }

        public async UniTask LoadScene(string sceneName)
        {
            if (IsSceneChanging)
            {
                Log.W($"Scene load ignored, another load is in progress. scene={sceneName}", LogTags.Loader);
                return;
            }

            Log.D($"Loading scene {sceneName}", LogTags.Loader);
            IsSceneChanging = true;
            CommandManager.Reset();
            OnSceneLoadStarted?.Invoke(sceneName);

            try
            {
                await SceneManager.LoadSceneAsync(sceneName).ToUniTask();
            }
            finally
            {
                IsSceneChanging = false;
            }
        }
    }
}
