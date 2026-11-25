using _Game.Scripts.Loader.PersistenceHelpers;
using _Game.Scripts.UserInventory.Data.Resource;

namespace _Game.Scripts.UserInventory.Data
{
    public class ResourceData
    {
        public IResource Coins { get; }

        public ResourceData(ResourcePersistence persistence)
        {
            Coins = new Resource.Resource(ConsumableResourceType.Coin, () => persistence.Coins, value => persistence.Coins = value);
        }
    }
}
