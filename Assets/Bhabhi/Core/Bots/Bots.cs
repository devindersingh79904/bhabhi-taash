using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Bots
{
    public enum BotLevel
    {
        Easy = 0,
        Medium = 1,
        Hard = 2,
    }

    public interface IBot
    {
        /// <summary>Returns one of <see cref="BotView.Legal"/>.</summary>
        Card Choose(BotView view);
    }

    public static class BotFactory
    {
        public static IBot Create(BotLevel level, IRandomSource rng)
        {
            switch (level)
            {
                case BotLevel.Easy: return new EasyBot(rng);
                case BotLevel.Medium: return new MediumBot();
                case BotLevel.Hard: return new HardBot();
                default: throw new ArgumentOutOfRangeException(nameof(level));
            }
        }
    }

    /// <summary>Random legal card, but takes the lower of two picks when others could still thulla it.</summary>
    public sealed class EasyBot : IBot
    {
        private readonly IRandomSource _rng;

        public EasyBot(IRandomSource rng) => _rng = rng ?? throw new ArgumentNullException(nameof(rng));

        public Card Choose(BotView view)
        {
            Card first = Pick(view.Legal);
            Card second = Pick(view.Legal);
            bool exposed = view.SeatsStillToAct().Count > 0;
            return exposed && second.RankValue < first.RankValue ? second : first;
        }

        private Card Pick(IReadOnlyList<Card> cards) => cards[_rng.NextNonNegativeBelow(cards.Count)];
    }

    /// <summary>Leads low (into a trap for someone else when it sees one), ducks under the best card, and sheds high when safe.</summary>
    public sealed class MediumBot : IBot
    {
        public Card Choose(BotView view)
        {
            IReadOnlyList<Card> legal = view.Legal;
            if (view.LedSuit == null) return legal.OrderBy(c => LeadRisk(view, c)).ThenBy(c => c).First();
            bool discarding = legal[0].Suit != view.LedSuit;
            if (discarding || view.TrickIsProtected || view.SeatsStillToAct().Count == 0) return Highest(legal);
            int best = view.BestLedRank();
            List<Card> under = legal.Where(c => c.RankValue < best).ToList();
            return under.Count > 0 ? Highest(under) : Lowest(legal);
        }

        /// <summary>0 when a known void will thulla somebody else, 2 when it would thulla this bot, otherwise 1.</summary>
        private static int LeadRisk(BotView view, Card card)
        {
            const int lowEnoughToBeBeaten = 8;
            IReadOnlyList<int> later = view.SeatsStillToAct();
            int before = later.TakeWhile(seat => !view.Memory.IsKnownVoid(seat, card.Suit)).Count();
            if (before == later.Count) return 1;
            return before > 0 && card.RankValue <= lowEnoughToBeBeaten ? 0 : 2;
        }

        private static Card Highest(IEnumerable<Card> cards) => cards.OrderByDescending(c => c).First();

        private static Card Lowest(IEnumerable<Card> cards) => cards.OrderBy(c => c).First();
    }

    /// <summary>
    /// Counts cards and voids to estimate, for each legal card, the chance of being thulla'd while holding
    /// power, and weighs it against the benefit of shedding a high card. The estimate gets
    /// sharper as cards leave play, until a draw from the waste makes the remembered discards uncertain.
    /// </summary>
    public sealed class HardBot : IBot
    {
        private const double PickupWeight = 3.0;
        private const double ShedWeight = 1.0;

        public Card Choose(BotView view)
        {
            bool discarding = view.LedSuit != null && view.Legal[0].Suit != view.LedSuit;
            return discarding
                ? view.Legal.OrderByDescending(c => Danger(view, c)).ThenByDescending(c => c).First()
                : view.Legal.OrderBy(c => Cost(view, c)).ThenByDescending(c => c).First();
        }

        private static readonly Suit[] AllSuits = { Suit.Spades, Suit.Hearts, Suit.Diamonds, Suit.Clubs };

        /// <summary>How much a card is worth getting rid of: high rank, in a suit others are running out of.</summary>
        private static double Danger(BotView view, Card card)
        {
            int unseen = Unseen(view, card.Suit).Count;
            return card.RankValue / 14.0 + 0.5 / (1 + unseen);
        }

        private static double Cost(BotView view, Card card)
        {
            double shed = ShedWeight * card.RankValue / 14.0;
            if (view.TrickIsProtected) return -shed;
            IReadOnlyList<int> later = view.SeatsStillToAct();
            double thulla = ThullaChance(view, card.Suit, later);
            double pile = view.Trick.Count + 2;
            return PickupWeight * thulla * HoldsPowerChance(view, card, later.Count) * pile / 4.0 - (1 - thulla) * shed;
        }

        private static double ThullaChance(BotView view, Suit suit, IReadOnlyList<int> later)
        {
            int unseenInSuit = Unseen(view, suit).Count;
            // Only cards that may still be held count, so the estimate sharpens as cards are discarded.
            int hidden = Math.Max(1, AllSuits.Sum(s => Unseen(view, s).Count));
            double allFollow = 1;
            foreach (int seat in later)
            {
                if (view.Memory.IsKnownVoid(seat, suit)) return 1;
                if (view.Memory.KnownCards(seat).Any(c => c.Suit == suit)) continue;
                double share = Math.Min(1.0, (double)view.CardCount(seat) / hidden);
                allFollow *= 1 - Math.Pow(1 - share, unseenInSuit);
            }
            return 1 - allFollow;
        }

        private static double HoldsPowerChance(BotView view, Card card, int laterCount)
        {
            if (card.RankValue < view.BestLedRank()) return 0;
            List<Card> unseen = Unseen(view, card.Suit);
            if (unseen.Count == 0 || laterCount == 0) return 1;
            double lower = unseen.Count(c => c.RankValue < card.RankValue) / (double)unseen.Count;
            // Whoever thullas does not add a led-suit card, so about half the later seats get to beat us.
            return Math.Pow(lower, Math.Max(1, laterCount / 2.0));
        }

        /// <summary>Cards of a suit that may still be in opponents' hands.</summary>
        private static List<Card> Unseen(BotView view, Suit suit)
        {
            var result = new List<Card>();
            for (int rank = (int)Rank.Two; rank <= (int)Rank.Ace; rank++)
            {
                var card = new Card(suit, (Rank)rank);
                if (!view.Memory.IsDiscarded(card) && !view.Hand.Contains(card) && !view.Trick.Any(p => p.Card == card)) result.Add(card);
            }
            return result;
        }
    }
}
