using System.Collections.Generic;

namespace _Game.Scripts.Base.Helper
{
    public class LockBin<T>
    {
        private readonly HashSet<T> bin;

        public bool IsLocked => bin.Count > 0;
        public bool IsUnlocked => bin.Count == 0;

        public LockBin(int capacity = 2) { bin = new HashSet<T>(capacity); }

        public bool Lock(T hash)
        {
            return bin.Add(hash);
        }

        public bool Unlock(T hash)
        {
            return bin.Remove(hash);
        }

        public void Reset()
        {
            bin.Clear();
        }
    }
}
