using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public class LevelPlacement
    {
        private LevelData level;
        private int[] occupancy;
        private bool[] outsideBlocks = new bool[0];
        private int[] overlappedBlocks = new int[0];

        public void Rebuild(LevelData newLevel)
        {
            level = newLevel;
            var size = level.width * level.height;
            if (occupancy == null || occupancy.Length != size)
            {
                occupancy = new int[size];
            }

            for (var i = 0; i < size; i++)
            {
                occupancy[i] = -1;
            }

            var blockCount = level.blocks.Count;
            if (outsideBlocks.Length != blockCount)
            {
                outsideBlocks = new bool[blockCount];
                overlappedBlocks = new int[blockCount];
            }

            for (var blockIndex = 0; blockIndex < blockCount; blockIndex++)
            {
                outsideBlocks[blockIndex] = false;
                overlappedBlocks[blockIndex] = -1;
                var block = level.blocks[blockIndex];
                var cells = BlockShapeLibrary.GetCells(block.shape, block.rotation);
                for (var i = 0; i < cells.Count; i++)
                {
                    var cell = block.position + cells[i];
                    if (!level.IsInside(cell))
                    {
                        outsideBlocks[blockIndex] = true;
                        continue;
                    }

                    var index = ToIndex(cell);
                    if (occupancy[index] < 0)
                    {
                        occupancy[index] = blockIndex;
                    }
                    else if (overlappedBlocks[blockIndex] < 0)
                    {
                        overlappedBlocks[blockIndex] = occupancy[index];
                    }
                }
            }
        }

        public bool IsOutside(int blockIndex)
        {
            return outsideBlocks[blockIndex];
        }

        public int GetOverlappedBlock(int blockIndex)
        {
            return overlappedBlocks[blockIndex];
        }

        public int CountOutsideBlocks()
        {
            var count = 0;
            for (var i = 0; i < outsideBlocks.Length; i++)
            {
                if (outsideBlocks[i])
                {
                    count++;
                }
            }

            return count;
        }

        public bool Matches(LevelData otherLevel)
        {
            return level == otherLevel && occupancy != null && occupancy.Length == otherLevel.width * otherLevel.height && outsideBlocks.Length == otherLevel.blocks.Count;
        }

        public int GetBlockAt(Vector2Int cell)
        {
            return level.IsInside(cell) ? occupancy[ToIndex(cell)] : -1;
        }

        public bool CanPlaceBlock(int ignoredBlockIndex, BlockShapeType shape, int rotation, Vector2Int position)
        {
            var cells = BlockShapeLibrary.GetCells(shape, rotation);
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = position + cells[i];
                if (!level.IsInside(cell))
                {
                    return false;
                }

                var blockIndex = GetBlockAt(cell);
                if (blockIndex >= 0 && blockIndex != ignoredBlockIndex)
                {
                    return false;
                }
            }

            return true;
        }

        public bool CanPlaceDoor(int ignoredDoorIndex, BoardSide side, int start, int length)
        {
            if (length < 1 || start < 0 || start + length > level.GetSideLength(side))
            {
                return false;
            }

            for (var i = 0; i < level.doors.Count; i++)
            {
                var door = level.doors[i];
                if (i != ignoredDoorIndex && door.side == side && start < door.start + door.length && door.start < start + length)
                {
                    return false;
                }
            }

            return true;
        }

        public int FindDoorAt(BoardSide side, int index)
        {
            for (var i = 0; i < level.doors.Count; i++)
            {
                var door = level.doors[i];
                if (door.side == side && index >= door.start && index < door.start + door.length)
                {
                    return i;
                }
            }

            return -1;
        }

        private int ToIndex(Vector2Int cell)
        {
            return cell.y * level.width + cell.x;
        }
    }
}
