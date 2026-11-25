using _Game.Scripts.Base;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Base.Popup;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.UI.Popups
{
    public class FailPopup : CenterPopup
    {
        [SerializeField] private UIButton retryButton;
        [SerializeField] private UIButton homeButton;

        protected override void Awake()
        {
            base.Awake();
            retryButton.onClick.AddListener(OnClickRetry);
            homeButton.onClick.AddListener(OnClickHome);
        }

        private void OnClickRetry()
        {
            RetryAsync().Forget();
        }

        private async UniTaskVoid RetryAsync()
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
