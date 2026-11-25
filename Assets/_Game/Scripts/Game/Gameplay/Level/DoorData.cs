using System;

namespace _Game.Scripts.Game.Gameplay.Level
{
    [Serializable]
    public class DoorData
    {
        public BoardSide side;
        public int start;
        public int length = 1;
        public BlockColor color;
    }
}
