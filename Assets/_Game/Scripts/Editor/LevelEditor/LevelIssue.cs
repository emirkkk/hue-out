namespace _Game.Scripts.Editor.LevelEditor
{
    public enum LevelIssueSeverity
    {
        Warning = 0,
        Error = 1,
    }

    public readonly struct LevelIssue
    {
        public readonly LevelIssueSeverity severity;
        public readonly string message;
        public readonly int blockIndex;
        public readonly int doorIndex;

        public LevelIssue(LevelIssueSeverity severity, string message, int blockIndex = -1, int doorIndex = -1)
        {
            this.severity = severity;
            this.message = message;
            this.blockIndex = blockIndex;
            this.doorIndex = doorIndex;
        }

        public bool HasTarget => blockIndex >= 0 || doorIndex >= 0;
    }
}
