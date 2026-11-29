using System;
using _Game.Scripts.Game.Gameplay.Core;
using _Game.Scripts.Game.Gameplay.Level;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace _Game.Tests.Editor
{
    public sealed class TestLevel : IDisposable
    {
        public LevelData Data { get; }

        public TestLevel(int width, int height, int timeLimitSeconds = 60)
        {
            Data = ScriptableObject.CreateInstance<LevelData>();
            Data.width = width;
            Data.height = height;
            Data.timeLimitSeconds = timeLimitSeconds;
        }

        public TestLevel Block(BlockShapeType shape, BlockColor color, int x, int y, int rotation = 0)
        {
            Data.blocks.Add(new BlockData { shape = shape, color = color, position = new Vector2Int(x, y), rotation = rotation });
            return this;
        }

        public TestLevel Door(BoardSide side, int start, int length, BlockColor color)
        {
            Data.doors.Add(new DoorData { side = side, start = start, length = length, color = color });
            return this;
        }

        public LevelSession Start()
        {
            return new LevelSession(Data);
        }

        public void Dispose()
        {
            Object.DestroyImmediate(Data);
        }

        public static void DragTo(LevelSession session, BlockModel block, Vector2 target, int steps = 1)
        {
            Assert.IsTrue(session.BeginDrag(block), "BeginDrag failed");
            var from = session.DragPosition;
            for (var i = 1; i <= steps; i++)
            {
                session.Drag(Vector2.Lerp(from, target, (float)i / steps));
            }
        }
    }
}
