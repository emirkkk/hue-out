using System;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Level
{
    [Serializable]
    public class BlockData
    {
        public BlockShapeType shape;
        public int rotation;
        public BlockColor color;
        public Vector2Int position;
    }
}
