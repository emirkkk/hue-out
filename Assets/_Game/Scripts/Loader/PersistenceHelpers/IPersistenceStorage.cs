namespace _Game.Scripts.Loader.PersistenceHelpers
{
    public interface IPersistenceStorage
    {
        int LoadInt(string key, int defaultValue);
        void SaveInt(string key, int value);
        long LoadLong(string key, long defaultValue);
        void SaveLong(string key, long value);
        void Flush();
    }
}
