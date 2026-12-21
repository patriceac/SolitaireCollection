using System.IO.Compression;

namespace SolitaireCollection.Core;

// Each puzzle language has its own vocabulary. Clue rows contain three
// answer/clue pairs. Board letters are folded the same way as keyboard input.
internal sealed class WordGamesData
{
    public (string Word, string Text)[] Clues { get; }
    public string[] Words { get; }
    public string[] LongWords { get; }
    public string FallbackGrid { get; }
    public string FallbackRack { get; }
    private readonly Lazy<string[]> lexicon;
    public bool Accepts(string word) => Array.BinarySearch(lexicon.Value, word, StringComparer.Ordinal) >= 0;

    private static readonly WordGamesData En = new(0, English, "TRAINETOPEATSTAR", "PAINTERS");
    private static readonly WordGamesData Fr = new(2, French, "ROSETIREMASSLENT", "ORIENTAS");
    private static readonly WordGamesData Es = new(4, Spanish, "ROSAATOSERATSOLE", "ORIENTAS");
    public static WordGamesData Get(Language language) => language switch
    {
        Language.French => Fr, Language.Spanish => Es, _ => En
    };

    private WordGamesData(int column, string vocabulary, string grid, string rack)
    {
        // Generate boards and hints from common words. Load the larger dictionary only
        // when a player enters a word outside that set, and only for this language.
        lexicon = new Lazy<string[]>(() =>
        {
            string language = column switch { 2 => "french", 4 => "spanish", _ => "english" };
            using var file = typeof(WordGamesData).Assembly.GetManifestResourceStream(
                $"SolitaireCollection.Core.Lexicons.{language}.txt.gz")!;
            using var text = new StreamReader(new GZipStream(file, CompressionMode.Decompress));
            return text.ReadToEnd().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        });
        FallbackGrid = grid;
        FallbackRack = rack;
        Clues = ClueRows.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(row => row.Split('|')).Select(row => (Word: WordGames.Fold(row[column]), Text: row[column + 1]))
            .Where(c => c.Word.Length <= WordGames.CrossSize).ToArray();
        Words = vocabulary.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(WordGames.Fold).Concat(Clues.Select(c => c.Word)).Where(w => w.Length is >= 3 and <= 8).Distinct().ToArray();
        LongWords = Words.Where(w => w.Length is >= 6 and <= 8).ToArray();
    }

    private const string ClueRows = """
        sun|Our nearest star|soleil|Notre étoile|sol|Nuestra estrella
        moon|It orbits the Earth|lune|Satellite de la Terre|luna|Satélite de la Tierra
        star|A bright point in the night sky|étoile|Elle brille la nuit|estrella|Brilla en el cielo nocturno
        rain|You might open an umbrella for it|pluie|Elle fait sortir les parapluies|lluvia|Nos hace abrir el paraguas
        snow|It falls in flakes|neige|Elle tombe en flocons|nieve|Cae en copos
        wind|It turns a weather vane|vent|Il fait tourner la girouette|viento|Hace girar la veleta
        cloud|A fluffy shape in the sky|nuage|Du coton dans le ciel|nube|Parece algodón en el cielo
        storm|Thunder and lightning show|orage|Tonnerre et éclairs|tormenta|Trae truenos y relámpagos
        river|A stream with two banks|rivière|Elle coule entre deux rives|río|Corre entre dos orillas
        sea|A sailor's workplace|mer|Domaine du marin|mar|Dominio del marinero
        beach|Sandy strip by the sea|plage|Étendue de sable au bord de la mer|playa|Arena junto al mar
        island|Land surrounded by water|île|Terre entourée d'eau|isla|Tierra rodeada de agua
        sand|It trickles through an hourglass|sable|Il coule dans un sablier|arena|Se pega a los pies en la playa
        wave|A surfer rides one|vague|Elle porte le surfeur|ola|La cabalga el surfista
        lake|Inland body of water|lac|Grande étendue d'eau dans les terres|lago|Masa de agua entre tierras
        bridge|It crosses a river|pont|Il relie les deux rives|puente|Une las dos orillas
        forest|A large area of trees|forêt|Grande étendue boisée|bosque|Gran conjunto de árboles
        tree|It has branches and a trunk|arbre|Il a des branches et un tronc|árbol|Tiene ramas y tronco
        leaf|It may turn red in autumn|feuille|Elle tombe de l'arbre en automne|hoja|Cae del árbol en otoño
        root|Part of a plant below ground|racine|Partie souterraine d'une plante|raíz|Parte de la planta bajo tierra
        flower|A bloom on a stem|fleur|On en fait des bouquets|flor|Se usa para hacer ramos
        rose|A flower with thorns|rose|Fleur qui a des épines|rosa|Flor con espinas
        grass|Green carpet on a lawn|herbe|Elle pousse dans les prés|hierba|Cubre de verde los prados
        garden|A place to grow flowers|jardin|On y cultive des fleurs|jardín|Lugar donde se cultivan flores
        stone|Small piece of rock|pierre|Morceau de roche|piedra|Trozo de roca
        fire|It gives off heat and flames|feu|Il dégage chaleur et flammes|fuego|Da calor y tiene llamas
        bird|Feathered animal|oiseau|Animal à plumes|ave|Animal con plumas
        nest|A bird builds it for eggs|nid|L'oiseau y pond ses œufs|nido|El ave pone sus huevos allí
        wing|A bird flaps it|aile|L'oiseau la déploie pour voler|ala|Un pájaro la bate al volar
        fish|It breathes through gills|poisson|Il respire par des branchies|pez|Respira por branquias
        bear|Grizzly or polar|ours|Brun ou polaire|oso|Pardo o polar
        lion|Big cat with a mane|lion|Félin à crinière|león|Felino con melena
        tiger|Striped big cat|tigre|Grand félin rayé|tigre|Gran felino de rayas
        horse|Animal ridden in a race|cheval|Monture du cavalier|caballo|Montura del jinete
        wolf|Canine that howls|loup|Il hurle à la lune|lobo|Aúlla a la luna
        cat|Pet that purrs|chat|Animal qui ronronne|gato|Mascota que ronronea
        dog|Pet that barks|chien|Animal qui aboie|perro|Mascota que ladra
        duck|Bird that quacks|canard|Oiseau qui fait coin-coin|pato|Ave que hace cuac
        mouse|Tiny rodent or computer device|souris|Rongeur ou accessoire informatique|ratón|Roedor o accesorio informático
        bee|Insect that makes honey|abeille|Insecte qui fait du miel|abeja|Insecto que produce miel
        rabbit|Long ears and a short tail|lapin|Longues oreilles et petite queue|conejo|Orejas largas y cola corta
        snake|Reptile without legs|serpent|Reptile sans pattes|serpiente|Reptil sin patas
        shell|A snail carries it|coquille|L'escargot la porte sur son dos|concha|La lleva el caracol
        apple|Fruit pressed for cider|pomme|Fruit dont on fait le cidre|manzana|Fruta de la que se hace sidra
        grape|Fruit used to make wine|raisin|Fruit de la vigne|uva|Fruta de la vid
        lemon|Sour yellow fruit|citron|Agrume jaune et acide|limón|Cítrico amarillo y ácido
        orange|Fruit and color|orange|Fruit et couleur|naranja|Fruta y color
        milk|What a cow gives us|lait|On en fait du fromage|leche|Con ella se hace queso
        bread|A loaf from the bakery|pain|On en fait des tartines|pan|Se corta en rebanadas
        butter|Spread made from cream|beurre|On le fabrique avec de la crème|manteca|Grasa usada en la cocina
        cheese|Dairy food that may have holes|fromage|Le gruyère en est un|queso|El manchego es uno
        egg|It has a yolk|œuf|Il a un jaune et un blanc|huevo|Tiene clara y yema
        honey|Sweet food from a hive|miel|Douceur de la ruche|miel|Dulce de la colmena
        salt|Pepper's partner|sel|Compagnon du poivre|sal|Compañera de la pimienta
        sugar|Sweetener from cane|sucre|Il adoucit le café|azúcar|Endulza el café
        rice|Grain in a risotto|riz|Céréale du risotto|arroz|Cereal de la paella
        soup|A dish served in a bowl|soupe|On la sert à la louche|sopa|Se sirve con un cucharón
        fork|Utensil with prongs|cuillère|Couvert pour la soupe|tenedor|Cubierto con púas
        cup|A mug's smaller cousin|tasse|On y boit le café|taza|Se usa para beber café
        plate|A dish for serving food|assiette|On y sert le repas|plato|Recipiente para servir comida
        house|A place to call home|maison|Logement avec un toit|casa|Lugar donde se vive
        door|What a visitor knocks on|porte|On y frappe avant d'entrer|puerta|Se llama antes de entrar
        key|It opens a lock|clé|Elle ouvre une serrure|llave|Abre una cerradura
        roof|Top of a house|toit|Il couvre la maison|techo|Cubre la casa
        chair|A seat with a back|chaise|Siège à dossier|silla|Asiento con respaldo
        table|Furniture set before dinner|table|On la met avant le repas|mesa|Se pone antes de comer
        lamp|Light on a bedside table|lampe|Lumière de chevet|lámpara|Luz de mesilla
        mirror|It shows your reflection|miroir|Il renvoie votre reflet|espejo|Muestra tu reflejo
        clock|It tells the time|horloge|Elle indique l'heure|reloj|Da la hora
        book|It has a spine and pages|livre|Il a un dos et des pages|libro|Tiene lomo y páginas
        page|One side of a sheet in a book|page|Un côté d'une feuille de livre|página|Cara de una hoja de un libro
        paper|Material for origami|papier|Matière de l'origami|papel|Material para origami
        pencil|Writing tool with a graphite core|crayon|Sa mine peut se tailler|lápiz|Se le saca punta
        ink|Liquid inside a pen|encre|Liquide du stylo|tinta|Líquido de la pluma
        map|A guide to roads and cities|carte|Elle montre les routes et les villes|mapa|Muestra caminos y ciudades
        wheel|Round part of a bicycle|roue|Le vélo en a deux|rueda|La bicicleta tiene dos
        train|It runs on rails|train|Il roule sur des rails|tren|Circula por raíles
        boat|A vessel on the water|bateau|Il flotte sur l'eau|barco|Navega por el agua
        sail|It catches the wind on a boat|voile|Le vent la gonfle sur le bateau|vela|El viento la hincha en un barco
        plane|It takes off from a runway|avion|Il décolle d'une piste|avión|Despega de una pista
        hand|It has five fingers|main|Elle a cinq doigts|mano|Tiene cinco dedos
        eye|The organ of sight|œil|Organe de la vue|ojo|Órgano de la vista
        ear|You hear with it|oreille|Organe de l'ouïe|oído|Órgano de la audición
        nose|It senses smells|nez|Il perçoit les odeurs|nariz|Percibe los olores
        heart|It pumps blood|cœur|Il pompe le sang|corazón|Bombea la sangre
        shoe|It protects a foot|soulier|Il protège le pied|zapato|Protege el pie
        ring|Jewelry for a finger|bague|Bijou de doigt|anillo|Joya para el dedo
        crown|A royal headpiece|couronne|Elle coiffe le roi|corona|La lleva el rey
        king|A monarch or a chess piece|roi|Monarque ou pièce d'échecs|rey|Monarca o pieza de ajedrez
        piano|Instrument with white and black keys|piano|Instrument à touches noires et blanches|piano|Instrumento de teclas blancas y negras
        music|An art made of sounds|musique|Art des sons|música|Arte de combinar sonidos
        song|Music with words|chanson|On en fredonne le refrain|canción|Melodía con letra
        gold|Precious yellow metal|argent|Métal précieux des pièces|oro|Metal precioso amarillo
        night|It follows sunset|nuit|Elle suit le coucher du soleil|noche|Sigue a la puesta de sol
        year|Twelve months|année|Douze mois|año|Doce meses
        """;

    private const string English = """
        ACE ACT ADD ADO ADS AFT AGE AGO AID AIL AIM AIR ALE ALL AND ANT ANY APE APT ARC ARE ARK ARM ART ASH ASK ATE
        AWE AWL AXE BAD BAG BAN BAR BAT BAY BED BEE BEG BET BIG BIN BIT BOA BOB BOG BOW BOX BOY BUD BUG BUN BUS BUT
        BUY CAB CAN CAP CAR CAT CAW COB COD COG COP COT COW CRY CUP CUR CUT DAD DAM DAY DEN DEW DID DIE DIG DIM DIP
        DOE DOG DOT DRY DUE DUG DYE EAR EAT EGG ELF ELK ELM END ERA EVE EYE FAD FAN FAR FAT FED FEE FEW FIG FIN FIT
        FIX FLU FLY FOE FOG FOR FOX FUN FUR GAP GAS GEM GET GIN GOD GOT GUM GUN GUY HAD HAM HAS HAT HAY HER HID HIM
        HIP HIS HIT HOT HOW HUG HUT ICE ILL INN ION ITS IVY JAM JAR JAW JET JOB JOG JOY JUG KEY KID KIN KIT LAB LAD
        LAP LAW LAY LED LEG LET LID LIE LIP LIT LOG LOT LOW MAD MAN MAP MAT MAY MEN MET MIX MOB MOM MOP MUD MUG NAP
        NET NEW NOD NOR NOT NOW NUT OAK ODD OFF OIL OLD ONE ORE OUR OUT OWE OWN PAD PAL PAN PAT PAW PAY PEA PEN PET
        PIE PIG PIN PIT POT PUT RAG RAM RAN RAT RAW RAY RED RIB RID RIP ROB ROD ROT ROW RUB RUN SAD SAT SAW SAY SEA
        SEE SET SHE SIN SIP SIR SIT SIX SKY SON SUN TAG TAN TAP TAR TAX TEA TEN TIE TIN TIP TOE TON TOP TOY TRY TWO
        USE VAN WAR WAS WAY WEB WET WHO WHY WIN WON YES YET YOU ZOO
        ABLE ACID ACRE AGES AIMS AIRS ALSO ANTS AREA ARMS ARMY ARTS AWAY BABY BACK BAGS BAKE BALL BAND BANK BANS
        BARE BARK BARN BARS BASE BATH BATS BEAR BEAT BEDS BEEN BELL BEND BEST BETS BIKE BIRD BITE BLOW BLUE BOAT
        BODY BOOK BORN BOTH BOWL BOYS BURN BUSY CAKE CALL CAME CAMP CARD CARE CARS CART CASE CASH CAST CATS CAVE
        CELL CITY CLAY CLOG CLUB COAL COAT COIN COLD COME CONE COOK COOL COPY CORD CORE CORK CORN COST CREW CROP
        CROW CUTE DARK DATE DAYS DEAL DEAR DEEP DESK DICE DIET DOGS DOLL DONE DOOR DOSE DOWN DRAG DRAW DROP DRUM
        DUST EACH EARS EAST EASY EATS EGGS ELSE ENDS EVEN EVER EYES FACE FACT FAIR FALL FANS FARM FAST FEEL FEET
        FILE FILL FIND FINE FIRE FISH FIVE FLAG FLAT FLEA FOAM FOLD FOOD FOOT FORT FOUR FREE FROG FROM FUEL FULL
        GAME GATE GAVE GEAR GIRL GIVE GLAD GOAL GOAT GOES GOLD GOOD GROW HAIR HALF HALL HAND HARD HATS HAVE HEAD
        HEAP HEAR HEAT HELP HERE HERO HIDE HIGH HILL HOLD HOLE HOME HOPE HORN HOST HOUR IDEA INCH INTO IRON ITEM
        JAIL JAZZ JOIN JUMP KEEP KEYS KIND KING KNEE KNOT LAKE LAND LANE LAST LATE LEAD LEAP LEFT LEGS LESS LIES
        LIFE LIFT LIKE LIME LINE LINK LIST LIVE LOAN LOCK LONG LOOK LOOP LOSE LOSS LOVE MADE MAIL MAKE MANY MAPS
        MARK MASK MATE MATS MEAL MEAN MEAT MEET MESS MILE MIND MINE MISS MOON MORE MOST MOVE MUCH MUST NAIL NAME
        NEAR NEAT NECK NEED NEST NETS NEWS NEXT NICE NOON NOSE NOTE NUTS OAKS ONCE ONES ONLY OPEN ORBS OVER PACE
        PAGE PAID PAIN PAIR PALE PANE PANS PARK PART PASS PAST PATH PEAK PEAR PEAS PEEL PENS PETS PICK PIES PIGS
        PILE PINE PINS PITS PLAN PLAY PLUM POLE PONY POOL POOR PORT POST POTS PULL PURE PUSH QUIT RACE RAFT RAIN
        RARE RATE RATS READ REAL RENT REST RICE RICH RIDE RING RISE RISK ROAD ROCK ROLE ROLL ROOM ROPE ROSE ROWS
        RULE RUNS SAFE SAIL SALE SAME SAND SAVE SEAL SEAT SEED SEEK SEEM SEEN SELF SEND SENT SETS SHOP SHOW SHUT
        SIDE SIGN SILK SING SINK SITE SIZE SLIP SNOW SOAP SOFT SOIL SOME SONG SOON SORT SPIN SPOT STAR STAY STEP
        STOP SUIT SURE TAKE TALE TALL TAPE TASK TEAM TEAR TELL TEND TENS TENT TEST TEXT THAN THAT THEM THEN THEY
        THIN THIS TIDE TIDY TIES TILE TIME TINS TINY TIPS TOES TONE TOOK TOSS TOWN TOYS TRAP TREE TRIP TRUE TURN
        TWIN TYPE UNDO UNIT UPON USED USER VAST VERY VINE WAIT WALK WALL WANT WARM WASH WAYS WEAR WEED WEEK WELL
        WENT WEST WHAT WHEN WIDE WILD WILL WIND WINE WISE WISH WOOL WORD WORK YARD YEAR YOUR ZERO
        ACTOR AFTER AGAIN AGREE ALIVE ALONE ALONG AMONG ANGLE ANGRY ANGST APART APPLE APPLY ARISE ASIDE BASES BEACH
        BEARS BEGIN BELLS BELOW BENCH BIRDS BIRTH BITES BLACK BLANK BLIND BLOOD BOARD BOATS BONES BONUS BOOKS BOOTS
        BOXES BRAIN BREAD BREAK BRIEF BRING BROAD BROWN BUILD BUILT CARDS CARES CARRY CAUSE CAVES CHAIN CHAIR CHART
        CHEAP CHEAT CHECK CHILD CLAWS CLEAN CLEAR CLOSE CLOTH CLOUD COAST COATS COINS COLOR CONES CORES COUNT COVER
        CROSS DAILY DANCE DEATH DREAM DRESS DRINK DRIVE EAGLE EARLY EARTH EIGHT EMPTY ENJOY ENTER EQUAL EVENT EVERY
        FARMS FIELD FIFTH FIGHT FINAL FIRES FIRST FLASH FLEET FLIES FLOOR FOCUS FOODS FORCE FOUND FRESH FRONT FRUIT
        FUNNY GAMES GIANT GLASS GOATS GRANT GRASS GREEN GROUP GUESS HANDS HAPPY HEART HEAVY HILLS HORSE HOTEL HOUSE
        IDEAS IMAGE ISSUE JOKES KNEES LAMPS LANDS LARGE LATER LAUGH LEAPS LEARN LEAST LEAVE LEMON LEVEL LIGHT LINES
        LISTS LIVES LOANS LOCAL LUCKY MAGIC MATCH MATES MEALS MEANS MIGHT MONTH MOONS MOUSE MUSIC NAILS NAMES NESTS
        NEVER NIGHT NORTH NOTES OCEAN OFTEN ORDER PAINT PAIRS PANEL PANES PAPER PARTS PARTY PASTE PAUSE PEACE PEARL
        PEARS PHONE PIECE PILES PILOT PINES PLACE PLAIN PLANE PLANS PLANT PLATE POINT POWER PRESS PRICE PRINT PRIZE
        QUEEN QUICK QUITE RACES RAINS RAISE RANGE RATES REACH RIGHT RINGS RIVER ROADS ROSES ROUND ROUTE RULES SCORE
        SEATS SHAPE SHARE SHINE SHOES SHORE SHORT SIGHT SITES SKIES SMALL SMILE SOUND SOUTH SPACE SPARE SPEAK SPEAR
        SPOON STAGE STAIN STAIR STALE STARS START STATE STEAL STEPS STONE STORE STORY SUGAR SWEET TABLE TALES TASKS
        TEACH TEAMS TEARS THERE THESE THING THINK THIRD THOSE THREE TIGER TILES TIMES TODAY TONES TOTAL TOUCH TOWER
        TRADE TRAIL TRAIN TREAT TREES TRIPS TRUTH UNDER UNITS UNTIL VALUE VISIT VOICE WASTE WATCH WATER WAVES WEEKS
        WHALE WHEEL WHILE WHITE WHOLE WINDS WOMAN WOMEN WORDS WORLD WOULD WRITE WRONG YEARS YOUNG ZEBRA
        ACTION ACTORS ALMOST ALWAYS ANIMAL ANSWER ANYONE AROUND ARTIST AUTUMN BASKET BECOME BEFORE BEHIND BETTER
        BOARDS BORDER BOTTLE BRANCH BRIDGE BRIGHT BUTTON CAMERA CANDLE CASTLE CENTER CHANCE CHANGE CHEESE CHOICE
        CIRCLE CLOSET COFFEE COMING COMMON CORNER COURSE COUSIN CREATE DANGER DINNER DOCTOR DRIVER DURING EATING
        EITHER ENERGY ENOUGH EXCEPT FAMILY FATHER FLOWER FOLLOW FOREST FRIEND FUTURE GARDEN GOLDEN GROUND GUITAR
        HAPPEN HEALTH HEARTS IMAGES INSIDE ISLAND LETTER LISTEN LITTLE MARKET MASTER MATTER MIDDLE MINUTE MOMENT
        MOTHER MYSELF NATURE NUMBER OFFICE ORANGE OTHERS PARENT PEOPLE PERSON PILLOW PLANES PLANET PLATES PLAYER
        POCKET POINTS PRINTS PUBLIC PUZZLE RABBIT REALLY REASON RECORD REPORT RETURN SCHOOL SCREEN SEARCH SEASON
        SECOND SHELLS SHOULD SIMPLE SINGER SISTER SOCIAL SPRING SQUARE STONES STORES STRAIN STREET STRONG SUMMER
        SYSTEM TABLES TAKING THINGS THOUGH TOWARD TRAINS TRAVEL TRYING USEFUL VALLEY WANTED WINDOW WINTER WISHES
        YELLOW
        ANIMALS ANOTHER ARTISTS BALANCE BLANKET BROTHER CAPTAIN CHICKEN COUNTRY DANCING EVENING EXAMPLE FEELING
        FLOWERS FREEDOM KITCHEN MORNING NATURAL NEAREST PAINTED PAINTER PARTIES PICTURE PLANETS PLAYERS PRESENT
        RAINBOW READING SCIENCE TEACHER THOUGHT VILLAGE WAITING WITHOUT WORKING
        AIRPLANE BIRTHDAY CHILDREN CREATING ELEPHANT FAVORITE HOSPITAL LANGUAGE LEARNING MOUNTAIN PAINTERS PAINTING
        POSITION QUESTION SHOULDER SUNSHINE SURPRISE TRIANGLE VACATION
        """;

    private const string French = """
        AGE AIL AIR AME AMI ANE ANS ARC ART AUX AVE AXE BAL BAN BAR BAS BEC BEL BEN BLE BOL BON BUS BUT CAP CAR CAS
        CES CET CLE COL COQ COR COU CRI DES DIT DIX DON DOS DUC DUR EAU EST ETE EUX FEU FIL FIN FIT FOI FOU GAI GAZ
        GEL ICI ILE ILS JEU JUS LAC LES LIE LIT LOI LOT LUI MAL MER MES MET MIL MOI MON MOT MUR NEZ NID NOM NON NOS
        NUL OUI PAR PAS PEU PIE PLI POT PRE PUR QUE QUI RAT RAZ RIZ ROI RUE SAC SEC SEL SES SIX SOL SON SOT SUD SUR
        TAS TEL TES THE TOI TON TOT TUE UNE VIE VIN VIS VOL VOS VUE ZEN ZOO
        ABRI ACTE AFIN AIDE AIGU AILE AIME AINE AIRE AIRS AISE ALLE AMIE AMIS ANES ANGE ANSE AOUT ARCS ARME ARTS
        AUBE AUTO AVEC AVIS AXES BAIL BAIN BANC BARS BASE BEAU BEBE BECS BETE BIEN BLEU BOIS BOLS BONS BORD BOUE
        BOUT BRAS BRUN BUTS CAFE CAMP CANE CARS CASE CAVE CENT CERF CHAT CHER CHEZ CIEL CINQ CIRE CITE CLEF CLOS
        CLOU COIN COLS COQS COTE COUP COUR COUT CRIS CRUE DAME DANS DATE DEJA DEMI DENT DEUX DIEU DIRE DONC DONS
        DONT DOUX DRAP DURE DURS EAUX ECHO ELLE ETAT ETES ETRE EURO FACE FAIM FAIS FAIT FAUT FAUX FETE FEUX FILM
        FILS FINE FINI FIXE FLOU FOIS FOND FONT FORT FOUR GARE GARS GENS GOUT GRIS GROS HAUT HIER IDEE ILES JEUX
        JOIE JOLI JOUE JOUR JUGE JUIN JURY LAID LAIT LAME LAVE LENT LIEN LIER LIEU LINO LION LIRA LIRE LITS LOIN
        LOIS LONG LOUP LUNE MAIL MAIN MAIS MARS MEME MERE MERS MIEL MIEN MINE MOIS MORT MOTS MURS NEUF NOIR NOIX
        NOMS NORD NOTE NOUS NUIT OEIL OEUF ONDE PAGE PAIN PAIX PARC PART PATE PAYS PEAU PERE PEUR PEUT PEUX PIED
        PILE PIRE PLAN PLAT PLUS PONT PORT POSE POTS PRES PRIS PRIX PUIS QUEL RAGE RAIL RANG RARE RATS RECU REVE
        RIEN RIRE ROBE ROIS ROLE ROSE ROUE RUES SACS SAGE SALE SANS SAUF SAUT SEAU SEIN SENT SEPT SERA SEUL SITE
        SOIN SOIR SOIS SOIT SOLS SONS SONT SORT SOUS SUIS TANT TARD TETE TIEN TIRE TOIT TOUR TOUS TOUT TRES TROP
        TYPE UNIS VENT VERS VERT VEUT VEUX VIES VITE VOIE VOIR VOIX VOLE VOUS VRAI YEUX ZERO
        ABORD ACHAT ACIDE ACTES ADIEU AIDER AILES AIMER AINSI ALLEE ALLER ALORS AMIES AMOUR ANCRE ANGES ANGLE ANNEE
        APRES ARBRE ARMES ARRET ASILE ASSEZ AUTOS AUTRE AVAIS AVAIT AVANT AVION AVOIR AVONS BAGUE BALLE BANCS BASES
        BASSE BELLE BLANC BLEUE BLEUS BONNE BOTTE BOULE BRISE BRUIT BRUTE CACHE CADRE CAFES CALME CAMPS CANNE CARRE
        CARTE CASES CELLE CETTE CHANT CHATS CHENE CHIEN CHOSE CLAVE CLEFS CLOUS COEUR COMME CONTE CORNE CORPS COUPE
        COUPS COURS COURT COURU CRANE CRISE CROIS CROIX CYCLE DAMES DANSE DATES DEBAT DEBUT DENTS DESIR DOIGT DONNE
        DOUCE DRAPS DROIT DROLE DUREE ECOLE EFFET ELLES ENTRE ENVIE ETAIS ETAIT ETUDE FACES FAIRE FAITE FAITS FARCE
        FEMME FERME FETES FILLE FINIR FLEUR FONDS FORCE FORET FORME FORTS FOURS FRAIS FRANC FRERE FROID FRONT FRUIT
        FUTUR GARDE GARES GLACE GRAND GUIDE HAUTS HEURE HIVER HOMME HUILE IDEES IMAGE JAUNE JETER JEUDI JEUNE JOLIE
        JOUER JOURS JUSTE LAMES LANCE LAPIN LARGE LAVER LEVER LIBRE LIEUX LIGNE LIONS LIVRE LUNDI MAINS MAMAN MANGE
        MARDI MATIN MERCI MERES MIEUX MILLE MINES MONDE MORTS MUSEE NAGER NEIGE NOTES NOTRE NUAGE NUITS OBJET OEUFS
        OMBRE ORDRE OUVRE PAGES PAINS PAIRE PARCS PARLE PARTS PASSE PELLE PENSE PERES PETIT PEURS PHOTO PIECE PIEDS
        PILES PLACE PLANS PLATS PLUIE POIDS POINT POMME PONTS PORTE POSER POSES POSTE POULE QUART REINE REPOS RESTE
        RHUME ROBES ROSES ROUES ROUGE ROUTE SABLE SALLE SANTE SEULE SEULS SIENS SIGNE SILEX SITES SOEUR SOIRS SORTE
        SPORT SUCRE SUJET TABLE TASSE TEMPS TENIR TERRE TETES TOILE TOITS TOMBE TOURS TOUTE TRAIN TROIS UNION USINE
        VAGUE VENIR VERRE VIENS VIENT VILLE VIVRE VOIES VOTRE
        ACCORD ACTION ACTIVE ALLURE AMITIE AMOURS ARBRES ARGENT ARRIVE ATTEND AURORE AUTOUR AVENIR AVOCAT BATEAU
        BEAUTE BESOIN BOUCHE BUREAU CADEAU CAHIER CAMION CANARD CARTES CARTON CASQUE CENTRE CHACUN CHAISE CHANCE
        CHANGE CHEMIN CHEVAL CHIENS CHOSES CLASSE CLIENT COEURS COMPTE CONTES COURBE COURIR COUSIN CRAYON CROIRE
        DEMAIN DEPUIS DESSIN DEVOIR DIABLE DISQUE DONNER DORMIR DROITE DROITS ECOUTE ECRIRE EFFORT ENCORE ENFANT
        ESPACE ESPRIT ETOILE EVITER FAITES FIDELE FILLES FLEURS FORMES FRERES FRUITS GATEAU GIRAFE GLACES GOUTER
        GRANDE GROUPE GUERRE GUIDES HEURES HOMMES IMAGES JAMAIS JARDIN JEUNES LANDES LANGUE LETTRE LIGNES LIVRES
        MAISON MAITRE MANGER MARCHE METTRE MILIEU MINUTE MIROIR MONTER MONTRE NATURE NAVIRE NOMBRE OBJETS OEUVRE
        OISEAU ORANGE OUVRIR PAIRES PAPIER PAQUET PARENT PARLER PAROLE PARTIE PARTIR PASSER PENSER PETITS PIERRE
        PLANTE POINTS POMMES PORTER PORTES PROJET QUATRE QUELLE RAISON REGARD RENDRE RESTER ROUTES SAISON SALLES
        SAMEDI SAVOIR SEMBLE SENTIR SERAIT SOEURS SOIREE SOLEIL SOMMES SORTIR SOURIS SUJETS TABLES TERRES TOILES
        TOMBER TRAINS TREFLE TROUVE UNIQUE VERRES VILLES VISAGE VOYAGE
        ABSENTE ADRESSE AFFREUX AMPOULE ARRIVER AUTOMNE BIENTOT BONJOUR BRANCHE CERTAIN CHALEUR CHAMBRE CHANGER
        CHANSON CHANTER CHATEAU COLONIE CONCERT CONNAIT CONSEIL COSTUME COULEUR COURANT COUTEAU CUISINE CULTURE
        DEVIENT DOCTEUR DRAPEAU ENFANTS ETOILES EXEMPLE FAMILLE FENETRE FEUILLE FROMAGE HABITER JARDINS JOURNEE
        LAISSER LANGUES LECTURE LETTRES LUMIERE MACHINE MAISONS MARCHER MINUTES MUSIQUE PARENTS PASSAGE PIERRES
        PISCINE PLANETE PLANTES POISSON POUVOIR PRAIRIE PREMIER PRENDRE QUELQUE REPONSE RIVIERE SEMAINE SERVICE
        SOURIRE TABLEAU TRAVAIL TROUVER VILLAGE VITESSE VOITURE VOULOIR VOYAGES
        ADDITION AIGUILLE ASSIETTE BOUTIQUE DEMANDER DIMANCHE ENSEMBLE ENTENDRE HISTOIRE MERCREDI MONTAGNE NOUVELLE
        OREILLES PEINTURE PERSONNE PROBLEME QUESTION RESOUDRE VACANCES VOITURES
        """;

    private const string Spanish = """
        AHI AJO ALA ALO AMA AMO ARO ASA ASI ATE AVE AÑO BAR CAL COL CON DAR DAS DIA DIO DOS ECO EJE ERA ESA ESE ESO
        FEO FIN FUE FUI GAS GOL HAY HAZ HOY IBA IRA IRE LAS LEY LOS LUZ MAL MAR MAS MES MIL MIO MIS MUY NOS OJO OLA
        ORO OSO PAN PAZ PEZ PIE POR QUE RED REY RIO SAL SEA SER SIN SOL SON SOY SUR TAL TAN TOS TUS UNA UNO UVA VAN
        VAS VEO VER VEZ VIA VIO VOY VOZ
        AGUA AIRE AJOS ALAS ALGO ALMA ALTA ALTO AMAN AMAR AMAS AMOR ANTE AQUI ARCO ARMA AROS ARPA ARTE ASAR ASAS
        ASNO AUNA AURA AUTO AVES AYER AZAR AZUL AÑOS BAJO BASE BATA BAÑO BEBE BECA BESO BIEN BOCA BODA BOLA BOTA
        BOTE CABO CADA CAFE CAJA CAMA CARA CARO CASA CASI CASO CAZA CENA CIEN CINE CITA COLA COMA COMO COPA COSA
        CRUZ CUAL CUBA CUNA DADO DAMA DATO DAÑA DAÑO DEBE DEBO DEDO DEJA DEJO DIAS DICE DIEZ DIJO DIOS DUDA DURO
        EDAD ELLA ELLO ERAN ERES ESAS ESOS ESTA ESTE ESTO FARO FIJO FINO FLOR FOCO FOTO FRIO GANA GATO GIRA GOTA
        GRAN GRIS HACE HIJA HIJO HILO HOJA HOLA HORA IDEA ISLA JEFE JUGO KILO LADO LAGO LANA LATA LEER LIMA LOCO
        LOMA LUNA MALO MANO MAPA MASA MAYO MESA MINA MIRA MODA MODO MONO NADA NIÑA NIÑO NOTA NUBE OBRA OCIO OJOS
        OLAS ONCE OSOS OTRA OTRO PAIS PALA PALO PARA PASA PASO PATO PELO PENA PERA PESO PIEL PIES PILA PINO PISO
        PLAN POCO POLO PONE PURO RAIZ RAMA RAMO RATA RATO REAL RIOS RISA ROCA ROPA ROSA ROTO RUTA SABE SALA SALE
        SANO SEDA SETA SIDO SINO SOLA SOLO SOPA TAZA TELA TEMA TIPO TIRA TIRO TODA TODO TOMA TORO TREN TRES TUYO
        UNAS UNOS USAR UVAS VACA VASO VELA VIDA VINO VISA VIVE VIVO YEMA ZONA
        ABEJA ABRIL ABRIR ADIOS AGUAS AGUJA AHORA ALTAS ALTOS AMIGA AMIGO ANCHO ANDAR ANTES ARBOL ARCOS ARENA ARMAS
        ARTES ASPAS AVION BAJAR BALON BANCO BANDA BARCO BARES BATAS BEBER BELLO BESOS BOCAS BOLAS BOLSA BOTAS BRAZO
        BREVE BRISA BUENA BUENO CAJAS CALLE CALOR CAMAS CAMPO CANAL CANTO CARAS CARNE CARTA CASAS CASOS CAUSA CENAR
        CENAS CERCA CIELO CINCO CLARO CLASE COCHE COFRE COLOR COMER COPAS CORTE CORTO COSAS CREAR CREMA CURSO DADOS
        DEBER DECIR DEJAR DESDE DOLOR DRAMA DUDAS DULCE ECHAR ELLOS ENERO EPOCA ESTAR ESTAS ESTOS ESTOY FALTA FECHA
        FINAL FINCA FIRMA FORMA FOTOS FRUTA FUEGO FUERA GANAR GATOS GENTE GRUPO HACER HASTA HECHO HIELO HIJAS HIJOS
        HORAS IDEAS IGUAL ISLAS JARRA JOVEN JUEGO JUGAR JULIO JUNIO JUNTO LADOS LAGOS LAPIZ LARGO LEJOS LETRA LEYES
        LIBRO LINEA LISTA LUGAR LUNES MADRE MANOS MARZO MAYOR MEDIO MEJOR MESAS MESES METRO MIEDO MINAS MIRAR MISMA
        MISMO MUCHO MUJER MUNDO MUSEO NADAR NIÑAS NIÑOS NOCHE NORMA NORTE NOTAS NUEVE NUEVO NUNCA ORDEN OREJA OTRAS
        OTROS PADRE PAPEL PARTE PASAR PASOS PEDIR PERRO PESAR PIEZA PILAS PISTA PLATO PLAYA POCOS PODER PONER PUNTO
        QUEDA QUESO QUIEN RADIO RATAS RATON RAZON REINA RELOJ ROCAS ROSAS RUEDA SABER SALAS SALIR SALSA SALTO SALUD
        SETAS SEÑOR SIETE SIGLO SILLA SOBRA SOBRE SUBIR SUELO TARDE TAZAS TEMAS TENER TENGO TIENE TIROS TODOS TOMAR
        TOROS TORRE TRAER VASOS VECES VELAS VENIR VERDE VIDAS VIEJO VIVIR
        ABRAZO ACCION ACEITE ACTUAL ADEMAS AGOSTO AGUILA AMIGAS AMIGOS ANILLO BAILAR BARCOS BARRIO BLANCO BONITO
        BOSQUE BRAZOS BUSCAR CABEZA CALLES CAMBIO CAMINO CAMISA CANTAR CARTAS CENTRO CERRAR CIUDAD COCHES COCINA
        COMIDA COMPRA CONEJO CONTAR CORRER CUADRA CUANDO CUATRO CUENTA CUENTO CUERPO CUIDAR DENTRO DIBUJO DINERO
        DORMIR EFECTO ENTRAR ESPADA ESTADO EXISTE FIESTA FLORES FRENTE FUERTE FUERZA FUTURO GRACIA GRANDE GUARDA
        HABLAR HAMBRE HELADO HOMBRE IDIOMA IMAGEN JARDIN JUEGOS JUEVES LENGUA LETRAS LIBROS LINEAS LLAMAR LLEGAR
        LLEVAR MARTES MAÑANA MINUTO MUSICA NOCHES NOMBRE NUMERO OCEANO PADRES PARQUE PARTES PARTIR PASADO PELOTA
        PENSAR PERDER PERROS PIEDRA PISTAS PORQUE PRECIO PRIMER PUEBLO PUENTE PUERTA PUNTOS QUEDAR QUERER QUIERO
        REGALO SEMANA SENTIR SERVIR SEÑORA SOBRAR SONIDO SUERTE TIEMPO TIENDA TIERRA VERANO VERDAD VIAJAR VIENTO
        VOLVER VUELTA ZAPATO
        ACUERDO ALCOHOL ALEGRIA AVENIDA BANDERA BELLEZA CABALLO CAMINAR CANCION CARTERA COLEGIO COLORES COMPRAR
        CONSEJO CORAZON CUCHARA CUENTOS CULTURA DEPORTE DESPUES DOMINGO ESCUELA ESPACIO FAMILIA FEBRERO FUNCION
        GRACIAS HERMANO LAMPARA MANZANA MERCADO MOMENTO MONTAÑA MUJERES NARANJA NOMBRES OCTUBRE ORACION PALABRA
        PARECER PEQUEÑA PERSONA PINTURA PLANETA PRIMERO SIEMPRE SONRISA TARJETA TORTUGA TRABAJO VENTANA VESTIDO
        VIERNES
        ESCUCHAR ESTRELLA HISTORIA INVIERNO NOSOTROS PALABRAS PREGUNTA TELEFONO
        """;
}
