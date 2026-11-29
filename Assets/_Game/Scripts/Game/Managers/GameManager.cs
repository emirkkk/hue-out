using System;
using _Game.Scripts.Base.Command;
using _Game.Scripts.Base.Helper;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace _Game.Scripts.Game.Managers
{
    public class GameManager : IUpdatable, IDisposable
    {
        private readonly LockBin<string> gameplayLockBin = new();

        public LevelSession Session { get; private set; }
        public bool IsEnabled => gameplayLockBin.IsUnlocked && Session != null && Session.State == LevelState.Playing;

        public event Action<IReadOnlyLevelSession> OnLevelStarted;

        public UniTask Initialize()
        {
            App.GameSceneManager.OnEnabled += StartLevel;
            return UniTask.CompletedTask;
        }

        public void Dispose()
        {
            var gameSceneManager = App.GameSceneManager;
            if (gameSceneManager != null)
            {
                gameSceneManager.OnEnabled -= StartLevel;
            }

            EndSession();
        }

        public void Update()
        {
            if (IsEnabled)
            {
                Session.Tick(Time.deltaTime);
            }
        }

        public void StartLevel()
        {
            var level = App.LevelManager.CurrentLevel;
            if (level == null)
            {
                Log.E($"Level {App.LevelManager.CurrentLevelNumber} cannot start: the level catalog is empty or has a missing entry", LogTags.Game);
                return;
            }

            EndSession();
            CommandManager.Reset();
            gameplayLockBin.Reset();
            Session = new LevelSession(level);
            Session.OnStateChanged += HandleStateChanged;
            Log.D($"Level {App.LevelManager.CurrentLevelNumber} started", LogTags.Game);
            OnLevelStarted?.Invoke(Session);
        }

        public void Stop(string trigger)
        {
            if (!gameplayLockBin.Lock(trigger))
            {
                Log.W($"Gameplay lock already active for '{trigger}'", LogTags.Game);
            }

            Session?.EndDrag();
        }

        public void Play(string trigger)
        {
            if (!gameplayLockBin.Unlock(trigger))
            {
                Log.W($"Gameplay unlock for inactive lock '{trigger}'", LogTags.Game);
            }
        }

        private void HandleStateChanged(LevelState state)
        {
            if (state == LevelState.Won)
            {
                App.UserManager.ResourceData.Coins.AddAmount(Session.Data.coinReward);
                App.LevelManager.CompleteCurrentLevel();
                App.PersistenceManager.Flush();
                App.VibrationManager.Medium();
            }

            Log.D($"Level ended: {state}", LogTags.Game);
        }

        private void EndSession()
        {
            if (Session == null)
            {
                return;
            }

            Session.OnStateChanged -= HandleStateChanged;
            Session = null;
        }
    }
}
