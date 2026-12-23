using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Randomness;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    /// <summary>Every command of every match is checked for the exact 52 cards, legality and honest bot memory.</summary>
    [TestFixture, Parallelizable(ParallelScope.All)]
    public sealed class SimulationTests
    {
        private const int MatchesPerTable = 4_000;

        [Test]
        public void TwelveThousandBotMatchesFinishCleanly([Values(4, 5, 6)] int players)
        {
            int longest = 0, largestHand = 0, takes = 0;
            for (int seed = 0; seed < MatchesPerTable; seed++)
            {
                var rng = new SeededRandomSource(seed * 31L + players);
                var settings = new MatchSettings(players, seed % players, seed % 5 != 0, seed % 7 != 0, (LastCardMode)(seed % 3));
                BotLevel[] levels = Enumerable.Range(0, players).Select(i => (BotLevel)((i + seed) % 3)).ToArray();
                bool useTake = seed % 4 == 0;
                MatchEngine g = Run(settings, levels, rng, useTake, ref largestHand, ref takes);
                Assert.That(g.Result.Reason, Is.Not.EqualTo(EndReason.TrickCap), $"seed={seed}");
                Assert.That(g.Result.EscapeOrder.Append(g.Result.LoserSeat), Is.EquivalentTo(Enumerable.Range(0, players)), $"seed={seed}");
                longest = Math.Max(longest, g.Result.TricksPlayed);
            }
            TestContext.Out.WriteLine($"players={players} matches={MatchesPerTable} longest={longest} largestHand={largestHand} takes={takes}");
            Assert.That(takes, Is.GreaterThan(0));
            Assert.That(largestHand, Is.GreaterThan(35));
        }

        [Test]
        public void StrongerBotsLoseLessOften()
        {
            var losses = new int[3];
            int hand = 0, takes = 0;
            const int matches = 6_000;
            for (int seed = 0; seed < matches; seed++)
            {
                BotLevel[] levels = Enumerable.Range(0, 6).Select(i => (BotLevel)((i + seed) % 3)).ToArray();
                MatchEngine g = Run(new MatchSettings(6, seed % 6), levels, new SeededRandomSource(seed), false, ref hand, ref takes);
                losses[(int)levels[g.Result.LoserSeat]]++;
            }
            TestContext.Out.WriteLine($"losses easy={losses[0]} medium={losses[1]} hard={losses[2]} of {matches}");
            Assert.That(losses[0], Is.GreaterThan(losses[1] * 1.1));
            Assert.That(losses[1], Is.GreaterThan(losses[2] * 1.1));
        }

        /// <summary>A bot that misjudges which cards are still held loses about 11% here; an even share is 25%.</summary>
        [Test]
        public void HardCountsCardsWellEnoughToBeatMediumBots()
        {
            int losses = 0, hand = 0, takes = 0;
            const int matches = 4_000;
            for (int seed = 0; seed < matches; seed++)
            {
                int hard = seed / 4 % 4;
                BotLevel[] levels = Enumerable.Range(0, 4).Select(i => i == hard ? BotLevel.Hard : BotLevel.Medium).ToArray();
                if (Run(new MatchSettings(4, seed % 4), levels, new SeededRandomSource(seed), false, ref hand, ref takes).Result.LoserSeat == hard) losses++;
            }
            TestContext.Out.WriteLine($"hard lost {losses} of {matches}");
            Assert.That(losses, Is.LessThan(matches * 0.095));
        }

        private static MatchEngine Run(MatchSettings settings, BotLevel[] levels, IRandomSource rng, bool useTake, ref int largestHand, ref int takes)
        {
            var g = new MatchEngine(settings, rng);
            using var memory = new BotMemory(g);
            var settledCheck = new List<string>();
            g.EventRaised += _ => { if (AllCards(g).Distinct().Count() != 52) settledCheck.Add("unsettled"); };
            IBot[] bots = levels.Select(l => BotFactory.Create(l, rng)).ToArray();
            while (!g.IsOver)
            {
                AssertTruthful(g, memory);
                int seat = g.CurrentSeat;
                if (useTake && g.ValidateTakeFromLeft(seat) == MoveError.None && rng.NextNonNegativeBelow(20) == 0)
                {
                    Assert.That(g.TakeFromLeft(seat), Is.EqualTo(MoveError.None));
                    takes++;
                    continue;
                }
                IReadOnlyList<Card> legal = g.LegalCards(seat);
                Assert.That(legal, Is.Not.Empty);
                Assert.That(g.Play(seat, bots[seat].Choose(new BotView(g, memory, seat))), Is.EqualTo(MoveError.None));
                largestHand = Math.Max(largestHand, g.HandOf(seat).Count);
            }
            AssertTruthful(g, memory);
            Assert.That(settledCheck, Is.Empty);
            return g;
        }

        private static IEnumerable<Card> AllCards(MatchEngine g) =>
            Enumerable.Range(0, g.Settings.PlayerCount).SelectMany(g.HandOf).Concat(g.Waste).Concat(g.Trick.Select(p => p.Card));

        private static void AssertTruthful(MatchEngine g, BotMemory memory)
        {
            List<Card> all = AllCards(g).ToList();
            if (all.Count != 52 || all.Distinct().Count() != 52) Assert.Fail($"{all.Count} cards, {all.Distinct().Count()} distinct");
            for (int seat = 0; seat < g.Settings.PlayerCount; seat++)
            {
                IReadOnlyList<Card> hand = g.HandOf(seat);
                foreach (Card c in hand)
                    if (memory.IsKnownVoid(seat, c.Suit) || memory.IsDiscarded(c)) Assert.Fail($"memory is wrong about {c.ToDisplayString()} at seat {seat}");
                if (memory.KnownCards(seat).Any(c => !hand.Contains(c))) Assert.Fail($"known card not held by seat {seat}");
            }
        }
    }
}
