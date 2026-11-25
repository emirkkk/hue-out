using _Game.Scripts.Base.Command;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Base.Popup;
using _Game.Scripts.Loader.UIHelpers;
using _Game.Scripts.UI;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Loader.Managers
{
    public class UIManager : IManager
    {
        private readonly PopupHelper popupHelper = new();

        public BaseUi ui;

        public bool IsMainScene { get; private set; }
        public bool IsGameScene { get; private set; }

        public UniTask Initialize()
        {
            App.MainSceneManager.OnEnabled += SetMainScene;
            App.GameSceneManager.OnEnabled += SetGameScene;
            return UniTask.CompletedTask;
        }

        private void SetMainScene()
        {
            IsMainScene = true;
            IsGameScene = false;
            SetupUi(App.MainSceneManager.controller.mainUi);
        }

        private void SetGameScene()
        {
            IsMainScene = false;
            IsGameScene = true;
            SetupUi(App.GameSceneManager.controller.gameUi);
        }

        private void SetupUi(BaseUi sceneUi)
        {
            ui = sceneUi;
            popupHelper.Setup(ui);
            ui.Initialize();
        }

        public T ShowPopup<T>() where T : BasePopup
        {
            var popup = ui.GetPopup<T>();
            if (!popup.IsShown && !CommandManager.ContainsPopup(popup))
            {
                CommandManager.Add(new PopupCommand(popup));
            }

            return popup;
        }

        public void NotifyPopupShown(BasePopup popup)
        {
            popupHelper.HandlePopupShown();
            popup.transform.SetAsLastSibling();
        }

        public void NotifyPopupHidden()
        {
            popupHelper.HandlePopupHidden();
        }
    }
}
