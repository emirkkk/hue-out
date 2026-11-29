using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public class MoveController
    {
        private const float Epsilon = 0.001f;
        private const float CornerTolerance = 0.3f;
        private const float AssistRange = 0.6f;
        private const float AssistPushDepth = 0.35f;

        private readonly BoardModel board;
        private readonly IReadOnlyList<DoorModel> doors;

        public MoveController(BoardModel board, IReadOnlyList<DoorModel> doors)
        {
            this.board = board;
            this.doors = doors;
        }

        public static Vector2Int ToCell(Vector2 position)
        {
            return new Vector2Int(Mathf.RoundToInt(position.x), Mathf.RoundToInt(position.y));
        }

        public MoveResult Move(BlockModel block, Vector2 position, Vector2 target)
        {
            var start = position;
            if (Mathf.Abs(target.x - position.x) >= Mathf.Abs(target.y - position.y))
            {
                position = MoveAxis(block, position, target.x, 0);
                position = MoveAxis(block, position, target.y, 1);
            }
            else
            {
                position = MoveAxis(block, position, target.y, 1);
                position = MoveAxis(block, position, target.x, 0);
            }

            var exitDoor = FindExit(block, start, position, target);
            if (exitDoor == null && TryAssistExit(block, position, target, out var pulled, out exitDoor))
            {
                position = pulled;
            }

            return new MoveResult(position, exitDoor);
        }

        private Vector2 MoveAxis(BlockModel block, Vector2 position, float target, int axis)
        {
            var moved = Sweep(block, position, target, axis);
            var remaining = Mathf.Abs(target - moved[axis]);
            if (remaining < Epsilon)
            {
                return moved;
            }

            var other = 1 - axis;
            var rounded = Mathf.Round(moved[other]);
            var offset = Mathf.Abs(moved[other] - rounded);
            if (offset < Epsilon || offset > CornerTolerance)
            {
                return moved;
            }

            var aligned = moved;
            aligned[other] = rounded;
            if (Mathf.Abs(Sweep(block, aligned, target, axis)[axis] - moved[axis]) < Epsilon)
            {
                return moved;
            }

            var nudged = moved;
            nudged[other] = Mathf.MoveTowards(moved[other], rounded, remaining);
            if (Mathf.Abs(nudged[other] - rounded) > Epsilon)
            {
                return nudged;
            }

            nudged[other] = rounded;
            return Sweep(block, nudged, target, axis);
        }

        private Vector2 Sweep(BlockModel block, Vector2 position, float target, int axis)
        {
            var current = position[axis];
            if (Mathf.Abs(target - current) < Epsilon)
            {
                return position;
            }

            var direction = target > current ? 1 : -1;
            var reach = direction > 0 ? Mathf.CeilToInt(current - Epsilon) : Mathf.FloorToInt(current + Epsilon);
            while (direction > 0 ? reach < target : reach > target)
            {
                if (!CanOccupy(block, position[1 - axis], axis, reach + direction))
                {
                    break;
                }

                reach += direction;
            }

            position[axis] = direction > 0 ? Mathf.Min(target, reach) : Mathf.Max(target, reach);
            return position;
        }

        private bool CanOccupy(BlockModel block, float otherValue, int axis, int value)
        {
            var low = Mathf.FloorToInt(otherValue + Epsilon);
            var high = Mathf.CeilToInt(otherValue - Epsilon);
            for (var other = low; other <= high; other++)
            {
                var placed = axis == 0 ? board.CanPlace(block, value, other) : board.CanPlace(block, other, value);
                if (!placed)
                {
                    return false;
                }
            }

            return true;
        }

        private bool TryAssistExit(BlockModel block, Vector2 position, Vector2 target, out Vector2 pulled, out DoorModel door)
        {
            pulled = position;
            door = null;
            var best = float.MaxValue;
            for (var i = 0; i < doors.Count; i++)
            {
                var candidate = doors[i];
                if (candidate.Color != block.Color)
                {
                    continue;
                }

                var outward = ExitRule.GetOutwardDirection(candidate.Side);
                var axis = outward.x != 0 ? 0 : 1;
                var wall = outward[axis] > 0 ? (axis == 0 ? board.Width - block.Size.x : board.Height - block.Size.y) : 0;
                if (Mathf.Abs(position[axis] - wall) > Epsilon || (target[axis] - position[axis]) * outward[axis] < AssistPushDepth)
                {
                    continue;
                }

                if (TryFindPullCell(block, position, target, axis, wall, candidate, out var cell, out var score) && score < best)
                {
                    best = score;
                    pulled = cell;
                    door = candidate;
                }
            }

            return door != null;
        }

        private bool TryFindPullCell(BlockModel block, Vector2 position, Vector2 target, int axis, int wall, DoorModel door, out Vector2 cell, out float score)
        {
            var other = 1 - axis;
            var low = Mathf.CeilToInt(position[other] - AssistRange - Epsilon);
            var high = Mathf.FloorToInt(position[other] + AssistRange + Epsilon);
            cell = position;
            score = float.MaxValue;
            for (var lateral = low; lateral <= high; lateral++)
            {
                var candidate = axis == 0 ? new Vector2Int(wall, lateral) : new Vector2Int(lateral, wall);
                if (!ExitRule.CanExitThrough(block, candidate, board, door) || !CanSlide(block, position[other], lateral, axis, wall))
                {
                    continue;
                }

                var distance = Mathf.Abs(lateral - target[other]);
                if (distance < score)
                {
                    score = distance;
                    cell = candidate;
                }
            }

            return score < float.MaxValue;
        }

        private bool CanSlide(BlockModel block, float from, int to, int axis, int wall)
        {
            var lateral = to >= from ? Mathf.FloorToInt(from + Epsilon) : Mathf.CeilToInt(from - Epsilon);
            var step = to >= lateral ? 1 : -1;
            while (true)
            {
                var placed = axis == 0 ? board.CanPlace(block, wall, lateral) : board.CanPlace(block, lateral, wall);
                if (!placed)
                {
                    return false;
                }

                if (lateral == to)
                {
                    return true;
                }

                lateral += step;
            }
        }

        private DoorModel FindExit(BlockModel block, Vector2 start, Vector2 position, Vector2 target)
        {
            var cell = ToCell(position);
            var door = ExitRule.FindExit(block, cell, board, doors);
            if (door == null)
            {
                return null;
            }

            var outward = ExitRule.GetOutwardDirection(door.Side);
            var axis = outward.x != 0 ? 0 : 1;
            var other = 1 - axis;
            if (Mathf.Abs(position[axis] - cell[axis]) > Epsilon || Mathf.Abs(position[other] - cell[other]) > CornerTolerance)
            {
                return null;
            }

            var moved = (position - start).sqrMagnitude > Epsilon * Epsilon;
            var pushing = (target[axis] - position[axis]) * outward[axis] > Epsilon;
            return moved || pushing ? door : null;
        }
    }
}
