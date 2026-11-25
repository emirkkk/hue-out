using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public static class ExitRule
    {
        public static DoorModel FindExit(BlockModel block, Vector2Int position, BoardModel board, IReadOnlyList<DoorModel> doors)
        {
            for (var i = 0; i < doors.Count; i++)
            {
                var door = doors[i];
                if (door.Color == block.Color && IsAligned(block.Size, position, board, door))
                {
                    return door;
                }
            }

            return null;
        }

        public static Vector2Int GetOutwardDirection(BoardSide side)
        {
            return side switch
            {
                BoardSide.Top => Vector2Int.up,
                BoardSide.Bottom => Vector2Int.down,
                BoardSide.Left => Vector2Int.left,
                _ => Vector2Int.right
            };
        }

        private static bool IsAligned(Vector2Int size, Vector2Int position, BoardModel board, DoorModel door)
        {
            var doorEnd = door.Start + door.Length;
            return door.Side switch
            {
                BoardSide.Top => position.y + size.y == board.Height && position.x >= door.Start && position.x + size.x <= doorEnd,
                BoardSide.Bottom => position.y == 0 && position.x >= door.Start && position.x + size.x <= doorEnd,
                BoardSide.Left => position.x == 0 && position.y >= door.Start && position.y + size.y <= doorEnd,
                _ => position.x + size.x == board.Width && position.y >= door.Start && position.y + size.y <= doorEnd
            };
        }
    }
}
