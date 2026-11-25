using System;
using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Level;
using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public class LevelSession
    {
        private readonly List<BlockModel> blocks;
        private readonly List<DoorModel> doors;
        private readonly MoveController moveController;

        public LevelData Data { get; }
        public BoardModel Board { get; }
        public IReadOnlyList<BlockModel> Blocks => blocks;
        public IReadOnlyList<DoorModel> Doors => doors;
        public LevelState State { get; private set; }
        public float TimeRemaining { get; private set; }
        public int SecondsRemaining { get; private set; }
        public int RemainingBlockCount { get; private set; }
        public BlockModel DraggedBlock { get; private set; }

        public event Action<BlockModel> OnBlockMoved;
        public event Action<BlockModel, DoorModel> OnBlockExited;
        public event Action<int> OnSecondsChanged;
        public event Action<LevelState> OnStateChanged;

        public LevelSession(LevelData data)
        {
            Data = data;
            Board = new BoardModel(data.width, data.height);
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
                Board.Place(block);
            }

            RemainingBlockCount = blocks.Count;
            moveController = new MoveController(Board, doors);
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

#if UNITY_EDITOR || DEVELOPMENT_BUILD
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
#endif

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

        public bool BeginDrag(BlockModel block)
        {
            if (State != LevelState.Playing || DraggedBlock != null || block == null || block.IsExited)
            {
                return false;
            }

            Board.Remove(block);
            DraggedBlock = block;
            return true;
        }

        public void Drag(Vector2 target)
        {
            if (DraggedBlock == null)
            {
                return;
            }

            var result = moveController.Move(DraggedBlock, target);
            if (result.position != DraggedBlock.Position)
            {
                DraggedBlock.Position = result.position;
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

            Board.Place(DraggedBlock);
            DraggedBlock = null;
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
