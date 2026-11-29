using System;
using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public class LevelSession : IReadOnlyLevelSession
    {
        private readonly List<BlockModel> blocks;
        private readonly List<DoorModel> doors;
        private readonly MoveController moveController;
        private readonly BoardModel board;

        public LevelData Data { get; }
        public int Width => board.Width;
        public int Height => board.Height;
        public IReadOnlyList<BlockModel> Blocks => blocks;
        public IReadOnlyList<DoorModel> Doors => doors;
        IReadOnlyList<IBlockState> IReadOnlyLevelSession.Blocks => blocks;
        public LevelState State { get; private set; }
        public float TimeRemaining { get; private set; }
        public int SecondsRemaining { get; private set; }
        public int RemainingBlockCount { get; private set; }
        public BlockModel DraggedBlock { get; private set; }
        public Vector2 DragPosition { get; private set; }
        IBlockState IReadOnlyLevelSession.DraggedBlock => DraggedBlock;

        public event Action<IBlockState> OnBlockGrabbed;
        public event Action<IBlockState> OnBlockMoved;
        public event Action<IBlockState> OnBlockReleased;
        public event Action<IBlockState, DoorModel> OnBlockExited;
        public event Action<int> OnSecondsChanged;
        public event Action<LevelState> OnStateChanged;

        public LevelSession(LevelData data)
        {
            Data = data;
            board = new BoardModel(data.width, data.height);
            TimeRemaining = data.timeLimitSeconds;
            SecondsRemaining = data.timeLimitSeconds;

            doors = new List<DoorModel>(data.doors.Count);
            for (var i = 0; i < data.doors.Count; i++)
            {
                doors.Add(new DoorModel(data.doors[i]));
            }

            blocks = new List<BlockModel>(data.blocks.Count);
            for (var i = 0; i < data.blocks.Count; i++)
            {
                var block = new BlockModel(i, data.blocks[i]);
                blocks.Add(block);
                board.Place(block);
            }

            RemainingBlockCount = blocks.Count;
            moveController = new MoveController(board, doors);
        }

        public void Tick(float deltaTime)
        {
            if (State != LevelState.Playing)
            {
                return;
            }

            SetTimeRemaining(TimeRemaining - deltaTime);
            if (TimeRemaining <= 0f)
            {
                EndDrag();
                SetState(LevelState.Failed);
            }
        }

        public void DebugSetTimeRemaining(float seconds)
        {
            if (State == LevelState.Playing)
            {
                SetTimeRemaining(seconds);
            }
        }

        public void DebugFinish(LevelState state)
        {
            if (State != LevelState.Playing || state == LevelState.Playing)
            {
                return;
            }

            EndDrag();
            SetState(state);
        }

        public BlockModel GetBlockAt(Vector2Int cell)
        {
            for (var i = 0; i < blocks.Count; i++)
            {
                if (!blocks[i].IsExited && blocks[i].Contains(cell))
                {
                    return blocks[i];
                }
            }

            return null;
        }

        public BlockModel FindBlockNear(Vector2 point, float radius)
        {
            BlockModel nearest = null;
            var nearestSqrDistance = radius * radius;
            for (var i = 0; i < blocks.Count; i++)
            {
                var block = blocks[i];
                if (block.IsExited)
                {
                    continue;
                }

                var cells = block.Cells;
                for (var c = 0; c < cells.Count; c++)
                {
                    var center = block.Position + cells[c];
                    var dx = Mathf.Max(Mathf.Abs(point.x - center.x) - 0.5f, 0f);
                    var dy = Mathf.Max(Mathf.Abs(point.y - center.y) - 0.5f, 0f);
                    var sqrDistance = dx * dx + dy * dy;
                    if (sqrDistance <= nearestSqrDistance)
                    {
                        nearestSqrDistance = sqrDistance;
                        nearest = block;
                    }
                }
            }

            return nearest;
        }

        public bool BeginDrag(BlockModel block)
        {
            if (State != LevelState.Playing || DraggedBlock != null || block == null || block.IsExited)
            {
                return false;
            }

            board.Remove(block);
            DraggedBlock = block;
            DragPosition = block.Position;
            OnBlockGrabbed?.Invoke(block);
            return true;
        }

        public void Drag(Vector2 target)
        {
            if (DraggedBlock == null)
            {
                return;
            }

            var result = moveController.Move(DraggedBlock, DragPosition, target);
            if (result.position != DragPosition)
            {
                DragPosition = result.position;
                DraggedBlock.Position = MoveController.ToCell(DragPosition);
                OnBlockMoved?.Invoke(DraggedBlock);
            }

            if (result.exitDoor != null)
            {
                ExitDraggedBlock(result.exitDoor);
            }
        }

        public void EndDrag()
        {
            if (DraggedBlock == null)
            {
                return;
            }

            var block = DraggedBlock;
            block.Position = MoveController.ToCell(DragPosition);
            board.Place(block);
            DraggedBlock = null;
            OnBlockReleased?.Invoke(block);
        }

        private void ExitDraggedBlock(DoorModel door)
        {
            var block = DraggedBlock;
            DraggedBlock = null;
            block.MarkExited();
            RemainingBlockCount--;
            OnBlockExited?.Invoke(block, door);

            if (RemainingBlockCount == 0)
            {
                SetState(LevelState.Won);
            }
        }

        private void SetTimeRemaining(float seconds)
        {
            TimeRemaining = Mathf.Max(0f, seconds);
            var wholeSeconds = Mathf.CeilToInt(TimeRemaining);
            if (wholeSeconds == SecondsRemaining)
            {
                return;
            }

            SecondsRemaining = wholeSeconds;
            OnSecondsChanged?.Invoke(wholeSeconds);
        }

        private void SetState(LevelState state)
        {
            if (State == state)
            {
                return;
            }

            State = state;
            OnStateChanged?.Invoke(state);
        }
    }
}
