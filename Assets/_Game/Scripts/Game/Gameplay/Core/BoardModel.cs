namespace _Game.Scripts.Game.Gameplay.Core
{
    public class BoardModel
    {
        private readonly int[] rows;

        public int Width { get; }
        public int Height { get; }

        public BoardModel(int width, int height)
        {
            Width = width;
            Height = height;
            rows = new int[height];
        }

        public bool CanPlace(BlockModel block, int x, int y)
        {
            var size = block.Size;
            if (x < 0 || y < 0 || x + size.x > Width || y + size.y > Height)
            {
                return false;
            }

            for (var row = 0; row < size.y; row++)
            {
                if (((block.GetRowMask(row) << x) & rows[y + row]) != 0)
                {
                    return false;
                }
            }

            return true;
        }

        public bool IsOccupied(int x, int y)
        {
            return (rows[y] & (1 << x)) != 0;
        }

        public void Place(BlockModel block)
        {
            var position = block.Position;
            for (var row = 0; row < block.Size.y; row++)
            {
                rows[position.y + row] |= block.GetRowMask(row) << position.x;
            }
        }

        public void Remove(BlockModel block)
        {
            var position = block.Position;
            for (var row = 0; row < block.Size.y; row++)
            {
                rows[position.y + row] &= ~(block.GetRowMask(row) << position.x);
            }
        }
    }
}
