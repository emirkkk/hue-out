using _Game.Scripts.Base.Command;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Managers;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.Base.Popup
{
    [RequireComponent(typeof(CanvasGroup))]
    public abstract class BasePopup : MonoBehaviour
    {
        [SerializeField] protected RectTransform popup;
        [SerializeField] protected UIButton closeButton;
        [SerializeField] private bool enableCloseWithBackground = true;

        private string lockTrigger;
        private GameManager lockedGameManager;
        private PopupCommand command;

        protected CanvasGroup canvasGroup;

        public bool IsShown { get; private set; }
        public bool IsHiding { get; private set; }
        public bool EnableCloseWithBackground => enableCloseWithBackground;

        protected abstract UniTask PlayShowAnimation();
        protected abstract UniTask PlayHideAnimation();

        protected virtual void Awake()
        {
            lockTrigger = $"Popup.{name}";
            canvasGroup = GetComponent<CanvasGroup>();
            SetInteractable(false);
            canvasGroup.alpha = 0f;

            if (closeButton != null)
            {
                closeButton.onClick.AddListener(OnClickCloseButton);
            }
        }

        public virtual void OnClickCloseButton()
        {
            Hide().Forget();
        }

        public void SetCommand(PopupCommand popupCommand)
        {
            command = popupCommand;
        }

        public virtual async UniTask Show()
        {
            if (IsShown)
            {
                return;
            }

            gameObject.SetActive(true);
            IsShown = true;
            LockGameplay();
            App.UIManager.NotifyPopupShown(this);
            SetInteractable(true);
            await PlayShowAnimation();
        }

        public virtual async UniTask Hide()
        {
            if (!IsShown || IsHiding)
            {
                return;
            }

            IsHiding = true;
            SetInteractable(false);
            App.UIManager.NotifyPopupHidden();
            await PlayHideAnimation();
            ReleaseGameplayLock();
            IsHiding = false;
            IsShown = false;
            gameObject.SetActive(false);
            CompleteCommand();
        }

        private void CompleteCommand()
        {
            var finishedCommand = command;
            command = null;
            finishedCommand?.Complete();
        }

        private void SetInteractable(bool isInteractable)
        {
            canvasGroup.interactable = isInteractable;
            canvasGroup.blocksRaycasts = isInteractable;
        }

        private void LockGameplay()
        {
            lockedGameManager = App.GameManager;
            lockedGameManager?.Stop(lockTrigger);
        }

        private void ReleaseGameplayLock()
        {
            if (lockedGameManager == null)
            {
                return;
            }

            lockedGameManager.Play(lockTrigger);
            lockedGameManager = null;
        }
    }
}
