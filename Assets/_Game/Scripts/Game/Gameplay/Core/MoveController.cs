using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public class MoveController
    {
        private const float StepThreshold = 0.5f;

        private readonly BoardModel board;
        private readonly IReadOnlyList<DoorModel> doors;
        private readonly int maxSteps;

        public MoveController(BoardModel board, IReadOnlyList<DoorModel> doors)
        {
            this.board = board;
            this.doors = doors;
            maxSteps = (board.Width + board.Height) * 2;
        }

        public MoveResult Move(BlockModel block, Vector2 target)
        {
            var position = block.Position;
            for (var step = 0; step < maxSteps; step++)
            {
                var deltaX = target.x - position.x;
                var deltaY = target.y - position.y;
                var stepX = Mathf.Abs(deltaX) >= StepThreshold ? (int)Mathf.Sign(deltaX) : 0;
                var stepY = Mathf.Abs(deltaY) >= StepThreshold ? (int)Mathf.Sign(deltaY) : 0;

                var pushedExit = FindPushedExit(block, position, stepX, stepY);
                if (pushedExit != null)
                {
                    return new MoveResult(position, pushedExit);
                }

                var preferX = Mathf.Abs(deltaX) >= Mathf.Abs(deltaY);
                var moved = preferX
                    ? TryStep(block, ref position, stepX, 0) || TryStep(block, ref position, 0, stepY)
                    : TryStep(block, ref position, 0, stepY) || TryStep(block, ref position, stepX, 0);

                if (!moved)
                {
                    break;
                }

                var exitDoor = ExitRule.FindExit(block, position, board, doors);
                if (exitDoor != null)
                {
                    return new MoveResult(position, exitDoor);
                }
            }

            return new MoveResult(position, null);
        }

        private DoorModel FindPushedExit(BlockModel block, Vector2Int position, int stepX, int stepY)
        {
            if (stepX == 0 && stepY == 0)
            {
                return null;
            }

            var door = ExitRule.FindExit(block, position, board, doors);
            if (door == null)
            {
                return null;
            }

            var outward = ExitRule.GetOutwardDirection(door.Side);
            return outward.x == stepX && outward.x != 0 || outward.y == stepY && outward.y != 0 ? door : null;
        }

        private bool TryStep(BlockModel block, ref Vector2Int position, int stepX, int stepY)
        {
            if (stepX == 0 && stepY == 0)
            {
                return false;
            }

            var nextX = position.x + stepX;
            var nextY = position.y + stepY;
            if (!board.CanPlace(block, nextX, nextY))
            {
                return false;
            }

            position = new Vector2Int(nextX, nextY);
            return true;
        }
    }
}
