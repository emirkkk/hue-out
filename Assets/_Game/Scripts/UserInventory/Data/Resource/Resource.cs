using System;
using _Game.Scripts.Base.Manager;

namespace _Game.Scripts.UserInventory.Data.Resource
{
    public class Resource : IResource
    {
        private readonly Func<int> loadFromPersistence;
        private readonly Action<int> saveToPersistence;

        public ConsumableResourceType Type { get; }
        public int Amount { get; private set; }

        public event Action<int> OnAmountUpdated;

        public Resource(ConsumableResourceType type, Func<int> loadFromPersistence, Action<int> saveToPersistence)
        {
            Type = type;
            this.loadFromPersistence = loadFromPersistence;
            this.saveToPersistence = saveToPersistence;
            Amount = Math.Max(0, this.loadFromPersistence.Invoke());
        }

        public bool HasEnough(int amount)
        {
            return Amount >= amount;
        }

        public void AddAmount(int amount)
        {
            if (amount < 0)
            {
                Log.E($"{Type}: Attempting to add a negative amount ({amount}).", LogTags.User);
                return;
            }

            SetAmount(Amount + amount);
        }

        public bool SpendAmount(int amount)
        {
            if (amount < 0)
            {
                Log.E($"{Type}: Attempting to spend a negative amount ({amount}).", LogTags.User);
                return false;
            }

            if (!HasEnough(amount))
            {
                return false;
            }

            SetAmount(Amount - amount);
            return true;
        }

        private void SetAmount(int amount)
        {
            if (Amount == amount)
            {
                return;
            }

            Log.D($"{Type}: {Amount} -> {amount}", LogTags.User);
            Amount = amount;
            saveToPersistence.Invoke(Amount);
            OnAmountUpdated?.Invoke(Amount);
        }
    }
}
