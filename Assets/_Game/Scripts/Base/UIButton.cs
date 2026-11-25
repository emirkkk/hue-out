using _Game.Scripts.Base.Manager;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace _Game.Scripts.Base
{
    public class UIButton : Button
    {
        [SerializeField] private float scalePercentage = 0.92f;
        [SerializeField] private float scaleDuration = 0.08f;
        [SerializeField] private bool vibrate = true;

        private Vector3 initialScale = Vector3.one;

        protected override void OnEnable()
        {
            base.OnEnable();
            initialScale = transform.localScale;
            transition = Transition.None;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            transform.DOKill();
            transform.localScale = initialScale;
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            base.OnPointerDown(eventData);
            if (IsInteractable())
            {
                Animate(true);
            }
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            if (IsInteractable())
            {
                Animate(false);
            }
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (IsInteractable() && vibrate)
            {
                App.VibrationManager?.Light();
            }

            base.OnPointerClick(eventData);
        }

        private void Animate(bool isPressed)
        {
            transform.DOKill();
            var targetScale = isPressed ? initialScale * scalePercentage : initialScale;
            transform.DOScale(targetScale, scaleDuration).SetEase(isPressed ? Ease.InSine : Ease.OutSine);
        }
    }
}
