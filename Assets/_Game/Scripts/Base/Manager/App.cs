using _Game.Scripts.Game.Managers;
using _Game.Scripts.Loader.Managers;
using _Game.Scripts.Main.Managers;
using _Game.Scripts.UserInventory.Manager;

namespace _Game.Scripts.Base.Manager
{
    public static class App
    {
        public const string LoaderScene = "Loader";
        public const string MainScene = "Main";
        public const string GameScene = "Game";

        public static bool IsReady => ManagerLocator.controller != null && ManagerLocator.controller.IsInitialized;

        public static LoaderManager LoaderManager => ManagerLocator.Get<LoaderManager>();
        public static LevelManager LevelManager => ManagerLocator.Get<LevelManager>();
        public static PersistenceManager PersistenceManager => ManagerLocator.Get<PersistenceManager>();
        public static UserManager UserManager => ManagerLocator.Get<UserManager>();
        public static SoundManager SoundManager => ManagerLocator.Get<SoundManager>();
        public static VibrationManager VibrationManager => ManagerLocator.Get<VibrationManager>();
        public static MainSceneManager MainSceneManager => ManagerLocator.Get<MainSceneManager>();
        public static GameSceneManager GameSceneManager => ManagerLocator.Get<GameSceneManager>();
        public static GameManager GameManager => ManagerLocator.Get<GameManager>();
        public static UIManager UIManager => ManagerLocator.Get<UIManager>();
    }
}
