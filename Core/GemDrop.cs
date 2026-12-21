namespace SolitaireCollection.Core;

public sealed class GemDrop : IRound
{
    public const int Size = 9, Fireball = Size * Size;
    public enum Power { None, Row, Column, Bomb, Star }
    public readonly record struct Cell(int Color, Power Special = Power.None, int Armor = 0);
    public sealed record Burst(IReadOnlyList<int> Cells, int GroupSize, Power Created);

    private readonly Cell[] grid = new Cell[Size * Size];
    private readonly Random random;
    private readonly int difficulty, pattern;
    public IReadOnlyList<Cell> Grid { get; }
    public int Level { get; private set; }
    public int LevelCount { get; }
    public int Blockers { get; private set; }
    public int MovesLeft { get; private set; }
    public int Fireballs { get; private set; } = 1;
    public int Capacity => 2 + (Level - 1) / 10;
    public int MissionColor { get; private set; }
    public int MissionGoal => 4 + difficulty + (Level - 1) / 12;
    public int Collected { get; private set; }
    public int Score { get; private set; }
    public bool IsWon => Level == LevelCount && Blockers == 0;
    public bool IsLost => !IsWon && MovesLeft == 0 && Fireballs == 0;

    public GemDrop(int seed, int option = 0, bool daily = false)
    {
        if (option is < 0 or > 2) throw new ArgumentOutOfRangeException(nameof(option));
        difficulty = option;
        LevelCount = daily ? 1 : 40;
        random = new(seed);
        pattern = random.Next(8);
        Grid = Array.AsReadOnly(grid);
        NextLevel();
    }

    private void NextLevel()
    {
        Level++;
        MovesLeft = 17 + (Level - 1) / 5 + Math.Min(3, MovesLeft / 4);
        Array.Clear(grid);
        // Rank half the board by distance to a shape, then mirror through the center.
        // Every level changes the pattern, and later levels add double-layered stone.
        double Rank(int id)
        {
            int x = Math.Abs(id % Size - 4), y = Math.Abs(id / Size - 4);
            int distance = ((pattern + Level) % 8) switch
            {
                0 => Math.Abs(x + y - 3),
                1 => Math.Abs(x - y),
                2 => Math.Abs(Math.Max(x, y) - 3),
                3 => Math.Abs(x - 2),
                4 => Math.Min(x, y),
                5 => Math.Abs(y - 2),
                6 => Math.Abs(x - 2) + Math.Abs(y - 2),
                _ => Math.Abs(x + y - 5)
            };
            return distance + random.NextDouble() * 1.5;
        }
        // A daily challenge is a single mid-campaign board rather than a tutorial.
        int stage = LevelCount == 1 ? 18 : Level - 1;
        Blockers = 8 + 2 * (difficulty + stage / 6);
        int reinforced = difficulty + stage / 8;
        foreach (int i in Enumerable.Range(0, grid.Length / 2).OrderBy(Rank).Take(Blockers / 2))
            grid[i] = grid[grid.Length - 1 - i] = new(0, Armor: reinforced-- > 0 ? 2 : 1);
        Fill();
        NextMission();
    }

    private void NextMission()
    {
        Collected = 0;
        var choices = grid.Where(c => c.Color != 0 && c.Color != MissionColor).ToArray();
        if (choices.Length != 0) MissionColor = choices[random.Next(choices.Length)].Color;
    }

    private void Fill()
    {
        // Collapse each column in segments. Stones stay put until they break.
        for (int col = 0; col < Size; col++)
        {
            int to = grid.Length - Size + col;
            for (int i = to; i >= 0; i -= Size)
            {
                if (grid[i].Armor > 0) { to = i - Size; continue; }
                if (grid[i].Color == 0) continue;
                if (i != to) (grid[to], grid[i]) = (grid[i], default);
                to -= Size;
            }
        }
        for (int i = 0; i < grid.Length; i++)
            if (grid[i] == default) grid[i] = new(random.Next(1, 5 + difficulty));

        // A fresh drop must leave at least one match, even on a six-color board.
        int pair = -1;
        for (int i = 0; i < grid.Length; i++)
        {
            if (grid[i].Special != Power.None) return;
            if (grid[i].Color == 0) continue;
            if (i >= Size && grid[i - Size].Color == grid[i].Color) return;
            if (i % Size == 0 || grid[i - 1].Color == 0) continue;
            if (grid[i - 1].Color == grid[i].Color) return;
            pair = i;
        }
        if (pair >= 0) grid[pair] = grid[pair - 1];
    }

    private static IEnumerable<int> Neighbors(int i)
    {
        if (i % Size > 0) yield return i - 1;
        if (i % Size < Size - 1) yield return i + 1;
        if (i >= Size) yield return i - Size;
        if (i < Size * (Size - 1)) yield return i + Size;
    }

    // Click a cell, or use Play(Fireball, cell). Preview never consumes random numbers.
    public Burst? Preview(Play action)
    {
        bool shot = action.From == Fireball;
        int start = shot ? action.To : action.From;
        if (IsWon || (uint)start >= grid.Length || action.Index != -1) return null;
        if (shot) return Fireballs > 0 ? new([start], 0, Power.None) : null;
        if (MovesLeft == 0 || action.To != -1 || grid[start].Color == 0) return null;

        List<int> cells = [];
        bool[] marked = new bool[grid.Length];
        void Hit(int i)
        {
            if (marked[i]) return;
            marked[i] = true;
            cells.Add(i);
        }
        Hit(start);
        for (int n = 0; n < cells.Count; n++)
            foreach (int i in Neighbors(cells[n]))
                if (grid[i].Color == grid[start].Color) Hit(i);
        int count = cells.Count;
        if (count < 2 && grid[start].Special == Power.None) return null;
        Power created = count switch
        {
            >= 8 => Power.Star,
            >= 6 => Power.Bomb,
            >= 4 => cells.Max(i => i % Size) - cells.Min(i => i % Size) >=
                    cells.Max(i => i / Size) - cells.Min(i => i / Size) ? Power.Row : Power.Column,
            _ => Power.None
        };

        // The growing queue propagates chained blasts. Each stone takes only one hit.
        for (int n = 0; n < cells.Count; n++)
        {
            int i = cells[n];
            if (grid[i].Color == 0) continue;
            foreach (int j in Neighbors(i))
                if (grid[j].Armor != 0) Hit(j);
            if (grid[i].Special == Power.None) continue;
            for (int j = 0; j < grid.Length; j++)
            {
                int dx = Math.Abs(j % Size - i % Size), dy = Math.Abs(j / Size - i / Size);
                if (grid[i].Special switch
                {
                    Power.Row => dy == 0,
                    Power.Column => dx == 0,
                    Power.Bomb => dx <= 2 && dy <= 2,
                    Power.Star => grid[j].Color == grid[i].Color,
                    _ => false
                }) Hit(j);
            }
        }
        return new(cells, count, created);
    }

    public bool TryPlay(Play action)
    {
        if (Preview(action) is not Burst burst) return false;
        bool shot = action.From == Fireball;
        if (shot) Fireballs--;
        else MovesLeft += burst.GroupSize switch { >= 8 => 1, >= 6 => 0, _ => -1 };
        int color = grid[burst.Cells[0]].Color;
        int before = Blockers;
        foreach (int i in burst.Cells)
        {
            Cell cell = grid[i];
            if (cell.Armor > 0)
            {
                if (cell.Armor == 1 || shot) Blockers--;
                else { grid[i] = cell with { Armor = cell.Armor - 1 }; continue; }
            }
            if (!shot && cell.Color == MissionColor) Collected++;
            grid[i] = default;
        }
        if (burst.Created != Power.None) grid[action.From] = new(color, burst.Created);
        Score += Level * (5 * burst.GroupSize * burst.GroupSize + 10 * burst.Cells.Count + 80 * (before - Blockers));
        Fill();
        if (Collected >= MissionGoal)
        {
            Fireballs = Math.Min(Capacity, Fireballs + 1);
            NextMission();
        }
        if (Blockers == 0)
        {
            Score += 100 * Level * (MovesLeft + 1);
            if (!IsWon) NextLevel();
        }
        return true;
    }

    public Play? Hint()
    {
        if (IsWon || IsLost) return null;
        int best = 0;
        Play? hint = null;
        for (int i = 0; i < grid.Length; i++)
        {
            if (Preview(new(i)) is not Burst burst) continue;
            int value = burst.Cells.Sum(j => grid[j].Armor > 0 ? 30 : grid[j].Color == MissionColor ? 4 : 1);
            if (burst.Created != Power.None) value += 10;
            if (value > best) (best, hint) = (value, new Play(i));
        }
        if (Fireballs > 0 && best < 30)
            return new(Fireball, Array.FindIndex(grid, cell => cell.Armor > 0));
        return hint;
    }
}
