using System;
using Bhabhi.Core.Bots;
using Bhabhi.Core.Profile;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bhabhi.UI
{
    /// <summary>A drawn face that fills its parent's circle. Bots change their expression with <see cref="Show"/>.</summary>
    internal sealed class Portrait : VisualElement
    {
        private static readonly int[] MenLooks = { 2, 5, 0 };
        private static readonly int[] WomenLooks = { 1, 3, 4 };
        private static readonly Color Skin = new Color32(0xE3, 0xA8, 0x78, 255);
        private static readonly Color Hair = new Color32(0x24, 0x16, 0x10, 255);
        private static readonly Color Ink = new Color32(0x2A, 0x17, 0x0E, 255);
        private static readonly Color Orange = new Color32(0xF0, 0x7C, 0x1E, 255);
        private static readonly Color Teal = new Color32(0x3F, 0xB5, 0xA3, 255);
        private static readonly Color Red = new Color32(0xC8, 0x1E, 0x1E, 255);
        private static readonly Color Cream = new Color32(0xFF, 0xFD, 0xF8, 255);

        private readonly int _look;
        private Reaction _reaction;
        private Painter2D _p;
        private Vector2 _centre;
        private float _r;

        /// <param name="look">0 short hair, 1 bun and bindi, 2 turban and beard, 3 scarf, 4 long hair, 5 glasses and moustache.</param>
        public Portrait(int look)
        {
            _look = look;
            pickingMode = PickingMode.Ignore;
            AddToClassList("portrait");
            generateVisualContent += Draw;
        }

        public static int ForBot(string name, int seat)
        {
            int[] looks = PlayerNames.IsWoman(name) ? WomenLooks : MenLooks;
            return looks[seat % looks.Length];
        }

        public void Show(Reaction reaction)
        {
            _reaction = reaction;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            _p = context.painter2D;
            _centre = contentRect.center;
            _r = Mathf.Min(contentRect.width, contentRect.height) / 2;
            if (_r <= 0) return;

            if (_look == 4)
            {
                Dot(0, -.08f, .54f, Hair);
                Slice(0, 0, .8f, 48, 132, Hair);
                Shape(Hair, (-.54f, -.08f), (.54f, -.08f), (.54f, .6f), (-.54f, .6f));
            }
            if (_look == 3)
            {
                Dot(0, -.06f, .6f, Teal);
                Shape(Teal, (-.6f, -.06f), (.6f, -.06f), (.7f, .66f), (-.7f, .66f));
            }
            if (_look == 1) Dot(0, -.66f, .2f, Hair);
            Slice(0, 0, .97f, 32, 148, _look == 3 ? Teal : Cream);
            Shape(Skin, (-.15f, .3f), (.15f, .3f), (.15f, .62f), (-.15f, .62f));
            Dot(0, 0, .42f, Skin);
            switch (_look)
            {
                case 1:
                    Slice(0, -.05f, .47f, 198, 342, Hair);
                    Dot(0, -.13f, .05f, Red);
                    break;
                case 2:
                    Slice(0, .02f, .45f, 12, 168, Hair);
                    Slice(0, -.14f, .53f, 184, 356, Orange);
                    Line(Red, .05f, (-.36f, -.24f), (0, -.52f), (.36f, -.24f));
                    break;
                case 3:
                    Slice(0, -.05f, .46f, 205, 335, Hair);
                    break;
                default:
                    Slice(0, -.06f, .47f, 194, 346, Hair);
                    break;
            }
            Dot(-.16f, -.01f, .05f, Ink);
            Dot(.16f, -.01f, .05f, Ink);
            if (_look == 5)
            {
                Ring(-.17f, -.01f, .12f);
                Ring(.17f, -.01f, .12f);
                Line(Ink, .1f, (-.16f, .19f), (0, .14f), (.16f, .19f));
            }
            Mouth(_look == 2 ? Cream : Ink);
        }

        private void Mouth(Color color)
        {
            switch (_reaction)
            {
                case Reaction.Shocked:
                    Dot(0, .26f, .08f, color);
                    break;
                case Reaction.Sad:
                    Curve(.36f, .13f, 215, 325, color);
                    break;
                case Reaction.Happy:
                case Reaction.Phew:
                    Slice(0, .17f, .17f, 0, 180, color);
                    break;
                default:
                    Curve(.12f, .15f, 35, 145, color);
                    break;
            }
        }

        private Vector2 At(float x, float y) => _centre + new Vector2(x, y) * _r;

        private void Dot(float x, float y, float radius, Color color) => Slice(x, y, radius, 0, 360, color);

        /// <summary>The part of a circle on one side of a straight line. Angles run clockwise from the right.</summary>
        private void Slice(float x, float y, float radius, float from, float to, Color color)
        {
            _p.fillColor = color;
            _p.BeginPath();
            _p.Arc(At(x, y), radius * _r, from, to);
            _p.ClosePath();
            _p.Fill();
        }

        private void Shape(Color color, params (float x, float y)[] points)
        {
            _p.fillColor = color;
            Trace(points);
            _p.ClosePath();
            _p.Fill();
        }

        private void Line(Color color, float width, params (float x, float y)[] points)
        {
            _p.strokeColor = color;
            _p.lineWidth = width * _r;
            _p.lineCap = LineCap.Round;
            _p.lineJoin = LineJoin.Round;
            Trace(points);
            _p.Stroke();
        }

        private void Trace((float x, float y)[] points)
        {
            _p.BeginPath();
            _p.MoveTo(At(points[0].x, points[0].y));
            foreach ((float x, float y) in points.AsSpan(1)) _p.LineTo(At(x, y));
        }

        private void Ring(float x, float y, float radius)
        {
            _p.strokeColor = Ink;
            _p.lineWidth = .04f * _r;
            _p.BeginPath();
            _p.Arc(At(x, y), radius * _r, 0, 360);
            _p.Stroke();
        }

        private void Curve(float y, float radius, float from, float to, Color color)
        {
            _p.strokeColor = color;
            _p.lineWidth = .055f * _r;
            _p.lineCap = LineCap.Round;
            _p.BeginPath();
            _p.Arc(At(0, y), radius * _r, from, to);
            _p.Stroke();
        }
    }
}
