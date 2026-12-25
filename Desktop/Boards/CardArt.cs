using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using SolitaireCollection.Core;

namespace SolitaireCollection.Desktop;

internal static class CardArt
{
    public const double Aspect = .75, Radius = .058;
    private const double H = 100 / Aspect, R = Radius * 100;
    private const string Symbols = "♣♦♥♠";
    private static readonly Rect Paper = new(0, 0, 100, H);
    private static readonly Brush Red = Ink(0xffec0015), Black = Ink(0xff101011);
    private static readonly Brush Ruby = new LinearGradientBrush(Color.FromRgb(255, 18, 30), Color.FromRgb(203, 0, 19), 90);
    private static readonly Brush Jet = new LinearGradientBrush(Color.FromRgb(59, 59, 61), Colors.Black, 90);
    private static readonly Geometry[] Suits =
    [
        Geometry.Parse("M50,0 C68,0 79,22 65,38 C84,28 99,43 99,58 C99,80 69,89 55,67 C55,80 61,91 72,98 L28,98 C39,91 45,80 45,67 C31,89 1,80 1,58 C1,43 16,28 35,38 C21,22 32,0 50,0Z"),
        Geometry.Parse("M50,0 L90,50 50,100 10,50 Z"),
        Geometry.Parse("M50,97 C43,84 2,61 2,30 C2,1 35,-7 50,19 C65,-7 98,1 98,30 C98,61 57,84 50,97Z"),
        Geometry.Parse("M50,0 C41,14 2,38 2,59 C2,81 31,87 44,68 C43,82 36,92 28,98 L72,98 C64,92 57,82 56,68 C69,87 98,81 98,59 C98,38 59,14 50,0Z")
    ];
    private static readonly Dictionary<string, Geometry> Letters = [];
    private static readonly Dictionary<Card, DrawingGroup> Faces = [];
    private static readonly DrawingGroup Base = Picture(DrawPaper);
    private static readonly DrawingGroup Back = Picture(DrawBack);
    private static readonly DrawingGroup Glow = Picture(dc =>
    {
        dc.DrawRoundedRectangle(null, new Pen(Ink(0x5465ffbc), 6), Paper, R, R);
        dc.DrawRoundedRectangle(Ink(0x1765ffbc), new Pen(Ink(0xff65ffbc), 2.6), Paper, R, R);
    });

    private static SolidColorBrush Ink(uint color) => new(Color.FromArgb((byte)(color >> 24),
        (byte)(color >> 16), (byte)(color >> 8), (byte)color));

    private static DrawingGroup Picture(Action<DrawingContext> paint)
    {
        var image = new DrawingGroup();
        using (var dc = image.Open()) paint(dc);
        if (image.CanFreeze) image.Freeze();
        return image;
    }

    private static void Begin(DrawingContext dc, Rect rect) => dc.PushTransform(
        new MatrixTransform(rect.Width / 100, 0, 0, rect.Height / H, rect.Left, rect.Top));

    public static void Draw(DrawingContext dc, Rect rect, Card? card, bool highlighted = false)
    {
        Begin(dc, rect);
        if (card is Card face)
        {
            if (!Faces.TryGetValue(face, out var image))
                Faces[face] = image = Picture(canvas => DrawFace(canvas, face));
            dc.DrawDrawing(image);
        }
        else dc.DrawDrawing(Back);
        if (highlighted) dc.DrawDrawing(Glow);
        dc.Pop();
    }

    // Keep both the suit and rank visible even when a long tableau has a narrow overlap.
    public static void Stack(DrawingContext dc, Rect rect, Card card, double exposed, bool highlighted)
    {
        double band = 100 * exposed / rect.Width;
        if (band >= 36) { Draw(dc, rect, card, highlighted); return; }
        Begin(dc, rect);
        dc.DrawDrawing(Base);
        var ink = card.IsRed ? Red : Black;
        double size = Math.Min(17, band * .76);
        Letter(dc, Rank(card), ink, 12, band / 2, size, 18);
        Pip(dc, card.Suit, ink, 31, band / 2, size);
        if (highlighted) dc.DrawDrawing(Glow);
        dc.Pop();
    }

    public static void Slot(DrawingContext dc, Rect rect, string label = "", bool highlighted = false)
    {
        Begin(dc, rect);
        dc.DrawRoundedRectangle(Ink(0x1000141e), new Pen(Ink(0x56c2ffdb), 3.8),
            new Rect(2, 2, 96, H - 4), R, R);
        var ink = Ink(0x78dfedff);
        int index = label.Length == 1 ? Symbols.IndexOf(label[0]) : -1;
        if (index >= 0)
            Pip(dc, (Suit)index, ink, 50, H / 2, 39);
        else if (label == "↻")
        {
            dc.DrawGeometry(null, new Pen(ink, 4), Geometry.Parse("M68,74 A18,18 0 1 1 64,60"));
            dc.DrawGeometry(ink, null, Geometry.Parse("M70,67 L54,62 L68,51Z"));
        }
        else if (label.Length != 0)
            Letter(dc, label, ink, 50, H / 2, 28, 79);
        if (highlighted) dc.DrawDrawing(Glow);
        dc.Pop();
    }

    private static void DrawPaper(DrawingContext dc)
    {
        for (int i = 5; i >= 1; i--)
            dc.DrawRoundedRectangle(Ink(0x16000b13), null, new Rect(-i * .66, 1, 100 + i * 1.32, H + i * 1.18), R + i, R + i);
        var paper = new LinearGradientBrush(Colors.White, Color.FromRgb(252, 251, 250), 75);
        dc.DrawRoundedRectangle(paper, new Pen(Ink(0xffc7c7c9), .65), Paper, R, R);
    }

    private static string Rank(Card card) => card.Rank switch
    {
        1 => "A", 11 => "J", 12 => "Q", 13 => "K", _ => card.Rank.ToString(CultureInfo.InvariantCulture)
    };

    private static void Letter(DrawingContext dc, string text, Brush ink, double x, double y, double height, double maxWidth)
    {
        if (!Letters.TryGetValue(text, out var shape))
        {
            var font = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);
            var formatted = new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, font, 100, Brushes.Black, 1);
            Letters[text] = shape = formatted.BuildGeometry(new Point());
            shape.Freeze();
        }
        var b = shape.Bounds;
        if (b.IsEmpty || b.Width == 0 || b.Height == 0) return;
        double sy = height / b.Height, sx = Math.Min(sy, maxWidth / b.Width);
        dc.PushTransform(new MatrixTransform(sx, 0, 0, sy, x - sx * (b.Left + b.Width / 2), y - sy * (b.Top + b.Height / 2)));
        dc.DrawGeometry(ink, null, shape);
        dc.Pop();
    }

    private static void Pip(DrawingContext dc, Suit suit, Brush ink, double x, double y, double size, bool invert = false)
    {
        double scale = (invert ? -size : size) / 100;
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale, x - 50 * scale, y - 50 * scale));
        dc.DrawGeometry(ink, null, Suits[(int)suit]);
        dc.Pop();
    }

    private static void DrawFace(DrawingContext dc, Card card)
    {
        dc.DrawDrawing(Base);
        var ink = card.IsRed ? Red : Black;
        if (card.Rank >= 11)
            dc.DrawImage(Art.Court(card.Suit, card.Rank), new Rect(14, 22, 72, H - 44));
        for (int i = 0; i < 2; i++)
        {
            if (i == 1) dc.PushTransform(new RotateTransform(180, 50, H / 2));
            Letter(dc, Rank(card), ink, 11.6, 12.45, 16.7, 18.5);
            Pip(dc, card.Suit, ink, 11.6, 27.5, 12.4);
            if (i == 1) dc.Pop();
        }
        if (card.Rank >= 11) return;

        int n = card.Rank;
        double size = n == 1 ? 46 : n <= 3 ? 20 : n <= 8 ? 21 : 19;
        void Mark(double x, double y) => Pip(dc, card.Suit, card.IsRed ? Ruby : Jet, x, y, size, y > H / 2);
        void Pair(double y) { Mark(32, y); Mark(68, y); }
        if (n is 2 or 3) { Mark(50, 26); Mark(50, H - 26); }
        if (n >= 4) { Pair(23); Pair(H - 23); }
        if (n is 1 or 3 or 5 or 9) Mark(50, H / 2);
        if (n is 6 or 7 or 8) Pair(H / 2);
        if (n is 7 or 8) Mark(50, 47);
        if (n == 8) Mark(50, H - 47);
        if (n is 9 or 10) { Pair(55); Pair(H - 55); }
        if (n == 10) { Mark(50, 39); Mark(50, H - 39); }
    }

    private static void DrawBack(DrawingContext dc)
    {
        dc.DrawDrawing(Base);
        var field = new RadialGradientBrush(Color.FromRgb(0, 108, 204), Color.FromRgb(0, 50, 123))
            { RadiusX = .72, RadiusY = .72 };
        dc.DrawRoundedRectangle(field, null, new Rect(3.2, 3.2, 93.6, H - 6.4), 3.6, 3.6);
        var pearl = Ink(0xdde8f7ff);
        dc.DrawRoundedRectangle(null, new Pen(pearl, .95), new Rect(5.5, 5.5, 89, H - 11), 2.5, 2.5);
        var mesh = Picture(tile =>
        {
            // Repeat four engraved acanthus leaves around a diamond.
            var leaf = Geometry.Parse("M14,12 C8,9 6,5 9,3 Q11,2 12,5 Q11,4 10,5 Q10,7 13,8 L14,0 L15,8 Q18,7 18,5 Q17,4 16,5 Q17,2 19,3 C22,5 20,9 14,12Z");
            var blue = Ink(0xb767caff);
            for (int i = 0; i < 4; i++)
            {
                tile.PushTransform(new RotateTransform(i * 90, 14, 14));
                tile.DrawGeometry(blue, null, leaf);
                tile.DrawEllipse(blue, null, new Point(5, 5), 1.6, 1.6);
                tile.Pop();
            }
            tile.DrawGeometry(pearl, null, Geometry.Parse("M14,12 L16,14 14,16 12,14Z"));
        });
        var pattern = new DrawingBrush(mesh)
        {
            Viewport = new Rect(8, H / 2 - 14, 28, 28), ViewportUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.Tile, Stretch = Stretch.Fill
        };
        dc.DrawRoundedRectangle(pattern, new Pen(pearl, .55), new Rect(8, 8, 84, H - 16), 1.8, 1.8);

        // A two-way rosette of fine engraved loops surrounds the four heart-shaped leaves.
        dc.PushTransform(new TranslateTransform(50, H / 2));
        var ring = new Pen(pearl, .75);
        for (int i = 0; i < 12; i++)
        {
            dc.PushTransform(new RotateTransform(i * 15));
            dc.DrawEllipse(null, ring, new Point(), 17, 33);
            dc.Pop();
        }
        dc.DrawEllipse(Ink(0xff0a57b9), new Pen(pearl, 1.4), new Point(), 26, 26);
        dc.DrawEllipse(field, ring, new Point(), 23, 23);
        var leaf = Geometry.Parse("M0,-1 C-1,-3 -9,-9 -9,-14 C-9,-19 -4,-21 0,-17 C4,-21 9,-19 9,-14 C9,-9 1,-3 0,-1Z");
        for (int i = 0; i < 4; i++)
        {
            dc.PushTransform(new RotateTransform(45 + i * 90));
            dc.DrawGeometry(Brushes.White, null, leaf);
            dc.Pop();
        }
        dc.Pop();
    }
}
