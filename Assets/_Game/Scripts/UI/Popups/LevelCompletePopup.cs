using _Game.Scripts.Base;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Base.Popup;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace _Game.Scripts.UI.Popups
{
    public class LevelCompletePopup : CenterPopup
    {
        [SerializeField] private TMP_Text rewardText;
        [SerializeField] private UIButton continueButton;
        [SerializeField] private UIButton homeButton;

        protected override void Awake()
        {
            base.Awake();
            continueButton.onClick.AddListener(OnClickContinue);
            homeButton.onClick.AddListener(OnClickHome);
        }

        public void Setup(int coinReward)
        {
            rewardText.text = $"+{coinReward}";
        }

        private void OnClickContinue()
        {
            ContinueAsync().Forget();
        }

        private async UniTaskVoid ContinueAsync()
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
