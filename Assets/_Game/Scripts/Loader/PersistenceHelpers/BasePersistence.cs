namespace _Game.Scripts.Loader.PersistenceHelpers
{
    public abstract class BasePersistence
    {
        private readonly IPersistenceStorage storage;

        protected BasePersistence(IPersistenceStorage storage)
        {
            this.storage = storage;
        }

        protected int LoadInt(string key, int defaultValue) => storage.LoadInt(key, defaultValue);
        protected void SaveInt(string key, int value) => storage.SaveInt(key, value);
        protected long LoadLong(string key, long defaultValue) => storage.LoadLong(key, defaultValue);
        protected void SaveLong(string key, long value) => storage.SaveLong(key, value);
    }
}
