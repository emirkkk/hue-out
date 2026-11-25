using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public static class LevelValidator
    {
        public static bool HasErrors(List<LevelIssue> issues)
        {
            for (var i = 0; i < issues.Count; i++)
            {
                if (issues[i].severity == LevelIssueSeverity.Error)
                {
                    return true;
                }
            }

            return false;
        }

        public static void Validate(LevelData level, List<LevelIssue> issues)
        {
            issues.Clear();

            if (level.timeLimitSeconds <= 0)
            {
                AddError(issues, "Time limit must be greater than zero.");
            }

            if (level.blocks.Count == 0)
            {
                AddError(issues, "Level has no blocks.");
            }

            ValidateBlockPlacement(level, issues);
            ValidateDoorPlacement(level, issues);
            ValidateColors(level, issues);
        }

        private static void ValidateBlockPlacement(LevelData level, List<LevelIssue> issues)
        {
            var occupancy = new int[level.width * level.height];
            for (var i = 0; i < occupancy.Length; i++)
            {
                occupancy[i] = -1;
            }

            for (var blockIndex = 0; blockIndex < level.blocks.Count; blockIndex++)
            {
                var block = level.blocks[blockIndex];
                var cells = BlockShapeLibrary.GetCells(block.shape, block.rotation);
                for (var i = 0; i < cells.Count; i++)
                {
                    var cell = block.position + cells[i];
                    if (!level.IsInside(cell))
                    {
                        AddError(issues, $"Block {blockIndex + 1} is outside the board.");
                        break;
                    }

                    var index = cell.y * level.width + cell.x;
                    if (occupancy[index] >= 0)
                    {
                        AddError(issues, $"Block {blockIndex + 1} overlaps block {occupancy[index] + 1}.");
                        break;
                    }

                    occupancy[index] = blockIndex;
                }
            }
        }

        private static void ValidateDoorPlacement(LevelData level, List<LevelIssue> issues)
        {
            for (var doorIndex = 0; doorIndex < level.doors.Count; doorIndex++)
            {
                var door = level.doors[doorIndex];
                if (door.length < 1 || door.start < 0 || door.start + door.length > level.GetSideLength(door.side))
                {
                    AddError(issues, $"Door {doorIndex + 1} does not fit on the {door.side} edge.");
                    continue;
                }

                for (var otherIndex = 0; otherIndex < doorIndex; otherIndex++)
                {
                    var other = level.doors[otherIndex];
                    if (other.side == door.side && door.start < other.start + other.length && other.start < door.start + door.length)
                    {
                        AddError(issues, $"Door {doorIndex + 1} overlaps door {otherIndex + 1}.");
                    }
                }
            }
        }

        private static void ValidateColors(LevelData level, List<LevelIssue> issues)
        {
            for (var blockIndex = 0; blockIndex < level.blocks.Count; blockIndex++)
            {
                var block = level.blocks[blockIndex];
                var size = BlockShapeLibrary.GetSize(block.shape, block.rotation);
                var hasDoor = false;
                var fitsDoor = false;
                for (var doorIndex = 0; doorIndex < level.doors.Count; doorIndex++)
                {
                    var door = level.doors[doorIndex];
                    if (door.color != block.color)
                    {
                        continue;
                    }

                    hasDoor = true;
                    if (GetSpanAlongSide(size, door.side) <= door.length)
                    {
                        fitsDoor = true;
                        break;
                    }
                }

                if (!hasDoor)
                {
                    AddError(issues, $"Block {blockIndex + 1} ({block.color}) has no {block.color} door.");
                }
                else if (!fitsDoor)
                {
                    AddError(issues, $"Block {blockIndex + 1} ({block.color}) is too wide for every {block.color} door.");
                }
            }

            for (var doorIndex = 0; doorIndex < level.doors.Count; doorIndex++)
            {
                var door = level.doors[doorIndex];
                if (!HasBlockOfColor(level, door.color))
                {
                    issues.Add(new LevelIssue(LevelIssueSeverity.Warning, $"Door {doorIndex + 1} ({door.color}) has no matching block."));
                }
            }
        }

        public static int GetSpanAlongSide(Vector2Int blockSize, BoardSide side)
        {
            return side == BoardSide.Top || side == BoardSide.Bottom ? blockSize.x : blockSize.y;
        }

        private static bool HasBlockOfColor(LevelData level, BlockColor color)
        {
            for (var i = 0; i < level.blocks.Count; i++)
            {
                if (level.blocks[i].color == color)
                {
                    return true;
                }
            }

            return false;
        }

        private static void AddError(List<LevelIssue> issues, string message)
        {
            issues.Add(new LevelIssue(LevelIssueSeverity.Error, message));
        }
    }
}
