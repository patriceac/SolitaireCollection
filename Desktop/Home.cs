using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using static SolitaireCollection.Desktop.UI;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed partial class MainWindow
{
    private static readonly int[] TopX = [24, 297, 570, 844, 1117];
    private static readonly int[] LowerX = [33, 298, 564, 829, 1095, 1360, 1626];
    private const int CoverTop = 118, CoverHeight = 365, CasualTop = CoverTop + CoverHeight;

    private void Home()
    {
        Dismiss();
        board?.Cancel();
        game?.Pause();
        Flush();
        game = null;
        ExtendBackground();
        board = null;
        surface = null;
        Title = "Solitaire Collection";
        scene.Children.Clear();
        Background = Ink("#082854");
        scene.Background = Background;
        scene.Put(Sprite("CollectionDesign", 0, 0, 1672, 69), 0, 0);
        scene.Put(new Image { Source = Art.ClassicSpade, Width = 52, Height = 52 }, 39, 8);
        scene.Put(Text(Title, 36, bold: true), 115, 7);
        if (words.Active != Core.Language.English)
        {
            void LocalTitle(string text, int x, int w)
            {
                scene.Put(Sprite("CollectionDesign", 1030, 6, w, 53), x, 6);
                scene.Put(Fit(Text(text, 26), w - 10, 53), x + 5, 6);
            }
            LocalTitle(words[Label.Statistics], 1226, 138);
            LocalTitle(words.LanguageName(words.Active), 1451, 100);
        }
        scene.Put(Button(words[Label.Statistics], Statistics, "", 56, 217), 1144, 5);
        scene.Put(Button(words[Label.Language], Languages, "", 56, 196), 1388, 5);
        scene.Put(Button(words[Label.Settings], Options, "", 58, 65), 1591, 4);

        var upper = new LinearGradientBrush(ColorOf("#0C3874"), ColorOf("#0A3164"), 0);
        scene.Put(Box(upper, 1672, CasualTop - 69), 0, 69);
        void Heading(Label label, double top)
        {
            scene.Put(Box(Mint, 35, 7, 3.5), 50, top + 23);
            scene.Put(Text(words[label], 39, bold: true), 101, top - 4);
        }
        Heading(Label.Solitaire, 73);
        Heading(Label.CasualGames, CasualTop + 1);

        // Scale the artwork and native buttons together. Both casual rows stay visible.
        const double scale = CoverHeight / 453d, margin = (WidthUnits - 1390 * scale) / 2;
        var cards = new Canvas { Width = 1390, Height = 453, RenderTransform = new ScaleTransform(scale, scale) };
        scene.Put(Box(EdgeGradient(true), margin + 16, CoverHeight), 0, CoverTop);
        scene.Put(Box(EdgeGradient(false), margin + 16, CoverHeight), WidthUnits - margin - 16, CoverTop);
        scene.Put(cards, margin, CoverTop);
        var covers = Sprite("Solitaire", 0, 0, 1390, 453);
        // Blend only the empty outer margins into the background. Every cover stays opaque.
        covers.OpacityMask = new LinearGradientBrush(new GradientStopCollection
        {
            new(Colors.Transparent, 0), new(Colors.White, .011),
            new(Colors.White, .989), new(Colors.Transparent, 1)
        }, 0);
        cards.Put(covers, 0, 0);
        for (int i = 0; i < TopX.Length; i++)
            Tile(cards, (GameKind)i, TopX[i], 18, 250, 420);
        scene.Put(Box(new LinearGradientBrush(ColorOf("#53001939"), ColorOf("#00001939"), 90), 1672, 16), 0, CasualTop);
        const double zoom = .755;
        var casual = new Canvas { Width = 1872, Height = 535, RenderTransform = new ScaleTransform(zoom, zoom) };
        scene.Put(casual, (WidthUnits - 1872 * zoom) / 2, 529);
        // Slots follow the supplied seven-column strip. Only the ten playable covers are packaged.
        for (int i = 0; i < 10; i++)
        {
            int x = LowerX[i % 7], y = i / 7 * 281;
            casual.Put(Sprite("Casual", i % 5 * 227, i / 5 * 257, 227, 257), x - 3, y - 3);
            Tile(casual, (GameKind)(i + 5), x, y, 213, 243);
        }
    }

    private void Tile(Canvas parent, GameKind kind, int x, int y, int width, int height)
    {
        var canvas = new Canvas { Width = width, Height = height, Background = Brushes.Transparent };
        int i = (int)kind;
        string title = words.Title(kind);
        if (words.Active != Core.Language.English)
        {
            if (kind == GameKind.Klondike)
            {
                var sky = Sprite("Solitaire", 32, 70, 5, 39);
                sky.Width = 244;
                canvas.Put(sky, 3, 52);
                canvas.Put(Fit(Text(words[Label.ClassicSolitaire], 27, bold: true), 234, 38), 8, 52);
            }
            if (title != new Words(Core.Language.English).Title(kind))
            {
                if (i < 5)
                {
                    int[] titleX = [78, 56, 64, 46, 56];
                    string[] fills = ["#1882A7", "#7E3AB4", "#B2232D", "#BE5A02", "#2F841F"];
                    int xpos = titleX[i];
                    canvas.Put(Box(Ink(fills[i]), 245 - xpos, 43), xpos, 5);
                    var caption = Text(title, 28, bold: true);
                    var holder = Fit(caption, 241 - xpos, 43);
                    holder.StretchDirection = StretchDirection.DownOnly;
                    var align = new Grid { Width = 244 - xpos, Height = 43 };
                    holder.Width = double.NaN;
                    holder.MaxWidth = 241 - xpos;
                    holder.HorizontalAlignment = HorizontalAlignment.Left;
                    align.Children.Add(holder);
                    canvas.Put(align, xpos + 2, 4);
                }
                else
                {
                    string[] shades = ["#02777A", "#03003B", "#0A0835", "#0F341A", "#04367E", "#08336B",
                        "#64224C", "#0C408F", "#103662", "#033CDF"];
                    var color = ColorOf(shades[i - 5]);
                    var gradient = new LinearGradientBrush(color, color, 90);
                    gradient.GradientStops.Clear();
                    gradient.GradientStops.Add(new(Color.FromArgb(0, color.R, color.G, color.B), 0));
                    gradient.GradientStops.Add(new(color, .10));
                    gradient.GradientStops.Add(new(color, .87));
                    gradient.GradientStops.Add(new(Color.FromArgb(0, color.R, color.G, color.B), 1));
                    int h = kind == GameKind.WordGames ? 88 : 51;
                    canvas.Put(Box(gradient, width - 4, h), 2, 2);
                    if (kind == GameKind.WordGames)
                        title = title.Replace(" de ", " de\n");
                    var caption = Text(title, 28);
                    caption.TextAlignment = TextAlignment.Center;
                    canvas.Put(Fit(caption, width - 10, h - 9), 5, 3);
                }
            }
            if (kind == GameKind.Jigsaw)
            {
                canvas.Put(Box(Ink("#B60024"), 110, 31), 100, 54);
                canvas.Put(Fit(Text(words[Label.New], 23, bold: true), 107, 30), 101, 54);
            }
        }
        var button = Button(words.Title(kind), () => Choose(kind), canvas, height, width);
        // Keep the text masks opaque when a modal window disables the menu.
        button.Opacity = 1;
        var focus = Box(Brushes.Transparent, width, height, 6);
        focus.BorderBrush = Mint;
        focus.BorderThickness = new Thickness(3);
        focus.Opacity = 0;
        focus.Effect = new DropShadowEffect { BlurRadius = 13, ShadowDepth = 0, Color = ColorOf("#49DFF9") };
        canvas.Put(focus, 0, 0);
        button.MouseEnter += (_, _) => focus.Opacity = 1;
        button.MouseLeave += (_, _) => focus.Opacity = 0;
        parent.Put(button, x, y);
    }
}
