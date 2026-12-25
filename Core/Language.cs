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
    ClassicSolitaire, Swap, Reserve, WonToday, Practice, NoHint,
    MinesRemaining, FlagMode, MineHit, TimeUp, InProgress, FindWords, Shots, UndoAll, Next, Edges, Level,
    Winnable, RandomDeal, Solver, SolvedIn, NoLine, New, More, HideTools, ShowTools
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
        [Label.New] = new("New", "Nouveau", "Nueva"),
        [Label.More] = new("More", "Plus", "Más"),
        [Label.HideTools] = new("Hide toolbar", "Masquer la barre d’outils", "Ocultar barra de herramientas"),
        [Label.ShowTools] = new("Show toolbar", "Afficher la barre d’outils", "Mostrar barra de herramientas"),
        [Label.SelectMode] = new("Choose a mode", "Choisis un mode", "Elige un modo"),
        [Label.Start] = new("Play", "Jouer", "Jugar"),
        [Label.Resume] = new("Resume", "Reprendre", "Reanudar"),
        [Label.Restart] = new("Restart", "Recommencer", "Reiniciar"),
        [Label.Undo] = new("Undo", "Annuler", "Deshacer"),
        [Label.UndoAll] = new("Undo All", "Tout annuler", "Deshacer todo"),
        [Label.Winnable] = new("Winnable deal", "Partie gagnable", "Partida con solución"),
        [Label.RandomDeal] = new("Random deal", "Partie aléatoire", "Partida aleatoria"),
        [Label.Solver] = new("Solver", "Solveur", "Solucionador"),
        [Label.SolvedIn] = new("Winning line · {0} moves", "Solution en {0} coups", "Solución en {0} movimientos"),
        [Label.NoLine] = new("No winning line found", "Aucune solution trouvée", "No se encontró una solución"),
        [Label.Shots] = new("Shots", "Tirs", "Tiros"),
        [Label.Next] = new("Next", "Suivante", "Siguiente"),
        [Label.Level] = new("Level", "Niveau", "Nivel"),
        [Label.Edges] = new("Edges", "Bords", "Bordes"),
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
            "Tap two or more gems of one color that share an edge. Break nearby obstacles before moves run out. Groups of 4, 6 or 8 create special gems. In Classic, collect 50 target gems for 20 moves and activate 10 specials for a fireball. In the other modes the color goal earns a fireball. Select the launcher, then a target.",
            "Sélectionne au moins deux gemmes de même couleur qui se touchent par un côté. Brise les obstacles voisins avant d’épuiser tes coups. Les groupes de 4, 6 ou 8 créent des gemmes spéciales. En classique, collecte 50 gemmes de la couleur demandée pour gagner 20 coups et active 10 gemmes spéciales pour gagner une boule de feu. Ailleurs, la couleur demandée rapporte une boule de feu. Choisis le lanceur, puis une cible.",
            "Toca dos o más gemas del mismo color unidas por un lado. Rompe los obstáculos cercanos antes de agotar los movimientos. Los grupos de 4, 6 u 8 crean gemas especiales. En el modo clásico, recoge 50 gemas del color indicado para ganar 20 movimientos y activa 10 gemas especiales para ganar una bola de fuego. En los otros modos, la meta de color da una bola de fuego. Elige el lanzador y un objetivo."),
        [GameKind.Mahjong3D] = new(
            "Drag or use the arrows or A and D to rotate. Match cubes with the same symbol and two adjacent sides free. Quick matches multiply your score. Clear five towers on one clock, starting at 3 minutes 30 seconds. Gold pairs add 10 seconds. In single towers, clocks add time and gold pairs turn other cubes into bonuses.",
            "Fais pivoter la tour avec la souris, les flèches ou les touches A et D. Associe deux cubes de même symbole ayant deux côtés voisins libres. Enchaîne les paires pour multiplier tes points. Vide cinq tours en 3 min 30 s. Les paires dorées ajoutent 10 s. En tour unique, les horloges ajoutent du temps et les paires dorées transforment d’autres cubes en bonus.",
            "Arrastra o usa las flechas o las teclas A y D para girar. Une cubos con el mismo símbolo y dos lados contiguos libres. Encadena parejas para multiplicar los puntos. Despeja cinco torres en 3 min 30 s. Las parejas doradas suman 10 s. En una sola torre, los relojes añaden tiempo y las parejas doradas convierten otros cubos en bonificaciones."),
        [GameKind.WordGames] = new(
            "Find eight words of 3 to 8 letters. Use each tile once per word. In Word Paths, drag across neighboring letters, including diagonals. The corner numbers give their points. Rotate with Ctrl+R. In Word Twister, use the rack in any order. In Crosswords, select a clue and type the answer. Accents are optional.",
            "Trouve huit mots de 3 à 8 lettres. Utilise chaque tuile une seule fois par mot. Dans Mots reliés, relie des lettres voisines, même en diagonale. Le chiffre en haut de chaque tuile indique sa valeur. Ctrl+R fait pivoter la grille. Dans Anagrammes, utilise les lettres dans l’ordre de ton choix. Dans Mots croisés, choisis une définition et saisis la réponse. Les accents sont facultatifs.",
            "Encuentra ocho palabras de 3 a 8 letras. Usa cada ficha una sola vez por palabra. En Palabras enlazadas, arrastra por letras vecinas, incluso en diagonal. El número de cada ficha indica su valor. Gira con Ctrl+R. En Anagramas, usa las letras en cualquier orden. En Crucigramas, elige una pista y escribe la respuesta. Las tildes son opcionales."),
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
            "Pair free cards totaling 13, including the face-up stock and waste cards. Remove a king on its own. Select the arrow or press Space to move the stock card to the waste. Clear the pyramid within three passes.",
            "Associe deux cartes libres qui font 13, y compris les cartes visibles de la pioche et de la défausse. Un roi se retire seul. Clique sur la flèche ou appuie sur Espace pour défausser la carte de la pioche. Vide la pyramide en trois passages maximum.",
            "Empareja cartas libres que sumen 13, incluidas las cartas visibles del mazo y del descarte. Retira cada rey solo. Pulsa la flecha o la barra espaciadora para descartar la carta del mazo. Vacía la pirámide en tres pasadas como máximo."),
        [GameKind.TriPeaks] = new(
            "Choose an uncovered card one rank above or below the face-up card. Aces connect to both kings and twos. Draw a new card when stuck. Clear all three peaks before the stock runs out.",
            "Choisis une carte dégagée juste au-dessus ou au-dessous de la carte visible en valeur. L’as se joue sur le roi ou le deux. Si tu es bloqué, pioche. Vide les trois sommets avant d’épuiser la pioche.",
            "Elige una carta libre de valor inmediatamente superior o inferior a la carta visible. El as enlaza con el rey y el dos. Si te atascas, roba otra carta. Despeja los tres picos antes de agotar el mazo."),
        [GameKind.Mahjong] = new(
            "Match two identical tiles. A tile is free when nothing covers it and its left or right edge is open. Any two flowers or any two seasons also make a pair. Shuffle if you run out of pairs.",
            "Associe deux tuiles identiques. Une tuile est libre si rien ne la recouvre et si son côté gauche ou droit est dégagé. Deux fleurs ou deux saisons forment aussi une paire. Si tu n’as plus de paire, mélange les tuiles.",
            "Empareja dos fichas iguales. Una ficha está libre si no tiene otra encima y su lado izquierdo o derecho está despejado. También puedes unir dos flores o dos estaciones distintas. Mezcla las fichas si te quedas sin parejas."),
        [GameKind.Bubble] = new(
            "Connect three or more bubbles of one color. Bounce shots off walls or swap colors at the launcher. Detached groups fall. In Classic, start with 60 shots and earn 10 more for every 50 bubbles matched. In other modes, misses add rows. Clear the board before bubbles reach the line.",
            "Réunis au moins trois bulles de même couleur. Utilise les rebonds et change de couleur au lanceur. Les groupes détachés tombent. En classique, tu as 60 tirs et tu en gagnes 10 par tranche de 50 bulles associées. Ailleurs, les tirs ratés ajoutent des rangées. Vide le plateau avant la ligne.",
            "Une tres o más burbujas del mismo color. Usa los rebotes o cambia de color en el lanzador. Los grupos sueltos caen. En el modo clásico tienes 60 tiros y ganas 10 por cada 50 burbujas combinadas. En otros modos, los fallos añaden filas. Despeja el tablero antes de llegar a la línea."),
        [GameKind.Jewel] = new(
            "Swap neighbors to line up at least three matching jewels. In Classic, collect eight of each target color as new jewels fall. In other modes, slide jewels into gaps to reach the total. Place a bonus jewel anywhere it completes a match.",
            "Échange deux joyaux voisins pour en aligner au moins trois identiques. En classique, récupère huit joyaux de chaque couleur demandée pendant que le plateau se remplit. Dans les autres modes, utilise les cases vides pour atteindre le total. Place un bonus là où il complète un alignement.",
            "Intercambia joyas vecinas para alinear al menos tres iguales. En el modo clásico recoge ocho de cada color indicado mientras caen nuevas joyas. En otros modos usa los huecos para alcanzar el total. Coloca una joya de reserva donde complete una línea."),
        [GameKind.GravityBlocks] = new(
            "Place shapes to complete rows and columns. Clear gems to charge gravity, then activate it to drop the blocks. Collect ten gems to win Classic. In other modes, keep going until no shape fits. Stones need several hits.",
            "Pose les formes pour remplir des lignes et des colonnes. Récolte des gemmes pour charger la gravité, puis active-la pour faire tomber les blocs. En classique, récupère dix gemmes pour gagner. Sinon, joue tant qu’une forme peut être posée. Les pierres résistent à plusieurs coups.",
            "Coloca piezas para completar filas y columnas. Recoge gemas para cargar la gravedad y actívala para dejar caer los bloques. Consigue diez gemas para ganar en el modo clásico. En otros modos, sigue hasta que no quepa ninguna pieza. Las piedras resisten varios golpes."),
        [GameKind.Sudoku] = new(
            "Use the digits 1 to 9 once per row, column and outlined region. In Irregular, follow the heavy lines instead of 3 × 3 boxes. Select a square and type or tap a digit. Use notes to mark possible answers. Each key shows how many of that digit remain.",
            "Place les chiffres de 1 à 9 une fois par ligne, colonne et région. En mode irrégulier, les traits épais délimitent les régions. Choisis une case et saisis un chiffre au clavier ou à l’écran. Note les possibilités au crayon. Chaque touche indique combien de fois il reste à placer le chiffre.",
            "Usa los números del 1 al 9 una vez por fila, columna y región. En el modo irregular, las líneas gruesas delimitan las regiones. Elige una casilla y pulsa un número. Usa las notas para anotar posibilidades. Cada tecla indica cuántas veces queda por colocar ese número."),
        [GameKind.Jigsaw] = new(
            "Choose a picture and a piece count. The square puzzle uses the center of the picture. Drag pieces into the frame or join them outside it. Connected pieces move together. Edges shows loose border groups and pieces already in place. Preview shows the finished picture.",
            "Choisis une image et le nombre de pièces. Le puzzle carré utilise le centre de l’image. Fais glisser les pièces dans le cadre ou assemble-les à côté. Les groupes se déplacent ensemble. Bords affiche les groupes du contour et les pièces déjà placées. Modèle montre l’image finale.",
            "Elige una imagen y la cantidad de piezas. El rompecabezas cuadrado usa el centro de la imagen. Arrastra las piezas al marco o únelas fuera de él. Las piezas unidas se mueven juntas. Bordes muestra los grupos del contorno y las piezas ya colocadas. Vista previa muestra la imagen final.")
    };

    private static readonly Translation[] Levels =
    [
        new("Easy", "Facile", "Fácil"), new("Medium", "Moyen", "Medio"), new("Hard", "Difficile", "Difícil")
    ];
    private static readonly Dictionary<GameKind, Translation[]> Modes = new()
    {
        [GameKind.Bubble] = [.. Levels, new("Classic · 60 shots", "Classique · 60 tirs", "Clásico · 60 tiros")],
        [GameKind.Sudoku] = [.. Levels, new("Irregular", "Irrégulier", "Irregular"),
            new("Expert", "Expert", "Experto"), new("Master", "Maître", "Maestro"),
            new("Grandmaster", "Grand maître", "Gran maestro")],
        [GameKind.Jewel] = [.. Levels, new("Classic · Cascades", "Classique · Cascades", "Clásico · Cascadas")],
        [GameKind.GravityBlocks] = [.. Levels, new("Classic · 10 × 10", "Classique · 10 × 10", "Clásico · 10 × 10")],
        [GameKind.GemDrop] = [.. Levels, new("Classic · 11 × 14", "Classique · 11 × 14", "Clásico · 11 × 14")],
        [GameKind.Mahjong3D] = [.. Levels, new("5 levels · 03:30", "5 niveaux · 03:30", "5 niveles · 03:30")],
        [GameKind.WordGames] = [new("Word Paths", "Mots reliés", "Palabras enlazadas"),
            new("Word Twister", "Anagrammes", "Anagramas"), new("Crosswords", "Mots croisés", "Crucigramas")],
        [GameKind.Minesweeper] = [new("Easy · 9 × 9", "Facile · 9 × 9", "Fácil · 9 × 9"),
            new("Medium · 16 × 16", "Moyen · 16 × 16", "Medio · 16 × 16"),
            new("Expert · 30 × 16", "Expert · 30 × 16", "Experto · 30 × 16"),
            new("Classic · 8 × 8", "Classique · 8 × 8", "Clásico · 8 × 8")],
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
            new("Lantern", "Lanterne", "Farol"), new("Turtle", "Tortue", "Tortuga")],
        [GameKind.Jigsaw] = [new("12 pieces", "12 pièces", "12 piezas"), new("24 pieces", "24 pièces", "24 piezas"),
            new("54 pieces", "54 pièces", "54 piezas"), new("49 pieces · Square", "49 pièces · Carré", "49 piezas · Cuadrado")]
    };
}
