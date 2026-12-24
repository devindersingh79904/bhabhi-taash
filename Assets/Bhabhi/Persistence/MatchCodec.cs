using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Cards;
using Bhabhi.Core.Dealing;
using Bhabhi.Core.Decks;
using Bhabhi.Core.Engine;
using Bhabhi.Core.Profile;
using Bhabhi.Core.Session;

namespace Bhabhi.Persistence
{
    /// <summary>The unfinished match inside the save file. All or nothing: one bad value drops the match, never the profile.</summary>
    internal static class MatchCodec
    {
        internal const string Prefix = "match.";
        private const string Human = "Human";
        private const string Take = "take";

        private static readonly Dictionary<string, Card> Cards =
            CardDeck.CreateStandard52().Cards.ToDictionary(c => c.ToDisplayString());

        private delegate bool Parser<T>(string raw, out T value);

        public static void Encode(SavedMatch match, Action<string, object> add)
        {
            void Add(string key, object value) => add(Prefix + key, value);
            MatchSettings s = match.Settings;
            Add("players", s.PlayerCount);
            Add("dealer", s.DealerSeat);
            Add("trick1Protected", s.Trick1Protected);
            Add("strictAce", s.StrictAceLead);
            Add("lastCard", s.LastCardMode);
            Add("takeFromLeft", s.TakeFromLeft);
            Add("seconds", match.PlayedSeconds);
            for (int i = 0; i < s.PlayerCount; i++)
            {
                Add("kind" + i, match.Seats[i].Bot?.ToString() ?? Human);
                Add("name" + i, match.Seats[i].Name);
                Add("hand" + i, string.Join(" ", match.Hands[i].Select(c => c.ToDisplayString())));
            }
            Add("moves", string.Join(" ", match.Moves.Select(m => m?.ToDisplayString() ?? Take)));
            Add("draws", string.Join(" ", match.Draws.Select(d => d.ToString(CultureInfo.InvariantCulture))));
        }

        /// <summary>Null when any value is missing or malformed. Whether the moves are legal is checked when the match is resumed.</summary>
        public static SavedMatch Decode(IReadOnlyDictionary<string, string> raw)
        {
            bool ok = true;
            T Read<T>(string key, Parser<T> parse)
            {
                T value = default;
                ok = ok && raw.TryGetValue(Prefix + key, out string text) && parse(text, out value);
                return value;
            }
            T[] ReadList<T>(string key, Parser<T> parse) => Read(key, (string text, out T[] values) =>
            {
                string[] parts = text.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                values = new T[parts.Length];
                for (int i = 0; i < parts.Length; i++)
                    if (!parse(parts[i], out values[i])) return false;
                return true;
            });

            int players = Read<int>("players", Number);
            int dealer = Read<int>("dealer", Number);
            if (!ok || !DistributionTable.IsSupportedPlayerCount(players) || dealer >= players) return null;
            var seats = new SeatConfig[players];
            var hands = new Card[players][];
            for (int i = 0; i < players; i++)
            {
                string kind = Read("kind" + i, (string text, out string value) => (value = text) == Human || Choice<BotLevel>(text, out _));
                string name = Read("name" + i, (string text, out string value) => (value = PlayerNames.Clean(text)) != null);
                hands[i] = ReadList<Card>("hand" + i, Cards.TryGetValue);
                if (!ok) return null;
                seats[i] = kind == Human ? SeatConfig.Human(name) : SeatConfig.Computer(name, (BotLevel)Enum.Parse(typeof(BotLevel), kind));
            }
            var settings = new MatchSettings(players, dealer, Read<bool>("trick1Protected", bool.TryParse), Read<bool>("strictAce", bool.TryParse),
                Read<LastCardMode>("lastCard", Choice), Read<bool>("takeFromLeft", bool.TryParse));
            Card?[] moves = ReadList<Card?>("moves", Move);
            int[] draws = ReadList<int>("draws", Number);
            int seconds = Read<int>("seconds", Number);
            return ok ? new SavedMatch(settings, seats, hands, moves, draws, seconds) : null;
        }

        private static bool Number(string text, out int value) => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value);

        private static bool Choice<T>(string text, out T value) where T : struct, Enum => Enum.TryParse(text, out value) && Enum.IsDefined(typeof(T), value);

        private static bool Move(string text, out Card? move)
        {
            bool known = Cards.TryGetValue(text, out Card card);
            move = known ? card : (Card?)null;
            return known || text == Take;
        }
    }
}
