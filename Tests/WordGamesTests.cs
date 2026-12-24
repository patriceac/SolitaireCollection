using SolitaireCollection.Core;

internal static class WordGamesTests
{
    public static void Run()
    {
        if (WordGames.Fold("école, niño, corazón, œuf") != "ECOLE, NIÑO, CORAZON, OEUF")
            throw new Exception("Accents should fold while Spanish Ñ remains distinct.");
        foreach (var language in new[] { Language.English, Language.French, Language.Spanish })
        for (int mode = 0; mode < 3; mode++)
        {
            var game = new WordGames(171, mode, language);
            if (mode == WordGames.Rack)
            {
                var word = language switch { Language.French => "soie", Language.Spanish => "caos", _ => "mice" };
                if (game.Trace(word) is not { } tiles || game.Spell(tiles) == null)
                    throw new Exception($"Missing supplemental dictionary word in {language}.");
            }
            if (mode == WordGames.Grid && game.Points("TABLE") != 13)
                throw new Exception("Grid scores should add the displayed tile values.");
            if (mode == WordGames.Crossword)
            {
                var open = game.Clues[0].Cells[0];
                int wall = Enumerable.Range(0, game.Entries.Count).First(i => game.Entries[i] == '#');
                if (!game.Clues.Any(c => c.Down) || !game.Clues.Any(c => !c.Down) ||
                    game.TryPlay(new(wall, 'A')) || !game.TryPlay(new(open, 'é')) ||
                    game.Entries[open] != 'E' || !game.TryPlay(new(open, 0)))
                    throw new Exception("Crossword grid, typing or erase failed.");
            }
            else
            {
                if (game.CanAppend([0], 0) || game.CanAppend([3], 4) != (mode == WordGames.Rack) ||
                    game.Hint() is not Play first || game.Spell(game.Trace(game.Read(WordGames.Path(first)))!) != first ||
                    !game.TryPlay(first) || game.TryPlay(first))
                    throw new Exception("Tile reuse, adjacency, typed word or duplicate word check failed.");
                if (game.Score != (mode == WordGames.Grid ? game.Found[0].Sum(WordGames.LetterValue) : 10))
                    throw new Exception("Only Word Paths scores by letter value.");
            }
            for (int i = 0; i < 81 && game.Hint() is Play step; i++)
                if (!game.TryPlay(step)) throw new Exception("Word game hint is invalid.");
            if (!game.IsWon || game.Score <= 0 || game.Hint() != null)
                throw new Exception("Word puzzle cannot be completed.");
        }
    }
}
