using Bhabhi.Core.Bots;

namespace Bhabhi.Core.Session
{
    /// <summary>Who sits in a seat. A null bot level means a human.</summary>
    public sealed class SeatConfig
    {
        private SeatConfig(string name, BotLevel? bot)
        {
            Name = name;
            Bot = bot;
        }

        public string Name { get; }
        public BotLevel? Bot { get; }
        public bool IsHuman => Bot == null;

        public static SeatConfig Human(string name) => new SeatConfig(name, null);

        public static SeatConfig Computer(string name, BotLevel level) => new SeatConfig(name, level);
    }
}
