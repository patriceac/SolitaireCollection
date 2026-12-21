using SolitaireCollection.Core;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SolitaireCollection.Desktop;

internal sealed record BoardTool(Label Label, Action Run, bool Active = false, bool Enabled = true);

internal abstract class Board(Session session, Words words)
{
    protected Session Session { get; } = session;
    protected IRound Round => Session.Round;
    protected Words Words { get; } = words;
    public Point Pointer { get; internal set; } = new(-1000, -1000);
    public Play? Hint { get; internal set; }
    public bool SingleClick { get; internal set; }
    public bool Animations { get; internal set; }
    public virtual bool Busy => false;
    public virtual string Status => "";
    public virtual IEnumerable<BoardTool> Tools => [];
    internal Action<bool>? Changed { get; set; }
    internal Action? Redraw { get; set; }
    protected bool Commit(Play action)
    {
        if (!Session.TryPlay(action)) return false;
        Hint = null;
        Changed?.Invoke(true);
        return true;
    }
    protected void Refresh() => Changed?.Invoke(false);
    protected void Animate() => Redraw?.Invoke();
    public abstract void Draw(DrawingContext dc);
    public virtual void Down(Point p) { }
    public virtual void RightClick(Point p) { }
    public virtual void Move(Point p) { }
    public virtual void Up(Point p) { }
    public virtual void Cancel() { }
    public virtual bool KeyDown(Key key) => false;
}

internal sealed class Surface : FrameworkElement
{
    private readonly Board board;
    private readonly Action interact;
    public Surface(Board board, Action interact)
    {
        this.board = board;
        this.interact = interact;
        Width = 1600;
        Height = 760;
        ClipToBounds = true;
        Focusable = true;
        board.Redraw = InvalidateVisual;
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.HighQuality);
    }

    protected override void OnRender(DrawingContext dc)
    {
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(0, 0, Width, Height));
        board.Draw(dc);
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        if (board.Busy) return;
        Focus();
        CaptureMouse();
        interact();
        board.Down(board.Pointer = e.GetPosition(this));
        e.Handled = true;
    }
    protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
    {
        if (board.Busy || IsMouseCaptured) return;
        Focus();
        interact();
        board.RightClick(board.Pointer = e.GetPosition(this));
        e.Handled = true;
    }
    protected override void OnMouseMove(MouseEventArgs e)
    {
        if (!board.Busy) board.Move(board.Pointer = e.GetPosition(this));
    }
    protected override void OnMouseLeave(MouseEventArgs e)
    {
        if (!IsMouseCaptured && !board.Busy) board.Move(board.Pointer = new(-1000, -1000));
    }
    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (!IsMouseCaptured) return;
        ReleaseMouseCapture();
        board.Up(board.Pointer = e.GetPosition(this));
        e.Handled = true;
    }
}
