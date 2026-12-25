using SolitaireCollection.Core;
using System.Text.Json;
using System.Globalization;

static void Check(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

CardChecks.Run();
ArcadeChecks.Run();
PuzzleChecks.Run();
WordGoalChecks.Run();

var game = new Klondike(42, 1);
var stock = game.Pile(Klondike.Stock).ToArray();
var draw = new Play(Klondike.Stock);
var rewind = new Session(GameKind.Klondike, seed: 42);
Check(rewind.TryPlay(draw) && rewind.TryPlay(draw), "Cannot test undo all without a deal.");
rewind.UndoAll();
Check(rewind.Moves == 0 && rewind.Redo() && rewind.Redo() && !rewind.CanRedo,
      "Undo all must keep the original deal and allow every move to be redone.");
Check(Enumerable.Range(0, 13).SelectMany(game.Pile).Distinct().Count() == 52 &&
      Enumerable.Range(0, 7).All(i => game.Pile(i).Count == i + 1 && game.Hidden(i) == i),
      "A deal must contain 52 distinct cards and one exposed card per column.");
Check(game.TryPlay(draw) && game.Pile(Klondike.Waste).SequenceEqual(stock.TakeLast(3).Reverse()),
      "A three-card draw must turn over the top cards in order.");
for (int i = 0; i < 8; i++) game.TryPlay(draw);
Check(game.Passes == 1 && game.Pile(Klondike.Stock).SequenceEqual(stock), "Incorrect recycling order.");
var vegas = new Klondike(7, 2);
for (int i = 0; i < 24; i++) Check(vegas.TryPlay(draw), "Vegas draw failed.");
Check(!vegas.TryPlay(draw) && vegas.Score == -52, "Invalid Vegas redeal.");

var (deal, move) = (from seed in Enumerable.Range(0, 64)
                    let g = new Klondike(seed)
                    from m in g.LegalMoves()
                    where m.From is > 0 and < 7 && m.To < 7
                    select (g, m)).First();
Check(!deal.TryPlay(move with { Index = 0 }), "Hidden cards cannot move.");
Check(deal.TryPlay(move) && deal.Hidden(move.From) == move.Index - 1 && deal.Score == 5,
      "A transfer should reveal and score the next card.");

ColumnGameTests.Run();
PeakGameTests.Run();
LogicGameTests.Run();
JigsawTests.Run();
BlocksTests.Run();
BubbleTests.Run();
JewelTests.Run();
SudokuTests.Run();
GemDropTests.Run();
Mahjong3DTests.Run();
WordGamesTests.Run();
MinesweeperTests.Run();

var french = new Session(GameKind.WordGames, seed: 171, language: Language.French);
Check(french.TryPlay(french.Round.Hint()!.Value), "French word puzzle has no opening.");
var savedWords = JsonSerializer.Deserialize<SavedRound>(JsonSerializer.Serialize(french.Save()))!;
var resumedWords = Session.Restore(savedWords);
Check(resumedWords.WordLanguage == Language.French && resumedWords.Round.Hint() == french.Round.Hint(),
      "A resumed word puzzle must use the original language.");
var tower = new Session(GameKind.Mahjong3D, seed: 56);
var timeout = Session.Restore(tower.Save() with { Seconds = tower.DisplaySeconds });
Check(timeout.DisplaySeconds == 0 && timeout.Round.IsLost, "Restoring a timed game must not reset its clock.");

foreach (var (culture, expected) in new[] { ("en-GB", Language.English), ("fr-CA", Language.French),
    ("es-MX", Language.Spanish), ("de-DE", Language.English) })
{
    var labels = new Words(Language.System, CultureInfo.GetCultureInfo(culture));
    Check(labels.Active == expected, $"Unexpected language for {culture}.");
    foreach (var key in Enum.GetValues<Label>())
        Check(!string.IsNullOrWhiteSpace(labels[key]), $"Missing translation for {key}.");
    foreach (var kind in Enum.GetValues<GameKind>())
    {
        Check(labels.Rules(kind).Length > 50 && labels.Title(kind).Length > 0, $"Incomplete translation for {kind}.");
        for (int i = 0; i < Session.Options(kind); i++)
            Check(labels.Option(kind, i).Length > 0, $"Missing {kind} option {i}.");
    }
}
Check(new Words(Language.Spanish, CultureInfo.GetCultureInfo("fr-FR"))[Label.NewGame] == "Nueva partida",
    "An explicit language must override the system default.");

var shelf = new Library();
rewind.UndoAll();
shelf.Keep(rewind);
Check(Session.Restore(shelf.Pending(GameKind.Klondike)!).Redo(), "Undo all lost the saved redo history.");
var puzzle = shelf.New(GameKind.Sudoku, 1);
puzzle.TryPlay(puzzle.Round.Hint()!.Value);
shelf.Keep(puzzle);
var jigsaw = shelf.New(GameKind.Jigsaw, 0, picture: 2);
Check((jigsaw.Seed & 3) == 2, "The selected picture must determine the puzzle image.");
while (jigsaw.Round.Hint() is Play step) Check(jigsaw.TryPlay(step), "Jigsaw hint failed.");
shelf.Keep(jigsaw);
shelf.Keep(jigsaw);
var libraryCopy = JsonSerializer.Deserialize<Library>(JsonSerializer.Serialize(shelf))!;
Check(libraryCopy.Settings.Language == Language.System && libraryCopy.Stats(GameKind.Jigsaw).Wins == 1 &&
      libraryCopy.Pending(GameKind.Jigsaw) == null && libraryCopy.Pending(GameKind.Sudoku)?.Cursor == 1,
      "Resuming a different game must preserve progress and avoid counting a win twice.");
var today = new DateOnly(2026, 12, 20);
var sudokuDaily = libraryCopy.New(GameKind.Sudoku, 0, today);
while (sudokuDaily.Round.Hint() is Play step) Check(sudokuDaily.TryPlay(step), "Sudoku daily hint failed.");
libraryCopy.Keep(sudokuDaily);
Check(libraryCopy.Stats(GameKind.Sudoku).LastDaily == today && libraryCopy.Pending(GameKind.Sudoku)?.Seed == puzzle.Seed,
      "Finishing a challenge must keep the original casual game.");

var bubble = new Bubble(9);
Check(bubble.Trace(600)?.Path.Count >= 3 && bubble.Trace(900) is null, "Bubble bank shot or aim limit.");
var jewels = new Jewel(10);
Check(!jewels.TryPlay(new(0, 63)) && jewels.TryPlay(jewels.Hint()!.Value) &&
      jewels.Cleared >= 3 && jewels.Bonuses.Sum() > 0, "A match should award a reserve gem.");

foreach (var kind in Enum.GetValues<GameKind>())
for (int option = 0; option < Session.Options(kind); option++)
{
    var session = new Session(kind, option, seed: 171);
    if (kind <= GameKind.TriPeaks)
    {
        var dealToSolve = shelf.New(kind, option);
        Check(dealToSolve.SolutionLength() is > 0 && dealToSolve.Moves == 0,
              $"Checking a winnable {kind} {option} must find a solution without playing it.");
    }
    var opening = session.Round.Hint();
    Check(opening != null && session.TryPlay(opening.Value), $"{kind} has an invalid starting hint.");
    var expected = (session.Round.Hint(), session.Round.Score);
    Check(session.Undo() && !session.CanUndo && session.CanRedo, $"{kind} undo failed.");
    var json = JsonSerializer.Serialize(session.Save());
    var restored = Session.Restore(JsonSerializer.Deserialize<SavedRound>(json)!);
    Check(restored.Round.Hint() == opening && restored.Redo() &&
          (restored.Round.Hint(), restored.Round.Score) == expected, $"{kind} resume changed the deal.");
    if (kind <= GameKind.TriPeaks)
    {
        restored.UndoAll();
        Check(!restored.CanUndo && restored.CanRedo && restored.Redo() && restored.Round.Score == expected.Score,
              $"{kind} must keep Redo available after Undo All.");
    }
    restored.Restart();
    Check(!restored.CanRedo && restored.Moves == 0 && restored.Round.Hint() == opening,
          $"{kind} restart changed the deal.");
}
foreach (var kind in Enum.GetValues<GameKind>())
{
    var session = new Session(kind, daily: today);
    var challenge = session.Round;
    for (int step = 0; step < 200 && !challenge.IsWon; step++)
        Check(challenge.Hint() is Play action && challenge.TryPlay(action), $"Daily {kind} has no next step.");
    Check(challenge.IsWon, $"Daily {kind} did not finish.");
}
Console.WriteLine($"Solitaire Collection passed all {Enum.GetValues<GameKind>().Length} game and daily checks, save/restore and EN/FR/ES.");
