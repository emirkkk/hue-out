using UnityEngine;

namespace _Game.Scripts.Game.Gameplay.View
{
    public static class PieceRotation
    {
        private static readonly Quaternion[] Yaws =
        {
            Quaternion.identity,
            Quaternion.Euler(0f, 90f, 0f),
            Quaternion.Euler(0f, 180f, 0f),
            Quaternion.Euler(0f, 270f, 0f)
        };

        public static Quaternion FacingAxis(int x, int y)
        {
            if (y > 0)
            {
                return Yaws[0];
            }

            if (x > 0)
            {
                return Yaws[1];
            }

            return y < 0 ? Yaws[2] : Yaws[3];
        }

        public static Quaternion FacingDiagonal(int x, int y)
        {
            if (x > 0)
            {
                return y > 0 ? Yaws[0] : Yaws[1];
            }

            return y < 0 ? Yaws[2] : Yaws[3];
        }
    }
}
