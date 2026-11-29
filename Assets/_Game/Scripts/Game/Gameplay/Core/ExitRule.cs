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
                if (CanExitThrough(block, position, board, doors[i]))
                {
                    return doors[i];
                }
            }

            return null;
        }

        public static bool CanExitThrough(BlockModel block, Vector2Int position, BoardModel board, DoorModel door)
        {
            return door.Color == block.Color && IsAligned(block.Size, position, board, door) && IsPathClear(block, position, board, door.Side);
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

        private static bool IsPathClear(BlockModel block, Vector2Int position, BoardModel board, BoardSide side)
        {
            var outward = GetOutwardDirection(side);
            var size = block.Size;
            for (var y = 0; y < size.y; y++)
            {
                var mask = block.GetRowMask(y);
                for (var x = 0; x < size.x; x++)
                {
                    if ((mask & (1 << x)) == 0)
                    {
                        continue;
                    }

                    var local = new Vector2Int(x, y) + outward;
                    while (local.x >= 0 && local.y >= 0 && local.x < size.x && local.y < size.y)
                    {
                        if ((block.GetRowMask(local.y) & (1 << local.x)) == 0 && board.IsOccupied(position.x + local.x, position.y + local.y))
                        {
                            return false;
                        }

                        local += outward;
                    }
                }
            }

            return true;
        }
    }
}
