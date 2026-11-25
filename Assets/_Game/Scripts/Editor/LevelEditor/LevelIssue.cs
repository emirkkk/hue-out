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

        public LevelIssue(LevelIssueSeverity severity, string message)
        {
            this.severity = severity;
            this.message = message;
        }
    }
}
