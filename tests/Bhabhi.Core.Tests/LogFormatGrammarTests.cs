using System.IO;
using System.Text.RegularExpressions;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Decks;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class LogFormatGrammarTests
    {
        // QA hook regex head from docs/logging.md §QA Grep Hooks, extended here to cover the full six-field grammar tail used by SimpleConsoleLogger output.
        private static readonly Regex FullGrammarPattern = new Regex(
            @"^\[(\d{4}-\d{2}-\d{2})\] \[(\d{2}:\d{2}:\d{2}\.\d{3}) IST\] \[(DEBUG|INFO|WARN|ERROR|FATAL)\] \[([a-f0-9\-]{1,8}|\[-)\] \[[^\]]*\] \[([A-Za-z0-9_.]+\.cs):(\d+)\] (.*)$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private StringWriter _capturedLines;

        [SetUp]
        public void CaptureWriterSetup() => _capturedLines = new StringWriter();

        [Test]
        public void BoundTokensPropagateVerbatimToEveryLineAndInfoSummaryMatchesDocExampleShape()
        {
            const string corrToken = "a1b2c3d4";
            const string userToken = "u-7f3e";
            var logger = new Logging.SimpleConsoleLogger(_capturedLines, correlationId: corrToken, userId: userToken);
            Assert.Multiple(() =>
            {
                Assert.That(logger.CorrelationToken, Is.EqualTo(corrToken));
                Assert.That(logger.UserToken, Is.EqualTo(userToken));
            });

            foreach (int seed in new[] { 5L, 6L, 7L })
            {
                var deck = CardDeck.CreateStandard52().Shuffled(new Randomness.SeededRandomSource(seed));
                new Dealing.Dealer(logger).Deal(deck, n: 4, dealerSeatIndex: 1);
            }

            using var reader = new StringReader(_capturedLines.ToString());
            string line; int matched = 0, seen = 0;
            while ((line = reader.ReadLine()) != null)
            {
                seen++;
                Match grammarMatch = FullGrammarPattern.Match(line);
                if (!grammarMatch.Success) TestContext.Error.WriteLine("grammar violation: " + line);
                Assert.That(grammarMatch.Success, $"line failed logging.md grammar check: {line}");
                matched++;
                Assert.Multiple(() =>
                {
                    Assert.That(grammarMatch.Groups[3].Value, Is.EqualTo("INFO"), "deal summaries are INFO per logging.md level meanings table");
                    Assert.That(grammarMatch.Groups[4].Value, Is.EqualTo(corrToken), "correlation-id propagated verbatim on every line of this match lifetime");
                    Assert.That(grammarMatch.Groups[5].Value, Is.EqualTo(userToken), "user-id propagated verbatim");
                    Assert.IsMatch(grammarMatch.Groups[6].Value, @"^[A-Za-z0-9_.]+\.cs:\d+$", "caller site token must be File.cs:N shape supplied via caller-info attributes");
                    Assert.That(grammarMatch.Groups[7].Value.Length, Is.LessThanOrEqualTo(240), "single-line message stays within documented ≤240 char budget");
                });
            }

            Assert.That(seen, Is.GreaterThanOrEqualTo(1));
            Assert.That(matched, Is.EqualTo(seen), "every emitted line parsed cleanly against the published QA hook grammar head plus our tail extension");
        }

        [Test]
        public void UnboundLoggerRendersLiteralDashPlaceholdersForMissingCorrAndUserId_ExactBracketContractNeverOmitted()
        {
            var unbound = new Logging.SimpleConsoleLogger(_capturedLines); // no context bound: logging.md mandates literal [-], never empty brackets
            unbound.Write(LogLevel.DEBUG, "probe without match binding");
            string singleLine = _capturedLines.ToString().TrimEnd('\r', '\n');
            Match m = FullGrammarPattern.Match(singleLine);
            Assert.Multiple(() =>
            {
                Assert.That(m.Success, $"unbound line broke grammar entirely: {singleLine}");
                Assert.That(unbound.CorrelationToken, Is.EqualTo("[-]"));
                Assert.That(unbound.UserToken, Is.EqualTo("[-]"));
                if (m.Success)
                    Assert.Multiple(() =>
                    {
                        Assert.That(m.Groups[3].Value, Is.EqualTo("DEBUG"), "uppercase level token literal preserved exactly as logged.md tokens table specifies");
                        Assert.That(m.Groups[4].Value, Is.EqualTo("[-]"), "missing correlation renders as literal dash inside brackets");
                        Assert.That(m.Groups[5].Value, Is.EqualTo("[-]"), "missing user-id renders as literal dash inside brackets — bracket pairs NEVER omitted per logging.md field spec row 'missing values'");
                        Assert.IsMatch(m.Groups[6].Value, @"^RngUniformityTests|DeckIntegrityTests|DealDistributionTests|LeaderAndDeterminismTests|LogFormatGrammarTests\.cs:\d+$", "source file token present and non-empty even for cross-boundary interface calls");
                    });
            });
        }

        [Test]
        public void OversizedMessagesTruncatedToExactlyTwoHundredFortyCharsKeepingBudgetInvariant()
        {
            var logger = new Logging.SimpleConsoleLogger(_capturedLines);
            string oversizedPayload = new string('x', 500);
            logger.Write(LogLevel.WARN, oversizedPayload);
            string emitted = _capturedLines.ToString().TrimEnd('\r', '\n');
            Match m = FullGrammarPattern.Match(emitted);
            Assert.Multiple(() =>
            {
                Assert.That(m.Success, $"truncation test line broke grammar: {emitted}");
                if (m.Success) Assert.That(m.Groups[7].Value.Length, Is.EqualTo(240), $"message segment must equal exactly the documented 240-char cap after truncation; got length={m.Groups[7].Value.Length}");
            });
        }
    }
}