using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public interface IBlockState
    {
        int Id { get; }
        BlockColor Color { get; }
        IReadOnlyList<Vector2Int> Cells { get; }
        Vector2Int Size { get; }
        Vector2Int Position { get; }
        bool IsExited { get; }
    }
}
