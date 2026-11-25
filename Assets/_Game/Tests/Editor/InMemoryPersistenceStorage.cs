using System.Collections.Generic;
using _Game.Scripts.Loader.PersistenceHelpers;

namespace _Game.Tests.Editor
{
    public class InMemoryPersistenceStorage : IPersistenceStorage
    {
        private readonly Dictionary<string, int> ints = new();
        private readonly Dictionary<string, long> longs = new();

        public int FlushCount { get; private set; }

        public int LoadInt(string key, int defaultValue) => ints.TryGetValue(key, out var value) ? value : defaultValue;
        public void SaveInt(string key, int value) => ints[key] = value;
        public long LoadLong(string key, long defaultValue) => longs.TryGetValue(key, out var value) ? value : defaultValue;
        public void SaveLong(string key, long value) => longs[key] = value;
        public void Flush() => FlushCount++;
    }
}
