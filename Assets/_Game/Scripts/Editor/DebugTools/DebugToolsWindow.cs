using _Game.Scripts.Base.Manager;
using _Game.Scripts.Debugging;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using _Game.Scripts.Loader.PersistenceHelpers;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace _Game.Scripts.Editor.DebugTools
{
    public class DebugToolsWindow : EditorWindow
    {
        private const string GameScenePath = "Assets/_Game/Scenes/Game.unity";
        private const int LevelButtonColumns = 3;
        private const int SmallCoinStep = 100;
        private const int LargeCoinStep = 1000;
        private const float ExtraSeconds = 10f;
        private const float AlmostOutSeconds = 5f;

        private static readonly Color CurrentLevelColor = new(0.45f, 0.85f, 0.5f);

        private LevelCatalog catalog;
        private IPersistenceStorage savedStorage;
        private ProgressPersistence savedProgress;
        private ResourcePersistence savedResource;
        private SettingsPersistence savedSettings;
        private int coinInput;
        private Vector2 scroll;

        private static bool IsLive => EditorApplication.isPlaying;

        [MenuItem("_Game/Debug Tools")]
        private static void Open()
        {
            GetWindow<DebugToolsWindow>("Debug Tools");
        }

        private void OnEnable()
        {
            minSize = new Vector2(300f, 360f);
            catalog = FindCatalog();
            ReloadSavedData();
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
        }

        private void OnFocus()
        {
            if (!IsLive)
            {
                ReloadSavedData();
            }
        }

        private void OnInspectorUpdate()
        {
            if (IsLive)
            {
                Repaint();
            }
        }

        private void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                ReloadSavedData();
            }

            Repaint();
        }

        private void ReloadSavedData()
        {
            savedStorage = new PlayerPrefsPersistenceStorage();
            savedProgress = new ProgressPersistence(savedStorage);
            savedResource = new ResourcePersistence(savedStorage);
            savedSettings = new SettingsPersistence(savedStorage);
            coinInput = savedResource.Coins;
        }

        private static LevelCatalog FindCatalog()
        {
            var guids = AssetDatabase.FindAssets($"t:{nameof(LevelCatalog)}");
            return guids.Length == 0 ? null : AssetDatabase.LoadAssetAtPath<LevelCatalog>(AssetDatabase.GUIDToAssetPath(guids[0]));
        }

        private void OnGUI()
        {
            if (catalog == null || catalog.levels.Count == 0)
            {
                EditorGUILayout.HelpBox("No LevelCatalog with levels was found.", MessageType.Error);
                return;
            }

            if (IsLive && !App.IsReady)
            {
                EditorGUILayout.HelpBox("Waiting for the game to finish loading...", MessageType.Info);
                return;
            }

            EditorGUILayout.HelpBox(IsLive ? "Play mode: changes apply to the running game and are saved." : "Edit mode: changes are written to the saved data used on the next play.", MessageType.None);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            DrawLevelSection();
            DrawCoinSection();
            DrawSettingsSection();
            if (IsLive)
            {
                DrawGameplaySection();
            }
            else
            {
                DrawSaveDataSection();
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawLevelSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Level", EditorStyles.boldLabel);

            var currentIndex = GetLevelIndex();
            var catalogIndex = currentIndex % catalog.levels.Count;
            var currentLevel = catalog.levels[catalogIndex];
            EditorGUILayout.LabelField($"Current: Level {currentIndex + 1}", currentLevel != null ? currentLevel.name : "Missing level");

            for (var i = 0; i < catalog.levels.Count; i += LevelButtonColumns)
            {
                EditorGUILayout.BeginHorizontal();
                for (var column = 0; column < LevelButtonColumns; column++)
                {
                    var index = i + column;
                    if (index >= catalog.levels.Count)
                    {
                        GUILayout.FlexibleSpace();
                        continue;
                    }

                    DrawLevelButton(index, index == catalogIndex);
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.BeginHorizontal();
            GUI.enabled = currentIndex > 0;
            if (GUILayout.Button("◀ Previous"))
            {
                SelectLevel(currentIndex - 1);
            }

            GUI.enabled = true;
            if (GUILayout.Button("Next ▶"))
            {
                SelectLevel(currentIndex + 1);
            }

            EditorGUILayout.EndHorizontal();

            if (IsLive)
            {
                GUI.enabled = App.UIManager.IsGameScene;
                if (GUILayout.Button("Restart Current Level"))
                {
                    DebugActions.RestartLevel();
                }

                GUI.enabled = true;
            }
            else if (GUILayout.Button("Play Current Level", GUILayout.Height(28f)))
            {
                PlayCurrentLevel();
            }
        }

        private void DrawLevelButton(int index, bool isCurrent)
        {
            var level = catalog.levels[index];
            var label = $"{index + 1}. {(level != null ? level.name : "Missing")}";
            var previousColor = GUI.backgroundColor;
            if (isCurrent)
            {
                GUI.backgroundColor = CurrentLevelColor;
            }

            if (GUILayout.Button(label))
            {
                SelectLevel(index);
            }

            GUI.backgroundColor = previousColor;
        }

        private void DrawCoinSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Coins", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Current", GetCoins().ToString());

            EditorGUILayout.BeginHorizontal();
            coinInput = Mathf.Max(0, EditorGUILayout.IntField(coinInput));
            if (GUILayout.Button("Set", GUILayout.Width(60f)))
            {
                SetCoins(coinInput);
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button($"+{SmallCoinStep}"))
            {
                SetCoins(GetCoins() + SmallCoinStep);
            }

            if (GUILayout.Button($"+{LargeCoinStep}"))
            {
                SetCoins(GetCoins() + LargeCoinStep);
            }

            if (GUILayout.Button("Reset to 0"))
            {
                SetCoins(0);
            }

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSettingsSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Settings", EditorStyles.boldLabel);

            var sound = IsLive ? App.SoundManager.IsSoundActive : savedSettings.Sound;
            if (EditorGUILayout.Toggle("Sound", sound) != sound)
            {
                if (IsLive)
                {
                    App.SoundManager.ToggleSoundSetting();
                }
                else
                {
                    savedSettings.Sound = !sound;
                }

                FlushSavedData();
            }

            var music = IsLive ? App.SoundManager.IsMusicActive : savedSettings.Music;
            if (EditorGUILayout.Toggle("Music", music) != music)
            {
                if (IsLive)
                {
                    App.SoundManager.ToggleMusicSetting();
                }
                else
                {
                    savedSettings.Music = !music;
                }

                FlushSavedData();
            }

            var vibration = IsLive ? App.VibrationManager.IsVibrationActive : savedSettings.Vibration;
            if (EditorGUILayout.Toggle("Vibration", vibration) != vibration)
            {
                if (IsLive)
                {
                    App.VibrationManager.ToggleVibrationSetting();
                }
                else
                {
                    savedSettings.Vibration = !vibration;
                }

                FlushSavedData();
            }
        }

        private static void DrawGameplaySection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Gameplay", EditorStyles.boldLabel);

            var session = App.GameManager?.Session;
            if (session == null)
            {
                EditorGUILayout.HelpBox("Open a level to use the gameplay tools.", MessageType.Info);
                return;
            }

            EditorGUILayout.LabelField("State", session.State.ToString());
            EditorGUILayout.LabelField("Time Left", $"{session.TimeRemaining:0.0} s");
            EditorGUILayout.LabelField("Blocks Left", $"{session.RemainingBlockCount} / {session.Blocks.Count}");

            GUI.enabled = session.State == LevelState.Playing;
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Win Level"))
            {
                DebugActions.WinLevel();
            }

            if (GUILayout.Button("Fail Level"))
            {
                DebugActions.FailLevel();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button($"+{ExtraSeconds:0} s"))
            {
                DebugActions.AddTime(ExtraSeconds);
            }

            if (GUILayout.Button($"Set {AlmostOutSeconds:0} s Left"))
            {
                DebugActions.SetTimeRemaining(AlmostOutSeconds);
            }

            EditorGUILayout.EndHorizontal();
            GUI.enabled = true;
        }

        private void DrawSaveDataSection()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Save Data", EditorStyles.boldLabel);
            if (!GUILayout.Button("Reset All Save Data"))
            {
                return;
            }

            if (!EditorUtility.DisplayDialog("Reset Save Data", "Delete all saved progress, coins and settings? This cannot be undone.", "Reset", "Cancel"))
            {
                return;
            }

            PlayerPrefs.DeleteAll();
            PlayerPrefs.Save();
            ReloadSavedData();
        }

        private int GetLevelIndex()
        {
            return IsLive ? App.LevelManager.CurrentLevelIndex : savedProgress.CurrentLevelIndex;
        }

        private void SelectLevel(int index)
        {
            if (!IsLive)
            {
                savedProgress.CurrentLevelIndex = index;
                FlushSavedData();
                return;
            }

            DebugActions.SelectLevel(index);
        }

        private int GetCoins()
        {
            return IsLive ? App.UserManager.ResourceData.Coins.Amount : savedResource.Coins;
        }

        private void SetCoins(int amount)
        {
            amount = Mathf.Max(0, amount);
            coinInput = amount;
            if (!IsLive)
            {
                savedResource.Coins = amount;
                FlushSavedData();
                return;
            }

            DebugActions.SetCoins(amount);
        }

        private void FlushSavedData()
        {
            if (IsLive)
            {
                App.PersistenceManager.Flush();
            }
            else
            {
                savedStorage.Flush();
            }
        }

        private static void PlayCurrentLevel()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EditorSceneManager.OpenScene(GameScenePath);
            EditorApplication.EnterPlaymode();
        }
    }
}
