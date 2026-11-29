using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public class BlockModel : IBlockState
    {
        private readonly int[] rowMasks;

        public int Id { get; }
        public BlockColor Color { get; }
        public IReadOnlyList<Vector2Int> Cells { get; }
        public Vector2Int Size { get; }
        public Vector2Int Position { get; set; }
        public bool IsExited { get; private set; }

        public BlockModel(int id, BlockData data)
        {
            Id = id;
            Color = data.color;
            Position = data.position;
            Cells = BlockShapeLibrary.GetCells(data.shape, data.rotation);
            Size = BlockShapeLibrary.GetSize(data.shape, data.rotation);

            rowMasks = new int[Size.y];
            for (var i = 0; i < Cells.Count; i++)
            {
                rowMasks[Cells[i].y] |= 1 << Cells[i].x;
            }
        }

        public int GetRowMask(int row)
        {
            return rowMasks[row];
        }

        public bool Contains(Vector2Int cell)
        {
            var local = cell - Position;
            if (local.x < 0 || local.y < 0 || local.x >= Size.x || local.y >= Size.y)
            {
                return false;
            }

            return (rowMasks[local.y] & (1 << local.x)) != 0;
        }

        public void MarkExited()
        {
            IsExited = true;
        }
    }
}
