using System.Collections.Generic;
using _Game.Scripts.Base.Manager;
using _Game.Scripts.Base.Popup;

namespace _Game.Scripts.Base.Command
{
    public static class CommandManager
    {
        private static readonly List<BaseCommand> commands = new(8);

        private static BaseCommand currentCommand;

        public static bool HasCommands => commands.Count > 0;

        public static void Add(BaseCommand command, bool addFirst = false)
        {
            if (addFirst)
            {
                commands.Insert(0, command);
            }
            else
            {
                commands.Add(command);
            }

            command.OnCompleted += HandleCompleted;
            ExecuteNext();
        }

        public static bool ContainsPopup(BasePopup popup)
        {
            for (var i = 0; i < commands.Count; i++)
            {
                if (commands[i] is PopupCommand popupCommand && popupCommand.Popup == popup)
                {
                    return true;
                }
            }

            return false;
        }

        public static void Reset()
        {
            for (var i = 0; i < commands.Count; i++)
            {
                commands[i].OnCompleted -= HandleCompleted;
            }

            commands.Clear();
            currentCommand = null;
        }

        private static void ExecuteNext()
        {
            if (currentCommand != null || commands.Count == 0)
            {
                return;
            }

            currentCommand = commands[0];
            Log.D($"Execute command: {currentCommand}", LogTags.Command);
            currentCommand.Execute();
        }

        private static void HandleCompleted(BaseCommand command)
        {
            command.OnCompleted -= HandleCompleted;
            commands.Remove(command);
            if (command != currentCommand)
            {
                return;
            }

            currentCommand = null;
            ExecuteNext();
        }
    }
}
