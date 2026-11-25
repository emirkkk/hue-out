using _Game.Scripts.Base.Manager;
using _Game.Scripts.Base.Popup;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.UI.Popups
{
    public class SettingsPopup : CenterPopup
    {
        [SerializeField] private ToggleUi soundToggle;
        [SerializeField] private ToggleUi musicToggle;
        [SerializeField] private ToggleUi vibrationToggle;

        public override UniTask Show()
        {
            soundToggle.Initialize(App.SoundManager.IsSoundActive, SetSoundState);
            musicToggle.Initialize(App.SoundManager.IsMusicActive, SetMusicState);
            vibrationToggle.Initialize(App.VibrationManager.IsVibrationActive, SetVibrationState);
            return base.Show();
        }

        private void SetSoundState()
        {
            App.SoundManager.ToggleSoundSetting();
            soundToggle.SetState(App.SoundManager.IsSoundActive);
        }

        private void SetMusicState()
        {
            App.SoundManager.ToggleMusicSetting();
            musicToggle.SetState(App.SoundManager.IsMusicActive);
        }

        private void SetVibrationState()
        {
            App.VibrationManager.ToggleVibrationSetting();
            vibrationToggle.SetState(App.VibrationManager.IsVibrationActive);
        }
    }
}
