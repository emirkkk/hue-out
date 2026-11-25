namespace _Game.Scripts.Loader.PersistenceHelpers
{
    public class ResourcePersistence : BasePersistence
    {
        private const string CoinsKey = "Coins";

        public ResourcePersistence(IPersistenceStorage storage) : base(storage) { }

        public int Coins
        {
            get => LoadInt(CoinsKey, 0);
            set => SaveInt(CoinsKey, value);
        }
    }
}
