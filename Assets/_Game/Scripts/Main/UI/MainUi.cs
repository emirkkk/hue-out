using _Game.Scripts.Base;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.UI;
using _Game.Scripts.UI.Popups;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;

namespace _Game.Scripts.Main.UI
{
    public class MainUi : BaseUi
    {
        [SerializeField] private UIButton levelButton;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private UIButton settingsButton;

        public override void Initialize()
        {
            base.Initialize();
            UpdateLevelText();
            App.LevelManager.OnCurrentLevelChanged += UpdateLevelText;
            levelButton.onClick.AddListener(OnClickLevel);
            settingsButton.onClick.AddListener(OnClickSettings);
        }

        private void UpdateLevelText()
        {
            levelText.text = $"Level {App.LevelManager.CurrentLevelNumber}";
        }

        private void OnDestroy()
        {
            var levelManager = App.LevelManager;
            if (levelManager != null)
            {
                levelManager.OnCurrentLevelChanged -= UpdateLevelText;
            }
        }

        private static void OnClickLevel()
        {
            if (!App.LevelManager.HasCurrentLevel)
            {
                Log.E($"Level {App.LevelManager.CurrentLevelNumber} cannot start: the level catalog is empty or has a missing entry", LogTags.Game);
                return;
            }

            App.LoaderManager.LoadScene(App.GameScene).Forget();
        }

        private static void OnClickSettings()
        {
            App.UIManager.ShowPopup<SettingsPopup>();
        }
    }
}
