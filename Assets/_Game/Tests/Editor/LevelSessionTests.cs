using System.Collections.Generic;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using NUnit.Framework;
using UnityEngine;

namespace _Game.Tests.Editor
{
    public class LevelSessionTests
    {
        private static TestLevel CreateTwoBlockLevel(int timeLimitSeconds = 60)
        {
            return new TestLevel(3, 3, timeLimitSeconds)
                .Block(BlockShapeType.Single, BlockColor.Red, 2, 2)
                .Block(BlockShapeType.Single, BlockColor.Blue, 2, 0)
                .Door(BoardSide.Right, 2, 1, BlockColor.Red)
                .Door(BoardSide.Right, 0, 1, BlockColor.Blue);
        }

        [Test]
        public void ExitingLastBlock_WinsLevel()
        {
            using var level = CreateTwoBlockLevel();
            var session = level.Start();
            var states = new List<LevelState>();
            session.OnStateChanged += states.Add;

            TestLevel.DragTo(session, session.Blocks[0], new Vector2(4f, 2f), 5);
            Assert.AreEqual(LevelState.Playing, session.State);
            Assert.AreEqual(0, states.Count);

            TestLevel.DragTo(session, session.Blocks[1], new Vector2(4f, 0f), 5);
            Assert.AreEqual(LevelState.Won, session.State);
            Assert.AreEqual(0, session.RemainingBlockCount);
            CollectionAssert.AreEqual(new[] { LevelState.Won }, states);
        }

        [Test]
        public void AfterWin_TimerStops()
        {
            using var level = new TestLevel(3, 3, 5)
                .Block(BlockShapeType.Single, BlockColor.Red, 2, 1)
                .Door(BoardSide.Right, 1, 1, BlockColor.Red);
            var session = level.Start();
            session.Tick(1f);
            TestLevel.DragTo(session, session.Blocks[0], new Vector2(4f, 1f), 5);

            session.Tick(100f);

            Assert.AreEqual(LevelState.Won, session.State);
            Assert.AreEqual(4f, session.TimeRemaining);
        }

        [Test]
        public void Timer_CountsDownInWholeSeconds_AndFailsAtZero()
        {
            using var level = CreateTwoBlockLevel(3);
            var session = level.Start();
            var reportedSeconds = new List<int>();
            session.OnSecondsChanged += reportedSeconds.Add;

            session.Tick(0.4f);
            Assert.AreEqual(3, session.SecondsRemaining);
            session.Tick(0.6f);
            session.Tick(1.5f);
            Assert.AreEqual(LevelState.Playing, session.State);
            Assert.AreEqual(1, session.SecondsRemaining);

            session.Tick(0.5f);
            Assert.AreEqual(LevelState.Failed, session.State);
            Assert.AreEqual(0f, session.TimeRemaining);
            CollectionAssert.AreEqual(new[] { 2, 1, 0 }, reportedSeconds);
        }

        [Test]
        public void TimeRunsOut_WhileDragging_FailsAndReleasesBlockOnNearestCell()
        {
            using var level = new TestLevel(4, 3, 10).Block(BlockShapeType.Single, BlockColor.Red, 0, 1);
            var session = level.Start();
            var block = session.Blocks[0];
            var released = 0;
            session.OnBlockReleased += _ => released++;

            TestLevel.DragTo(session, block, new Vector2(1.7f, 1f), 4);
            session.Tick(11f);

            Assert.AreEqual(LevelState.Failed, session.State);
            Assert.IsNull(session.DraggedBlock);
            Assert.AreEqual(1, released);
            Assert.AreEqual(new Vector2Int(2, 1), block.Position);
            Assert.AreSame(block, session.GetBlockAt(new Vector2Int(2, 1)));
            Assert.IsFalse(session.BeginDrag(block));
        }

        [Test]
        public void TimeRunsOut_WhileDraggingTowardsDoor_BlockDoesNotExit()
        {
            using var level = new TestLevel(4, 3, 10)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 1)
                .Door(BoardSide.Right, 1, 1, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(1f, 1f), 2);
            session.Tick(10f);
            session.Drag(new Vector2(6f, 1f));

            Assert.AreEqual(LevelState.Failed, session.State);
            Assert.IsFalse(block.IsExited);
            Assert.AreEqual(1, session.RemainingBlockCount);
        }

        [Test]
        public void NewSession_FromSameData_StartsFromInitialState()
        {
            using var level = CreateTwoBlockLevel(30);
            var first = level.Start();
            TestLevel.DragTo(first, first.Blocks[0], new Vector2(4f, 2f), 5);
            TestLevel.DragTo(first, first.Blocks[1], new Vector2(0f, 0f), 5);
            first.EndDrag();
            first.Tick(12f);

            var restarted = level.Start();

            Assert.AreEqual(LevelState.Playing, restarted.State);
            Assert.AreEqual(30f, restarted.TimeRemaining);
            Assert.AreEqual(2, restarted.RemainingBlockCount);
            Assert.IsFalse(restarted.Blocks[0].IsExited);
            Assert.AreEqual(new Vector2Int(2, 2), restarted.Blocks[0].Position);
            Assert.AreEqual(new Vector2Int(2, 0), restarted.Blocks[1].Position);
            Assert.AreEqual(new Vector2Int(2, 0), level.Data.blocks[1].position);
        }
    }
}
