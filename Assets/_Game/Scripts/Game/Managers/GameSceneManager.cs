using System;
using _Game.Scripts.Base.Manager;
using Cysharp.Threading.Tasks;
using DG.Tweening;

namespace _Game.Scripts.Game.Managers
{
    public class GameSceneManager : IManager
    {
        public GameSceneManagerController controller;

        public event Action OnEnabled;
        public event Action OnDisabled;

        public bool IsEnabled { get; private set; }

        public UniTask Initialize()
        {
            return UniTask.CompletedTask;
        }

        public void Enable(GameSceneManagerController managerController)
        {
            controller = managerController;
            IsEnabled = true;
            Log.D("Game scene manager enabled", LogTags.Game);
            OnEnabled?.Invoke();
        }

        public void Disable()
        {
            Log.D("Game scene manager disabled", LogTags.Game);
            DOTween.KillAll();
            OnDisabled?.Invoke();
            IsEnabled = false;
            controller = null;
        }
    }
}
