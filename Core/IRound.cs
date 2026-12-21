using System.Text.Json.Serialization;

namespace SolitaireCollection.Core;

// Each engine interprets the indices in its own board coordinates.
public readonly record struct Play([property: JsonRequired] int From,
    [property: JsonRequired] int To = -1, [property: JsonRequired] int Index = -1);

public interface IRound
{
    int Score { get; }
    bool IsWon { get; }
    bool IsLost { get; }
    bool TryPlay(Play action);
    Play? Hint();
}
