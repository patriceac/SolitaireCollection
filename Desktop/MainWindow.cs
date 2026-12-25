using SolitaireCollection.Core;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using static SolitaireCollection.Desktop.UI;
using Label = SolitaireCollection.Core.Label;

namespace SolitaireCollection.Desktop;

internal sealed partial class MainWindow : Window
{
    private const double WidthUnits = 1672, HeightUnits = 941;
    private readonly string savePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SolitaireCollection", "library.json");
    private readonly Grid stage = new() { Width = WidthUnits, Height = HeightUnits };
    private readonly Canvas scene = new() { Width = WidthUnits, Height = HeightUnits };
    private readonly Canvas backdrop = new() { IsHitTestVisible = false, ClipToBounds = true };
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    private readonly EventWaitHandle show = new(false, EventResetMode.AutoReset, @"Local\SolitaireCollection.Show");
    private readonly RegisteredWaitHandle showRegistration;
    private readonly Library library;
    private Preferences Settings => library.Settings;
    private Words words;
    private Session? game;
    private Board? board;
    private Surface? surface;
    private Grid? overlay;
    private Action? escape;
    private WindowState previous;
    private bool dirty, error, savedWarning, finished;
    private long lastInput, lastWrite, hintAt;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    public MainWindow()
    {
        Title = "Solitaire Collection";
        Width = 1350;
        Height = 795;
        MinWidth = 850;
        MinHeight = 565;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        WindowState = WindowState.Maximized;
        FontFamily = new FontFamily("Segoe UI");
        SourceInitialized += (_, _) =>
        {
            int on = 1;
            DwmSetWindowAttribute(new WindowInteropHelper(this).Handle, 20, ref on, sizeof(int));
        };
        try { library = Library.Open(savePath); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            library = new();
            error = true;
            savePath = Path.ChangeExtension(savePath, "recovery.json");
        }
        words = library.Words;
        showRegistration = ThreadPool.RegisterWaitForSingleObject(show, (_, _) =>
            Dispatcher.BeginInvoke(() =>
            {
                if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
                Activate();
            }), null, Timeout.Infinite, false);
        stage.Children.Add(scene);
        var frame = new Grid();
        frame.Children.Add(cardHeader);
        frame.Children.Add(cardBar);
        frame.Children.Add(backdrop);
        frame.Children.Add(new Viewbox { Child = stage, Stretch = Stretch.Uniform });
        frame.SizeChanged += (_, _) => ExtendBackground();
        Content = frame;
        RenderOptions.SetBitmapScalingMode(stage, BitmapScalingMode.HighQuality);
        PreviewKeyDown += OnKey;
        Activated += (_, _) => { if (overlay == null) game?.Resume(); Touch(); };
        Deactivated += (_, _) => { game?.Pause(); Flush(); };
        timer.Tick += (_, _) => Tick();
        timer.Start();
        Home();
    }

    private static LinearGradientBrush EdgeGradient(bool left) => new(
        ColorOf(left ? "#0C3976" : "#0A3062"), ColorOf(left ? "#104A97" : "#0B3771"), 90);

    // Continue the horizontal bands beyond the centered play area on wide displays.
    private void ExtendBackground()
    {
        double width = backdrop.ActualWidth, height = backdrop.ActualHeight;
        backdrop.Children.Clear();
        SizeCardBars(width, height);
        double scale = height / HeightUnits;
        if (width <= WidthUnits * scale || height == 0) return;
        double side = (width - WidthUnits * scale) * .5 + 1;
        foreach (bool left in new[] { true, false })
        {
            double x = left ? 0 : width - side;
            void Band(Brush brush, int y, int h) =>
                backdrop.Put(Box(brush, side, h * scale + .5), x, y * scale);
            if (game == null)
            {
                Band(Ink("#031E49"), 0, 69);
                Band(Ink(left ? "#0C3874" : "#0A3164"), 69, CoverTop - 69);
                Band(EdgeGradient(left), CoverTop, CoverHeight);
            }
            else if (!PlayingCards)
            {
                Band(casualTint, 0, 78);
            }
        }
        if (overlay != null) backdrop.Put(Box(Ink("#AF010D23"), width, height), 0, 0);
    }

    private void Touch()
    {
        lastInput = Environment.TickCount64;
        if (hintAt != 0 && board != null)
        {
            hintAt = 0;
            board.Hint = null;
            Changed(false);
        }
    }

    private void Flush()
    {
        if (game != null) library.Keep(game);
        if (!dirty && game == null) return;
        try
        {
            library.Write(savePath);
            dirty = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { error = true; }
        lastWrite = Environment.TickCount64;
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        timer.Stop();
        game?.Pause();
        board?.Cancel();
        Flush();
        showRegistration.Unregister(null);
        show.Dispose();
        base.OnClosing(e);
    }

    private void Tick()
    {
        long now = Environment.TickCount64;
        if (dirty && now - lastWrite >= 1200) Flush();
        if (error && overlay == null && !savedWarning)
        {
            savedWarning = true;
            Message(words[Label.SaveError], words[Label.Close], Dismiss);
        }
        if (game == null || board == null || overlay != null || !IsActive) return;
        game.UpdateClock();
        if (!finished && !board.Busy && (game.Round.IsWon || game.Round.IsLost))
        {
            finished = true;
            GameOver();
            return;
        }
        var clock = FormatTime(game.DisplaySeconds);
        if (game.Kind == GameKind.Minesweeper && timeText.Text != clock) surface?.InvalidateVisual();
        timeText.Text = clock;
        if (game.Round is Mahjong3D) status.Text = board.Status;
        if (hintAt != 0 && now - hintAt > 6500) Touch();
        if (Settings.AutomaticHints && board.Hint == null && !board.Busy && !surface!.IsMouseCaptured &&
            now - lastInput > 20000) ShowHint();
    }

    private void Fullscreen()
    {
        if (WindowStyle != WindowStyle.None)
        {
            previous = WindowState;
            WindowState = WindowState.Normal;
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowState = WindowState.Normal;
            ResizeMode = ResizeMode.CanResize;
            WindowStyle = WindowStyle.SingleBorderWindow;
            WindowState = previous;
        }
    }

    private void OnKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F11) { Fullscreen(); e.Handled = true; return; }
        if (overlay != null)
        {
            if (e.Key == Key.Escape) { escape?.Invoke(); e.Handled = true; }
            return;
        }
        if (game == null || board == null)
        {
            if (e.Key == Key.Escape && WindowStyle == WindowStyle.None) Fullscreen();
            return;
        }
        if (e.Key is Key.Space or Key.Enter && Keyboard.FocusedElement is Button) return;
        bool ctrl = Keyboard.Modifiers.HasFlag(ModifierKeys.Control);
        if (ctrl && e.Key == Key.Z) Undo(Keyboard.Modifiers.HasFlag(ModifierKeys.Shift));
        else if (ctrl && e.Key == Key.Y) Undo(true);
        else if (e.Key == Key.F2 || ctrl && e.Key == Key.N) Choose(game.Kind, true);
        else if (e.Key == Key.F1) Help(game.Kind);
        else if (e.Key == Key.H && (ctrl || game.Kind != GameKind.WordGames)) ShowHint();
        else if (e.Key == Key.P && (ctrl || game.Kind != GameKind.WordGames)) Pause();
        else if (e.Key == Key.Home) Home();
        else if (!board.Busy && board.KeyDown(e.Key)) Touch();
        else if (e.Key == Key.Escape) Pause();
        else return;
        e.Handled = true;
    }

    private static string FormatTime(long seconds) => seconds >= 3600 ?
        $"{seconds / 3600}:{seconds % 3600 / 60:00}:{seconds % 60:00}" : $"{seconds / 60:00}:{seconds % 60:00}";
}
