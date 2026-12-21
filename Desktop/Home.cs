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
    private static readonly int[] LowerX = [42, 278, 515, 751, 987, 1224];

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
        scene.Put(Box(upper, 1672, 518), 0, 69);
        void Heading(Label label, double top)
        {
            scene.Put(Box(Mint, 35, 7, 3.5), 50, top + 23);
            scene.Put(Text(words[label], 39, bold: true), 101, top - 4);
        }
        Heading(Label.Solitaire, 85);
        Heading(Label.CasualGames, 598);

        // Use the two supplied strips at their original aspect ratios. The hit targets are
        // independent native buttons, including focus navigation and localized names.
        const int ax = 141, ay = 133, bx = 98, by = 657;
        scene.Put(Box(EdgeGradient(true), ax + 16, 453), 0, ay);
        scene.Put(Box(EdgeGradient(false), ax + 16, 453), ax + 1390 - 16, ay);
        var covers = Sprite("Solitaire", 0, 0, 1390, 453);
        // Blend only the empty outer margins into the background. Every cover stays opaque.
        covers.OpacityMask = new LinearGradientBrush(new GradientStopCollection
        {
            new(Colors.Transparent, 0), new(Colors.White, .011),
            new(Colors.White, .989), new(Colors.Transparent, 1)
        }, 0);
        scene.Put(covers, ax, ay);
        scene.Put(Box(new LinearGradientBrush(ColorOf("#53001939"), ColorOf("#00001939"), 90), 1672, 22), 0, 586);
        scene.Put(Sprite("Casual", 0, 0, 1476, 281), bx, by);
        for (int i = 0; i < TopX.Length; i++)
            Tile((GameKind)i, ax + TopX[i], ay + 18, 250, 420);
        for (int i = 0; i < LowerX.Length; i++)
            Tile((GameKind)(i + 5), bx + LowerX[i], by + 17, 198, 226);
    }

    private void Tile(GameKind kind, int x, int y, int width, int height)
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
                    string[] shades = ["#02777A", "#03003B", "#0A0835", "#0F341A", "#04367E", "#08336B"];
                    var color = ColorOf(shades[i - 5]);
                    var gradient = new LinearGradientBrush(color, color, 90);
                    gradient.GradientStops.Clear();
                    gradient.GradientStops.Add(new(Color.FromArgb(0, color.R, color.G, color.B), 0));
                    gradient.GradientStops.Add(new(color, .16));
                    gradient.GradientStops.Add(new(color, .75));
                    gradient.GradientStops.Add(new(Color.FromArgb(0, color.R, color.G, color.B), 1));
                    canvas.Put(Box(gradient, 194, 49), 2, 2);
                    canvas.Put(Fit(Text(title, 26), 188, 39), 5, 3);
                }
            }
            if (kind == GameKind.Jigsaw)
            {
                canvas.Put(Box(Ink("#B60024"), 101, 28), 93, 49);
                canvas.Put(Fit(Text(words[Label.New], 23, bold: true), 99, 27), 94, 49);
            }
        }
        var button = Button(title, () => Choose(kind), canvas, height, width);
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
        scene.Put(button, x, y);
    }
}
