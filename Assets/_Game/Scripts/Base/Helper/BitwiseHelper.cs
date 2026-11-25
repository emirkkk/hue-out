using System;

namespace _Game.Scripts.Base.Helper
{
    public static class BitwiseHelper
    {
        public static bool IsBitSetAtPosition(long number, int position)
        {
            ValidatePosition(position, 64);
            return (number & (1L << position)) != 0;
        }

        public static long SetBitAtPosition(long number, int position, bool set)
        {
            ValidatePosition(position, 64);
            return set ? number | (1L << position) : number & ~(1L << position);
        }

        public static int SetBitAtPositionInt(int number, int position, bool set)
        {
            ValidatePosition(position, 32);
            return set ? number | (1 << position) : number & ~(1 << position);
        }

        public static long Extract(long fromNumber, int fromPosition, int toPosition)
        {
            ValidatePositionRange(fromPosition, toPosition, 64);
            return (fromNumber >> fromPosition) & CreateValueMask(toPosition - fromPosition + 1);
        }

        public static int ExtractInt(long fromNumber, int fromPosition, int toPosition)
        {
            return (int)Extract(fromNumber, fromPosition, toPosition);
        }

        public static byte ExtractByte(long fromNumber, int fromPosition, int toPosition)
        {
            return (byte)Extract(fromNumber, fromPosition, toPosition);
        }

        public static int UpdateInt(int toNumber, int number, int fromPosition, int toPosition)
        {
            ValidatePositionRange(fromPosition, toPosition, 32);
            return (int)UpdateBits(toNumber, number, fromPosition, toPosition);
        }

        public static long UpdateLong(long toNumber, long number, int fromPosition, int toPosition)
        {
            ValidatePositionRange(fromPosition, toPosition, 64);
            return UpdateBits(toNumber, number, fromPosition, toPosition);
        }

        private static long UpdateBits(long toNumber, long number, int fromPosition, int toPosition)
        {
            var valueMask = CreateValueMask(toPosition - fromPosition + 1);
            var clearedNumber = toNumber & ~(valueMask << fromPosition);
            return clearedNumber | ((number & valueMask) << fromPosition);
        }

        private static long CreateValueMask(int bitCount)
        {
            return bitCount >= 64 ? -1L : (1L << bitCount) - 1;
        }

        private static void ValidatePosition(int position, int bitWidth)
        {
            if (position < 0 || position >= bitWidth)
            {
                throw new ArgumentOutOfRangeException(nameof(position), $"Position must be between 0 and {bitWidth - 1}.");
            }
        }

        private static void ValidatePositionRange(int fromPosition, int toPosition, int bitWidth)
        {
            if (fromPosition < 0 || toPosition >= bitWidth || fromPosition > toPosition)
            {
                throw new ArgumentOutOfRangeException(nameof(fromPosition),
                    $"Positions must be between 0 and {bitWidth - 1}, and fromPosition must be less than or equal to toPosition.");
            }
        }
    }
}
