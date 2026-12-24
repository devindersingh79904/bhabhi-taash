using Bhabhi.Core.Session;

namespace Bhabhi.Core.Profile
{
    public sealed class SaveData
    {
        public PlayerProfile Profile { get; } = new PlayerProfile();
        public GameSettings Settings { get; } = new GameSettings();

        /// <summary>The match to offer again, or null. It shares the file with the score, so a result is counted exactly once.</summary>
        public SavedMatch Match { get; set; }
    }

    public interface ISaveStore
    {
        /// <summary>Never throws for missing or damaged data; returns defaults instead.</summary>
        SaveData Load();

        /// <summary>Returns false when the data could not be written.</summary>
        bool Save(SaveData data);
    }
}
