using System;
using System.Collections.Generic;
using System.Linq;
using Bhabhi.Core.Cards;

namespace Bhabhi.Core.Session
{
    /// <summary>A point in dp. X grows right and Y grows down.</summary>
    public readonly struct LayoutPoint
    {
        public LayoutPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    /// <summary>Seat and trick positions around the oval, relative to its centre.</summary>
    public static class SeatLayout
    {
        /// <summary>The smallest table on which every trick card clears every seat.</summary>
        public const float MinRadiusX = 134;
        public const float MinRadiusY = 114;
        private const float MaxSpread = 1.5f;

        // Card centres in dp on the smallest table, clockwise from the viewer, for 4, 5 and 6 players.
        private static readonly LayoutPoint[][] TrickSpots =
        {
            new[] { P(0, 38), P(-52, 0), P(0, -38), P(52, 0) },
            new[] { P(0, 38), P(-58, 35), P(-25, -16), P(25, -16), P(58, 35) },
            new[] { P(0, 38), P(-50, 26), P(-50, -26), P(0, -38), P(50, -26), P(50, 26) },
        };

        /// <summary>The viewer sits at the bottom; seats continue clockwise, so the left neighbour is on the left.</summary>
        public static LayoutPoint Seat(int seat, int viewer, int playerCount, float radiusX, float radiusY)
        {
            double angle = 2 * Math.PI * ((seat - viewer + playerCount) % playerCount) / playerCount;
            return new LayoutPoint((float)(-radiusX * Math.Sin(angle)), (float)(radiusY * Math.Cos(angle)));
        }

        /// <summary>Where a seat's played card rests: near its player, clear of every seat.</summary>
        public static LayoutPoint TrickCard(int seat, int viewer, int playerCount, float radiusX, float radiusY)
        {
            LayoutPoint spot = TrickSpots[playerCount - 4][(seat - viewer + playerCount) % playerCount];
            float spread = Math.Max(1, Math.Min(MaxSpread, Math.Min(radiusX / MinRadiusX, radiusY / MinRadiusY)));
            return new LayoutPoint(spot.X * spread, spot.Y * spread);
        }

        private static LayoutPoint P(float x, float y) => new LayoutPoint(x, y);
    }

    /// <summary>Positions for the hand: as few overlapping rows as fit the width, which scroll only when even the most rows allowed are too wide.</summary>
    public sealed class HandLayout
    {
        public const float CardWidth = 64;
        public const float CardHeight = 92;
        public const float MinStep = 48;
        public const float RowOffset = 52;

        private HandLayout(LayoutPoint[] positions, float width, int rows)
        {
            Positions = positions;
            Width = width;
            Rows = rows;
        }

        /// <summary>Top-left corner of each card, in hand order.</summary>
        public IReadOnlyList<LayoutPoint> Positions { get; }

        /// <summary>Content width; the hand scrolls when this exceeds the space available.</summary>
        public float Width { get; }

        public int Rows { get; }

        /// <summary>Height of that many rows, without the space above for a raised card.</summary>
        public static float HeightOf(int rows) => CardHeight + (rows - 1) * RowOffset;

        public static HandLayout For(int count, float available, int maxRows)
        {
            if (count <= 0) return new HandLayout(Array.Empty<LayoutPoint>(), 0, 0);
            int rows = 1;
            while (rows < maxRows && RowWidth(PerRow(count, rows), MinStep) > available) rows++;
            int perRow = PerRow(count, rows);
            float step = perRow == 1 ? 0 : Math.Min(CardWidth + 4, Math.Max(MinStep, (available - CardWidth) / (perRow - 1)));
            float content = RowWidth(perRow, step);
            var positions = new LayoutPoint[count];
            for (int i = 0; i < count; i++)
            {
                int row = i / perRow;
                float inset = (content - RowWidth(Math.Min(perRow, count - row * perRow), step)) / 2;
                positions[i] = new LayoutPoint(inset + i % perRow * step, row * RowOffset);
            }
            return new HandLayout(positions, content, rows);
        }

        /// <summary>Spades, hearts, diamonds, clubs; high to low inside each suit.</summary>
        public static IReadOnlyList<Card> Sort(IEnumerable<Card> hand) =>
            hand.OrderBy(c => c.Suit).ThenByDescending(c => c.RankValue).ToList();

        private static int PerRow(int count, int rows) => (count + rows - 1) / rows;

        private static float RowWidth(int cards, float step) => cards == 0 ? 0 : (cards - 1) * step + CardWidth;
    }
}
