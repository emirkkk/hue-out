using System.Globalization;
using UnityEngine;

namespace _Game.Scripts.Loader.PersistenceHelpers
{
    public class PlayerPrefsPersistenceStorage : IPersistenceStorage
    {
        public int LoadInt(string key, int defaultValue)
        {
            return PlayerPrefs.GetInt(key, defaultValue);
        }

        public void SaveInt(string key, int value)
        {
            PlayerPrefs.SetInt(key, value);
        }

        public long LoadLong(string key, long defaultValue)
        {
            var text = PlayerPrefs.GetString(key, string.Empty);
            return long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : defaultValue;
        }

        public void SaveLong(string key, long value)
        {
            PlayerPrefs.SetString(key, value.ToString(CultureInfo.InvariantCulture));
        }

        public void Flush()
        {
            PlayerPrefs.Save();
        }
    }
}
