using System;
using System.Collections.Generic;
using System.Linq;

namespace Bhabhi.Core.Profile
{
    /// <summary>Local player identity, with a separate score for each play mode.</summary>
    public sealed class PlayerProfile
    {
        public const string DefaultName = "Player";
        public const int MaxNameLength = 16;

        private readonly Dictionary<ScoreMode, ScoreCard> _scores =
            Enum.GetValues(typeof(ScoreMode)).Cast<ScoreMode>().ToDictionary(mode => mode, _ => new ScoreCard());

        private string _name = DefaultName;

        public string Name
        {
            get => _name;
            set => _name = PlayerNames.Clean(value) ?? DefaultName;
        }

        public int Avatar { get; set; }

        public IReadOnlyDictionary<ScoreMode, ScoreCard> Scores => _scores;

        public ScoreCard Score(ScoreMode mode) => _scores[mode];
    }
}
