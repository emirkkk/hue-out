using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public readonly struct MoveResult
    {
        public readonly Vector2Int position;
        public readonly DoorModel exitDoor;

        public MoveResult(Vector2Int position, DoorModel exitDoor)
        {
            this.position = position;
            this.exitDoor = exitDoor;
        }
    }
}
