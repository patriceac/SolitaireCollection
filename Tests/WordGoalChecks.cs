using SolitaireCollection.Core;

internal static class WordGoalChecks
{
    public static void Run()
    {
        foreach (var language in new[] { Language.English, Language.French, Language.Spanish })
        foreach (int seed in new[] { 97, 171 })
        {
            var session = new Session(GameKind.WordGames, WordGames.Grid, seed, language: language);
            while (session.Round.Hint() is Play move)
                if (!session.TryPlay(move)) throw new Exception("Invalid bonus word.");
            session.Undo();
            var restored = Session.Restore(session.Save());
            if (!restored.Redo() || restored.Round is not WordGames g || !g.IsWon || g.Completed != 8 ||
                g.ShortGoal < 1 || g.PointGoal < 1 || g.CornerGoal < 1 || g.ShortWords < g.ShortGoal ||
                g.Score < g.PointGoal || g.CornerWords < g.CornerGoal)
                throw new Exception($"Word Paths goals must be attainable together and survive replay in {language}.");
        }
    }
}
