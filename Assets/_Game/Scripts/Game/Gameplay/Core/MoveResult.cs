using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public readonly struct MoveResult
    {
        public readonly Vector2 position;
        public readonly DoorModel exitDoor;

        public MoveResult(Vector2 position, DoorModel exitDoor)
        {
            this.position = position;
            this.exitDoor = exitDoor;
        }
    }
}
