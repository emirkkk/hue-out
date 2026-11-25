using _Game.Scripts.Base.Manager;
using _Game.Scripts.Loader.PersistenceHelpers;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Loader.Managers
{
    public class PersistenceManager : IManager
    {
        private IPersistenceStorage storage;

        public SettingsPersistence Settings { get; private set; }
        public ProgressPersistence Progress { get; private set; }
        public ResourcePersistence Resource { get; private set; }

        public UniTask Initialize()
        {
            storage = new PlayerPrefsPersistenceStorage();
            Settings = new SettingsPersistence(storage);
            Progress = new ProgressPersistence(storage);
            Resource = new ResourcePersistence(storage);
            return UniTask.CompletedTask;
        }

        public void Flush()
        {
            storage.Flush();
        }
    }
}
