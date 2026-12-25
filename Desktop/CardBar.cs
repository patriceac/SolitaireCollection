using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using static SolitaireCollection.Desktop.UI;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed partial class MainWindow
{
    // The toolbar follows the window edges independently of the centered card table.
    private const int BarHeight = 83;
    private readonly Viewbox cardBar = new() { VerticalAlignment = VerticalAlignment.Bottom, Stretch = Stretch.Fill };

    private void SizeCardBars(double width, double height)
    {
        if (!PlayingCards)
        {
            cardBar.Child = cardHeader.Child = null;
            return;
        }
        if (width <= 0 || height <= 0) return;
        void SizeBar(Viewbox bar, double minWidth, double maxScale)
        {
            if (bar.Child is not Grid strip) return;
            bar.IsEnabled = bar.IsHitTestVisible = overlay == null;
            double scale = Math.Min(maxScale, Math.Min(width / minWidth, height / HeightUnits));
            strip.Width = width / scale;
            bar.Height = strip.Height * scale;
        }
        // Keep the first row close to the header when a tall window adds vertical margins.
        if (surface != null)
        {
            double gap = Math.Max(0, (height * WidthUnits / width - HeightUnits) / 2);
            Canvas.SetTop(surface, 67 - Math.Max(0, gap - 28));
        }
        SizeBar(cardHeader, WidthUnits, 64d / 60);
        SizeBar(cardBar, 1370, 1);
    }

    private void AddCardBar()
    {
        // Only sample the blank felt and the five pictures from the supplied strip.
        // The text, enabled states and click targets are independent native controls.
        var felt = new ImageBrush(Art.Sprite("CommandBar", 140, 0, 248, BarHeight))
        {
            TileMode = TileMode.FlipX, Viewport = new Rect(0, 0, 248, BarHeight),
            ViewportUnits = BrushMappingMode.Absolute
        };
        var strip = new Grid { Height = BarHeight, Width = WidthUnits, Background = felt };
        var commands = new UniformGrid { Rows = 1, Columns = 5, Margin = new Thickness(60, 0, 60, 0) };
        strip.Children.Add(commands);
        Button Command(Label label, int center, Action run)
        {
            var face = new Grid { Width = 230, Height = BarHeight };
            var picture = Sprite("CommandBar", center - 30, 2, 60, 50);
            picture.VerticalAlignment = VerticalAlignment.Top;
            picture.Margin = new Thickness(0, 2, 0, 0);
            face.Children.Add(picture);
            var caption = Text(words[label], 25);
            caption.Margin = new Thickness(0, 46, 0, 0);
            caption.VerticalAlignment = VerticalAlignment.Top;
            caption.HorizontalAlignment = HorizontalAlignment.Center;
            face.Children.Add(caption);
            var button = Button(words[label], () =>
            {
                run();
                if (overlay == null) surface?.Focus();
            }, face, BarHeight);
            button.Opacity = 1;
            if (label is Label.Undo or Label.UndoAll)
            {
                var active = UndoIcon(label == Label.UndoAll);
                face.Children.Add(active);
                picture.Visibility = Visibility.Hidden;
                button.IsEnabledChanged += (_, _) =>
                {
                    active.Visibility = button.IsEnabled ? Visibility.Visible : Visibility.Hidden;
                    picture.Visibility = button.IsEnabled ? Visibility.Hidden : Visibility.Visible;
                    caption.Foreground = button.IsEnabled ? Brushes.White : Ink("#999999");
                };
            }
            commands.Children.Add(button);
            return button;
        }
        Command(Label.New, 91, () => Choose(game!.Kind, true)).ToolTip = words[Label.NewGame] + " (F2)";
        Command(Label.Solver, 451, Solve);
        hintButton = Command(Label.Hint, 811, ShowHint);
        hintButton.ToolTip = "H";
        undoAllButton = Command(Label.UndoAll, 1171, () =>
        {
            board!.Cancel();
            Touch();
            game!.UndoAll();
            dirty = true;
            finished = false;
            Changed(false);
        });
        undoButton = Command(Label.Undo, 1531, () => Undo(false));
        undoButton.ToolTip = "Ctrl+Z";

        var more = new StackPanel();
        var dots = Text("•••", 26, Pale);
        dots.HorizontalAlignment = HorizontalAlignment.Center;
        more.Children.Add(dots);
        more.Children.Add(Text(words[Label.More], 13));
        var menu = Button(words[Label.More], MoreCardCommands, more, BarHeight, 60);
        menu.HorizontalAlignment = HorizontalAlignment.Right;
        menu.Background = Ink("#58000F08");
        strip.Children.Add(menu);
        var triangle = Text("⏷", 25);
        var fold = Button(words[Label.HideTools], () =>
        {
            bool hide = commands.Visibility == Visibility.Visible;
            commands.Visibility = menu.Visibility = hide ? Visibility.Collapsed : Visibility.Visible;
            strip.Background = hide ? null : felt;
            triangle.Text = hide ? "⏶" : "⏷";
            var name = words[hide ? Label.ShowTools : Label.HideTools];
            var button = (Button)triangle.Parent;
            button.ToolTip = name;
            AutomationProperties.SetName(button, name);
        }, triangle, BarHeight, 60);
        fold.HorizontalAlignment = HorizontalAlignment.Left;
        fold.Background = menu.Background;
        fold.ToolTip = words[Label.HideTools];
        strip.Children.Add(fold);
        cardBar.Child = strip;
        SizeCardBars(backdrop.ActualWidth, backdrop.ActualHeight);
    }

    // The supplied picture shows the two arrows at rest. Draw their lit faces when moves exist.
    private static Path UndoIcon(bool all)
    {
        var paint = new LinearGradientBrush { StartPoint = new Point(.5, 0), EndPoint = new Point(.5, 1) };
        paint.GradientStops.Add(new GradientStop(ColorOf("#FFD075"), 0));
        paint.GradientStops.Add(new GradientStop(ColorOf("#F48137"), .38));
        paint.GradientStops.Add(new GradientStop(ColorOf("#C25018"), .68));
        paint.GradientStops.Add(new GradientStop(ColorOf("#F99C32"), 1));
        return new Path
        {
            Data = Geometry.Parse(all
                ? "M2,4 L6,8 C20,-9 44,5 31,23 C37,6 20,3 11,13 L15,17 L2,18 Z M16,18 H23 V25 H16 Z M10,25 H17 V34 H10 Z M23,25 H30 V34 H23 Z"
                : "M1,3 L7,9 C23,-12 50,12 24,34 C33,17 23,6 13,16 L17,22 L1,23 Z"),
            Fill = paint, Stretch = Stretch.Fill, Width = 35, Height = 33,
            Stroke = Ink("#FFC378"), StrokeThickness = 1.15, StrokeLineJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Top,
            Margin = new Thickness(0, 11, 0, 0),
            Effect = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 3, Opacity = .8, Direction = 270 }
        };
    }

    private void MoreCardCommands()
    {
        var panel = Dialog(words[Label.More], 450);
        Choice(panel, words[Label.Restart], () => { Dismiss(); Restart(); }, icon: "\uE72C");
        Choice(panel, words[Label.Redo], () => { Dismiss(); Undo(true); }, icon: "\uE7A6").IsEnabled = game!.CanRedo;
        foreach (var item in board!.Tools)
            Choice(panel, words[item.Label], () => { Dismiss(); item.Run(); Changed(false); },
                icon: "\uE73E").IsEnabled = item.Enabled;
    }
}
