using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public readonly struct LevelEditorLayout
    {
        private readonly Vector2 origin;
        private readonly int width;
        private readonly int height;

        public readonly float cellSize;

        public LevelEditorLayout(Rect canvas, int width, int height, float padding)
        {
            this.width = width;
            this.height = height;
            var ringWidth = width + 2;
            var ringHeight = height + 2;
            cellSize = Mathf.Floor(Mathf.Min((canvas.width - padding * 2f) / ringWidth, (canvas.height - padding * 2f) / ringHeight));
            cellSize = Mathf.Max(cellSize, 8f);
            var boardSize = new Vector2(ringWidth * cellSize, ringHeight * cellSize);
            origin = canvas.center - boardSize * 0.5f;
        }

        public Rect BoardRect => new Rect(origin, new Vector2((width + 2) * cellSize, (height + 2) * cellSize));

        public Rect GetCellRect(Vector2Int cell)
        {
            return GetRingRect(cell.x + 1, height - cell.y);
        }

        public Rect GetDoorSlotRect(BoardSide side, int index)
        {
            return side switch
            {
                BoardSide.Top => GetRingRect(index + 1, 0),
                BoardSide.Bottom => GetRingRect(index + 1, height + 1),
                BoardSide.Left => GetRingRect(0, height - index),
                _ => GetRingRect(width + 1, height - index)
            };
        }

        public Rect GetDoorRect(BoardSide side, int start, int length)
        {
            var first = GetDoorSlotRect(side, start);
            var last = GetDoorSlotRect(side, start + length - 1);
            return Rect.MinMaxRect(Mathf.Min(first.xMin, last.xMin), Mathf.Min(first.yMin, last.yMin), Mathf.Max(first.xMax, last.xMax), Mathf.Max(first.yMax, last.yMax));
        }

        public Rect GetRingRect(int ringX, int ringY)
        {
            return new Rect(origin.x + ringX * cellSize, origin.y + ringY * cellSize, cellSize, cellSize);
        }

        public bool TryGetCell(Vector2 mousePosition, out Vector2Int cell)
        {
            GetRingCoordinates(mousePosition, out var ringX, out var ringY);
            cell = new Vector2Int(ringX - 1, height - ringY);
            return ringX >= 1 && ringX <= width && ringY >= 1 && ringY <= height;
        }

        public bool TryGetDoorSlot(Vector2 mousePosition, out BoardSide side, out int index)
        {
            GetRingCoordinates(mousePosition, out var ringX, out var ringY);
            var insideX = ringX >= 1 && ringX <= width;
            var insideY = ringY >= 1 && ringY <= height;

            if (insideX && ringY == 0)
            {
                side = BoardSide.Top;
                index = ringX - 1;
                return true;
            }

            if (insideX && ringY == height + 1)
            {
                side = BoardSide.Bottom;
                index = ringX - 1;
                return true;
            }

            if (insideY && ringX == 0)
            {
                side = BoardSide.Left;
                index = height - ringY;
                return true;
            }

            if (insideY && ringX == width + 1)
            {
                side = BoardSide.Right;
                index = height - ringY;
                return true;
            }

            side = BoardSide.Top;
            index = -1;
            return false;
        }

        private void GetRingCoordinates(Vector2 mousePosition, out int ringX, out int ringY)
        {
            ringX = Mathf.FloorToInt((mousePosition.x - origin.x) / cellSize);
            ringY = Mathf.FloorToInt((mousePosition.y - origin.y) / cellSize);
        }
    }
}
