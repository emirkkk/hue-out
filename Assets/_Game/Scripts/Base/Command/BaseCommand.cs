using System;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Base.Command
{
    public abstract class BaseCommand
    {
        public bool IsRunning { get; private set; }

        public event Action<BaseCommand> OnCompleted;

        protected abstract UniTask ExecuteAsync();

        public void Execute()
        {
            IsRunning = true;
            ExecuteAsync().Forget();
        }

        public void Complete()
        {
            if (!IsRunning)
            {
                return;
            }

            IsRunning = false;
            OnCompleted?.Invoke(this);
        }
    }
}
