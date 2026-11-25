using System.Text.RegularExpressions;
using _Game.Scripts.Loader.PersistenceHelpers;
using _Game.Scripts.UserInventory.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace _Game.Tests.Editor
{
    public class PersistenceTests
    {
        [Test]
        public void Settings_DefaultToAllEnabled()
        {
            var settings = new SettingsPersistence(new InMemoryPersistenceStorage());
            Assert.IsTrue(settings.Sound);
            Assert.IsTrue(settings.Music);
            Assert.IsTrue(settings.Vibration);
        }

        [Test]
        public void Settings_TogglesAreIndependentAndPersisted()
        {
            var storage = new InMemoryPersistenceStorage();
            var settings = new SettingsPersistence(storage) { Music = false };

            var reloaded = new SettingsPersistence(storage);
            Assert.IsTrue(reloaded.Sound);
            Assert.IsFalse(reloaded.Music);
            Assert.IsTrue(reloaded.Vibration);

            settings.Vibration = false;
            settings.Music = true;
            reloaded = new SettingsPersistence(storage);
            Assert.IsTrue(reloaded.Sound);
            Assert.IsTrue(reloaded.Music);
            Assert.IsFalse(reloaded.Vibration);
        }

        [Test]
        public void Progress_FreshSave_StampsSchemaVersionAndStartsAtFirstLevel()
        {
            var progress = new ProgressPersistence(new InMemoryPersistenceStorage());
            Assert.AreEqual(ProgressPersistence.CurrentSchemaVersion, progress.SchemaVersion);
            Assert.AreEqual(0, progress.CurrentLevelIndex);
        }

        [Test]
        public void Progress_LevelIndex_RoundTripsWithoutCorruptingVersion()
        {
            var storage = new InMemoryPersistenceStorage();
            new ProgressPersistence(storage) { CurrentLevelIndex = 4 };

            var reloaded = new ProgressPersistence(storage);
            Assert.AreEqual(4, reloaded.CurrentLevelIndex);
            Assert.AreEqual(ProgressPersistence.CurrentSchemaVersion, reloaded.SchemaVersion);
        }

        [Test]
        public void Coins_AreWrittenThroughOnEveryChange()
        {
            var storage = new InMemoryPersistenceStorage();
            var coins = new ResourceData(new ResourcePersistence(storage)).Coins;

            coins.AddAmount(50);
            Assert.IsTrue(coins.SpendAmount(20));
            Assert.IsFalse(coins.SpendAmount(100));

            var reloaded = new ResourceData(new ResourcePersistence(storage)).Coins;
            Assert.AreEqual(30, reloaded.Amount);
        }

        [Test]
        public void Coins_RejectNegativeAmounts()
        {
            var coins = new ResourceData(new ResourcePersistence(new InMemoryPersistenceStorage())).Coins;
            coins.AddAmount(10);
            LogAssert.Expect(LogType.Error, new Regex("negative"));
            LogAssert.Expect(LogType.Error, new Regex("negative"));

            coins.AddAmount(-5);
            Assert.IsFalse(coins.SpendAmount(-5));
            Assert.AreEqual(10, coins.Amount);
        }
    }
}
