using System;
using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Level
{
    public static class BlockShapeLibrary
    {
        public const int RotationCount = 4;

        private static readonly Vector2Int[][][] cells;
        private static readonly Vector2Int[][] sizes;

        public static readonly BlockShapeType[] Shapes = (BlockShapeType[])Enum.GetValues(typeof(BlockShapeType));

        static BlockShapeLibrary()
        {
            cells = new Vector2Int[Shapes.Length][][];
            sizes = new Vector2Int[Shapes.Length][];
            for (var i = 0; i < Shapes.Length; i++)
            {
                var shape = Shapes[i];
                cells[(int)shape] = new Vector2Int[RotationCount][];
                sizes[(int)shape] = new Vector2Int[RotationCount];

                var rotated = GetBaseCells(shape);
                for (var rotation = 0; rotation < RotationCount; rotation++)
                {
                    sizes[(int)shape][rotation] = Normalize(rotated);
                    cells[(int)shape][rotation] = rotated;
                    rotated = RotateClockwise(rotated);
                }
            }
        }

        public static IReadOnlyList<Vector2Int> GetCells(BlockShapeType shape, int rotation)
        {
            return cells[(int)shape][WrapRotation(rotation)];
        }

        public static Vector2Int GetSize(BlockShapeType shape, int rotation)
        {
            return sizes[(int)shape][WrapRotation(rotation)];
        }

        public static int WrapRotation(int rotation)
        {
            return ((rotation % RotationCount) + RotationCount) % RotationCount;
        }

        private static Vector2Int[] RotateClockwise(Vector2Int[] source)
        {
            var result = new Vector2Int[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                result[i] = new Vector2Int(source[i].y, -source[i].x);
            }

            return result;
        }

        private static Vector2Int Normalize(Vector2Int[] shapeCells)
        {
            var min = new Vector2Int(int.MaxValue, int.MaxValue);
            var max = new Vector2Int(int.MinValue, int.MinValue);
            for (var i = 0; i < shapeCells.Length; i++)
            {
                min = Vector2Int.Min(min, shapeCells[i]);
                max = Vector2Int.Max(max, shapeCells[i]);
            }

            for (var i = 0; i < shapeCells.Length; i++)
            {
                shapeCells[i] -= min;
            }

            return max - min + Vector2Int.one;
        }

        private static Vector2Int[] GetBaseCells(BlockShapeType shape)
        {
            return shape switch
            {
                BlockShapeType.Single => new[] { new Vector2Int(0, 0) },
                BlockShapeType.Domino => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0) },
                BlockShapeType.I3 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0) },
                BlockShapeType.Corner3 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1) },
                BlockShapeType.Square => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
                BlockShapeType.I4 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(3, 0) },
                BlockShapeType.L4 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
                BlockShapeType.J4 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(1, 2) },
                BlockShapeType.T4 => new[] { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1) },
                BlockShapeType.S4 => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(1, 1), new Vector2Int(2, 1) },
                BlockShapeType.Z4 => new[] { new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(1, 1) },
                BlockShapeType.Plus => new[] { new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2) },
                BlockShapeType.BigL => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(0, 2) },
                BlockShapeType.U => new[] { new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(2, 1) },
                _ => throw new ArgumentOutOfRangeException(nameof(shape), shape, null)
            };
        }
    }
}
