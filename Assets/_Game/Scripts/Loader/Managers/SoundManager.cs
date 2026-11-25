using System;
using _Game.Scripts.Base.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.Loader.Managers
{
    public class SoundManager : IManager
    {
        private AudioSource musicSource;
        private AudioSource soundSource;

        public event Action OnSoundSettingsChange;

        public bool IsSoundActive { get; private set; }
        public bool IsMusicActive { get; private set; }

        public UniTask Initialize()
        {
            musicSource = ManagerLocator.controller.MusicSource;
            soundSource = ManagerLocator.controller.SoundSource;

            var settings = App.PersistenceManager.Settings;
            IsSoundActive = settings.Sound;
            IsMusicActive = settings.Music;
            ApplyMuteStates();
            return UniTask.CompletedTask;
        }

        public void ToggleSoundSetting()
        {
            IsSoundActive = !IsSoundActive;
            App.PersistenceManager.Settings.Sound = IsSoundActive;
            ApplyMuteStates();
            OnSoundSettingsChange?.Invoke();
        }

        public void ToggleMusicSetting()
        {
            IsMusicActive = !IsMusicActive;
            App.PersistenceManager.Settings.Music = IsMusicActive;
            ApplyMuteStates();
            OnSoundSettingsChange?.Invoke();
        }

        public void PlaySound(AudioClip clip)
        {
            if (!IsSoundActive || clip == null)
            {
                return;
            }

            soundSource.PlayOneShot(clip);
        }

        private void ApplyMuteStates()
        {
            soundSource.mute = !IsSoundActive;
            musicSource.mute = !IsMusicActive;
        }
    }
}
