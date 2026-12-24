using System;
using System.Linq;
using Bhabhi.Core.Engine;

namespace Bhabhi.Core.Profile
{
    /// <summary>Where a match was played. Each mode has its own score, and its name is part of the save format.</summary>
    public enum ScoreMode
    {
        /// <summary>Solo against bots on this phone.</summary>
        Offline,

        /// <summary>Rooms with other phones. Nothing records to it yet.</summary>
        Online,
    }

    /// <summary>Lifetime statistics for one <see cref="ScoreMode"/>.</summary>
    public sealed class ScoreCard
    {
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
        /// Records a finished match for the given seat.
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

        public void Reset() => GamesPlayed = Escapes = BhabhiCount = WinStreak = BestStreak = LossStreak = WorstStreak = Conceded = Points = 0;
    }
}
