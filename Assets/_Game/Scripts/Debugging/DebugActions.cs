#if UNITY_EDITOR || DEVELOPMENT_BUILD
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.Debugging
{
    public static class DebugActions
    {
        private static LevelSession Session => App.GameManager?.Session;

        public static bool HasActiveLevel => Session != null;

        public static void SelectLevel(int index)
        {
            App.LevelManager.SelectLevel(index);
            App.PersistenceManager.Flush();
            if (App.UIManager.IsGameScene)
            {
                RestartLevel();
            }
        }

        public static void RestartLevel()
        {
            RestartLevelAsync().Forget();
        }

        public static void SetCoins(int amount)
        {
            var coins = App.UserManager.ResourceData.Coins;
            var difference = Mathf.Max(0, amount) - coins.Amount;
            if (difference > 0)
            {
                coins.AddAmount(difference);
            }
            else if (difference < 0)
            {
                coins.SpendAmount(-difference);
            }

            App.PersistenceManager.Flush();
        }

        public static void WinLevel()
        {
            Session?.DebugFinish(LevelState.Won);
        }

        public static void FailLevel()
        {
            Session?.DebugFinish(LevelState.Failed);
        }

        public static void SetTimeRemaining(float seconds)
        {
            Session?.DebugSetTimeRemaining(seconds);
        }

        public static void AddTime(float seconds)
        {
            var session = Session;
            session?.DebugSetTimeRemaining(session.TimeRemaining + seconds);
        }

        private static async UniTaskVoid RestartLevelAsync()
        {
            var gameManager = App.GameManager;
            if (gameManager == null)
            {
                return;
            }

            var popups = App.UIManager.ui.popups;
            for (var i = 0; i < popups.Length; i++)
            {
                if (popups[i].IsShown)
                {
                    await popups[i].Hide();
                }
            }

            gameManager.StartLevel();
        }
    }
}
#endif
