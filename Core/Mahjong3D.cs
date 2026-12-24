namespace SolitaireCollection.Core;

public readonly record struct MahjongCube(int Id, int X, int Y, int Z, int Face, bool Bonus = false);

public sealed class Mahjong3D : IRound
{
    public const int Classic = 3, ClassicClockBonus = 10;
    public const int Gold = 16, Clock = 17, ClockBonus = 12, ComboSeconds = 4;
    public static readonly Play Shuffle = new(-1);
    private static readonly string[][] Towers =
    [
        ["00300", "01210", "32423", "01210", "00300"],
        ["02420", "12021", "23432", "12021", "02420"],
        ["30003", "22322", "03430", "22322", "30003"],
        ["004400", "023320", "320023", "320023", "023320", "004400"],
        ["410014", "232232", "032230", "032230", "232232", "410014"]
    ];
    private static readonly int[] ClassicFaces = [0, 1, 8, 10, 12, 3, 7, 2, 5];
    private readonly Random random;
    private MahjongCube[] cubes = [];
    private bool[] removed = [];
    private (int West, int East, int North, int South)[] neighbors = [];
    private Play[] route = [];
    private int lastMatch = -1;

    public IReadOnlyList<MahjongCube> Cubes { get; private set; } = [];
    public int Level { get; private set; } = 1;
    public int LevelCount { get; }
    public int Remaining { get; private set; }
    public int Multiplier { get; private set; } = 1;
    public int Score { get; private set; }
    public int TimeLimitSeconds { get; private set; }
    public bool IsWon => Remaining == 0;
    public bool IsLost { get; private set; }

    public Mahjong3D(int seed, int option = 0)
    {
        random = new(seed);
        LevelCount = option == Classic ? Towers.Length : 1;
        TimeLimitSeconds = option == Classic ? 210 : 120 + 30 * option;
        StartLevel(option);
    }

    private void StartLevel(int option)
    {
        bool towers = random.Next(2) == 1;
        // The digits give the height of each column of cubes, viewed from above.
        string[] map = option switch
        {
            0 => towers ? ["3223", "2112", "2112", "3223"] :
                          ["1221", "2332", "2332", "1221"],
            1 => towers ? ["43234", "32123", "21212", "32123", "43234"] :
                          ["12221", "23432", "24442", "23432", "12221"],
            2 => towers ? ["432234", "321123", "212212", "212212", "321123", "432234"] :
                          ["122221", "233332", "234432", "234432", "233332", "122221"],
            Classic => Towers[Level - 1],
            _ => throw new ArgumentOutOfRangeException(nameof(option))
        };
        var slots = new List<MahjongCube>();
        for (int y = 0; y < map.Length; y++)
        for (int x = 0; x < map[y].Length; x++)
        for (int z = 0; z < map[y][x] - '0'; z++)
            slots.Add(new(slots.Count, x, y, z, 0));
        cubes = slots.ToArray();
        Cubes = Array.AsReadOnly(cubes);
        Remaining = cubes.Length;
        removed = new bool[Remaining];
        var ids = cubes.ToDictionary(c => (c.X, c.Y, c.Z), c => c.Id);
        neighbors = cubes.Select(c => (ids.GetValueOrDefault((c.X - 1, c.Y, c.Z), -1),
            ids.GetValueOrDefault((c.X + 1, c.Y, c.Z), -1),
            ids.GetValueOrDefault((c.X, c.Y - 1, c.Z), -1),
            ids.GetValueOrDefault((c.X, c.Y + 1, c.Z), -1))).ToArray();
        int[] faces = option == Classic
            ? Enumerable.Range(0, Remaining / 2 - 1).Select(i => ClassicFaces[i % (4 + Level)]).Append(Clock).ToArray()
            : Enumerable.Range(0, Remaining / 2 - option - 2).Select(i => i % (8 + 4 * option))
                .Concat(Enumerable.Repeat(Clock, option + 1)).Append(Gold).ToArray();
        Deal(faces);
    }

    public bool IsRemoved(int id) => (uint)id >= cubes.Length || removed[id];
    public bool IsFree(int id) => (uint)id < cubes.Length && Free(id, removed);
    public bool CanPair(int a, int b) => a != b && IsFree(a) && IsFree(b) && cubes[a].Face == cubes[b].Face;

    private bool Free(int id, bool[] gone)
    {
        var (w, e, n, s) = neighbors[id];
        return !gone[id] && (w < 0 || gone[w] || e < 0 || gone[e]) &&
            (n < 0 || gone[n] || s < 0 || gone[s]);
    }

    private void Deal(int[] faces)
    {
        random.Shuffle(faces);
        route = new Play[faces.Length];
        var gone = (bool[])removed.Clone();
        // Every layer has exposed corners at the extremes of X + Y. There are always
        // two choices until the last pair, even when players split the original pairs.
        for (int i = 0; i < faces.Length; i++)
        {
            var free = cubes.Where(c => Free(c.Id, gone)).ToArray();
            int j = random.Next(free.Length);
            (free[0], free[j]) = (free[j], free[0]);
            int a = free[0].Id, b = free[random.Next(1, free.Length)].Id;
            route[i] = new(a, b);
            gone[a] = gone[b] = true;
            cubes[a] = cubes[a] with { Face = faces[i] };
            cubes[b] = cubes[b] with { Face = faces[i] };
        }
    }

    public void UpdateClock(long elapsedSeconds)
    {
        if (!IsWon && elapsedSeconds >= TimeLimitSeconds) IsLost = true;
    }

    public int ComboAt(long elapsedSeconds) => elapsedSeconds - lastMatch > ComboSeconds ? 1 : Multiplier;
    public int ComboTicks(long seconds) =>
        lastMatch < 0 || IsWon || IsLost ? 0 : (int)Math.Clamp(ComboSeconds + 1L - (seconds - lastMatch), 0, ComboSeconds + 1);

    public bool TryPlay(Play action)
    {
        if (IsWon || IsLost) return false;
        if (action == Shuffle)
        {
            Deal(cubes.Where(c => !removed[c.Id]).GroupBy(c => c.Face)
                .SelectMany(g => Enumerable.Repeat(g.Key, g.Count() / 2)).ToArray());
            Score = Math.Max(0, Score - 25);
            Multiplier = 1;
            lastMatch = -1;
            return true;
        }

        // Save the elapsed second in the action so replays don't depend on the clock.
        var (a, b, second) = action;
        if (second == -1) second = Math.Max(lastMatch, 0);
        if (second < 0 || second < lastMatch || second >= TimeLimitSeconds || !CanPair(a, b)) return false;
        Multiplier = lastMatch >= 0 && second - lastMatch <= ComboSeconds ? Math.Min(5, Multiplier + 1) : 1;
        lastMatch = second;
        removed[a] = removed[b] = true;
        Remaining -= 2;
        Score += (50 + (cubes[a].Bonus ? 50 : 0) + (cubes[b].Bonus ? 50 : 0)) * Multiplier;
        if (cubes[a].Face == Clock) TimeLimitSeconds += LevelCount > 1 ? ClassicClockBonus : ClockBonus;
        if (cubes[a].Face == Gold)
        {
            var live = cubes.Where(c => !removed[c.Id] && c.Face != Clock).ToArray();
            random.Shuffle(live);
            foreach (var cube in live.Take((live.Length + 2) / 3)) cubes[cube.Id] = cube with { Bonus = true };
        }
        if (Remaining == 0 && Level < LevelCount)
        {
            Level++;
            StartLevel(Classic);
        }
        return true;
    }

    public Play? Hint()
    {
        if (IsWon || IsLost) return null;
        foreach (var pair in route)
            if (CanPair(pair.From, pair.To)) return pair;
        // A player can pair the same face across two different planned moves.
        Span<int> seen = stackalloc int[Clock + 1];
        seen.Fill(-1);
        foreach (var cube in cubes)
        {
            if (!IsFree(cube.Id)) continue;
            if (seen[cube.Face] >= 0) return new Play(seen[cube.Face], cube.Id);
            seen[cube.Face] = cube.Id;
        }
        return Shuffle;
    }
}
