using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Randomness;
using Bhabhi.Persistence;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class ProfileAndSaveTests
    {
        private string _dir;
        private string _path;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "bhabhi-" + Path.GetRandomFileName());
            _path = Path.Combine(_dir, "save.txt");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static MatchResult Result(int loser, EndReason reason = EndReason.LastPlayerHolding) =>
            new MatchResult(loser, reason, loser == 0 ? new[] { 1, 2, 3 } : new[] { 0, 1, 2 }, 10, 4);

        [Test]
        public void StatsSeparateEscapesLossesAndConcessions()
        {
            var p = new ScoreCard();
            p.Record(Result(3), 0);
            p.Record(Result(3), 0);
            p.Record(Result(0), 0);
            p.Record(Result(0, EndReason.Conceded), 0);
            Assert.That(new[] { p.GamesPlayed, p.Escapes, p.BhabhiCount, p.Conceded, p.WinStreak, p.BestStreak, p.Points },
                Is.EqualTo(new[] { 4, 2, 1, 1, 0, 2, 10 }));
        }

        [Test]
        public void StreaksCountWinsAndLossesAndKeepTheLongest()
        {
            var p = new ScoreCard();
            Assert.That(p.WinPercent(), Is.Zero, "no games yet");
            void Play(string games)
            {
                foreach (char g in games) p.Record(g == 'W' ? Result(3) : Result(0, g == 'L' ? EndReason.LastPlayerHolding : EndReason.Conceded), 0);
            }
            int[] Streaks() => new[] { p.WinStreak, p.BestStreak, p.LossStreak, p.WorstStreak };
            Play("WWW");
            Assert.That(Streaks(), Is.EqualTo(new[] { 3, 3, 0, 0 }));
            Play("LCL");
            Assert.That(Streaks(), Is.EqualTo(new[] { 0, 3, 3, 3 }), "giving up is a loss too");
            Play("W");
            Assert.That(Streaks(), Is.EqualTo(new[] { 1, 3, 0, 3 }));
            Play("LL");
            Assert.That(Streaks(), Is.EqualTo(new[] { 0, 3, 2, 3 }), "a shorter streak never replaces the longest");
            Assert.That(p.WinPercent(), Is.EqualTo(400.0 / 9).Within(1e-9));
        }

        [Test]
        public void ASaveFromBeforeLosingStreaksKeepsItsScore()
        {
            var d = new SaveData();
            d.Profile.Score(ScoreMode.Offline).Record(Result(3), 0);
            string old = string.Join("\n", SaveCodec.Encode(d).Split('\n').Where(l => !l.StartsWith("lossStreak") && !l.StartsWith("worstStreak") && !l.StartsWith("checksum")));
            uint hash = 2166136261;
            foreach (byte b in System.Text.Encoding.UTF8.GetBytes(old)) hash = unchecked((hash ^ b) * 16777619);
            Assert.That(SaveCodec.TryDecode(old + "checksum=" + hash.ToString("x8") + "\n", out SaveData back));
            Assert.That(new[] { back.Profile.Score(ScoreMode.Offline).GamesPlayed, back.Profile.Score(ScoreMode.Offline).Escapes, back.Profile.Score(ScoreMode.Offline).BestStreak, back.Profile.Score(ScoreMode.Offline).LossStreak, back.Profile.Score(ScoreMode.Offline).WorstStreak },
                Is.EqualTo(new[] { 1, 1, 1, 0, 0 }));
        }

        [Test]
        public void SaveRoundTripsEveryField()
        {
            var d = new SaveData();
            int next = 1;
            foreach (object part in new object[] { d.Profile, d.Settings }.Concat(d.Profile.Scores.Values))
                foreach (PropertyInfo p in part.GetType().GetProperties().Where(p => p.CanWrite)) p.SetValue(part, Different(p, p.GetValue(part), next++));
            Assert.That(new FileSaveStore(_path).Save(d));
            SaveData back = new FileSaveStore(_path).Load();
            foreach (PropertyInfo p in typeof(PlayerProfile).GetProperties().Where(p => p.CanWrite)) Assert.That(p.GetValue(back.Profile), Is.EqualTo(p.GetValue(d.Profile)), p.Name);
            foreach (ScoreMode mode in Enum.GetValues(typeof(ScoreMode)))
                foreach (PropertyInfo p in typeof(ScoreCard).GetProperties()) Assert.That(p.GetValue(back.Profile.Score(mode)), Is.EqualTo(p.GetValue(d.Profile.Score(mode))), mode + " " + p.Name);
            foreach (PropertyInfo p in typeof(GameSettings).GetProperties()) Assert.That(p.GetValue(back.Settings), Is.EqualTo(p.GetValue(d.Settings)), p.Name);
        }

        /// <summary>A value that differs from the default, and for numbers from every other field.</summary>
        private static object Different(PropertyInfo p, object current, int unique)
        {
            if (p.PropertyType == typeof(bool)) return !(bool)current;
            if (p.PropertyType == typeof(int)) return unique;
            if (p.PropertyType == typeof(string)) return "ਦੇਵ=checksum=";
            Array values = Enum.GetValues(p.PropertyType);
            return values.GetValue((Array.IndexOf(values, current) + 1) % values.Length);
        }

        [Test]
        public void NegativePointsFromOlderVersionsBecomeZero()
        {
            var d = new SaveData();
            d.Profile.Score(ScoreMode.Offline).Points = -9;
            new FileSaveStore(_path).Save(d);
            Assert.That(new FileSaveStore(_path).Load().Profile.Score(ScoreMode.Offline).Points, Is.Zero);
        }

        [Test]
        public void ResetClearsStatsButKeepsIdentity()
        {
            var profile = new PlayerProfile { Name = "Asha", Avatar = 2 };
            ScoreCard p = profile.Score(ScoreMode.Offline);
            p.Record(Result(3), 0);
            p.Record(Result(0), 0);
            p.Reset();
            Assert.That((profile.Name, profile.Avatar), Is.EqualTo(("Asha", 2)));
            Assert.That(new[] { p.GamesPlayed, p.Escapes, p.BhabhiCount, p.Conceded, p.WinStreak, p.BestStreak, p.LossStreak, p.WorstStreak, p.Points }, Is.All.Zero);
        }

        [Test]
        public void EachModeKeepsItsOwnScore()
        {
            var d = new SaveData();
            ScoreCard offline = d.Profile.Score(ScoreMode.Offline), online = d.Profile.Score(ScoreMode.Online);
            offline.Record(Result(3), 0);
            Assert.That((offline.GamesPlayed, online.GamesPlayed), Is.EqualTo((1, 0)));
            online.Record(Result(3), 0);
            online.Record(Result(0), 0);
            offline.Reset();
            Assert.That((offline.GamesPlayed, online.GamesPlayed), Is.EqualTo((0, 2)));
        }

        /// <summary>The save layout from before scores were split by mode. Never change this text.</summary>
        [Test]
        public void ASaveFromBeforeModesBecomesTheOfflineScore()
        {
            const string old = "bhabhi-save=1\nname=Asha\navatar=2\ngames=12\nescapes=9\nbhabhi=2\nstreak=0\nbestStreak=5\nlossStreak=1\nworstStreak=2\nconceded=1\npoints=34\nlanguage=English\nchecksum=9ad616f7\n";
            Assert.That(SaveCodec.TryDecode(old, out SaveData back));
            ScoreCard p = back.Profile.Score(ScoreMode.Offline);
            Assert.That(back.Profile.Name, Is.EqualTo("Asha"));
            Assert.That(new[] { p.GamesPlayed, p.Escapes, p.BhabhiCount, p.WinStreak, p.BestStreak, p.LossStreak, p.WorstStreak, p.Conceded, p.Points },
                Is.EqualTo(new[] { 12, 9, 2, 0, 5, 1, 2, 1, 34 }));
            Assert.That(typeof(ScoreCard).GetProperties().Select(x => x.GetValue(back.Profile.Score(ScoreMode.Online))), Is.All.EqualTo(0));
        }

        [Test]
        public void RandomNamesAreDifferentAndNeverTheTakenOne()
        {
            var tables = new HashSet<string>();
            for (long seed = 0; seed < 200; seed++)
            {
                IReadOnlyList<string> names = PlayerNames.PickRandom(6, new SeededRandomSource(seed), "priya");
                Assert.That(names, Is.Unique.And.No.Member("Priya"));
                Assert.That(names.Select(n => n.Length), Is.All.LessThanOrEqualTo(6), "fits beside a seat");
                tables.Add(string.Join(",", names));
            }
            Assert.That(tables, Has.Count.GreaterThan(190));
        }

        [Test]
        public void SomeoneElseConcedingIsNotAnEscape()
        {
            var p = new ScoreCard { WinStreak = 2 };
            p.Record(new MatchResult(2, EndReason.Conceded, new int[0], 3, 4), 0);
            Assert.That(new[] { p.GamesPlayed, p.Escapes, p.WinStreak, p.Conceded, p.BhabhiCount }, Is.EqualTo(new[] { 1, 0, 2, 0, 0 }));
        }

        [Test]
        public void BrokenEmojiInNameCannotBlockSaving()
        {
            var d = new SaveData();
            d.Profile.Name = "a\uD83Db";
            Assert.That(d.Profile.Name, Is.EqualTo("ab"));
            Assert.That(new FileSaveStore(_path).Save(d));
        }

        [Test]
        public void UnreadableSaveIsKeptAside()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_path, "bhabhi-save=2\nfrom the future");
            Assert.That(new FileSaveStore(_path).Save(new SaveData()));
            Assert.That(File.ReadAllText(_path + ".bad"), Does.Contain("from the future"));
        }

        [Test]
        public void RecoveryIsLogged()
        {
            using var output = new StringWriter();
            var store = new FileSaveStore(_path, new SimpleConsoleLogger(output));
            store.Load();
            Assert.That(output.ToString(), Is.Empty, "a first launch is not a problem");
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_path + ".bak", "junk");
            store.Load();
            Assert.That(output.ToString(), Does.Contain("[WARN]").And.Contain("default profile restored"));
        }

        [Test]
        public void UnknownValuesFallBackAndAreReported()
        {
            var ignored = new System.Collections.Generic.List<string>();
            string text = SaveCodec.Encode(new SaveData()).Replace("theme=Green", "theme=Pink");
            string body = text.Substring(0, text.LastIndexOf("checksum=", StringComparison.Ordinal));
            var checksum = (string)typeof(SaveCodec).GetMethod("Checksum", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, new object[] { body });
            Assert.That(SaveCodec.TryDecode(body + "checksum=" + checksum, out SaveData data, ignored));
            Assert.That(data.Settings.Theme, Is.EqualTo(TableTheme.Green));
            Assert.That(ignored, Is.EqualTo(new[] { "theme" }));
        }

        [Test]
        public void LongDuplicateAndInvisibleNamesStayUsable() =>
            Assert.That(PlayerNames.Resolve(new[] { "ABCDEFGHIJKLMNOP", "ABCDEFGHIJKLMNOP", "\u200B\u200B" }),
                Is.EqualTo(new[] { "ABCDEFGHIJKLMNOP", "ABCDEFGHIJKLMN 2", "Player 3" }));

        [Test]
        public void MissingFileGivesDefaults() =>
            Assert.That(SaveCodec.Encode(new FileSaveStore(_path).Load()), Is.EqualTo(SaveCodec.Encode(new SaveData())));

        [TestCase("")]
        [TestCase("{not a save}")]
        [TestCase("bhabhi-save=1\ngames=5\nchecksum=00000000\n")]
        public void DamagedFileGivesDefaults(string content)
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(_path, content);
            Assert.That(new FileSaveStore(_path).Load().Profile.Score(ScoreMode.Offline).GamesPlayed, Is.Zero);
        }

        [Test]
        public void DamagedFileFallsBackToPreviousSaveAndBadFileNeverReplacesBackup()
        {
            var store = new FileSaveStore(_path);
            var d = new SaveData();
            d.Profile.Score(ScoreMode.Offline).GamesPlayed = 1;
            store.Save(d);
            d.Profile.Score(ScoreMode.Offline).GamesPlayed = 2;
            store.Save(d);
            File.WriteAllText(_path, "junk");
            Assert.That(store.Load().Profile.Score(ScoreMode.Offline).GamesPlayed, Is.EqualTo(1));
            d.Profile.Score(ScoreMode.Offline).GamesPlayed = 3;
            store.Save(d);
            File.WriteAllText(_path, "junk");
            Assert.That(store.Load().Profile.Score(ScoreMode.Offline).GamesPlayed, Is.EqualTo(1));
        }

        [Test]
        public void UnwritablePathReportsFailure()
        {
            Directory.CreateDirectory(_path);
            Assert.That(new FileSaveStore(_path).Save(new SaveData()), Is.False);
        }

        [Test]
        public void NamesAreCleanedNumberedAndUnique() =>
            Assert.That(PlayerNames.Resolve(new[] { " Asha ", "asha", "", null, "Player 3", "a\nb" }),
                Is.EqualTo(new[] { "Asha", "asha 2", "Player 3", "Player 4", "Player 3 2", "ab" }));
    }
}
