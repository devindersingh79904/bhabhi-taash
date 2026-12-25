using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;

namespace Bhabhi.Persistence
{
    /// <summary>
    /// Versioned "key=value" text with a checksum line. Reflection-free so IL2CPP stripping cannot break it.
    /// The checksum detects damage, not tampering.
    /// </summary>
    public static class SaveCodec
    {
        private const string Header = "bhabhi-save=1";
        private const string ChecksumKey = "checksum=";

        public static string Encode(SaveData data)
        {
            PlayerProfile p = data.Profile;
            GameSettings s = data.Settings;
            var body = new StringBuilder(Header).Append('\n');
            void Add(string key, object value) => body.Append(key).Append('=').Append(Convert.ToString(value, CultureInfo.InvariantCulture)).Append('\n');
            Add("name", p.Name);
            Add("avatar", p.Avatar);
            foreach (KeyValuePair<ScoreMode, ScoreCard> score in p.Scores)
            {
                string prefix = ScorePrefix(score.Key);
                ScoreCard c = score.Value;
                Add(prefix + "games", c.GamesPlayed);
                Add(prefix + "escapes", c.Escapes);
                Add(prefix + "bhabhi", c.BhabhiCount);
                Add(prefix + "streak", c.WinStreak);
                Add(prefix + "bestStreak", c.BestStreak);
                Add(prefix + "lossStreak", c.LossStreak);
                Add(prefix + "worstStreak", c.WorstStreak);
                Add(prefix + "conceded", c.Conceded);
                Add(prefix + "points", c.Points);
            }
            Add("language", s.Language);
            Add("theme", s.Theme);
            Add("hand", s.Handedness);
            Add("loserLabel", s.LoserLabel);
            Add("lastCard", s.LastCardMode);
            Add("sound", s.Sound);
            Add("vibration", s.Vibration);
            Add("showLegal", s.ShowLegalCards);
            Add("fourColor", s.FourColorDeck);
            Add("reduceMotion", s.ReduceMotion);
            Add("seenIntro", s.SeenIntro);
            Add("seenVersion", s.SeenVersion);
            Add("postponedVersion", s.PostponedVersion);
            Add("postponedDay", s.PostponedDay);
            Add("fastBots", s.FastBots);
            Add("oneTapPlay", s.OneTapPlay);
            Add("autoPlay", s.AutoPlay);
            Add("trick1Protected", s.Trick1Protected);
            Add("strictAce", s.StrictAceLead);
            Add("takeFromLeft", s.TakeFromLeft);
            if (data.Match != null) MatchCodec.Encode(data.Match, Add);
            return body + ChecksumKey + Checksum(body.ToString()) + "\n";
        }

        /// <summary>False when the text is damaged. Missing or unknown individual values keep their defaults; unknown ones are listed in <paramref name="ignored"/>.</summary>
        public static bool TryDecode(string text, out SaveData data, ICollection<string> ignored = null)
        {
            data = new SaveData();
            if (text == null) return false;
            int mark = text.LastIndexOf(ChecksumKey, StringComparison.Ordinal);
            if (mark < 0 || !text.StartsWith(Header + "\n", StringComparison.Ordinal)) return false;
            string body = text.Substring(0, mark);
            if (text.Substring(mark + ChecksumKey.Length).Trim() != Checksum(body)) return false;

            Dictionary<string, string> raw = body.Split('\n').Where(l => l.Contains("="))
                .GroupBy(l => l.Substring(0, l.IndexOf('=')))
                .ToDictionary(g => g.Key, g => g.Last().Substring(g.Key.Length + 1));
            var v = new Values(ignored, raw);

            PlayerProfile p = data.Profile;
            p.Name = v.Text("name", p.Name);
            p.Avatar = v.Count("avatar");
            foreach (KeyValuePair<ScoreMode, ScoreCard> score in p.Scores)
            {
                string prefix = ScorePrefix(score.Key);
                ScoreCard c = score.Value;
                c.GamesPlayed = v.Count(prefix + "games");
                c.Escapes = v.Count(prefix + "escapes");
                c.BhabhiCount = v.Count(prefix + "bhabhi");
                c.WinStreak = v.Count(prefix + "streak");
                c.BestStreak = v.Count(prefix + "bestStreak");
                c.LossStreak = v.Count(prefix + "lossStreak");
                c.WorstStreak = v.Count(prefix + "worstStreak");
                c.Conceded = v.Count(prefix + "conceded");
                c.Points = v.Count(prefix + "points");
            }

            GameSettings s = data.Settings;
            s.Language = v.Enum("language", s.Language);
            s.Theme = v.Enum("theme", s.Theme);
            s.Handedness = v.Enum("hand", s.Handedness);
            s.LoserLabel = v.Enum("loserLabel", s.LoserLabel);
            s.LastCardMode = v.Enum("lastCard", s.LastCardMode);
            s.Sound = v.Bool("sound", s.Sound);
            s.Vibration = v.Bool("vibration", s.Vibration);
            s.ShowLegalCards = v.Bool("showLegal", s.ShowLegalCards);
            s.FourColorDeck = v.Bool("fourColor", s.FourColorDeck);
            s.ReduceMotion = v.Bool("reduceMotion", s.ReduceMotion);
            s.SeenIntro = v.Bool("seenIntro", s.SeenIntro);
            s.SeenVersion = v.Text("seenVersion", s.SeenVersion);
            s.PostponedVersion = v.Count("postponedVersion");
            s.PostponedDay = v.Count("postponedDay");
            s.FastBots = v.Bool("fastBots", s.FastBots);
            s.OneTapPlay = v.Bool("oneTapPlay", s.OneTapPlay);
            s.AutoPlay = v.Bool("autoPlay", s.AutoPlay);
            s.Trick1Protected = v.Bool("trick1Protected", s.Trick1Protected);
            s.StrictAceLead = v.Bool("strictAce", s.StrictAceLead);
            s.TakeFromLeft = v.Bool("takeFromLeft", s.TakeFromLeft);

            if (!raw.Keys.Any(k => k.StartsWith(MatchCodec.Prefix, StringComparison.Ordinal))) return true;
            data.Match = MatchCodec.Decode(raw);
            if (data.Match == null) ignored?.Add("match");
            return true;
        }

        /// <summary>Offline has no prefix because its keys are older than the other modes.</summary>
        private static string ScorePrefix(ScoreMode mode) => mode == ScoreMode.Offline ? string.Empty : mode.ToString().ToLowerInvariant() + ".";

        private static string Checksum(string text)
        {
            uint hash = 2166136261;
            foreach (byte b in Encoding.UTF8.GetBytes(text)) hash = unchecked((hash ^ b) * 16777619);
            return hash.ToString("x8", CultureInfo.InvariantCulture);
        }

        private sealed class Values
        {
            private readonly ICollection<string> _ignored;
            private readonly Dictionary<string, string> _raw;

            public Values(ICollection<string> ignored, Dictionary<string, string> raw)
            {
                _ignored = ignored;
                _raw = raw;
            }

            private delegate bool Parser<T>(string raw, out T value);

            public string Text(string key, string fallback) => _raw.TryGetValue(key, out string raw) ? raw : fallback;

            public int Int(string key) => Parse(key, 0, (string raw, out int n) => int.TryParse(raw, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out n));

            public int Count(string key) => Math.Max(0, Int(key));

            public bool Bool(string key, bool fallback) => Parse(key, fallback, bool.TryParse);

            public T Enum<T>(string key, T fallback) where T : struct, Enum =>
                Parse(key, fallback, (string raw, out T value) => System.Enum.TryParse(raw, out value) && System.Enum.IsDefined(typeof(T), value));

            private T Parse<T>(string key, T fallback, Parser<T> parser)
            {
                if (!_raw.TryGetValue(key, out string raw)) return fallback;
                if (parser(raw, out T value)) return value;
                _ignored?.Add(key);
                return fallback;
            }
        }
    }
}
