namespace _Game.Scripts.Editor.LevelEditor
{
    public enum LevelSolveStatus
    {
        Solved = 0,
        Unsolvable = 1,
        SearchLimit = 2,
    }

    public readonly struct LevelSolveResult
    {
        public readonly LevelSolveStatus status;
        public readonly int exits;
        public readonly int repositions;
        public readonly int exploredStates;

        public LevelSolveResult(LevelSolveStatus status, int exits, int repositions, int exploredStates)
        {
            this.status = status;
            this.exits = exits;
            this.repositions = repositions;
            this.exploredStates = exploredStates;
        }

        public int Moves => exits + repositions;
    }
}
