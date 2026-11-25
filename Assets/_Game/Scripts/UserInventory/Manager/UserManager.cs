using _Game.Scripts.Base.Manager;
using _Game.Scripts.UserInventory.Data;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.UserInventory.Manager
{
    public class UserManager : IManager
    {
        public ResourceData ResourceData { get; private set; }

        public UniTask Initialize()
        {
            ResourceData = new ResourceData(App.PersistenceManager.Resource);
            return UniTask.CompletedTask;
        }
    }
}
