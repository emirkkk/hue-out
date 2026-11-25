using System;
using _Game.Scripts.Base.Helper;
using NUnit.Framework;

namespace _Game.Tests.Editor
{
    public class BitwiseHelperTests
    {
        [Test]
        public void SetBit_ThenRead_ReturnsSetState()
        {
            var value = BitwiseHelper.SetBitAtPosition(0L, 40, true);
            Assert.IsTrue(BitwiseHelper.IsBitSetAtPosition(value, 40));
            Assert.IsFalse(BitwiseHelper.IsBitSetAtPosition(value, 39));

            value = BitwiseHelper.SetBitAtPosition(value, 40, false);
            Assert.AreEqual(0L, value);
        }

        [Test]
        public void UpdateLong_WritesRange_WithoutTouchingNeighbours()
        {
            const long neighbours = (1L << 7) | (1L << 24);
            var value = BitwiseHelper.UpdateLong(neighbours, 0xABCD, 8, 23);

            Assert.AreEqual(0xABCD, BitwiseHelper.ExtractInt(value, 8, 23));
            Assert.IsTrue(BitwiseHelper.IsBitSetAtPosition(value, 7));
            Assert.IsTrue(BitwiseHelper.IsBitSetAtPosition(value, 24));
        }

        [Test]
        public void UpdateLong_TruncatesValuesWiderThanTheRange()
        {
            var value = BitwiseHelper.UpdateLong(0L, 0x1FF, 0, 7);
            Assert.AreEqual(0xFF, BitwiseHelper.ExtractInt(value, 0, 7));
            Assert.IsFalse(BitwiseHelper.IsBitSetAtPosition(value, 8));
        }

        [Test]
        public void Range_EndingAtTopBit_IsHandled()
        {
            // 1L << 64 wraps to 1L in C#; the helper must not depend on that shift.
            var value = BitwiseHelper.UpdateLong(0x0FL, 0x3, 62, 63);
            Assert.AreEqual(3L, BitwiseHelper.Extract(value, 62, 63));
            Assert.AreEqual(0x0FL, BitwiseHelper.Extract(value, 0, 61));
        }

        [Test]
        public void FullWidthRanges_RoundTrip()
        {
            Assert.AreEqual(-1L, BitwiseHelper.Extract(-1L, 0, 63));
            Assert.AreEqual(long.MinValue, BitwiseHelper.UpdateLong(0L, long.MinValue, 0, 63));
            Assert.AreEqual(int.MinValue, BitwiseHelper.UpdateInt(0, int.MinValue, 0, 31));
            Assert.AreEqual(unchecked((int)0x80000005), BitwiseHelper.UpdateInt(5, 1, 31, 31));
        }

        [Test]
        public void InvalidRanges_Throw()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => BitwiseHelper.Extract(0L, 5, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => BitwiseHelper.Extract(0L, 0, 64));
            Assert.Throws<ArgumentOutOfRangeException>(() => BitwiseHelper.UpdateInt(0, 1, 0, 32));
            Assert.Throws<ArgumentOutOfRangeException>(() => BitwiseHelper.IsBitSetAtPosition(0L, -1));
        }
    }
}
