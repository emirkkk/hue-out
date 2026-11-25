namespace _Game.Scripts.UI
{
    public static class TimeTextCache
    {
        private const int MaxCachedSeconds = 3599;

        private static readonly string[] texts = new string[MaxCachedSeconds + 1];

        public static string Get(int seconds)
        {
            if (seconds < 0)
            {
                seconds = 0;
            }

            if (seconds > MaxCachedSeconds)
            {
                seconds = MaxCachedSeconds;
            }

            return texts[seconds] ??= $"{seconds / 60}:{seconds % 60:00}";
        }
    }
}
