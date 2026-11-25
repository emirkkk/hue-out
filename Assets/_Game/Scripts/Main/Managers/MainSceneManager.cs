using System;
using _Game.Scripts.Base.Manager;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Main.Managers
{
    public class MainSceneManager : IManager
    {
        public MainSceneManagerController controller;

        public event Action OnEnabled;
        public event Action OnDisabled;

        public bool IsEnabled { get; private set; }

        public UniTask Initialize()
        {
            return UniTask.CompletedTask;
        }

        public void Enable(MainSceneManagerController managerController)
        {
            controller = managerController;
            IsEnabled = true;
            Log.D("Main scene manager enabled", LogTags.App);
            OnEnabled?.Invoke();
        }

        public void Disable()
        {
            Log.D("Main scene manager disabled", LogTags.App);
            OnDisabled?.Invoke();
            IsEnabled = false;
            controller = null;
        }
    }
}
