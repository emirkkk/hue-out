using System.Collections.Generic;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.View;
using _Game.Scripts.Game.Managers;
using _Game.Scripts.Game.UI;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.Game
{
    public class GameSceneManagerController : MonoBehaviour
    {
        public GameUi gameUi;

        [SerializeField] private BoardView boardView;
        [SerializeField] private BoardCameraFitter cameraFitter;

        private readonly List<IManager> managerList = new(2);

        private void Awake()
        {
            RegisterManagers();
            App.GameManager.OnLevelStarted += HandleLevelStarted;
        }

        private void Start()
        {
            App.GameSceneManager.Enable(this);
        }

        private void RegisterManagers()
        {
            managerList.Add(new GameManager());
            for (var i = 0; i < managerList.Count; i++)
            {
                ManagerLocator.Register(managerList[i]);
            }

            ManagerLocator.InitializeList(managerList).Forget();
        }

        private void HandleLevelStarted(IReadOnlyLevelSession session)
        {
            boardView.Bind(session);
            cameraFitter.Fit(boardView.Bounds);
            gameUi.Bind(session);
        }

        private void OnDestroy()
        {
            var gameManager = App.GameManager;
            if (gameManager != null)
            {
                gameManager.OnLevelStarted -= HandleLevelStarted;
            }

            App.GameSceneManager?.Disable();
            for (var i = 0; i < managerList.Count; i++)
            {
                ManagerLocator.UnRegister(managerList[i]);
            }
        }
    }
}
