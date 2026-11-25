#if (UNITY_EDITOR || DEVELOPMENT_BUILD) && !DISABLE_SRDEBUGGER
using System.ComponentModel;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Debugging;
using StompyRobot.SRDebugger.Scripts;

namespace StompyRobot.SROptions.Categories
{
    public class SROptionsResource
    {
        private const int CoinStep = 1000;

        [Category("Resource")]
        [Sort(0)]
        public int Coins
        {
            get => App.UserManager.ResourceData.Coins.Amount;
            set => DebugActions.SetCoins(value);
        }

        [Category("Resource")]
        [Sort(1)]
        [DisplayName("+1000 Coins")]
        public void AddCoins()
        {
            DebugActions.SetCoins(App.UserManager.ResourceData.Coins.Amount + CoinStep);
        }
    }
}
#endif
