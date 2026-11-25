using _Game.Scripts.Base.Popup;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Base.Command
{
    public class PopupCommand : BaseCommand
    {
        public BasePopup Popup { get; }

        public PopupCommand(BasePopup popup)
        {
            Popup = popup;
        }

        protected override async UniTask ExecuteAsync()
        {
            if (Popup == null)
            {
                Complete();
                return;
            }

            Popup.SetCommand(this);
            await Popup.Show();
        }

        public override string ToString() => Popup != null ? Popup.name : "Missing Popup";
    }
}
