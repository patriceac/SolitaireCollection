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
        Language language = Language.System)
    {
        Kind = kind;
        if ((uint)option >= Options(kind)) throw new ArgumentOutOfRangeException(nameof(option));
        Option = option;
        Daily = daily;
        // A saved puzzle must keep its letters and clues when the display language changes.
        WordLanguage = kind == GameKind.WordGames ? Words.Resolve(language) : Language.System;
        Seed = seed ?? Random.Shared.Next();
        if (daily.HasValue && !seed.HasValue)
        {
            if (option != 0) throw new ArgumentOutOfRangeException(nameof(option));
            int first = DailySeed(kind, daily.Value);
            // Confirm an actual line of play on a disposable board before offering a daily deal.
            // Only the chosen seed is saved, so reopening never runs the search again.
            for (int attempt = 0; ; attempt++)
            {
                Seed = attempt < 96 ? unchecked(first + 7919 * attempt) & int.MaxValue : KnownDeal(kind);
                if (attempt >= 96 || kind is GameKind.Mahjong or GameKind.Jigsaw or GameKind.Sudoku ||
                    CanFinish(Start())) break;
            }
        }
        Round = Start();
    }

    public static int Options(GameKind kind) => kind switch
    {
        GameKind.Klondike => 4,
        GameKind.FreeCell => 1,
        GameKind.Pyramid or GameKind.TriPeaks => 2,
        _ => 3
    };

    private static int DailySeed(GameKind kind, DateOnly day) =>
        unchecked(day.DayNumber * 1000003 + (int)kind * 7411) & int.MaxValue;

    private static int KnownDeal(GameKind kind) => kind switch
    {
        GameKind.Pyramid => 3,
        GameKind.FreeCell => 2,
        GameKind.TriPeaks => 5,
        _ => 0
    };

    private static bool CanFinish(IRound round)
    {
        for (int i = 0; i < 200 && !round.IsWon; i++)
            if (round.Hint() is not Play action || !round.TryPlay(action)) return false;
        return round.IsWon;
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
