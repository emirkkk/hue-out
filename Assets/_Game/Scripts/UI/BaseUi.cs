using _Game.Scripts.Base.Popup;
using _Game.Scripts.UI.Inventory;
using UnityEngine;
using UnityEngine.UI;

namespace _Game.Scripts.UI
{
    public abstract class BaseUi : MonoBehaviour
    {
        public Image popupBackground;
        public BasePopup[] popups;
        public CoinUi coinUi;

        public virtual void Initialize()
        {
            coinUi.Initialize();
        }

        public T GetPopup<T>() where T : BasePopup
        {
            for (var i = 0; i < popups.Length; i++)
            {
                if (popups[i] is T popup)
                {
                    return popup;
                }
            }

            return null;
        }
    }
}
