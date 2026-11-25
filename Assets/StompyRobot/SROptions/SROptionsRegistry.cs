#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && !DISABLE_SRDEBUGGER
using StompyRobot.SRDebugger.Scripts;
using StompyRobot.SROptions.Categories;

namespace StompyRobot.SROptions
{
    public static class SROptionsRegistry
    {
        public static void Init()
        {
            if (SRDebug.IsInitialized)
            {
                return;
            }

            SRDebug.Init();
            SRDebug.Instance.AddOptionContainer(new SROptionsLevel());
            SRDebug.Instance.AddOptionContainer(new SROptionsResource());
        }
    }
}
#endif
