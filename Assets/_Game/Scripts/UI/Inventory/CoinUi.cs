using _Game.Scripts.Base.Manager;
using TMPro;
using UnityEngine;

namespace _Game.Scripts.UI.Inventory
{
    public class CoinUi : MonoBehaviour
    {
        [SerializeField] private TMP_Text coinAmount;

        private void OnEnable()
        {
            App.UserManager.ResourceData.Coins.OnAmountUpdated += OnAmountUpdated;
        }

        private void OnDisable()
        {
            var userManager = App.UserManager;
            if (userManager != null)
            {
                userManager.ResourceData.Coins.OnAmountUpdated -= OnAmountUpdated;
            }
        }

        public void Initialize()
        {
            OnAmountUpdated(App.UserManager.ResourceData.Coins.Amount);
        }

        private void OnAmountUpdated(int amount)
        {
            coinAmount.text = amount.ToString();
        }
    }
}
