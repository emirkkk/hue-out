using System;
using System.Collections.Generic;
using _Game.Scripts.Loader;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Base.Manager
{
    public static class ManagerLocator
    {
        public static ManagerController controller;

        private static readonly List<IUpdatable> updatables = new(4);
        private static readonly List<IUpdatable> updateBuffer = new(4);
        private static readonly Dictionary<Type, IManager> managers = new(16);
        private static readonly List<IManager> clearBuffer = new(16);

        public static void Register<T>(T manager) where T : IManager
        {
            if (!managers.TryAdd(manager.GetType(), manager))
            {
                Log.W($"{manager.GetType().Name} is already registered.", LogTags.App);
                return;
            }

            if (manager is IUpdatable updatable)
            {
                updatables.Add(updatable);
            }
        }

        public static void UnRegister<T>(T manager) where T : IManager
        {
            var type = manager.GetType();
            if (!managers.TryGetValue(type, out var registeredManager) || !ReferenceEquals(registeredManager, manager))
            {
                return;
            }

            managers.Remove(type);
            if (manager is IUpdatable updatable)
            {
                updatables.Remove(updatable);
            }

            if (manager is IDisposable disposable)
            {
                disposable.Dispose();
            }
        }

        public static T Get<T>() where T : IManager
        {
            return managers.TryGetValue(typeof(T), out var manager) ? (T)manager : default;
        }

        public static async UniTask InitializeList(IReadOnlyList<IManager> managerList)
        {
            for (var i = 0; i < managerList.Count; i++)
            {
                await managerList[i].Initialize();
            }
        }

        public static void UpdateAll()
        {
            updateBuffer.Clear();
            updateBuffer.AddRange(updatables);

            for (var i = 0; i < updateBuffer.Count; i++)
            {
                var updatable = updateBuffer[i];
                if (!updatables.Contains(updatable))
                {
                    continue;
                }

                updatable.Update();
            }

            updateBuffer.Clear();
        }

        public static void Clear()
        {
            clearBuffer.Clear();
            clearBuffer.AddRange(managers.Values);
            for (var i = 0; i < clearBuffer.Count; i++)
            {
                UnRegister(clearBuffer[i]);
            }

            clearBuffer.Clear();
            managers.Clear();
            updatables.Clear();
            updateBuffer.Clear();
        }
    }
}
