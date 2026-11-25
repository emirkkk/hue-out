using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Base.Manager
{
    public interface IManager
    {
        UniTask Initialize();
    }

    public interface IUpdatable : IManager
    {
        void Update();
    }
}
