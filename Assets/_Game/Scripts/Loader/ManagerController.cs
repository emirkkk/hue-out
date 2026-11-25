using System.Collections.Generic;
using _Game.Scripts.Base.Command;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Game.Managers;
using _Game.Scripts.Loader.Managers;
using _Game.Scripts.Main.Managers;
using _Game.Scripts.UserInventory.Manager;
using Cysharp.Threading.Tasks;
using UnityEngine;
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && !DISABLE_SRDEBUGGER
using StompyRobot.SROptions;
#endif

namespace _Game.Scripts.Loader
{
    public class ManagerController : MonoBehaviour
    {
        private const int TargetFrameRate = 60;

        private readonly List<IManager> managerList = new(10);

        public AudioSource MusicSource { get; private set; }
        public AudioSource SoundSource { get; private set; }
        public bool IsInitialized { get; private set; }

        private void Awake()
        {
            if (ManagerLocator.controller != null)
            {
                Destroy(gameObject);
                return;
            }

            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = TargetFrameRate;
            Input.multiTouchEnabled = false;

            MusicSource = CreateAudioSource("Music", true);
            SoundSource = CreateAudioSource("Sound", false);

            ManagerLocator.Clear();
            CommandManager.Reset();
            ManagerLocator.controller = this;
            RegisterManagers();
            InitializeAsync().Forget();
        }

        private void RegisterManagers()
        {
            managerList.Add(new PersistenceManager());
            managerList.Add(new UserManager());
            managerList.Add(new SoundManager());
            managerList.Add(new VibrationManager());
            managerList.Add(new LevelManager());
            managerList.Add(new MainSceneManager());
            managerList.Add(new GameSceneManager());
            managerList.Add(new UIManager());
            managerList.Add(new LoaderManager());

            for (var i = 0; i < managerList.Count; i++)
            {
                ManagerLocator.Register(managerList[i]);
            }
        }

        private async UniTaskVoid InitializeAsync()
        {
            await ManagerLocator.InitializeList(managerList);
            IsInitialized = true;
            Log.D("Managers initialized.", LogTags.App);
#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && !DISABLE_SRDEBUGGER
            SROptionsRegistry.Init();
#endif

            App.LoaderManager.LoadInitialScene();
        }

        private AudioSource CreateAudioSource(string sourceName, bool loop)
        {
            var source = new GameObject(sourceName).AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        private void Update()
        {
            ManagerLocator.UpdateAll();
        }

        private void OnApplicationPause(bool isPaused)
        {
            if (isPaused)
            {
                App.PersistenceManager?.Flush();
            }
        }

        private void OnApplicationQuit()
        {
            App.PersistenceManager?.Flush();
        }

        private void OnDestroy()
        {
            if (ManagerLocator.controller != this)
            {
                return;
            }

            ManagerLocator.Clear();
            ManagerLocator.controller = null;
        }
    }
}
