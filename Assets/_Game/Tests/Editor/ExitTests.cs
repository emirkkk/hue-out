using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using NUnit.Framework;
using UnityEngine;

namespace _Game.Tests.Editor
{
    public class ExitTests
    {
        [Test]
        public void MatchingDoor_BlockExits()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 1)
                .Block(BlockShapeType.Single, BlockColor.Blue, 0, 0)
                .Door(BoardSide.Right, 1, 1, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];
            DoorModel exitDoor = null;
            session.OnBlockExited += (_, door) => exitDoor = door;

            TestLevel.DragTo(session, block, new Vector2(5f, 1f), 10);

            Assert.IsTrue(block.IsExited);
            Assert.AreSame(session.Doors[0], exitDoor);
            Assert.IsNull(session.DraggedBlock);
            Assert.AreEqual(1, session.RemainingBlockCount);
            Assert.AreEqual(LevelState.Playing, session.State);
        }

        [Test]
        public void WrongColourDoor_BlockStaysOnBoard()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 1)
                .Door(BoardSide.Right, 1, 1, BlockColor.Blue);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(5f, 1f), 10);
            session.EndDrag();

            Assert.IsFalse(block.IsExited);
            Assert.AreEqual(new Vector2Int(2, 1), block.Position);
            Assert.AreEqual(1, session.RemainingBlockCount);
        }

        [Test]
        public void MatchingDoorOnAnotherRow_BlockStaysOnBoard()
        {
            using var level = new TestLevel(3, 4)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 0)
                .Door(BoardSide.Right, 3, 1, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(5f, 0f), 10);
            session.EndDrag();

            Assert.IsFalse(block.IsExited);
            Assert.AreEqual(new Vector2Int(2, 0), block.Position);
        }

        [Test]
        public void DoorShorterThanBlock_BlockStaysOnBoard()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.Domino, BlockColor.Red, 0, 0, 1)
                .Door(BoardSide.Right, 0, 1, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(5f, 0f), 10);
            session.EndDrag();

            Assert.IsFalse(block.IsExited);
            Assert.AreEqual(new Vector2Int(2, 0), block.Position);
        }

        [Test]
        public void ConcaveBlock_ExitsTowardsItsOpening_WhenNotchIsEmpty()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.U, BlockColor.Red, 0, 0)
                .Door(BoardSide.Top, 0, 3, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(0f, 4f), 10);

            Assert.IsTrue(block.IsExited);
        }

        [Test]
        public void ConcaveBlock_CannotExitTowardsItsOpening_WhenBlockSitsInNotch()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.U, BlockColor.Red, 0, 1)
                .Block(BlockShapeType.Single, BlockColor.Blue, 1, 2)
                .Door(BoardSide.Top, 0, 3, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(0f, 4f), 10);
            session.EndDrag();

            Assert.IsFalse(block.IsExited);
            Assert.AreEqual(new Vector2Int(0, 1), block.Position);
            Assert.AreEqual(new Vector2Int(1, 2), session.Blocks[1].Position);
        }

        [Test]
        public void ConcaveBlock_ExitsAwayFromBlockInNotch()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.U, BlockColor.Red, 0, 0)
                .Block(BlockShapeType.Single, BlockColor.Blue, 1, 1)
                .Door(BoardSide.Bottom, 0, 3, BlockColor.Red);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(0f, -3f), 10);

            Assert.IsTrue(block.IsExited);
            Assert.AreEqual(new Vector2Int(1, 1), session.Blocks[1].Position);
        }

        [Test]
        public void ExitedBlock_NoLongerBlocksMovement()
        {
            using var level = new TestLevel(3, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 2, 1)
                .Block(BlockShapeType.Single, BlockColor.Blue, 0, 1)
                .Door(BoardSide.Right, 1, 1, BlockColor.Red);
            var session = level.Start();
            var red = session.Blocks[0];
            var blue = session.Blocks[1];

            TestLevel.DragTo(session, red, new Vector2(4f, 1f), 5);
            Assert.IsTrue(red.IsExited);
            Assert.IsNull(session.GetBlockAt(new Vector2Int(2, 1)));

            TestLevel.DragTo(session, blue, new Vector2(2f, 1f), 5);
            session.EndDrag();
            Assert.AreEqual(new Vector2Int(2, 1), blue.Position);
        }
    }
}
