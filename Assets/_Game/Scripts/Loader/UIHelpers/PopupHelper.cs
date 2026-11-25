using _Game.Scripts.Base.Popup;
using _Game.Scripts.UI;
using DG.Tweening;
using UnityEngine.UI;

namespace _Game.Scripts.Loader.UIHelpers
{
    public class PopupHelper
    {
        private const float BackgroundAlpha = 0.75f;
        private const float BackgroundFadeDuration = 0.1f;

        private BaseUi ui;
        private Button backgroundButton;
        private int visiblePopupCount;

        public void Setup(BaseUi newUi)
        {
            ui = newUi;
            visiblePopupCount = 0;
            ui.popupBackground.gameObject.SetActive(false);
            backgroundButton = ui.popupBackground.GetComponent<Button>();
            backgroundButton.onClick.RemoveAllListeners();
            backgroundButton.onClick.AddListener(HandleBackgroundClicked);
        }

        public void HandlePopupShown()
        {
            visiblePopupCount++;
            if (visiblePopupCount > 1)
            {
                return;
            }

            var background = ui.popupBackground;
            background.DOKill();
            background.gameObject.SetActive(true);
            background.transform.SetAsLastSibling();
            var color = background.color;
            color.a = 0f;
            background.color = color;
            background.DOFade(BackgroundAlpha, BackgroundFadeDuration);
        }

        public void HandlePopupHidden()
        {
            visiblePopupCount--;
            if (visiblePopupCount > 0)
            {
                return;
            }

            visiblePopupCount = 0;
            var background = ui.popupBackground;
            background.DOKill();
            background.DOFade(0f, BackgroundFadeDuration).OnComplete(DisableBackground);
        }

        public BasePopup GetTopVisiblePopup()
        {
            BasePopup topPopup = null;
            var popups = ui.popups;
            for (var i = 0; i < popups.Length; i++)
            {
                var popup = popups[i];
                if (popup.IsShown && !popup.IsHiding && (topPopup == null || popup.transform.GetSiblingIndex() > topPopup.transform.GetSiblingIndex()))
                {
                    topPopup = popup;
                }
            }

            return topPopup;
        }

        private void HandleBackgroundClicked()
        {
            var popup = GetTopVisiblePopup();
            if (popup != null && popup.EnableCloseWithBackground)
            {
                popup.OnClickCloseButton();
            }
        }

        private void DisableBackground()
        {
            if (ui != null && visiblePopupCount == 0)
            {
                ui.popupBackground.gameObject.SetActive(false);
            }
        }
    }
}
