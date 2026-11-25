using System;
using Cysharp.Threading.Tasks;

namespace _Game.Scripts.Base.Command
{
    public class TaskCommand : BaseCommand
    {
        private readonly Func<UniTask> task;

        public TaskCommand(Func<UniTask> task)
        {
            this.task = task;
        }

        protected override async UniTask ExecuteAsync()
        {
            await task();
            Complete();
        }

        public override string ToString() => task.Method.Name;
    }
}
