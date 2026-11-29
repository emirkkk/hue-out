using _Game.Scripts.Game.Gameplay.Level;
using NUnit.Framework;
using UnityEngine;

namespace _Game.Tests.Editor
{
    public class MovementTests
    {
        [Test]
        public void Drag_StopsAtBoardEdge()
        {
            using var level = new TestLevel(4, 4).Block(BlockShapeType.Single, BlockColor.Red, 1, 1);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(10f, 1f));
            Assert.AreEqual(new Vector2Int(3, 1), block.Position);

            session.Drag(new Vector2(-10f, -10f));
            session.EndDrag();
            Assert.AreEqual(new Vector2Int(0, 0), block.Position);
        }

        [Test]
        public void Drag_StopsAgainstAnotherBlock()
        {
            using var level = new TestLevel(6, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 1)
                .Block(BlockShapeType.Single, BlockColor.Blue, 3, 1);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(5f, 1f), 10);
            session.EndDrag();

            Assert.AreEqual(new Vector2Int(2, 1), block.Position);
        }

        [Test]
        public void Drag_SingleLargeJump_DoesNotTunnelThroughBlocks()
        {
            using var level = new TestLevel(8, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 1)
                .Block(BlockShapeType.Single, BlockColor.Blue, 2, 1);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(7f, 1f));
            session.EndDrag();

            Assert.AreEqual(new Vector2Int(1, 1), block.Position);
        }

        [Test]
        public void Drag_DiagonallyIntoBlock_SlidesAlongIt()
        {
            using var level = new TestLevel(4, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 0)
                .Block(BlockShapeType.Single, BlockColor.Blue, 1, 0);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(3f, 1f), 10);
            session.EndDrag();

            Assert.AreEqual(new Vector2Int(3, 1), block.Position);
            Assert.AreEqual(new Vector2Int(1, 0), session.Blocks[1].Position);
        }

        [Test]
        public void Drag_ConcaveBlock_WrapsAroundBlockInItsNotch_ThenStops()
        {
            using var level = new TestLevel(5, 3)
                .Block(BlockShapeType.U, BlockColor.Red, 0, 0)
                .Block(BlockShapeType.Single, BlockColor.Blue, 1, 2);
            var session = level.Start();
            var block = session.Blocks[0];

            TestLevel.DragTo(session, block, new Vector2(0f, 2f), 10);
            session.EndDrag();

            Assert.AreEqual(new Vector2Int(0, 1), block.Position);
        }

        [Test]
        public void Release_SnapsToNearestCell_AndBlocksOthersThere()
        {
            using var level = new TestLevel(6, 3)
                .Block(BlockShapeType.Single, BlockColor.Red, 0, 1)
                .Block(BlockShapeType.Single, BlockColor.Blue, 5, 1);
            var session = level.Start();
            var red = session.Blocks[0];
            var blue = session.Blocks[1];

            TestLevel.DragTo(session, red, new Vector2(2.6f, 1f), 5);
            session.EndDrag();
            Assert.AreEqual(new Vector2Int(3, 1), red.Position);
            Assert.AreSame(red, session.GetBlockAt(new Vector2Int(3, 1)));

            TestLevel.DragTo(session, blue, new Vector2(0f, 1f), 10);
            session.EndDrag();
            Assert.AreEqual(new Vector2Int(4, 1), blue.Position);
        }
    }
}
