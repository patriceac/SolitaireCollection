using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SolitaireCollection.Core;

[JsonConverter(typeof(JsonStringEnumConverter<GameKind>))]
public enum GameKind
{
    Klondike, Spider, FreeCell, Pyramid, TriPeaks, Mahjong, Bubble, Jewel, GravityBlocks, Sudoku, Jigsaw,
    GemDrop, Mahjong3D, WordGames, Minesweeper
}

public sealed record SavedRound(
    GameKind Kind, int Seed, int Option, Play[] History, int Cursor, long Seconds,
    bool Counted = false, DateOnly? Daily = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] Language WordLanguage = Language.System);

public sealed class Session
{
    private readonly List<Play> history = [];
    private readonly Stopwatch clock = new();
    private long offset;
    public GameKind Kind { get; }
    public int Option { get; }
    public int Seed { get; }
    public DateOnly? Daily { get; }
    public Language WordLanguage { get; }
    public IRound Round { get; private set; }
    public int Moves { get; private set; }
    public bool CanUndo => Moves > 0;
    public bool CanRedo => Moves < history.Count;
    public long Seconds => offset + clock.ElapsedMilliseconds / 1000;
    public long DisplaySeconds => Round is Mahjong3D tower ? Math.Max(0, tower.TimeLimitSeconds - Seconds) : Seconds;
    public bool Counted { get; internal set; }

    public Session(GameKind kind, int option = 0, int? seed = null, DateOnly? daily = null,
        Language language = Language.System, bool winnable = false)
    {
        Kind = kind;
        if ((uint)option >= Options(kind)) throw new ArgumentOutOfRangeException(nameof(option));
        Option = option;
        Daily = daily;
        // A saved puzzle must keep its letters and clues when the display language changes.
        WordLanguage = kind == GameKind.WordGames ? Words.Resolve(language) : Language.System;
        Seed = seed ?? Random.Shared.Next();
        if (!seed.HasValue && (daily.HasValue || winnable && kind <= GameKind.TriPeaks))
        {
            if (daily.HasValue && option != 0) throw new ArgumentOutOfRangeException(nameof(option));
            int first = daily is DateOnly day ? DailySeed(kind, day) : Seed;
            // Four-suit wins are too rare to search for while the player waits.
            if (kind == GameKind.Spider && option == 2)
                Seed = FourSuitDeals[Random.Shared.Next(FourSuitDeals.Length)];
            else
            {
                for (int attempt = 0; attempt <= 96; attempt++)
                {
                    Seed = attempt < 96 ? unchecked(first + 7919 * attempt) & int.MaxValue : KnownDeal(kind, option);
                    if (attempt == 96 || kind is GameKind.Mahjong or GameKind.Jigsaw or GameKind.Sudoku ||
                        SolutionLength(Start(), 200) != null) break;
                }
            }
        }
        Round = Start();
    }

    public static int Options(GameKind kind) => kind switch
    {
        GameKind.Klondike or GameKind.Bubble or GameKind.Jewel or GameKind.GravityBlocks
            or GameKind.Mahjong or GameKind.Jigsaw or GameKind.GemDrop or GameKind.Mahjong3D
            or GameKind.Minesweeper => 4,
        GameKind.Sudoku => 7,
        GameKind.FreeCell => 1,
        GameKind.Pyramid or GameKind.TriPeaks => 2,
        _ => 3
    };

    private static int DailySeed(GameKind kind, DateOnly day) =>
        unchecked(day.DayNumber * 1000003 + (int)kind * 7411) & int.MaxValue;

    // Every seed here has a complete winning line using the same hints as the player.
    private static readonly int[] FourSuitDeals = [348, 2285, 2621, 4135, 4679, 5366, 6005, 6593, 7701, 8245,
        8906, 10144, 11222, 13844, 14116, 16012, 16911, 17118, 17731, 18962, 20921, 21356, 23340, 24410,
        24768, 26184, 26402, 26735];

    private static int KnownDeal(GameKind kind, int option) => kind switch
    {
        GameKind.Klondike => 2,
        GameKind.Spider when option == 1 => 15,
        GameKind.Pyramid => 8,
        GameKind.FreeCell => 2,
        GameKind.TriPeaks => 5,
        _ => 0
    };

    // A failed search is inconclusive. The hint strategy only follows one line.
    public int? SolutionLength() => SolutionLength(Replay(Moves), 220);

    private static int? SolutionLength(IRound round, int limit)
    {
        int steps = 0;
        while (!round.IsWon && steps < limit)
        {
            if (round.Hint() is not Play action || !round.TryPlay(action)) return null;
            steps++;
        }
        return round.IsWon ? steps : null;
    }

    private IRound Start() => Kind switch
    {
        GameKind.Klondike => new Klondike(Seed, Option),
        GameKind.Spider => new Spider(Seed, Option),
        GameKind.FreeCell => new FreeCell(Seed, Option),
        GameKind.Pyramid => new Pyramid(Seed, Option),
        GameKind.TriPeaks => new TriPeaks(Seed, Option),
        GameKind.Mahjong => new Mahjong(Seed, Option),
        GameKind.Bubble => new Bubble(Seed, Option),
        GameKind.Jewel => new Jewel(Seed, Option),
        GameKind.GravityBlocks => new Blocks(Seed, Option) { LineGoal = Daily.HasValue ? 10 : 0 },
        GameKind.Sudoku => new Sudoku(Seed, Option),
        GameKind.Jigsaw => new Jigsaw(Seed, Option),
        GameKind.GemDrop => new GemDrop(Seed, Option, Daily.HasValue),
        GameKind.Mahjong3D => new Mahjong3D(Seed, Option),
        GameKind.WordGames => new WordGames(Seed, Option, WordLanguage),
        GameKind.Minesweeper => new Minesweeper(Seed, Option),
        _ => throw new ArgumentOutOfRangeException(nameof(Kind))
    };

    public bool TryPlay(Play action)
    {
        UpdateClock();
        if (!Round.TryPlay(action)) return false;
        if (CanRedo) history.RemoveRange(Moves, history.Count - Moves);
        history.Add(action);
        Moves++;
        Resume();
        return true;
    }

    public void Pause() => clock.Stop();

    public void UpdateClock()
    {
        if (Round is Mahjong3D tower)
        {
            tower.UpdateClock(Seconds);
            if (tower.IsLost) Pause();
        }
    }

    public void Resume()
    {
        UpdateClock();
        if (Round.IsWon || Round.IsLost) clock.Stop();
        else if (history.Count > 0) clock.Start();
    }

    public bool Undo()
    {
        if (!CanUndo) return false;
        Round = Replay(--Moves);
        Resume();
        return true;
    }

    public void UndoAll()
    {
        if (!CanUndo) return;
        Round = Start();
        Moves = 0;
        Resume();
    }

    public bool Redo()
    {
        if (!CanRedo || !Round.TryPlay(history[Moves])) return false;
        Moves++;
        Resume();
        return true;
    }

    public void Restart()
    {
        Round = Start();
        Moves = 0;
        history.Clear();
        Counted = false;
        offset = 0;
        clock.Reset();
    }

    public SavedRound Save() => new(Kind, Seed, Option, history.ToArray(), Moves, Seconds, Counted, Daily, WordLanguage);

    private IRound Replay(int count)
    {
        var round = Start();
        for (int i = 0; i < count; i++)
            if (!round.TryPlay(history[i])) throw new JsonException("Invalid move in this game.");
        return round;
    }

    public static Session Restore(SavedRound saved)
    {
        if (!Enum.IsDefined(saved.Kind) || (uint)saved.Option >= Options(saved.Kind) ||
            saved.History is null || (uint)saved.Cursor > saved.History.Length || saved.Seconds < 0)
            throw new JsonException("Invalid game save.");
        var session = new Session(saved.Kind, saved.Option, saved.Seed, saved.Daily, saved.WordLanguage)
        {
            Moves = saved.Cursor,
            offset = saved.Seconds,
            Counted = saved.Counted
        };
        session.history.AddRange(saved.History);
        // Validate redo actions too, without playing them on the restored board.
        if (session.CanRedo) session.Replay(saved.History.Length);
        for (int i = 0; i < session.Moves; i++)
            if (!session.Round.TryPlay(saved.History[i])) throw new JsonException("Invalid game history.");
        session.UpdateClock();
        return session;
    }
}
