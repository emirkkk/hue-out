using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Level
{
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "_Game/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        public List<LevelData> levels = new();

        public LevelData GetLevel(int index)
        {
            return levels[index % levels.Count];
        }
    }
}
