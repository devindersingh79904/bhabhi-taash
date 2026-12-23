using Bhabhi.Core.Cards;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bhabhi.UI
{
    /// <summary>A suit symbol drawn as vector shapes, so it never depends on a font glyph.</summary>
    internal sealed class SuitIcon : VisualElement
    {
        private readonly Suit _suit;
        private readonly Color _color;

        public SuitIcon(Suit suit, Color color, string classes)
        {
            _suit = suit;
            _color = color;
            pickingMode = PickingMode.Ignore;
            this.With(classes);
            generateVisualContent += Draw;
        }

        public static Color ColorOf(Suit suit, bool fourColour)
        {
            switch (suit)
            {
                case Suit.Hearts: return new Color32(0xB9, 0x1C, 0x1C, 255);
                case Suit.Diamonds: return fourColour ? new Color32(0x1D, 0x4E, 0xD8, 255) : new Color32(0xB9, 0x1C, 0x1C, 255);
                case Suit.Clubs when fourColour: return new Color32(0x16, 0x65, 0x34, 255);
                default: return new Color32(0x11, 0x18, 0x27, 255);
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            float size = Mathf.Min(r.width, r.height);
            if (size <= 0) return;
            Vector2 P(float x, float y) => new Vector2(r.center.x + (x - 0.5f) * size, r.center.y + (y - 0.5f) * size);
            Painter2D p = context.painter2D;
            p.fillColor = _color;
            p.BeginPath();
            switch (_suit)
            {
                case Suit.Hearts:
                    p.MoveTo(P(.5f, .93f));
                    p.BezierCurveTo(P(.2f, .7f), P(.03f, .5f), P(.03f, .3f));
                    p.BezierCurveTo(P(.03f, .05f), P(.37f, 0), P(.5f, .26f));
                    p.BezierCurveTo(P(.63f, 0), P(.97f, .05f), P(.97f, .3f));
                    p.BezierCurveTo(P(.97f, .5f), P(.8f, .7f), P(.5f, .93f));
                    break;
                case Suit.Diamonds:
                    p.MoveTo(P(.5f, .03f));
                    p.LineTo(P(.88f, .5f));
                    p.LineTo(P(.5f, .97f));
                    p.LineTo(P(.12f, .5f));
                    break;
                case Suit.Spades:
                    p.MoveTo(P(.5f, .04f));
                    p.BezierCurveTo(P(.8f, .28f), P(.97f, .44f), P(.97f, .62f));
                    p.BezierCurveTo(P(.97f, .85f), P(.65f, .88f), P(.54f, .68f));
                    p.LineTo(P(.66f, .96f));
                    p.LineTo(P(.34f, .96f));
                    p.LineTo(P(.46f, .68f));
                    p.BezierCurveTo(P(.35f, .88f), P(.03f, .85f), P(.03f, .62f));
                    p.BezierCurveTo(P(.03f, .44f), P(.2f, .28f), P(.5f, .04f));
                    break;
                case Suit.Clubs:
                    foreach (Vector2 c in new[] { new Vector2(.5f, .27f), new Vector2(.25f, .58f), new Vector2(.75f, .58f) })
                    {
                        p.BeginPath();
                        p.Arc(P(c.x, c.y), size * .225f, 0, 360);
                        p.Fill();
                    }
                    p.BeginPath();
                    p.MoveTo(P(.5f, .35f));
                    p.LineTo(P(.66f, .96f));
                    p.LineTo(P(.34f, .96f));
                    break;
            }
            p.ClosePath();
            p.Fill();
        }
    }

    internal sealed class CardView : VisualElement
    {
        public CardView(Card card, bool fourColour, string classes)
        {
            Card = card;
            usageHints = UsageHints.DynamicTransform;
            this.With("card " + classes);
            Color color = SuitIcon.ColorOf(card.Suit, fourColour);
            Add(Corner(card, color, "corner-left"));
            Add(new SuitIcon(card.Suit, color, "card-pip"));
        }

        public Card Card { get; }

        private static VisualElement Corner(Card card, Color color, string side)
        {
            Label rank = Ui.Text(card.ToString(), "card-rank");
            rank.style.color = color;
            VisualElement corner = Ui.Box("corner " + side, rank, new SuitIcon(card.Suit, color, "corner-suit"));
            corner.pickingMode = PickingMode.Ignore;
            return corner;
        }
    }
}
