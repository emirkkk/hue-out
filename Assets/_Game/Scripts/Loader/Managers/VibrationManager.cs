using _Game.Scripts.Base.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.Loader.Managers
{
    public class VibrationManager : IManager
    {
        private const long LightDurationMs = 20;
        private const long MediumDurationMs = 40;

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject vibrator;
#endif

        public bool IsVibrationActive { get; private set; }

        public UniTask Initialize()
        {
            IsVibrationActive = App.PersistenceManager.Settings.Vibration;
#if UNITY_ANDROID && !UNITY_EDITOR
            using var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
#endif
            return UniTask.CompletedTask;
        }

        public void ToggleVibrationSetting()
        {
            IsVibrationActive = !IsVibrationActive;
            App.PersistenceManager.Settings.Vibration = IsVibrationActive;
        }

        public void Light()
        {
            Vibrate(LightDurationMs);
        }

        public void Medium()
        {
            Vibrate(MediumDurationMs);
        }

        private void Vibrate(long durationMs)
        {
            if (!IsVibrationActive)
            {
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if (vibrator != null)
            {
                vibrator.Call("vibrate", durationMs);
            }
            else
            {
                Handheld.Vibrate();
            }
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }
    }
}
