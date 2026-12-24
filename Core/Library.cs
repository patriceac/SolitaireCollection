using System.Text.Json;
using System.Text.Json.Serialization;

namespace SolitaireCollection.Core;

public sealed class Preferences
{
    public Language Language { get; set; }
    public bool SingleClick { get; set; } = true;
    public bool Animations { get; set; } = true;
    public bool AutomaticHints { get; set; } = true;
    public bool Sound { get; set; } = true;
    public bool WinnableDeals { get; set; } = true;
    public Dictionary<GameKind, int> LastMode { get; init; } = [];
}

public sealed class Record
{
    public int Games { get; set; }
    public int Wins { get; set; }
    public int CurrentStreak { get; set; }
    public int BestStreak { get; set; }
    public int BestScore { get; set; }
    public long? BestTime { get; set; }
    public DateOnly? LastDaily { get; set; }

    internal void Update(Session session)
    {
        if (session.Counted || session.Moves == 0) return;
        session.Counted = true;
        if (Games++ == 0 || session.Round.Score > BestScore) BestScore = session.Round.Score;
        if (!session.Round.IsWon) { CurrentStreak = 0; return; }
        Wins++;
        BestStreak = Math.Max(BestStreak, ++CurrentStreak);
        BestTime = Math.Min(BestTime ?? long.MaxValue, session.Seconds);
        if (session.Daily is DateOnly day) LastDaily = day;
    }
}

// Each game keeps separate casual and daily progress. Only explicit replacement ends a pending game.
public sealed class Library
{
    public Preferences Settings { get; init; } = new();
    public Dictionary<GameKind, SavedRound> Games { get; init; } = [];
    public Dictionary<GameKind, SavedRound> Challenges { get; init; } = [];
    public Dictionary<GameKind, Record> Records { get; init; } = [];
    [JsonIgnore] public Words Words => new(Settings.Language);

    public Record Stats(GameKind kind)
    {
        if (!Records.TryGetValue(kind, out var record)) Records[kind] = record = new();
        return record;
    }

    private Dictionary<GameKind, SavedRound> Shelf(bool daily) => daily ? Challenges : Games;

    public SavedRound? Pending(GameKind kind, DateOnly? daily = null)
    {
        var saved = Shelf(daily.HasValue).GetValueOrDefault(kind);
        return saved?.Daily == daily && saved is { Counted: false, History.Length: > 0 } ? saved : null;
    }

    public Session New(GameKind kind, int option, DateOnly? daily = null, int? picture = null)
    {
        var shelf = Shelf(daily.HasValue);
        if (shelf.TryGetValue(kind, out var old) && !old.Counted && old.Cursor > 0)
            Stats(kind).Update(Session.Restore(old));
        if (!daily.HasValue) Settings.LastMode[kind] = option;
        int? seed = kind == GameKind.Jigsaw && picture is >= 0 and < 4 && daily == null
            ? (Random.Shared.Next() & ~3) | picture.Value : null;
        var session = new Session(kind, option, seed, daily, Settings.Language, Settings.WinnableDeals);
        Keep(session);
        return session;
    }

    public void Keep(Session session, bool end = false)
    {
        if (end || session.Round.IsWon) Stats(session.Kind).Update(session);
        Shelf(session.Daily.HasValue)[session.Kind] = session.Save();
    }

    public static Library Open(string path)
    {
        if (!File.Exists(path)) return new();
        using var stream = File.OpenRead(path);
        var library = JsonSerializer.Deserialize<Library>(stream);
        if (library?.Settings?.LastMode == null || library.Games == null ||
            library.Challenges == null || library.Records == null)
            throw new JsonException("Invalid library.");
        return library;
    }

    public void Write(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        string temp = path + ".tmp";
        using (var stream = File.Create(temp)) JsonSerializer.Serialize(stream, this);
        File.Move(temp, path, true);
    }
}
