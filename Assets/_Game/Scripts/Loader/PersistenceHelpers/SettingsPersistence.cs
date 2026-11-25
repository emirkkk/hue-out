using _Game.Scripts.Base.Helper;

namespace _Game.Scripts.Loader.PersistenceHelpers
{
    public class SettingsPersistence : BasePersistence
    {
        private const string SettingsKey = "Settings";

        private const int SoundIndex = 0;
        private const int MusicIndex = 1;
        private const int VibrationIndex = 2;

        private const int DefaultFlags = (1 << SoundIndex) | (1 << MusicIndex) | (1 << VibrationIndex);

        private int flags;

        public SettingsPersistence(IPersistenceStorage storage) : base(storage)
        {
            flags = LoadInt(SettingsKey, DefaultFlags);
        }

        public bool Sound
        {
            get => IsSet(SoundIndex);
            set => Set(SoundIndex, value);
        }

        public bool Music
        {
            get => IsSet(MusicIndex);
            set => Set(MusicIndex, value);
        }

        public bool Vibration
        {
            get => IsSet(VibrationIndex);
            set => Set(VibrationIndex, value);
        }

        private bool IsSet(int index)
        {
            return BitwiseHelper.IsBitSetAtPosition(flags, index);
        }

        private void Set(int index, bool value)
        {
            flags = BitwiseHelper.SetBitAtPositionInt(flags, index, value);
            SaveInt(SettingsKey, flags);
        }
    }
}
