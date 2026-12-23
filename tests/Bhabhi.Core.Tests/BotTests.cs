using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Randomness;
using NUnit.Framework;

namespace Bhabhi.Core.Tests
{
    [TestFixture]
    public sealed class BotTests
    {
        private static Card C(string s) => new Card((Suit)"SHDC".IndexOf(s[1]), (Rank)("23456789TJQKA".IndexOf(s[0]) + 2));

        private static MatchEngine Game(string hands, int leader = 0) => new MatchEngine(
            new MatchSettings(4), new SeededRandomSource(1), null, hands.Split('|').Select(h => h.Split(' ').Select(C)), leader, null, 5);

        private static Card Choose(BotLevel level, MatchEngine g, BotMemory m) =>
            BotFactory.Create(level, new SeededRandomSource(3)).Choose(new BotView(g, m, g.CurrentSeat));

        [Test]
        public void MediumDucksUnderTheBestCardAndDumpsHighOnThulla()
        {
            MatchEngine g = Game("9H 2C|3H 7H KH|4S AS|8H 5C");
            using var m = new BotMemory(g);
            g.Play(0, C("9H"));
            Assert.That(Choose(BotLevel.Medium, g, m), Is.EqualTo(C("7H")));
            g.Play(1, C("7H"));
            Assert.That(Choose(BotLevel.Medium, g, m), Is.EqualTo(C("AS")));
        }

        [Test]
        public void EasyLeansTowardsTheLowerCardOnlyWhileExposed()
        {
            int low = 0;
            for (int seed = 0; seed < 400; seed++)
            {
                MatchEngine g = Game("2H KH|3H 3C|4H 4C|8H 5C");
                using var m = new BotMemory(g);
                if (new EasyBot(new SeededRandomSource(seed)).Choose(new BotView(g, m, 0)) == C("2H")) low++;
            }
            Assert.That(low, Is.InRange(260, 340), "about three in four");
        }

        [Test]
        public void MediumLeadsLowAndShedsHighWhenLastToAct()
        {
            MatchEngine g = Game("2H KC|3H 4C|5H 6C|7H QH");
            using var m = new BotMemory(g);
            Assert.That(Choose(BotLevel.Medium, g, m), Is.EqualTo(C("2H")));
            g.Play(0, C("2H"));
            g.Play(1, C("3H"));
            g.Play(2, C("5H"));
            Assert.That(Choose(BotLevel.Medium, g, m), Is.EqualTo(C("QH")));
        }

        // The leader or the next seat picks up after seat "void" cannot follow hearts, and then leads.
        [TestCase("9H 4S|KH 3H 5C 6D|QC 4C|8H 7S", 0, 1, "5C", Description = "the void seat is next, so a heart would come straight back")]
        [TestCase("5H 4S|QC 4D|8H 7S|AH 6H 2C", 3, 3, "5H", Description = "somebody else can beat a low heart before the void seat plays")]
        public void MediumLeadsIntoAVoidOnlyWhenSomeoneElseWillPickUp(string hands, int leader, int picker, string expected)
        {
            MatchEngine g = Game(hands, leader);
            using var m = new BotMemory(g);
            for (int i = 0; i < 3; i++)
            {
                int seat = g.CurrentSeat;
                g.Play(seat, C(hands.Split('|')[seat].Split(' ')[0]));
            }
            Assert.That((g.CurrentSeat, g.AwaitingLead), Is.EqualTo((picker, true)));
            Assert.That(Choose(BotLevel.Medium, g, m), Is.EqualTo(C(expected)));
        }

        [Test]
        public void HardAvoidsLeadingHighIntoAKnownVoid()
        {
            MatchEngine g = Game("9H 2H 3C 4C|KH AH 2S 3D|QC 4S 5D|8H 5C 6C");
            using var m = new BotMemory(g);
            g.Play(0, C("9H"));
            g.Play(1, C("KH"));
            g.Play(2, C("QC"));
            Assert.That(m.IsKnownVoid(2, Suit.Hearts));
            Assert.That(m.KnownCards(1), Does.Contain(C("QC")));
            Assert.That(Choose(BotLevel.Hard, g, m).Suit, Is.Not.EqualTo(Suit.Hearts));
        }

        [Test]
        public void PickupClearsKnownVoid()
        {
            MatchEngine g = Game("9H 2D 3C|2C 3S 4S|4H 5D|8H 5C 6C");
            using var m = new BotMemory(g);
            g.Play(0, C("9H"));
            g.Play(1, C("2C"));
            Assert.That(m.IsKnownVoid(1, Suit.Hearts));
            g.TakeFromLeft(0);
            Assert.That(m.IsKnownVoid(0, Suit.Hearts), Is.False);
        }

        [Test]
        public void ReactionsFollowPublicEvents()
        {
            MatchEngine g = Game("9H 2D|2C 3S|4H 5D|8H 5C");
            GameEvent thulla = null;
            g.EventRaised += e => { if (e.Kind == GameEventKind.Thulla) thulla = e; };
            g.Play(0, C("9H"));
            g.Play(1, C("2C"));
            Assert.That(BotReactions.For(thulla, 0), Is.EqualTo(Reaction.Sad));
            Assert.That(BotReactions.For(thulla, 1), Is.EqualTo(Reaction.Happy));
            Assert.That(BotReactions.For(thulla, 2), Is.EqualTo(Reaction.None));
        }

        [Test]
        public void PacingIsPromptWhenForcedAndFastWhenHumansAreSafe()
        {
            var rng = new SeededRandomSource(1);
            Assert.That(BotPacing.DelayMs(1, false, rng), Is.EqualTo(BotPacing.ForcedMoveDelayMs));
            Assert.That(BotPacing.DelayMs(5, true, rng), Is.EqualTo(BotPacing.FastForwardDelayMs));
            Assert.That(BotPacing.DelayMs(5, false, rng), Is.InRange(BotPacing.MinDelayMs, BotPacing.MaxDelayMs));
            Assert.That(BotPacing.DelayMs(5, false, rng, 2), Is.LessThanOrEqualTo(BotPacing.MaxDelayMs / 2));
        }
    }
}
