using System;

namespace Bhabhi.Core.Domain
{
    /// <summary>
    /// Base type for rule-domain failures in Bhabhi.Core so sims/UI can filter "expected rule errors"
    /// separately from infrastructure crashes without catching every Exception subclass.
    /// Thrown instances are never used to smuggle control flow out of normal gameplay paths.
    /// </summary>
    public abstract class BhabhiRuleException : Exception
    {
        protected BhabhiRuleException(string message) : base(message) { }

        protected BhabhiRuleException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>
    /// Typed domain error for invalid input that violates the game-rules.md §1 contract —
    /// e.g., playerCount outside N∈{4,5,6} or dealer seat index outside the ring.
    /// </summary>
    public sealed class InvalidPlayerCountException : BhabhiRuleException
    {
        public InvalidPlayerCountException(string reason, int? offendingValue = null)
            : base(BuildMessage(reason, offendingValue))
        {
            OffendingValue = offendingValue;
            Reason = reason ?? "(no detail supplied)";
        }

        public int? OffendingValue { get; }

        public string Reason { get; }

        private static string BuildMessage(string reason, int? offendingValue)
        {
            string valuePart = offendingValue.HasValue ? " (got " + offendingValue.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + ")" : string.Empty;
            return "Invalid rule input: " + reason + ". Supported range per docs/game-rules.md §1 is N ∈ {4,5,6}." + valuePart;
        }
    }

    /// <summary>Raised when a deck is not exactly the 52 unique standard faces.</summary>
    public sealed class InvalidDeckException : BhabhiRuleException
    {
        public InvalidDeckException(string reason, int cardCount)
            : base("Invalid deck: " + reason + " (got " + cardCount.ToString(System.Globalization.CultureInfo.InvariantCulture) + " cards)") { }
    }

    /// <summary>
    /// Raised when an internal invariant check fails after dealing/verification — conservation I1 or deal-counts I2 breach.
    /// Per logging.md these correspond to FATAL-level conditions in headless sims and abort boundaries in production.
    /// </summary>
    public sealed class DealIntegrityException : BhabhiRuleException
    {
        public DealIntegrityException(string message) : base(message) { }
    }
}