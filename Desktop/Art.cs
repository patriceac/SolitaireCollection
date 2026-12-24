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

    public static Brush Table(GameKind kind)
    {
        if (kind <= GameKind.TriPeaks) return Felt;
        if (kind == GameKind.Jigsaw) return Linen;
        if (kind == GameKind.Minesweeper) return Slate;
        var (sheet, col, row) = kind switch
        {
            GameKind.Mahjong => ("Scenery", 0, 0),
            GameKind.Bubble => ("Scenery", 1, 0),
            GameKind.Jewel => ("Scenery", 0, 1),
            GameKind.GravityBlocks => ("Scenery", 1, 1),
            GameKind.GemDrop => ("Tables", 0, 0),
            GameKind.Mahjong3D => ("Tables", 1, 0),
            GameKind.WordGames => ("Tables", 0, 1),
            GameKind.Sudoku => ("Tables", 1, 1),
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };
        var image = Load(sheet);
        int w = image.PixelWidth / 2, h = image.PixelHeight / 2;
        var brush = new ImageBrush(Sprite(sheet, col * w + 4, row * h + 4, w - 8, h - 8))
            { Stretch = Stretch.UniformToFill };
        brush.Freeze();
        return brush;
    }

    // Tile the grain at display resolution so it stays sharp even on large screens.
    private static readonly Brush Felt = Grain(22, 127, 88, 23);
    private static readonly Brush Linen = Grain(232, 229, 221, 12);
    private static readonly Brush Slate = Grain(38, 40, 54, 6);

    private static ImageBrush Grain(byte red, byte green, byte blue, int contrast)
    {
        const int size = 256;
        var noise = new Random(531);
        var pixels = new byte[size * size * 3];
        for (int i = 0; i < pixels.Length; i += 3)
        {
            int n = noise.Next(contrast) - noise.Next(contrast);
            pixels[i] = (byte)(blue + n);
            pixels[i + 1] = (byte)(green + n);
            pixels[i + 2] = (byte)(red + n);
        }
        var brush = new ImageBrush(BitmapSource.Create(size, size, 96, 96, PixelFormats.Bgr24,
            null, pixels, size * 3))
        {
            TileMode = TileMode.Tile, Viewport = new Rect(0, 0, size, size),
            ViewportUnits = BrushMappingMode.Absolute
        };
        brush.Freeze();
        return brush;
    }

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

}
