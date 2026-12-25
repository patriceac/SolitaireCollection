namespace SolitaireCollection.Core;

public sealed record CrosswordClue(int Number, bool Down, string Text, IReadOnlyList<int> Cells);

public sealed class WordGames : IRound
{
    public const int Grid = 0, Rack = 1, Crossword = 2, CrossSize = 9;
    private const int Target = 8;
    private readonly List<string> found = [];
    private readonly Dictionary<string, int[]> paths = new(StringComparer.Ordinal);
    private readonly char[] solution = [], entries = [];
    public int Mode { get; }
    public Language Language { get; }
    public string Letters { get; } = "";
    public IReadOnlyList<string> Found => found;
    public IReadOnlyList<char> Entries => entries;
    public IReadOnlyList<CrosswordClue> Clues { get; } = [];
    public int Goal => Mode == Crossword ? Clues.Count : Target;
    public int Completed => Mode == Crossword ? Clues.Count(Solved) : found.Count;
    public int BonusLength { get; }
    public int ShortGoal { get; }
    public int ShortWords => found.Count(w => w.Length == BonusLength);
    public int PointGoal { get; }
    public int CornerGoal { get; }
    public int CornerWords { get; private set; }
    private readonly string[] bonusLine = [];
    public bool UseEdge { get; }
    private bool BonusTile(int tile) => UseEdge ? tile is not (5 or 6 or 9 or 10) : tile is 0 or 3 or 12 or 15;
    public int Score => Mode == Crossword
        ? 10 * Enumerable.Range(0, entries.Length).Count(i => entries[i] != '#' && entries[i] == solution[i])
        : found.Sum(Points);
    public bool IsWon => Completed == Goal;
    public bool IsLost => false;

    public static int LetterValue(char letter) => letter switch
    {
        'E' => 1,
        'A' or 'I' or 'N' or 'O' or 'R' or 'S' or 'T' => 2,
        'D' or 'L' or 'U' => 3,
        'C' or 'G' or 'H' or 'M' or 'P' => 4,
        'B' or 'F' or 'V' or 'Y' => 5,
        'K' or 'W' or 'Ñ' => 6,
        'J' or 'Q' or 'X' or 'Z' => 10,
        _ => 0
    };

    public int Points(string word) => Mode == Grid ? word.Sum(LetterValue) :
        word.Length < 3 ? 0 : 10 * (word.Length - 2) * (word.Length - 2);

    public WordGames(int seed, int option, Language language)
    {
        if (option is < Grid or > Crossword) throw new ArgumentOutOfRangeException(nameof(option));
        Mode = option;
        Language = Words.Resolve(language);
        var bank = WordGamesData.Get(Language);
        var random = new Random(seed);
        if (option == Crossword)
        {
            (solution, Clues) = MakeCrossword(random, bank.Clues);
            entries = solution.Select(c => c == '#' ? '#' : ' ').ToArray();
            return;
        }

        // Start from real words so long answers are possible even on a small rack.
        // Keep a choice of additional answers beyond the eight needed to win.
        for (int attempt = 0; ; attempt++)
        {
            string RackLetters()
            {
                var word = bank.LongWords[random.Next(bank.LongWords.Length)];
                while (word.Length < 8) word += "AEIORST"[random.Next(7)];
                return word;
            }
            var tiles = (RackLetters() + (Mode == Grid ? RackLetters() : "")).ToCharArray();
            random.Shuffle(tiles);
            Letters = attempt == 32 ? (Mode == Grid ? bank.FallbackGrid : bank.FallbackRack) : new string(tiles);
            paths.Clear();
            foreach (var word in bank.Words)
                if (FindPath(word) is { } path) paths.Add(word, path);
            if (paths.Count >= 12 || (attempt == 32 && paths.Count >= Target)) break;
            if (attempt == 32) throw new InvalidOperationException("Insufficient words for this board.");
        }
        if (Mode != Grid) return;
        // Derive all three targets from a single eight-word solution. Never reroll a saved board.
        var best = paths.Keys.OrderByDescending(Points).ToArray();
        BonusLength = best.Min(w => w.Length);
        var shortList = best.Where(w => w.Length == BonusLength).Take(3).ToArray();
        UseEdge = !best.Any(w => paths[w].Any(BonusTile));
        var corners = best.Where(w => paths[w].Any(BonusTile)).Take(3).ToArray();
        ShortGoal = shortList.Length;
        CornerGoal = corners.Length;
        bonusLine = shortList.Concat(corners).Concat(best).Distinct().Take(Target).ToArray();
        // Aim for 80% of that line's score, rounded down to five points.
        PointGoal = bonusLine.Sum(Points) * 4 / 25 * 5;
    }

    public static string Fold(string text) => new(text.Normalize().ToUpperInvariant()
        .Replace("Œ", "OE").Replace("Æ", "AE").Select(c => c switch
        {
            'À' or 'Á' or 'Â' or 'Ä' => 'A', 'Ç' => 'C', 'É' or 'È' or 'Ê' or 'Ë' => 'E',
            'Î' or 'Ï' or 'Í' => 'I', 'Ô' or 'Ó' or 'Ö' => 'O', 'Ù' or 'Ú' or 'Û' or 'Ü' => 'U',
            'Ÿ' => 'Y', _ => c
        }).ToArray());

    private bool Touches(int a, int b) => Mode == Rack ||
        (Math.Abs(a / 4 - b / 4) <= 1 && Math.Abs(a % 4 - b % 4) <= 1);

    public bool CanAppend(IReadOnlyList<int> path, int tile) => (uint)tile < Letters.Length &&
        path.Count < 8 && !path.Contains(tile) && (path.Count == 0 || Touches(path[^1], tile));

    // Mouse events can skip tiles on a fast straight swipe. Only interpolate
    // unambiguous rows, columns and diagonals, in display order after rotation.
    public static IEnumerable<int> Swipe(int from, int to)
    {
        if ((uint)from >= 16 || (uint)to >= 16 || from == to) yield break;
        int dx = to % 4 - from % 4, dy = to / 4 - from / 4;
        if (dx != 0 && dy != 0 && Math.Abs(dx) != Math.Abs(dy)) yield break;
        int step = Math.Sign(dx) + 4 * Math.Sign(dy);
        for (int i = from; i != to; i += step) yield return i + step;
    }

    // Search again from the first letter as a player types. A repeated letter may
    // need a different route through the grid when the next character is added.
    public int[]? Trace(string text) => FindPath(Fold(text));

    private int[]? FindPath(string word)
    {
        if (Mode == Crossword || word.Length is 0 or > 8 || !Letters.Contains(word[0])) return null;
        var path = new int[word.Length];
        bool Visit(int pos, int used)
        {
            if (pos == word.Length) return true;
            for (int i = 0; i < Letters.Length; i++)
            {
                if (Letters[i] != word[pos] || (used & (1 << i)) != 0 ||
                    (pos > 0 && !Touches(path[pos - 1], i))) continue;
                path[pos] = i;
                if (Visit(pos + 1, used | (1 << i))) return true;
            }
            return false;
        }
        return Visit(0, 0) ? path : null;
    }

    // Store tile positions in the move, never a dictionary index. Each needs four bits.
    public Play? Spell(IReadOnlyList<int> path)
    {
        if (IsWon || path.Count is < 3 or > 8) return null;
        int used = 0, tail = 0;
        for (int i = 0; i < path.Count; i++)
        {
            int tile = path[i];
            if ((uint)tile >= Letters.Length || (used & (1 << tile)) != 0 ||
                (i > 0 && !Touches(path[i - 1], tile))) return null;
            used |= 1 << tile;
            if (i > 0) tail |= tile << (4 * (i - 1));
        }
        string word = Read(path);
        if (found.Contains(word) || (!paths.ContainsKey(word) && !WordGamesData.Get(Language).Accepts(word))) return null;
        return new Play(path[0], path.Count, tail);
    }

    public string Read(IReadOnlyList<int> path) => new(path.Select(tile => Letters[tile]).ToArray());

    public static int[] Path(Play action)
    {
        if (action.To is < 3 or > 8 || action.Index < 0) return [];
        int[] path = new int[action.To];
        path[0] = action.From;
        for (int i = 1; i < path.Length; i++) path[i] = action.Index >> (4 * (i - 1)) & 15;
        return path;
    }

    public bool Solved(CrosswordClue clue) => clue.Cells.All(i => entries[i] == solution[i]);
    public bool Wrong(int cell) => (uint)cell < entries.Length && entries[cell] != ' ' && entries[cell] != solution[cell];

    public bool TryPlay(Play action)
    {
        if (IsWon) return false;
        if (Mode != Crossword)
        {
            var path = Path(action);
            if (Spell(path) != action) return false;
            found.Add(Read(path));
            if (Mode == Grid && path.Any(BonusTile)) CornerWords++;
            return true;
        }
        var (cell, value, index) = action;
        if ((uint)cell >= entries.Length || entries[cell] == '#' || index != -1 || (uint)value > char.MaxValue) return false;
        if (value is >= 0xd800 and <= 0xdfff) return false;
        string folded = value == 0 ? " " : Fold(((char)value).ToString());
        if (folded.Length != 1 || (folded[0] is not (>= 'A' and <= 'Z') and not ' ' &&
            !(Language == Language.Spanish && folded[0] == 'Ñ')) || entries[cell] == folded[0]) return false;
        entries[cell] = folded[0];
        return true;
    }

    public Play? Hint()
    {
        if (IsWon) return null;
        if (Mode == Grid) return Spell(paths[bonusLine.First(word => !found.Contains(word))]);
        if (Mode != Crossword)
        {
            int length = 3 + found.Count % 4;
            return Spell(paths.Where(pair => !found.Contains(pair.Key)).MinBy(pair => Math.Abs(pair.Key.Length - length)).Value);
        }
        int cell = Enumerable.Range(0, entries.Length).FirstOrDefault(Wrong, -1);
        if (cell == -1) cell = Array.IndexOf(entries, ' ');
        return new Play(cell, solution[cell]);
    }

    private static (char[], CrosswordClue[]) MakeCrossword(Random random, (string Word, string Text)[] source)
    {
        const int n = CrossSize;
        var words = source.ToArray();
        var map = new char[n * n];
        var placed = new List<(int Start, bool Down, string Clue, int[] Cells)>();
        char At(int x, int y) => (uint)x < n && (uint)y < n ? map[y * n + x] : '#';

        bool TryPlace(string word, string text, int x, int y, bool down)
        {
            int dx = down ? 0 : 1, dy = down ? 1 : 0;
            if (x < 0 || y < 0 || x + dx * (word.Length - 1) >= n || y + dy * (word.Length - 1) >= n ||
                At(x - dx, y - dy) != '#' || At(x + dx * word.Length, y + dy * word.Length) != '#') return false;
            for (int i = 0; i < word.Length; i++)
            {
                int col = x + dx * i, row = y + dy * i;
                if (At(col, row) == '#')
                {
                    if (At(col + dy, row + dx) != '#' || At(col - dy, row - dx) != '#') return false;
                }
                else if (At(col, row) != word[i] || At(col - dx, row - dy) != '#' || At(col + dx, row + dy) != '#') return false;
            }
            int[] cells = Enumerable.Range(0, word.Length).Select(i => y * n + x + (dy * n + dx) * i).ToArray();
            for (int i = 0; i < cells.Length; i++) map[cells[i]] = word[i];
            placed.Add((cells[0], down, text, cells));
            return true;
        }

        for (int attempt = 0; attempt < 8; attempt++)
        {
            random.Shuffle(words);
            Array.Fill(map, '#');
            placed.Clear();
            var first = words.First(w => w.Word.Length is >= 5 and <= 7);
            TryPlace(first.Word, first.Text, (n - first.Word.Length) / 2, n / 2, false);
            foreach (var (word, text) in words)
            {
                if (word == first.Word) continue;
                int start = random.Next(map.Length);
                for (int k = 0; k < map.Length; k++)
                {
                    int p = (start + k) % map.Length;
                    if (map[p] == '#') continue;
                    bool down = At(p % n - 1, p / n) != '#' || At(p % n + 1, p / n) != '#';
                    if (placed.Count(slot => slot.Down == down) == 4) continue;
                    bool added = false;
                    for (int i = 0; i < word.Length && !added; i++)
                        if (word[i] == map[p]) added = TryPlace(word, text, p % n - (down ? 0 : i), p / n - (down ? i : 0), down);
                    if (added) break;
                }
                if (placed.Count == 8) break;
            }
            if (placed.Count >= 7) break;
        }
        int[] starts = placed.Select(s => s.Start).Distinct().Order().ToArray();
        var clues = placed.OrderBy(s => s.Down).ThenBy(s => s.Start).Select(s => new CrosswordClue(
            Array.IndexOf(starts, s.Start) + 1, s.Down, s.Clue, s.Cells)).ToArray();
        return (map, clues);
    }
}
