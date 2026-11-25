using _Game.Scripts.Base;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Base.Popup;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.UI.Popups
{
    public class PausePopup : CenterPopup
    {
        [SerializeField] private UIButton resumeButton;
        [SerializeField] private UIButton restartButton;
        [SerializeField] private UIButton homeButton;

        protected override void Awake()
        {
            base.Awake();
            resumeButton.onClick.AddListener(OnClickCloseButton);
            restartButton.onClick.AddListener(OnClickRestart);
            homeButton.onClick.AddListener(OnClickHome);
        }

        private void OnClickRestart()
        {
            RestartAsync().Forget();
        }

        private async UniTaskVoid RestartAsync()
        {
            await Hide();
            App.GameManager.StartLevel();
        }

        private void OnClickHome()
        {
            App.LoaderManager.LoadScene(App.MainScene).Forget();
        }
    }
}
