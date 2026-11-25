using System.Collections.Generic;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public class BlockMeshBuilder
    {
        private static readonly Vector2Int[] Diagonals =
        {
            new(1, 1),
            new(1, -1),
            new(-1, -1),
            new(-1, 1)
        };

        private readonly BoardVisualConfig config;
        private readonly MeshAssembler assembler = new();
        private readonly HashSet<Vector2Int> occupied = new();
        private readonly HashSet<Vector3Int> consumed = new();
        private readonly Dictionary<IReadOnlyList<Vector2Int>, Mesh> cache = new();

        public BlockMeshBuilder(BoardVisualConfig config)
        {
            this.config = config;
        }

        public Mesh Get(IReadOnlyList<Vector2Int> cells)
        {
            if (!cache.TryGetValue(cells, out var mesh))
            {
                mesh = Build(cells);
                cache.Add(cells, mesh);
            }

            return mesh;
        }

        public void Dispose()
        {
            foreach (var mesh in cache.Values)
            {
                Object.Destroy(mesh);
            }

            cache.Clear();
        }

        private Mesh Build(IReadOnlyList<Vector2Int> cells)
        {
            occupied.Clear();
            consumed.Clear();
            for (var i = 0; i < cells.Count; i++)
            {
                occupied.Add(cells[i]);
            }

            for (var i = 0; i < cells.Count; i++)
            {
                AddInnerCorners(cells[i]);
            }

            for (var i = 0; i < cells.Count; i++)
            {
                AddQuadrants(cells[i]);
            }

            var mesh = new Mesh { name = "Block" };
            assembler.Build(mesh);
            return mesh;
        }

        private void AddInnerCorners(Vector2Int cell)
        {
            for (var q = 0; q < Diagonals.Length; q++)
            {
                var diagonal = Diagonals[q];
                var hasSide = occupied.Contains(cell + new Vector2Int(diagonal.x, 0));
                var hasFront = occupied.Contains(cell + new Vector2Int(0, diagonal.y));
                if (!hasSide || !hasFront || occupied.Contains(cell + diagonal))
                {
                    continue;
                }

                consumed.Add(new Vector3Int(cell.x, cell.y, q));
                consumed.Add(new Vector3Int(cell.x + diagonal.x, cell.y, IndexOf(-diagonal.x, diagonal.y)));
                consumed.Add(new Vector3Int(cell.x, cell.y + diagonal.y, IndexOf(diagonal.x, -diagonal.y)));

                var corner = new Vector3(cell.x + diagonal.x * 0.5f, 0f, cell.y + diagonal.y * 0.5f) * config.cellSize;
                assembler.Add(config.blockInnerCorner, corner, PieceRotation.FacingDiagonal(diagonal.x, diagonal.y), config.cellSize);
            }
        }

        private void AddQuadrants(Vector2Int cell)
        {
            for (var q = 0; q < Diagonals.Length; q++)
            {
                if (consumed.Contains(new Vector3Int(cell.x, cell.y, q)))
                {
                    continue;
                }

                var diagonal = Diagonals[q];
                var hasSide = occupied.Contains(cell + new Vector2Int(diagonal.x, 0));
                var hasFront = occupied.Contains(cell + new Vector2Int(0, diagonal.y));
                var position = new Vector3(cell.x + diagonal.x * 0.25f, 0f, cell.y + diagonal.y * 0.25f) * config.cellSize;

                if (hasSide && hasFront)
                {
                    assembler.Add(config.blockCenter, position, Quaternion.identity, config.cellSize);
                }
                else if (hasSide)
                {
                    assembler.Add(config.blockEdge, position, PieceRotation.FacingAxis(0, diagonal.y), config.cellSize);
                }
                else if (hasFront)
                {
                    assembler.Add(config.blockEdge, position, PieceRotation.FacingAxis(diagonal.x, 0), config.cellSize);
                }
                else
                {
                    assembler.Add(config.blockOuterCorner, position, PieceRotation.FacingDiagonal(diagonal.x, diagonal.y), config.cellSize);
                }
            }
        }

        private static int IndexOf(int x, int y)
        {
            for (var i = 0; i < Diagonals.Length; i++)
            {
                if (Diagonals[i].x == x && Diagonals[i].y == y)
                {
                    return i;
                }
            }

            return -1;
        }
    }
}
