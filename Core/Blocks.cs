using System.Numerics;

namespace SolitaireCollection.Core;

public sealed class Blocks : IRound
{
    public const int Classic = 3, PowerCost = 5;
    public int Size { get; }

    // Cells are offsets from the bounding box's top-left corner, using the board stride.
    public sealed record Piece(int Color, IReadOnlyList<int> Cells, int GemIndex, int Stride)
    {
        public int Width => Cells.Max(i => i % Stride) + 1;
        public int Height => Cells[^1] / Stride + 1;
    }

    private static readonly int[][] Shapes =
    [
        [0], [0,1], [0,9], [0,1,2], [0,9,18], [0,1,9], [0,1,10], [0,9,10], [1,9,10],
        [0,1,9,10], [0,1,2,3], [0,9,18,27], [0,1,2,10], [1,9,10,11], [0,1,10,11], [1,2,9,10],
        [0,9,18,19], [1,10,18,19], [0,1,2,3,4], [0,9,18,27,36], [1,9,10,11,19],
        [0,1,2,9,10,11], [0,1,9,10,18,19], [0,1,2,9,10,11,18,19,20]
    ];

    private readonly int[] grid;
    private readonly bool[] gems;
    private readonly Piece?[] rack = new Piece?[3];
    private readonly Random random;
    private readonly int shapeCount;

    // Positive values are colors. A negative value is a fixed block's remaining durability.
    public IReadOnlyList<int> Grid { get; }
    public IReadOnlyList<bool> Gems { get; }
    public Piece? Slot(int slot) => slot is >= 0 and < 3 ? rack[slot] : null;
    public Piece? Next { get; private set; }
    public int Collected { get; private set; }
    public int GemGoal { get; }
    public int Power { get; private set; }
    public int Lines { get; private set; }
    public int Streak { get; private set; }
    public int Multiplier => 1 + 2 * Streak;
    public int LastClear { get; private set; }
    public int Score { get; private set; }
    public bool CanGravity => Power >= PowerCost &&
        Enumerable.Range(Size, grid.Length - Size).Any(i => grid[i] == 0 && grid[i - Size] > 0);
    public int LineGoal { get; init; }
    public bool IsWon => GemGoal > 0 ? Collected >= GemGoal : LineGoal > 0 && Lines >= LineGoal;
    public bool IsLost => !IsWon && !LegalMoves().Any();

    public Blocks(int seed, int option = 0)
    {
        if (option is < 0 or > Classic) throw new ArgumentOutOfRangeException(nameof(option));
        random = new(seed);
        Size = option == Classic ? 10 : 9;
        grid = new int[Size * Size];
        gems = new bool[grid.Length];
        shapeCount = option == 0 ? 18 : option == 1 ? 21 : Shapes.Length;
        if (option is 1 or 2)
            foreach (int i in new[] { 20, 24, 56, 60 }) grid[i] = -1 - option;
        if (option == 2)
            foreach (int i in new[] { 13, 37, 43, 67 }) grid[i] = -3;
        Grid = Array.AsReadOnly(grid);
        Gems = Array.AsReadOnly(gems);
        Refill();
        if (option == Classic)
        {
            GemGoal = 10;
            Next = Draw(random.Next(3) != 0);
        }
    }

    private void Refill()
    {
        int plain = random.Next(rack.Length);
        for (int i = 0; i < rack.Length; i++) rack[i] = Draw(i != plain);
    }

    private Piece Draw(bool gem)
    {
        var shape = Shapes[random.Next(shapeCount)];
        // The shape catalogue uses nine cells per row, regardless of board size.
        if (Size != 9) shape = Array.ConvertAll(shape, i => i / 9 * Size + i % 9);
        return new(random.Next(1, 7), Array.AsReadOnly(shape), gem ? random.Next(shape.Length) : -1, Size);
    }

    private bool Fits(int[] board, Piece piece, int cell)
    {
        if (cell < 0 || cell >= board.Length) return false;
        foreach (int offset in piece.Cells)
            if (cell % Size + offset % Size >= Size || cell + offset >= board.Length || board[cell + offset] != 0)
                return false;
        return true;
    }

    public bool CanPlay(Play action) => !IsWon && (action == new Play(-1) ? CanGravity :
        action.Index == -1 && Slot(action.From) is Piece piece && Fits(grid, piece, action.To));

    public IEnumerable<Play> LegalMoves()
    {
        if (IsWon) yield break;
        for (int i = 0; i < rack.Length; i++)
            if (rack[i] is Piece piece)
                for (int cell = 0; cell < grid.Length; cell++)
                    if (Fits(grid, piece, cell)) yield return new(i, cell);
        if (CanGravity) yield return new(-1);
    }

    private void Drop(int[] board, bool[] jewels)
    {
        for (int col = 0; col < Size; col++)
        {
            int bottom = board.Length - Size + col;
            for (int i = bottom; i >= 0; i -= Size)
            {
                if (board[i] < 0) { bottom = i - Size; continue; }
                if (board[i] == 0) continue;
                if (bottom != i)
                {
                    (board[bottom], jewels[bottom]) = (board[i], jewels[i]);
                    (board[i], jewels[i]) = (0, false);
                }
                bottom -= Size;
            }
        }
    }

    private (int Rows, int Columns) Completed(int[] board)
    {
        int rows = (1 << Size) - 1, cols = rows;
        for (int i = 0; i < board.Length; i++)
            if (board[i] == 0)
            {
                rows &= ~(1 << (i / Size));
                cols &= ~(1 << (i % Size));
            }
        return (rows, cols);
    }

    public (int Rows, int Columns) PreviewLines(Play action)
    {
        if (!CanPlay(action) || Slot(action.From) is not Piece piece) return default;
        int[] board = [.. grid];
        foreach (int offset in piece.Cells) board[action.To + offset] = piece.Color;
        return Completed(board);
    }

    private (int Lines, int Gems) Apply(Play action, int[] board, bool[] jewels)
    {
        if (Slot(action.From) is Piece piece)
            for (int i = 0; i < piece.Cells.Count; i++)
            {
                int cell = action.To + piece.Cells[i];
                board[cell] = piece.Color;
                jewels[cell] = i == piece.GemIndex;
            }

        int lines = 0, collected = 0;
        do
        {
            if (action.From == -1) Drop(board, jewels);
            // Mark both axes before removing anything, so a crossing scores both lines.
            var (rows, cols) = Completed(board);
            if ((rows | cols) == 0) break;
            lines += BitOperations.PopCount((uint)rows) + BitOperations.PopCount((uint)cols);
            for (int i = 0; i < board.Length; i++)
            {
                int hits = ((rows >> (i / Size)) & 1) + ((cols >> (i % Size)) & 1);
                if (hits == 0) continue;
                if (jewels[i]) collected++;
                jewels[i] = false;
                board[i] = Math.Min(0, board[i] + hits);
            }
        } while (action.From == -1);
        return (lines, collected);
    }

    public bool TryPlay(Play action)
    {
        if (!CanPlay(action)) return false;
        var (lines, collected) = Apply(action, grid, gems);
        if (Slot(action.From) is Piece piece)
        {
            Score += piece.Cells.Count;
            rack[action.From] = Next;
            if (Next != null) Next = Draw(random.Next(3) != 0);
            else if (rack.All(p => p == null)) Refill();
        }
        else Power -= PowerCost;
        Collected += collected;
        Power = Math.Min(PowerCost, Power + collected);
        LastClear = lines;
        Lines += lines;
        Score += 10 * lines * (GemGoal > 0 ? Multiplier : lines + Streak + 1);
        Streak = lines == 0 ? 0 : Streak + 1;
        return true;
    }

    public Play? Hint()
    {
        int best = int.MinValue;
        Play? hint = null;
        foreach (var action in LegalMoves())
        {
            int[] board = [.. grid];
            var result = Apply(action, board, [.. gems]);
            int value = 250 * result.Lines + 20 * result.Gems;
            if (action.From == -1) value -= 100;
            // Prefer compact groups along edges, leaving connected space for other pieces.
            for (int i = 0; i < board.Length; i++)
                if (board[i] != 0)
                {
                    if (i % Size == 0 || board[i - 1] != 0) value++;
                    if (i % Size == Size - 1 || board[i + 1] != 0) value++;
                    if (i < Size || board[i - Size] != 0) value++;
                    if (i >= board.Length - Size || board[i + Size] != 0) value++;
                }
            if (value > best) (best, hint) = (value, action);
        }
        return hint;
    }
}
