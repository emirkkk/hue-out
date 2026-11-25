using System.Collections.Generic;
using System.Text;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Editor.LevelEditor
{
    public class LevelSolver
    {
        public const int DefaultStateLimit = 20000;

        private static readonly Vector2Int Exited = new(-1, -1);
        private static readonly Vector2Int[] Directions = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        private readonly int width;
        private readonly int height;
        private readonly List<BlockModel> blocks = new();
        private readonly List<DoorModel> doors = new();
        private readonly List<Vector2Int> reachable = new();
        private readonly List<Vector2Int> candidates = new();
        private readonly HashSet<Vector2Int> visited = new();
        private readonly Queue<Vector2Int> frontier = new();
        private readonly StringBuilder keyBuilder = new();

        private LevelSolver(LevelData level)
        {
            width = level.width;
            height = level.height;
            for (var i = 0; i < level.blocks.Count; i++)
            {
                blocks.Add(new BlockModel(i, level.blocks[i]));
            }

            for (var i = 0; i < level.doors.Count; i++)
            {
                doors.Add(new DoorModel(level.doors[i]));
            }
        }

        public static LevelSolveResult Solve(LevelData level, int stateLimit = DefaultStateLimit)
        {
            return new LevelSolver(level).Run(stateLimit);
        }

        private LevelSolveResult Run(int stateLimit)
        {
            var positions = new Vector2Int[blocks.Count];
            for (var i = 0; i < blocks.Count; i++)
            {
                positions[i] = blocks[i].Position;
            }

            var exits = 0;
            var repositions = 0;
            var explored = 0;
            while (CountAlive(positions) > 0)
            {
                if (TryExitAny(positions))
                {
                    exits++;
                    continue;
                }

                var next = FindNextExitState(positions, stateLimit, ref explored, out var steps);
                if (next == null)
                {
                    var status = explored >= stateLimit ? LevelSolveStatus.SearchLimit : LevelSolveStatus.Unsolvable;
                    return new LevelSolveResult(status, exits, repositions, explored);
                }

                positions = next;
                repositions += steps;
            }

            return new LevelSolveResult(LevelSolveStatus.Solved, exits, repositions, explored);
        }

        private bool TryExitAny(Vector2Int[] positions)
        {
            for (var i = 0; i < positions.Length; i++)
            {
                if (positions[i] != Exited && CanExit(positions, i))
                {
                    positions[i] = Exited;
                    return true;
                }
            }

            return false;
        }

        private Vector2Int[] FindNextExitState(Vector2Int[] start, int stateLimit, ref int explored, out int steps)
        {
            var parents = new Dictionary<string, string>();
            var states = new Dictionary<string, Vector2Int[]>();
            var queue = new Queue<string>();
            var startKey = GetKey(start);
            parents.Add(startKey, null);
            states.Add(startKey, start);
            queue.Enqueue(startKey);

            while (queue.Count > 0)
            {
                if (explored >= stateLimit)
                {
                    break;
                }

                explored++;
                var currentKey = queue.Dequeue();
                var current = states[currentKey];
                for (var i = 0; i < current.Length; i++)
                {
                    if (current[i] == Exited)
                    {
                        continue;
                    }

                    CollectReachable(current, i);
                    candidates.Clear();
                    candidates.AddRange(reachable);
                    for (var r = 0; r < candidates.Count; r++)
                    {
                        if (candidates[r] == current[i])
                        {
                            continue;
                        }

                        var next = (Vector2Int[])current.Clone();
                        next[i] = candidates[r];
                        var nextKey = GetKey(next);
                        if (parents.ContainsKey(nextKey))
                        {
                            continue;
                        }

                        parents.Add(nextKey, currentKey);
                        states.Add(nextKey, next);
                        if (CanAnyExit(next))
                        {
                            steps = CountSteps(parents, nextKey);
                            return next;
                        }

                        queue.Enqueue(nextKey);
                    }
                }
            }

            steps = 0;
            return null;
        }

        private static int CountSteps(Dictionary<string, string> parents, string key)
        {
            var steps = 0;
            while (parents[key] != null)
            {
                steps++;
                key = parents[key];
            }

            return steps;
        }

        private bool CanAnyExit(Vector2Int[] positions)
        {
            for (var i = 0; i < positions.Length; i++)
            {
                if (positions[i] != Exited && CanExit(positions, i))
                {
                    return true;
                }
            }

            return false;
        }

        private bool CanExit(Vector2Int[] positions, int index)
        {
            var board = CollectReachable(positions, index);
            var block = blocks[index];
            for (var i = 0; i < reachable.Count; i++)
            {
                if (ExitRule.FindExit(block, reachable[i], board, doors) != null)
                {
                    return true;
                }
            }

            return false;
        }

        private BoardModel CollectReachable(Vector2Int[] positions, int index)
        {
            var board = BuildBoard(positions, index);
            var block = blocks[index];
            reachable.Clear();
            visited.Clear();
            frontier.Clear();
            visited.Add(positions[index]);
            frontier.Enqueue(positions[index]);

            while (frontier.Count > 0)
            {
                var cell = frontier.Dequeue();
                reachable.Add(cell);
                for (var d = 0; d < Directions.Length; d++)
                {
                    var next = cell + Directions[d];
                    if (!visited.Contains(next) && board.CanPlace(block, next.x, next.y))
                    {
                        visited.Add(next);
                        frontier.Enqueue(next);
                    }
                }
            }

            return board;
        }

        private BoardModel BuildBoard(Vector2Int[] positions, int skipIndex)
        {
            var board = new BoardModel(width, height);
            for (var i = 0; i < positions.Length; i++)
            {
                if (i == skipIndex || positions[i] == Exited)
                {
                    continue;
                }

                blocks[i].Position = positions[i];
                board.Place(blocks[i]);
            }

            return board;
        }

        private string GetKey(Vector2Int[] positions)
        {
            keyBuilder.Clear();
            for (var i = 0; i < positions.Length; i++)
            {
                keyBuilder.Append((char)(positions[i] == Exited ? 0 : 1 + positions[i].x * 16 + positions[i].y));
            }

            return keyBuilder.ToString();
        }

        private static int CountAlive(Vector2Int[] positions)
        {
            var count = 0;
            for (var i = 0; i < positions.Length; i++)
            {
                if (positions[i] != Exited)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
