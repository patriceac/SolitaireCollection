using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace SolitaireCollection.Desktop;

internal static class UI
{
    public static Color ColorOf(string hex) => (Color)ColorConverter.ConvertFromString(hex);
    public static SolidColorBrush Ink(string hex)
    {
        var b = new SolidColorBrush(ColorOf(hex));
        b.Freeze();
        return b;
    }

    public static readonly Brush Mint = Ink("#62F0AB"), Pale = Ink("#C7E4FF"),
        Navy = Ink("#051E49"), Line = Ink("#446B97"), Field = Ink("#1B4878"),
        Tint = Ink("#2289DB");

    public static T Put<T>(this Canvas parent, T child, double x, double y) where T : UIElement
    {
        Canvas.SetLeft(child, x);
        Canvas.SetTop(child, y);
        parent.Children.Add(child);
        return child;
    }

    public static TextBlock Text(string text, double size = 24, Brush? ink = null, bool bold = false) => new()
    {
        Text = text,
        Foreground = ink ?? Brushes.White,
        FontFamily = new FontFamily("Segoe UI"),
        FontWeight = bold ? FontWeights.Bold : FontWeights.SemiBold,
        FontSize = size,
        VerticalAlignment = VerticalAlignment.Center
    };

    public static TextBlock Glyph(string glyph, double size = 26, Brush? ink = null) =>
        new() { Text = glyph, FontFamily = new FontFamily("Segoe MDL2 Assets"),
            FontSize = size, Foreground = ink ?? Brushes.White, VerticalAlignment = VerticalAlignment.Center };

    public static StackPanel Row(params UIElement[] elements)
    {
        var stack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        foreach (var child in elements) stack.Children.Add(child);
        return stack;
    }

    public static Button Button(string name, Action run, object? content = null, double height = 58, double width = double.NaN)
    {
        var button = new Button
        {
            Style = (Style)Application.Current.FindResource("Control"),
            Height = height, Width = width, Content = content ?? name, Padding = new Thickness(0),
            HorizontalContentAlignment = HorizontalAlignment.Center
        };
        AutomationProperties.SetName(button, name);
        button.Click += (_, _) => run();
        return button;
    }

    public static Button ActionButton(string name, Action run, string icon = "", bool primary = false)
    {
        var brush = primary ? Navy : Brushes.White;
        var title = Text(name, 23, brush);
        var row = Row();
        if (icon.Length > 0)
        {
            row.Children.Add(Glyph(icon, 23, brush));
            title.Margin = new Thickness(12, 0, 0, 0);
        }
        row.Children.Add(title);
        var button = Button(name, run, row);
        button.Background = primary ? Mint : Field;
        button.BorderBrush = primary ? Mint : Line;
        button.Padding = new Thickness(20, 0, 20, 0);
        return button;
    }

    public static Button IconButton(string name, string icon, Action run)
    {
        var button = Button(name, run, Glyph(icon, 29), 58, 60);
        button.ToolTip = name;
        return button;
    }

    public static Border Box(Brush brush, double width, double height, double radius = 0) => new()
    {
        Width = width, Height = height, Background = brush, CornerRadius = new CornerRadius(radius)
    };

    public static Image Sprite(string name, int x, int y, int w, int h) => new()
    {
        Source = Art.Sprite(name, x, y, w, h), Stretch = Stretch.Fill, Width = w, Height = h
    };

    public static Viewbox Fit(UIElement content, double width, double height) => new()
    {
        Child = content, Width = width, Height = height, StretchDirection = StretchDirection.DownOnly,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center
    };
}
