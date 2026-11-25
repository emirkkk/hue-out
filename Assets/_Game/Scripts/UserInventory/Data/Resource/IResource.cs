using System;

namespace _Game.Scripts.UserInventory.Data.Resource
{
    public interface IResource
    {
        ConsumableResourceType Type { get; }
        int Amount { get; }
        event Action<int> OnAmountUpdated;
        bool HasEnough(int amount);
        void AddAmount(int amount);
        bool SpendAmount(int amount);
    }
}
