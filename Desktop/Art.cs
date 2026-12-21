using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SolitaireCollection.Desktop;

internal static class Art
{
    private static readonly Dictionary<string, BitmapSource> Files = [];
    private static readonly Dictionary<(string, Int32Rect), BitmapSource> Sprites = [];
    private static BitmapSource Load(string name)
    {
        if (Files.TryGetValue(name, out var existing)) return existing;
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.UriSource = new Uri($"pack://application:,,,/Assets/{name}.png");
        image.EndInit();
        image.Freeze();
        return Files[name] = image;
    }

    public static BitmapSource Sprite(string name, int x, int y, int width, int height)
    {
        var area = new Int32Rect(x, y, width, height);
        if (Sprites.TryGetValue((name, area), out var image)) return image;
        var crop = new CroppedBitmap(Load(name), area);
        crop.Freeze();
        return Sprites[(name, area)] = crop;
    }

    public static ImageSource ClassicSpade => Load("ClassicSpade");

    public static ImageSource Puzzle(int seed)
    {
        int id = seed & 3;
        return Sprite("Puzzles", 768 * (id % 2), 512 * (id / 2), 768, 512);
    }

    public static ImageSource Court(Suit suit, int rank)
    {
        int[] columns = [0, 340, 665, 1024], rows = [0, 383, 768, 1154, 1536];
        int x = rank - 11, y = (int)suit;
        return Sprite("Courts", columns[x], rows[y], columns[x + 1] - columns[x], rows[y + 1] - rows[y]);
    }

    public static ImageBrush Fabric()
    {
        var brush = new ImageBrush(Sprite("CollectionDesign", 815, 76, 222, 52))
        {
            TileMode = TileMode.FlipXY,
            Viewport = new Rect(0, 0, 222, 52),
            ViewportUnits = BrushMappingMode.Absolute
        };
        brush.Freeze();
        return brush;
    }
}
