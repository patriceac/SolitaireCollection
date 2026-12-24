using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using static SolitaireCollection.Desktop.UI;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed partial class MainWindow
{
    private readonly Viewbox cardHeader = new() { VerticalAlignment = VerticalAlignment.Top, Stretch = Stretch.Fill };

    private void AddCardHeader()
    {
        var current = game!;
        var header = new Grid { Background = Ink("#70002212"), Height = 60, Width = WidthUnits };
        var left = Row();
        var right = Row();
        left.HorizontalAlignment = HorizontalAlignment.Left;
        right.HorizontalAlignment = HorizontalAlignment.Right;
        header.Children.Add(left);
        header.Children.Add(Fit(Text(words.Title(current.Kind), 23), 220, 60));
        header.Children.Add(right);
        cardHeader.Child = header;

        void Command(StackPanel group, string name, string icon, Action run, string tip, bool caption = false)
        {
            var symbol = Glyph(icon, caption ? 22 : 24);
            symbol.HorizontalAlignment = HorizontalAlignment.Center;
            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            content.Children.Add(symbol);
            if (caption)
            {
                var label = Text(name, 13);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                label.Margin = new Thickness(0, 2, 0, 0);
                content.Children.Add(label);
            }
            var button = Button(name, () =>
            {
                run();
                if (overlay == null) surface?.Focus();
            }, content, 58, 58);
            button.ToolTip = tip;
            if (caption)
            {
                button.Background = Ink("#2400130A");
                button.BorderBrush = Ink("#68FFFFFF");
                button.BorderThickness = new Thickness(1);
                button.Margin = new Thickness(1, 0, 9, 0);
            }
            group.Children.Add(button);
        }

        Command(left, new Translation("Menu", "Menu", "Menú").In(words.Active), "\uE700", Options, words[Label.Settings], true);
        Command(left, words[Label.Back], "\uE72B", Home, words[Label.Home], true);

        var info = Row();
        if (current.Daily.HasValue) info.Children.Add(Text(words[Label.Daily] + "   ·   ", 19));
        info.Children.Add(Text(words.Option(current.Kind, current.Option) + "   ·   ", 19));
        info.Children.Add(status = Text("", 19));
        left.Children.Add(new Viewbox { Child = info, StretchDirection = StretchDirection.DownOnly,
            Margin = new Thickness(14, 0, 0, 0), MaxWidth = 560, Height = 60 });

        TextBlock Meter(Label label, double width)
        {
            var caption = Text(words[label] + (words.Active == Core.Language.French ? "\u00A0: " : ": "), 21);
            caption.FontWeight = FontWeights.Normal;
            var value = Text("0", 21);
            right.Children.Add(Fit(Row(caption, value), width, 60));
            return value;
        }

        scoreText = Meter(Label.Score, 158);
        moveText = Meter(Label.Moves, 190);
        timeText = Meter(Label.Time, 173);
        Command(right, words[Label.Pause], "\uE769", Pause, words[Label.Pause] + " (P)");
        Command(right, words[Label.HowTo], "\uE897", () => Help(current.Kind), words[Label.HowTo] + " (F1)");
        Command(right, words[Label.FullScreen], "\uE740", Fullscreen, words[Label.FullScreen] + " (F11)");
    }
}
