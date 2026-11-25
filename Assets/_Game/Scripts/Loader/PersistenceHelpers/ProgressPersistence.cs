using _Game.Scripts.Base.Helper;

namespace _Game.Scripts.Loader.PersistenceHelpers
{
    public class ProgressPersistence : BasePersistence
    {
        private const string ProgressKey = "Progress";

        public const int CurrentSchemaVersion = 1;

        private const int SchemaVersionStartIndex = 0;
        private const int SchemaVersionEndIndex = 7;
        private const int CurrentLevelIndexStartIndex = 8;
        private const int CurrentLevelIndexEndIndex = 23;

        private long data;

        public ProgressPersistence(IPersistenceStorage storage) : base(storage)
        {
            data = LoadLong(ProgressKey, 0L);
            if (SchemaVersion == 0)
            {
                data = BitwiseHelper.UpdateLong(data, CurrentSchemaVersion, SchemaVersionStartIndex, SchemaVersionEndIndex);
            }
        }

        public int SchemaVersion => BitwiseHelper.ExtractInt(data, SchemaVersionStartIndex, SchemaVersionEndIndex);

        public int CurrentLevelIndex
        {
            get => BitwiseHelper.ExtractInt(data, CurrentLevelIndexStartIndex, CurrentLevelIndexEndIndex);
            set
            {
                data = BitwiseHelper.UpdateLong(data, value, CurrentLevelIndexStartIndex, CurrentLevelIndexEndIndex);
                SaveLong(ProgressKey, data);
            }
        }
    }
}
