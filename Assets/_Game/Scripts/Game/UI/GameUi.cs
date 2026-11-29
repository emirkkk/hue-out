using _Game.Scripts.Base;
using _Game.Scripts.Base.Command;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.UI;
using _Game.Scripts.UI.Popups;
using TMPro;
using UnityEngine;

namespace _Game.Scripts.Game.UI
{
    public class GameUi : BaseUi
    {
        private const int WarningSeconds = 10;

        [SerializeField] private UIButton pauseButton;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private LevelEndView levelEndView;
        [SerializeField] private Color timerColor = Color.white;
        [SerializeField] private Color timerWarningColor = new(1f, 0.35f, 0.3f);

        private IReadOnlyLevelSession session;

        public override void Initialize()
        {
            base.Initialize();
            pauseButton.onClick.AddListener(OnClickPause);
        }

        public void Bind(IReadOnlyLevelSession newSession)
        {
            Unbind();
            session = newSession;
            session.OnSecondsChanged += UpdateTimer;
            session.OnStateChanged += HandleStateChanged;
            levelText.text = $"Level {App.LevelManager.CurrentLevelNumber}";
            levelEndView.Hide();
            pauseButton.interactable = true;
            UpdateTimer(session.SecondsRemaining);
        }

        private void Unbind()
        {
            if (session == null)
            {
                return;
            }

            session.OnSecondsChanged -= UpdateTimer;
            session.OnStateChanged -= HandleStateChanged;
            session = null;
        }

        private void UpdateTimer(int seconds)
        {
            timerText.text = TimeTextCache.Get(seconds);
            timerText.color = seconds <= WarningSeconds ? timerWarningColor : timerColor;
        }

        private void HandleStateChanged(LevelState state)
        {
            switch (state)
            {
                case LevelState.Won:
                    pauseButton.interactable = false;
                    CommandManager.Add(new TaskCommand(levelEndView.PlayWin));
                    App.UIManager.ShowPopup<LevelCompletePopup>().Setup(session.Data.coinReward);
                    break;
                case LevelState.Failed:
                    pauseButton.interactable = false;
                    CommandManager.Add(new TaskCommand(levelEndView.PlayFail));
                    App.UIManager.ShowPopup<FailPopup>();
                    break;
            }
        }

        private static void OnClickPause()
        {
            App.UIManager.ShowPopup<PausePopup>();
        }

        private void OnDestroy()
        {
            Unbind();
        }
    }
}
