#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && !DISABLE_SRDEBUGGER
using System.ComponentModel;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Debugging;
using StompyRobot.SRDebugger.Scripts;

namespace StompyRobot.SROptions.Categories
{
    public class SROptionsLevel
    {
        private const float ExtraSeconds = 10f;
        private const float AlmostOutSeconds = 5f;

        [Category("Level")]
        [Sort(0)]
        [DisplayName("Current Level")]
        public int CurrentLevel => App.LevelManager.CurrentLevelNumber;

        [Category("Level")]
        [Sort(1)]
        [DisplayName("Target Level")]
        public int TargetLevel { get; set; } = 1;

        [Category("Level")]
        [Sort(2)]
        [DisplayName("Go To Target Level")]
        public void GoToTargetLevel()
        {
            DebugActions.SelectLevel(TargetLevel - 1);
        }

        [Category("Level")]
        [Sort(3)]
        [DisplayName("Previous Level")]
        public void PreviousLevel()
        {
            DebugActions.SelectLevel(App.LevelManager.CurrentLevelIndex - 1);
        }

        [Category("Level")]
        [Sort(4)]
        [DisplayName("Next Level")]
        public void NextLevel()
        {
            DebugActions.SelectLevel(App.LevelManager.CurrentLevelIndex + 1);
        }

        [Category("Gameplay")]
        [Sort(0)]
        [DisplayName("Restart Level")]
        public void RestartLevel()
        {
            DebugActions.RestartLevel();
        }

        [Category("Gameplay")]
        [Sort(1)]
        [DisplayName("Win Level")]
        public void WinLevel()
        {
            DebugActions.WinLevel();
        }

        [Category("Gameplay")]
        [Sort(2)]
        [DisplayName("Fail Level")]
        public void FailLevel()
        {
            DebugActions.FailLevel();
        }

        [Category("Gameplay")]
        [Sort(3)]
        [DisplayName("+10 Seconds")]
        public void AddTime()
        {
            DebugActions.AddTime(ExtraSeconds);
        }

        [Category("Gameplay")]
        [Sort(4)]
        [DisplayName("Set 5 Seconds Left")]
        public void SetAlmostOutOfTime()
        {
            DebugActions.SetTimeRemaining(AlmostOutSeconds);
        }
    }
}
#endif
