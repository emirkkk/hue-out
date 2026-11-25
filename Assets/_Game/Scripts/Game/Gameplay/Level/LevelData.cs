using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Level
{
    [CreateAssetMenu(fileName = "LevelData", menuName = "_Game/Level Data")]
    public class LevelData : ScriptableObject
    {
        public const int MinSize = 3;
        public const int MaxWidth = 10;
        public const int MaxHeight = 12;
        public const int MaxDoorLength = 3;

        public int width = 6;
        public int height = 8;
        public int timeLimitSeconds = 60;
        public int coinReward = 10;
        public List<BlockData> blocks = new();
        public List<DoorData> doors = new();

        public int GetSideLength(BoardSide side)
        {
            return side == BoardSide.Top || side == BoardSide.Bottom ? width : height;
        }

        public bool IsInside(Vector2Int cell)
        {
            return cell.x >= 0 && cell.y >= 0 && cell.x < width && cell.y < height;
        }
    }
}
