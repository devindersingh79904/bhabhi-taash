using System.IO;
using Bhabhi.Core.Config;
using Bhabhi.Core.Logging;
using Bhabhi.Core.Randomness;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    public sealed class AppConfigTests
    {
        private static object Values(AppConfig c) =>
            (c.PackageId, c.MinSdk, c.VersionCode, c.LogLevel, c.LogCorrelationId, c.SeededRng, c.RngSeed, c.DefaultPlayers);

        [Test]
        public void ReadsEveryValue()
        {
            AppConfig c = AppConfig.Parse("# note\r\nBHABHI_PACKAGE_ID=a.b\r\nBHABHI_MIN_SDK=30\nBHABHI_VERSION_CODE=12\nBHABHI_LOG_LEVEL=warn\nBHABHI_LOG_CORRELATION_ID=false\nBHABHI_RNG_MODE=seed\nBHABHI_RNG_SEED=-7\nBHABHI_DEFAULT_PLAYERS=\"6\"");
            Assert.That(Values(c), Is.EqualTo((object)("a.b", 30, 12, LogLevel.WARN, false, true, -7L, 6)));
            Assert.That(c.CreateRandom(), Is.InstanceOf<SeededRandomSource>());
        }

        [TestCase("")]
        [TestCase("BHABHI_PACKAGE_ID=\nBHABHI_MIN_SDK=5\nBHABHI_VERSION_CODE=0\nBHABHI_LOG_LEVEL=99\nBHABHI_LOG_CORRELATION_ID=x\nBHABHI_RNG_MODE=?\nBHABHI_RNG_SEED=x\nBHABHI_DEFAULT_PLAYERS=9\n=\nnonsense")]
        public void BadValuesKeepDefaults(string text) => Assert.That(Values(AppConfig.Parse(text)), Is.EqualTo(Values(new AppConfig())));

        [Test]
        public void MissingFileAndExampleFileGiveDefaults()
        {
            Assert.That(Values(AppConfig.Load(Path.GetRandomFileName())), Is.EqualTo(Values(new AppConfig())));
            string source = Path.GetDirectoryName(ThisFile());
            string example = Path.Combine(source, "..", "..", ".env.example");
            Assert.That(File.Exists(example), Is.True);
            Assert.That(Values(AppConfig.Load(example)), Is.EqualTo(Values(new AppConfig())));
        }

        private static string ThisFile([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;
    }
}
