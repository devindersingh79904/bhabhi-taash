using Bhabhi.Core.Engine;
using Bhabhi.Core.Randomness;

namespace Bhabhi.Core.Bots
{
    public enum Reaction
    {
        None,
        Happy,
        Shocked,
        Phew,
        Sad,
    }

    /// <summary>Picks reaction-only emotes (no chat) from public events.</summary>
    public static class BotReactions
    {
        private const int BigPickup = 4;

        public static Reaction For(GameEvent e, int botSeat)
        {
            switch (e.Kind)
            {
                case GameEventKind.Thulla when e.Seat == botSeat: return e.Count >= BigPickup ? Reaction.Shocked : Reaction.Sad;
                case GameEventKind.Thulla when e.OtherSeat == botSeat: return Reaction.Happy;
                case GameEventKind.Escaped when e.Seat == botSeat: return Reaction.Phew;
                case GameEventKind.MatchEnded when e.Seat == botSeat: return Reaction.Sad;
                default: return Reaction.None;
            }
        }
    }

    /// <summary>Think time in milliseconds before a bot acts.</summary>
    public static class BotPacing
    {
        public const int MinDelayMs = 450;
        public const int MaxDelayMs = 900;
        public const int ForcedMoveDelayMs = 250;
        public const int FastForwardDelayMs = 200;

        public static int DelayMs(int legalCardCount, bool allHumansSafe, IRandomSource rng, int speed = 1)
        {
            int delay = allHumansSafe ? FastForwardDelayMs
                : legalCardCount <= 1 ? ForcedMoveDelayMs
                : MinDelayMs + rng.NextNonNegativeBelow(MaxDelayMs - MinDelayMs + 1);
            return delay / (speed < 1 ? 1 : speed);
        }
    }
}
