using System;
using System.Linq;
using Bhabhi.Core.Engine;

namespace Bhabhi.Core.Profile
{
    /// <summary>Local player identity and lifetime statistics.</summary>
    public sealed class PlayerProfile
    {
        public const string DefaultName = "Player";
        public const int MaxNameLength = 16;

        private string _name = DefaultName;

        public string Name
        {
            get => _name;
            set => _name = PlayerNames.Clean(value) ?? DefaultName;
        }

        public int Avatar { get; set; }
        public int GamesPlayed { get; set; }
        public int Escapes { get; set; }
        public int BhabhiCount { get; set; }
        public int WinStreak { get; set; }
        public int BestStreak { get; set; }
        public int LossStreak { get; set; }
        public int WorstStreak { get; set; }
        public int Conceded { get; set; }
        public int Points { get; set; }

        /// <summary>Share of games finished safe, from 0 to 100.</summary>
        public double WinPercent() => GamesPlayed == 0 ? 0 : 100.0 * Escapes / GamesPlayed;

        /// <summary>
        /// Records a vs-bots match for the profile owner's seat; pass-and-play matches are not recorded.
        /// A seat that was still playing when someone else conceded counts as a game only.
        /// </summary>
        public void Record(MatchResult result, int seat)
        {
            if (result == null) throw new ArgumentNullException(nameof(result));
            GamesPlayed++;
            Points += result.PointsFor(seat);
            if (result.LoserSeat == seat)
            {
                WinStreak = 0;
                LossStreak++;
                WorstStreak = Math.Max(WorstStreak, LossStreak);
                if (result.Reason == EndReason.Conceded) Conceded++;
                else BhabhiCount++;
                return;
            }
            if (!result.EscapeOrder.Contains(seat)) return;
            Escapes++;
            LossStreak = 0;
            WinStreak++;
            BestStreak = Math.Max(BestStreak, WinStreak);
        }

        /// <summary>Clears statistics but keeps the name and avatar.</summary>
        public void ResetStats() => GamesPlayed = Escapes = BhabhiCount = WinStreak = BestStreak = LossStreak = WorstStreak = Conceded = Points = 0;
    }
}
