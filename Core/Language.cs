using System.Globalization;
using System.Text.Json.Serialization;

namespace SolitaireCollection.Core;

[JsonConverter(typeof(JsonStringEnumConverter<Language>))]
public enum Language { System, English, French, Spanish }

public readonly record struct Translation(string English, string French, string Spanish)
{
    public string In(Language language) => language switch
    {
        Language.French => French,
        Language.Spanish => Spanish,
        Language.English => English,
        _ => In(Words.Resolve(Language.System))
    };
}

public enum Label
{
    Solitaire, CasualGames, Statistics, Settings, Language, System, Home, Back, Close, HowTo,
    NewGame, SelectMode, Start, Resume, Restart, Undo, Redo, Hint, Finish, Pause, Paused,
    Score, Time, Moves, BestTime, BestScore, Played, Won, WinRate, Streak, BestStreak,
    Victory, NoMoves, PlayAgain, Shuffle, Notes, Erase, Check, Preview, Gravity, Clear,
    ChangeMode, Abandon, Cancel, Continue, Daily, Today, Complete, AutomaticHints, SingleClick,
    Sound, Animation, FullScreen, ExitFullScreen, SaveError, ShuffleHint, EmptyColumn,
    Deal, Pass, Target, Lines, Matches, Misses, Pieces, Cards, Remaining, Recycle, StockEmpty,
    ShowSolution, FinishHint, ChooseGame, NoStats, ResumePrompt, NewBest, Version,
    ClassicSolitaire, New, Swap, Reserve, WonToday, Practice, NoHint,
    MinesRemaining, FlagMode, MineHit, TimeUp, InProgress, FindWords
}

public sealed class Words
{
    public Language Active { get; }
    public Words(Language choice = Language.System, CultureInfo? displayCulture = null)
    {
        Active = Resolve(choice, displayCulture);
    }

    // Display and regional formatting can differ, e.g. English Windows with French dates.
    public static Language Resolve(Language choice, CultureInfo? displayCulture = null)
    {
        if (choice is Language.English or Language.French or Language.Spanish) return choice;
        return (displayCulture ?? CultureInfo.CurrentUICulture).TwoLetterISOLanguageName switch
        {
            "fr" => Language.French,
            "es" => Language.Spanish,
            _ => Language.English
        };
    }

    public string LanguageName(Language language) => language switch
    {
        Language.French => "Français",
        Language.Spanish => "Español",
        Language.English => "English",
        _ => this[Label.System]
    };
    public string this[Label key] => Text[key].In(Active);
    public string Title(GameKind kind) => Titles[kind].In(Active);
    public string Rules(GameKind kind) => Instructions[kind].In(Active);
    public string Option(GameKind kind, int index) => Modes.GetValueOrDefault(kind, Levels)[index].In(Active);

    private static readonly Dictionary<Label, Translation> Text = new()
    {
        [Label.Solitaire] = new("Solitaire", "Solitaires", "Solitarios"),
        [Label.CasualGames] = new("Casual games", "Jeux de détente", "Juegos casuales"),
        [Label.Statistics] = new("Statistics", "Statistiques", "Estadísticas"),
        [Label.Settings] = new("Settings", "Paramètres", "Ajustes"),
        [Label.Language] = new("Language", "Langue", "Idioma"),
        [Label.System] = new("Use Windows language", "Langue de Windows", "Idioma de Windows"),
        [Label.Home] = new("Home", "Accueil", "Inicio"),
        [Label.Back] = new("Back", "Retour", "Volver"),
        [Label.Close] = new("Close", "Fermer", "Cerrar"),
        [Label.HowTo] = new("How to play", "Règles du jeu", "Cómo jugar"),
        [Label.NewGame] = new("New game", "Nouvelle partie", "Nueva partida"),
        [Label.SelectMode] = new("Choose a mode", "Choisis un mode", "Elige un modo"),
        [Label.Start] = new("Play", "Jouer", "Jugar"),
        [Label.Resume] = new("Resume", "Reprendre", "Reanudar"),
        [Label.Restart] = new("Restart", "Recommencer", "Reiniciar"),
        [Label.Undo] = new("Undo", "Annuler", "Deshacer"),
        [Label.Redo] = new("Redo", "Rétablir", "Rehacer"),
        [Label.Hint] = new("Hint", "Indice", "Pista"),
        [Label.NoHint] = new("No hint available", "Aucun indice disponible", "No hay pistas disponibles"),
        [Label.Finish] = new("Auto-finish", "Fin automatique", "Completar"),
        [Label.Pause] = new("Pause", "Pause", "Pausa"),
        [Label.Paused] = new("Paused", "Jeu en pause", "En pausa"),
        [Label.Score] = new("Score", "Score", "Puntos"),
        [Label.Time] = new("Time", "Temps", "Tiempo"),
        [Label.Moves] = new("Moves", "Coups", "Movimientos"),
        [Label.BestTime] = new("Best time", "Meilleur temps", "Mejor tiempo"),
        [Label.BestScore] = new("High score", "Meilleur score", "Récord"),
        [Label.Played] = new("Games played", "Parties jouées", "Partidas jugadas"),
        [Label.Won] = new("Games won", "Victoires", "Partidas ganadas"),
        [Label.WinRate] = new("Win rate", "Taux de victoire", "Porcentaje de victorias"),
        [Label.Streak] = new("Streak", "Série", "Racha"),
        [Label.BestStreak] = new("Best streak", "Meilleure série", "Mejor racha"),
        [Label.Victory] = new("You won!", "Bravo, tu as gagné !", "¡Has ganado!"),
        [Label.NoMoves] = new("No moves left", "Plus de coups possibles", "No quedan movimientos"),
        [Label.PlayAgain] = new("Play again", "Rejouer", "Volver a jugar"),
        [Label.Shuffle] = new("Shuffle", "Mélanger", "Mezclar"),
        [Label.Notes] = new("Notes", "Notes", "Notas"),
        [Label.Erase] = new("Erase", "Effacer", "Borrar"),
        [Label.Check] = new("Check", "Vérifier", "Comprobar"),
        [Label.Preview] = new("Preview", "Modèle", "Vista previa"),
        [Label.Gravity] = new("Gravity", "Gravité", "Gravedad"),
        [Label.Clear] = new("Clear", "Effacer", "Borrar"),
        [Label.ChangeMode] = new("Change mode", "Changer de mode", "Cambiar de modo"),
        [Label.Abandon] = new("Replace the current game?", "Remplacer la partie en cours ?", "¿Reemplazar la partida actual?"),
        [Label.Cancel] = new("Cancel", "Annuler", "Cancelar"),
        [Label.Continue] = new("Continue", "Continuer", "Continuar"),
        [Label.Daily] = new("Daily challenge", "Défi du jour", "Desafío diario"),
        [Label.Today] = new("Today", "Aujourd’hui", "Hoy"),
        [Label.Complete] = new("Completed", "Terminé", "Completado"),
        [Label.AutomaticHints] = new("Automatic hints", "Indices automatiques", "Pistas automáticas"),
        [Label.SingleClick] = new("Single click to move", "Déplacer en un clic", "Mover con un clic"),
        [Label.Sound] = new("Sound effects", "Effets sonores", "Efectos de sonido"),
        [Label.Animation] = new("Animations", "Animations", "Animaciones"),
        [Label.FullScreen] = new("Full screen", "Plein écran", "Pantalla completa"),
        [Label.ExitFullScreen] = new("Exit full screen", "Quitter le plein écran", "Salir de pantalla completa"),
        [Label.SaveError] = new("Couldn’t save this game.", "Impossible d’enregistrer la partie.", "No se pudo guardar la partida."),
        [Label.ShuffleHint] = new("Shuffle to find a pair.", "Mélange les tuiles pour trouver une paire.", "Mezcla las fichas para encontrar una pareja."),
        [Label.EmptyColumn] = new("Fill all columns before dealing.", "Remplis les colonnes vides avant de distribuer.", "Llena las columnas vacías antes de repartir."),
        [Label.Deal] = new("Deal", "Donne", "Reparto"),
        [Label.Pass] = new("Pass", "Passage", "Vuelta"),
        [Label.Target] = new("Goal", "Objectif", "Objetivo"),
        [Label.Lines] = new("Lines", "Lignes", "Líneas"),
        [Label.Matches] = new("Pairs", "Paires", "Parejas"),
        [Label.Misses] = new("Shots before next row", "Tirs avant la prochaine rangée", "Tiros hasta la siguiente fila"),
        [Label.Pieces] = new("Pieces", "Pièces", "Piezas"),
        [Label.Cards] = new("Cards", "Cartes", "Cartas"),
        [Label.Remaining] = new("Remaining", "Restant", "Restantes"),
        [Label.Recycle] = new("Turn over the pile", "Retourner la pile", "Dar la vuelta al mazo"),
        [Label.StockEmpty] = new("No cards left", "Pioche épuisée", "Mazo vacío"),
        [Label.ShowSolution] = new("Show solution", "Voir la solution", "Mostrar solución"),
        [Label.FinishHint] = new("All cards can go home.", "Tu peux terminer la partie.", "Ya puedes completar la partida."),
        [Label.ChooseGame] = new("Choose a game", "Choisis un jeu", "Elige un juego"),
        [Label.NoStats] = new("No games played yet", "Aucune partie jouée", "Aún no has jugado"),
        [Label.ResumePrompt] = new("You have a game in progress.", "Tu as une partie en cours.", "Tienes una partida en curso."),
        [Label.NewBest] = new("New record!", "Nouveau record !", "¡Nuevo récord!"),
        [Label.Version] = new("Version", "Version", "Versión"),
        [Label.ClassicSolitaire] = new("Classic Solitaire", "Solitaire classique", "Solitario clásico"),
        [Label.New] = new("NEW", "NOUVEAU", "NUEVO"),
        [Label.Swap] = new("Swap", "Échanger", "Cambiar"),
        [Label.Reserve] = new("Bonus jewels", "Joyaux bonus", "Joyas de reserva"),
        [Label.WonToday] = new("Today’s challenge complete", "Défi du jour réussi", "Desafío de hoy completado"),
        [Label.Practice] = new("Random deal", "Partie aléatoire", "Partida aleatoria"),
        [Label.MinesRemaining] = new("Mines remaining", "Mines restantes", "Minas restantes"),
        [Label.FlagMode] = new("Flag mode", "Mode drapeau", "Modo bandera"),
        [Label.MineHit] = new("You hit a mine", "Tu as touché une mine", "Has pisado una mina"),
        [Label.TimeUp] = new("Time’s up", "Temps écoulé", "Se acabó el tiempo"),
        [Label.InProgress] = new("In progress", "En cours", "En curso"),
        [Label.FindWords] = new("Find words", "Trouve les mots", "Busca palabras")
    };

    private static readonly Dictionary<GameKind, Translation> Titles = new()
    {
        [GameKind.Klondike] = new("Klondike", "Klondike", "Klondike"),
        [GameKind.Spider] = new("Spider", "Spider", "Spider"),
        [GameKind.FreeCell] = new("FreeCell", "FreeCell", "Carta blanca"),
        [GameKind.Pyramid] = new("Pyramid", "Pyramide", "Pirámide"),
        [GameKind.TriPeaks] = new("TriPeaks", "TriPeaks", "Tres picos"),
        [GameKind.Mahjong] = new("Mahjong", "Mahjong", "Mahjong"),
        [GameKind.Bubble] = new("Bubble", "Bulles", "Burbujas"),
        [GameKind.Jewel] = new("Jewel", "Joyaux", "Joyas"),
        [GameKind.GravityBlocks] = new("Gravity Blocks", "Blocs à gravité", "Bloques y gravedad"),
        [GameKind.Sudoku] = new("Sudoku", "Sudoku", "Sudoku"),
        [GameKind.Jigsaw] = new("Jigsaw", "Puzzle", "Rompecabezas"),
        [GameKind.GemDrop] = new("Gem Drop", "Chute de gemmes", "Caída de gemas"),
        [GameKind.Mahjong3D] = new("Mahjong 3D", "Mahjong 3D", "Mahjong 3D"),
        [GameKind.WordGames] = new("Ultimate Word Games", "Jeux de lettres", "Juegos de palabras"),
        [GameKind.Minesweeper] = new("Minesweeper", "Démineur", "Buscaminas")
    };

    private static readonly Dictionary<GameKind, Translation> Instructions = new()
    {
        [GameKind.GemDrop] = new(
            "Select a group of at least two gems of the same color touching along an edge. Break all the adjacent stone blocks before you run out of moves. Groups of 4, 6 or 8 create stronger special gems. Select a special gem to activate it. Collect the mission color to earn a fireball, then select the launcher and a target.",
            "Sélectionne au moins deux gemmes de même couleur qui se touchent par un côté. Brise tous les blocs de pierre voisins avant d’épuiser tes coups. Les groupes de 4, 6 ou 8 créent des gemmes spéciales de plus en plus puissantes. Clique dessus pour les activer. Récolte la couleur demandée pour gagner une boule de feu, puis choisis le lanceur et une cible.",
            "Selecciona un grupo de al menos dos gemas del mismo color unidas por un lado. Rompe todos los bloques de piedra adyacentes antes de agotar tus movimientos. Los grupos de 4, 6 u 8 crean gemas especiales cada vez más potentes. Tócalas para activarlas. Recoge el color de la misión para ganar una bola de fuego y elige el lanzador y un objetivo."),
        [GameKind.Mahjong3D] = new(
            "Use the arrows to rotate the tower. Match cubes with the same symbol and two adjoining sides open. Make quick matches to build a multiplier. Clocks add time and gold pairs turn other cubes into bonuses. Clear the tower before time runs out.",
            "Fais pivoter la tour avec les flèches. Associe deux cubes qui portent le même symbole et dont deux côtés adjacents sont libres. Enchaîne les paires pour multiplier tes points. Les horloges ajoutent du temps et les paires dorées transforment d’autres cubes en bonus. Vide la tour avant la fin du temps imparti.",
            "Gira la torre con las flechas. Une cubos con el mismo símbolo y dos lados contiguos libres. Encadena parejas para multiplicar los puntos. Los relojes añaden tiempo y las parejas doradas convierten otros cubos en bonificaciones. Despeja la torre antes de que se agote el tiempo."),
        [GameKind.WordGames] = new(
            "Find eight different words of 3 to 8 letters. In Word Paths, trace neighboring letters in any direction, including diagonals. In Word Twister, use the rack in any order. Use each tile only once per word. In Crosswords, select a clue and fill in the answer. Accents are optional.",
            "Trouve huit mots différents de 3 à 8 lettres. Dans Mots reliés, relie des lettres voisines dans toutes les directions, même en diagonale. Dans Anagrammes, utilise les lettres dans l’ordre de ton choix. Chaque lettre ne sert qu’une fois par mot. Dans Mots croisés, choisis une définition et saisis la réponse. Les accents sont facultatifs.",
            "Encuentra ocho palabras distintas de 3 a 8 letras. En Palabras enlazadas, une letras vecinas en cualquier dirección, incluso en diagonal. En Anagramas, usa las letras en cualquier orden. Usa cada ficha una sola vez por palabra. En Crucigramas, elige una pista y escribe la respuesta. Las tildes son opcionales."),
        [GameKind.Minesweeper] = new(
            "Reveal every safe square. Each number counts mines in the eight surrounding squares. Right-click or use flag mode to mark a suspected mine. Click a number again to open its neighbors once you have placed the matching number of flags. A wrong flag can expose a mine.",
            "Découvre toutes les cases sans mine. Chaque chiffre indique le nombre de mines dans les huit cases voisines. Un clic droit ou le mode drapeau permet de signaler une mine. Clique à nouveau sur un chiffre quand tu as placé le bon nombre de drapeaux pour ouvrir les cases voisines. Un drapeau mal placé peut faire exploser une mine.",
            "Descubre todas las casillas sin minas. Cada número indica cuántas minas hay en las ocho casillas vecinas. Usa el botón derecho o el modo bandera para marcar una posible mina. Cuando hayas colocado tantas banderas como indica el número, púlsalo para abrir las casillas vecinas. Una bandera mal colocada puede destapar una mina."),
        [GameKind.Klondike] = new(
            "Build each suit from ace to king on the four foundations. Stack cards in descending order, alternating red and black. Only a king can fill an empty column. Draw from the stock when you need more cards. Vegas allows one pass with draw 1 and three passes with draw 3.",
            "Sur les quatre bases, monte chaque couleur de l’as au roi. Dans les colonnes, empile les cartes dans l’ordre décroissant en alternant rouge et noir. Seul un roi peut ouvrir une colonne vide. Pioche pour découvrir de nouvelles cartes. En mode Vegas, tu as droit à un passage avec le tirage d’une carte et à trois passages avec le tirage de trois cartes.",
            "Completa cada palo del as al rey en las cuatro bases. Ordena las columnas de mayor a menor alternando rojo y negro. Solo un rey puede iniciar una columna vacía. Roba cartas cuando lo necesites. En modo Vegas puedes recorrer el mazo una vez si robas una carta o tres veces si robas tres."),
        [GameKind.Spider] = new(
            "Stack cards in descending order. Move a run together only if all its cards share a suit. A complete run from king to ace leaves the board. Fill every empty column before dealing another row. Clear all eight runs to win.",
            "Empile les cartes dans l’ordre décroissant. Pour déplacer une suite entière, ses cartes doivent être de la même couleur, par exemple toutes à cœur. Une suite complète du roi à l’as disparaît. Remplis les colonnes vides avant de distribuer une autre rangée. Retire les huit suites pour gagner.",
            "Ordena las cartas de mayor a menor. Solo puedes mover una secuencia entera si todas sus cartas son del mismo palo. Al completar una secuencia del rey al as, se retira. Llena todas las columnas antes de repartir otra fila. Retira las ocho secuencias para ganar."),
        [GameKind.FreeCell] = new(
            "Build each suit from ace to king. Arrange columns in descending order, alternating red and black. Each free cell holds one card. Empty columns and free cells let you move longer runs.",
            "Monte chaque couleur de l’as au roi. Dans les colonnes, descends en alternant rouge et noir. Chaque case libre peut accueillir une carte. Plus tu libères de cases et de colonnes, plus les suites que tu peux déplacer sont longues.",
            "Completa cada palo del as al rey. Ordena las columnas de mayor a menor alternando rojo y negro. Cada celda libre admite una carta. Cuantas más celdas y columnas vacías tengas, más cartas podrás mover juntas."),
        [GameKind.Pyramid] = new(
            "Pair uncovered cards that add up to 13. An ace is 1, a jack is 11 and a queen is 12. Remove a king on its own. You can draw through the stock three times. Clear the pyramid to win.",
            "Associe deux cartes dégagées dont la somme fait 13. L’as vaut 1, le valet 11 et la dame 12. Retire chaque roi seul. Tu peux parcourir la pioche trois fois. Vide la pyramide pour gagner.",
            "Empareja cartas libres que sumen 13. El as vale 1, la jota 11 y la reina 12. Retira los reyes solos. Puedes recorrer el mazo tres veces. Vacía la pirámide para ganar."),
        [GameKind.TriPeaks] = new(
            "Choose an uncovered card one rank above or below the face-up card. Aces connect to both kings and twos. Draw a new card when stuck. Clear all three peaks before the stock runs out.",
            "Choisis une carte dégagée juste au-dessus ou au-dessous de la carte visible en valeur. L’as se joue sur le roi ou le deux. Si tu es bloqué, pioche. Vide les trois sommets avant d’épuiser la pioche.",
            "Elige una carta libre de valor inmediatamente superior o inferior a la carta visible. El as enlaza con el rey y el dos. Si te atascas, roba otra carta. Despeja los tres picos antes de agotar el mazo."),
        [GameKind.Mahjong] = new(
            "Match two identical tiles. A tile is free when nothing covers it and its left or right edge is open. Any two flowers or any two seasons also make a pair. Shuffle if you run out of pairs.",
            "Associe deux tuiles identiques. Une tuile est libre si rien ne la recouvre et si son côté gauche ou droit est dégagé. Deux fleurs ou deux saisons forment aussi une paire. Si tu n’as plus de paire, mélange les tuiles.",
            "Empareja dos fichas iguales. Una ficha está libre si no tiene otra encima y su lado izquierdo o derecho está despejado. También puedes unir dos flores o dos estaciones distintas. Mezcla las fichas si te quedas sin parejas."),
        [GameKind.Bubble] = new(
            "Aim and shoot to connect three or more bubbles of one color. Shots bounce off the walls. Choose a bubble from the launcher to swap colors. Bubbles cut off from the ceiling fall away. Clear the board before it reaches the line.",
            "Vise et tire pour réunir au moins trois bulles de même couleur. Les tirs rebondissent sur les parois. Choisis une bulle dans le lanceur pour changer de couleur. Les bulles qui ne sont plus reliées au plafond tombent. Vide le plateau avant que les bulles n’atteignent la ligne.",
            "Apunta y dispara para unir al menos tres burbujas del mismo color. Los tiros rebotan en las paredes. Elige otra burbuja del lanzador para cambiar de color. Las que quedan desconectadas del techo caen. Despeja el tablero antes de que lleguen a la línea."),
        [GameKind.Jewel] = new(
            "Swap neighboring jewels or slide one into a gap to line up three or more of the same kind. The other jewels stay in place. Select a bonus jewel to place it anywhere it completes a match. Reach the goal to win.",
            "Échange deux joyaux voisins ou glisse un joyau dans une case vide pour en aligner au moins trois identiques. Les autres restent en place. Choisis un joyau bonus et pose-le où tu veux pour compléter un alignement. Atteins l’objectif pour gagner.",
            "Intercambia dos joyas contiguas o desliza una a un hueco para alinear al menos tres iguales. Las demás no se mueven. Elige una joya de reserva y colócala donde complete una línea. Alcanza el objetivo para ganar."),
        [GameKind.GravityBlocks] = new(
            "Place the shapes to complete rows and columns. Clear blue gems to charge gravity, then use it to drop the blocks. Stone blocks need several hits. Keep going until no shape fits.",
            "Pose les formes pour remplir des lignes et des colonnes. Retire des gemmes bleues pour charger la gravité, puis active-la pour faire tomber les blocs. Les pierres résistent à plusieurs coups. Continue tant que tu peux poser une forme.",
            "Coloca las piezas para completar filas y columnas. Elimina gemas azules para cargar la gravedad y actívala para dejar caer los bloques. Las piedras resisten varios golpes. Sigue hasta que no quepa ninguna pieza."),
        [GameKind.Sudoku] = new(
            "Fill each row, column and 3 × 3 box with the digits 1 to 9, using each digit once. Select a square, then type a digit or choose one on the board. Use notes to mark possible answers.",
            "Place les chiffres de 1 à 9 une seule fois dans chaque ligne, chaque colonne et chaque carré de 3 × 3. Sélectionne une case, puis saisis un chiffre au clavier ou choisis-le à l’écran. Utilise les notes pour indiquer les possibilités.",
            "Completa cada fila, columna y cuadro de 3 × 3 con los números del 1 al 9 sin repetir ninguno. Elige una casilla y escribe el número o selecciónalo en pantalla. Usa las notas para anotar posibles respuestas."),
        [GameKind.Jigsaw] = new(
            "Drag pieces into the frame or join matching edges outside it. Connected pieces move together. A piece locks when you place it correctly. Use Preview to see the picture.",
            "Fais glisser les pièces dans le cadre ou assemble-les à côté. Les pièces emboîtées se déplacent ensemble. Une pièce bien placée reste en place. Utilise le modèle pour voir l’image.",
            "Arrastra las piezas al marco o une los bordes que encajen fuera de él. Las piezas unidas se mueven juntas. Cada pieza se fija al llegar a su sitio. Usa la vista previa para ver la imagen.")
    };

    private static readonly Translation[] Levels =
    [
        new("Easy", "Facile", "Fácil"), new("Medium", "Moyen", "Medio"), new("Hard", "Difficile", "Difícil")
    ];
    private static readonly Dictionary<GameKind, Translation[]> Modes = new()
    {
        [GameKind.WordGames] = [new("Word Paths", "Mots reliés", "Palabras enlazadas"),
            new("Word Twister", "Anagrammes", "Anagramas"), new("Crosswords", "Mots croisés", "Crucigramas")],
        [GameKind.Minesweeper] = [new("Easy · 9 × 9", "Facile · 9 × 9", "Fácil · 9 × 9"),
            new("Medium · 16 × 16", "Moyen · 16 × 16", "Medio · 16 × 16"),
            new("Hard · 30 × 16", "Difficile · 30 × 16", "Difícil · 30 × 16")],
        [GameKind.Klondike] = [new("Draw 1", "Tirage d’une carte", "Robar 1 carta"),
            new("Draw 3", "Tirage de 3 cartes", "Robar 3 cartas"),
            new("Vegas · Draw 1", "Vegas · 1 carte", "Vegas · 1 carta"),
            new("Vegas · Draw 3", "Vegas · 3 cartes", "Vegas · 3 cartas")],
        [GameKind.Spider] = [new("1 suit", "1 couleur", "1 palo"), new("2 suits", "2 couleurs", "2 palos"),
            new("4 suits", "4 couleurs", "4 palos")],
        [GameKind.FreeCell] = [new("Classic", "Classique", "Clásico")],
        [GameKind.Pyramid] = [new("One waste card", "1 carte de défausse", "1 carta de descarte"),
            new("Two waste cards", "2 cartes de défausse", "2 cartas de descarte")],
        [GameKind.TriPeaks] = [new("Face down", "Cartes cachées", "Boca abajo"),
            new("Face up", "Cartes visibles", "Boca arriba")],
        [GameKind.Mahjong] = [new("Terrace", "Terrasse", "Terraza"), new("Wings", "Ailes", "Alas"),
            new("Lantern", "Lanterne", "Farol")],
        [GameKind.Jigsaw] = [new("12 pieces", "12 pièces", "12 piezas"), new("24 pieces", "24 pièces", "24 piezas"),
            new("54 pieces", "54 pièces", "54 piezas")]
    };
}
