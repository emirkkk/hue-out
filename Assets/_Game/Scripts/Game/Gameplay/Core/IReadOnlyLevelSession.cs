using System;
using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public interface IReadOnlyLevelSession
    {
        LevelData Data { get; }
        int Width { get; }
        int Height { get; }
        IReadOnlyList<IBlockState> Blocks { get; }
        IReadOnlyList<DoorModel> Doors { get; }
        LevelState State { get; }
        int SecondsRemaining { get; }
        IBlockState DraggedBlock { get; }
        Vector2 DragPosition { get; }

        event Action<IBlockState> OnBlockGrabbed;
        event Action<IBlockState> OnBlockMoved;
        event Action<IBlockState> OnBlockReleased;
        event Action<IBlockState, DoorModel> OnBlockExited;
        event Action<int> OnSecondsChanged;
        event Action<LevelState> OnStateChanged;
    }
}
