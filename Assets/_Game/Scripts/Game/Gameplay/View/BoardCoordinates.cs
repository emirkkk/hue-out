using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public readonly struct BoardCoordinates
    {
        private readonly float halfWidth;
        private readonly float halfHeight;

        public readonly int width;
        public readonly int height;
        public readonly float cellSize;

        public BoardCoordinates(int width, int height, float cellSize)
        {
            this.width = width;
            this.height = height;
            this.cellSize = cellSize;
            halfWidth = (width - 1) * 0.5f;
            halfHeight = (height - 1) * 0.5f;
        }

        public Vector3 CellToWorld(Vector2 cell)
        {
            return new Vector3((cell.x - halfWidth) * cellSize, 0f, (cell.y - halfHeight) * cellSize);
        }

        public Vector2 WorldToCell(Vector3 world)
        {
            return new Vector2(world.x / cellSize + halfWidth, world.z / cellSize + halfHeight);
        }

        public Vector3 DirectionToWorld(Vector2Int direction)
        {
            return new Vector3(direction.x, 0f, direction.y);
        }

        public Bounds GetBounds(float border, float height)
        {
            var size = new Vector3((width + border * 2f) * cellSize, height, (this.height + border * 2f) * cellSize);
            return new Bounds(new Vector3(0f, height * 0.5f, 0f), size);
        }
    }
}
