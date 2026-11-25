using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace _Game.Scripts.Base.Popup
{
    public class CenterPopup : BasePopup
    {
        private const float FadeDuration = 0.08f;
        private const float OvershootDuration = 0.12f;
        private const float SettleDuration = 0.1f;

        protected override async UniTask PlayShowAnimation()
        {
            popup.DOKill();
            canvasGroup.DOKill();
            canvasGroup.DOFade(1f, FadeDuration);
            popup.localScale = Vector3.one * 0.9f;
            await popup.DOScale(Vector3.one * 1.03f, OvershootDuration).SetEase(Ease.OutQuad).AsyncWaitForCompletion();
            await popup.DOScale(Vector3.one, SettleDuration).SetEase(Ease.InOutQuad).AsyncWaitForCompletion();
        }

        protected override async UniTask PlayHideAnimation()
        {
            popup.DOKill();
            canvasGroup.DOKill();
            popup.DOScale(Vector3.one * 0.95f, FadeDuration).SetEase(Ease.InQuad);
            await canvasGroup.DOFade(0f, FadeDuration).AsyncWaitForCompletion();
        }

        private void OnDestroy()
        {
            popup.DOKill();
            canvasGroup.DOKill();
        }
    }
}
