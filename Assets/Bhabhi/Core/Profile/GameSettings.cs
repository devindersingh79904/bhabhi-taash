using Bhabhi.Core.Engine;

namespace Bhabhi.Core.Profile
{
    public enum Language { Hinglish, English, Hindi }
    public enum TableTheme { Classic, Green, Midnight }
    public enum Handedness { Center, Right, Left }
    public enum LoserLabel { Bhabhi, Pabho, Donkey }

    /// <summary>Persistent preferences. Defaults follow game-rules.md §6.</summary>
    public sealed class GameSettings
    {
        public Language Language { get; set; } = Language.English;
        public TableTheme Theme { get; set; } = TableTheme.Green;
        public Handedness Handedness { get; set; } = Handedness.Center;
        public LoserLabel LoserLabel { get; set; } = LoserLabel.Bhabhi;
        public LastCardMode LastCardMode { get; set; } = LastCardMode.WasteDraw;
        public bool Sound { get; set; } = true;
        public bool Vibration { get; set; } = true;
        public bool ShowLegalCards { get; set; } = true;
        public bool FourColorDeck { get; set; }
        public bool ReduceMotion { get; set; }
        public bool SeenIntro { get; set; }

        /// <summary>App version whose news were shown; empty in saves from before this was kept.</summary>
        public string SeenVersion { get; set; } = string.Empty;

        /// <summary>Version code the player answered Later to, and the day (since 1970) they did.</summary>
        public int PostponedVersion { get; set; }
        public int PostponedDay { get; set; }

        public bool FastBots { get; set; }
        public bool OneTapPlay { get; set; }

        /// <summary>Plays the only allowed card for the player.</summary>
        public bool AutoPlay { get; set; }

        public bool Trick1Protected { get; set; } = true;
        public bool StrictAceLead { get; set; } = true;
        public bool TakeFromLeft { get; set; } = true;

        public MatchSettings ToMatchSettings(int playerCount, int dealerSeat) =>
            new MatchSettings(playerCount, dealerSeat, Trick1Protected, StrictAceLead, LastCardMode, TakeFromLeft);
    }
}
