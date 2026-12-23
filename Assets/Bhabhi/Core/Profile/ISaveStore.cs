namespace Bhabhi.Core.Profile
{
    public sealed class SaveData
    {
        public PlayerProfile Profile { get; } = new PlayerProfile();
        public GameSettings Settings { get; } = new GameSettings();
    }

    public interface ISaveStore
    {
        /// <summary>Never throws for missing or damaged data; returns defaults instead.</summary>
        SaveData Load();

        /// <summary>Returns false when the data could not be written.</summary>
        bool Save(SaveData data);
    }
}
