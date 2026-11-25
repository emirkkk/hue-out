using _Game.Scripts.Game.Gameplay.Level;

namespace _Game.Scripts.Game.Gameplay.Core
{
    public class DoorModel
    {
        public BoardSide Side { get; }
        public int Start { get; }
        public int Length { get; }
        public BlockColor Color { get; }

        public DoorModel(DoorData data)
        {
            Side = data.side;
            Start = data.start;
            Length = data.length;
            Color = data.color;
        }
    }
}
