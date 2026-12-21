using SolitaireCollection.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SolitaireCollection.Desktop;

internal sealed class WordGamesBoard : Board
{
    private static readonly Brush Ink = UI.Ink("#0A1E41"), Mint = UI.Ink("#58F6B1"), Blue = UI.Ink("#64ACE6"),
        Shadow = UI.Ink("#68001532"), Edge = UI.Ink("#CBBDAF"), Emerald = UI.Ink("#0CD881"),
        Gold = UI.Ink("#FFD16B"), Error = UI.Ink("#FFB2A6"), Well = UI.Ink("#0E2046"),
        Panel = Gradient("#183469", "#081A40"), Ivory = Gradient("#FFFBF9", "#E4D9CD"),
        Green = Gradient("#BDFFDB", "#75F2B1"), Button = Gradient("#145EA7", "#08336D"),
        Press = Gradient("#2B82D3", "#094A94"), Primary = Gradient("#6FFFC2", "#2BDF93");
    private static readonly Rect Clear = new(976, 594, 204, 76), Submit = new(1201, 594, 211, 76),
        Shuffle = new(382, 570, 324, 76), Check = new(1295, 57, 198, 48);
    private readonly List<int> path = [];
    private readonly int[] order;
    private readonly List<(char Letter, Rect Area)> keys = [];
    private int selected, clueIndex, focus = -1, lastTile = -1;
    private bool dragging, check;
    private string message = "";
    private WordGames Game => (WordGames)Round;
    private bool IsRack => Game.Mode == WordGames.Rack;
    private bool IsCross => Game.Mode == WordGames.Crossword;
    private CrosswordClue Clue => Game.Clues[clueIndex];
    private string Local(string en, string fr, string es) => new Translation(en, fr, es).In(Words.Active);

    public WordGamesBoard(Session session, Words words) : base(session, words)
    {
        order = Enumerable.Range(0, Game.Letters.Length).ToArray();
        if (!IsCross) return;
        SelectClue(0);
        string[] rows = Game.Language switch
        {
            Language.French => ["AZERTYUIOP", "QSDFGHJKLM", "WXCVBN⌫"],
            Language.Spanish => ["QWERTYUIOP", "ASDFGHJKLÑ", "ZXCVBNM⌫"],
            _ => ["QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM⌫"]
        };
        for (int row = 0; row < rows.Length; row++)
            for (int col = 0; col < rows[row].Length; col++)
                keys.Add((rows[row][col], new Rect(1176 + (col - rows[row].Length / 2d) * 65, 507 + row * 66, 59, 57)));
    }

    public override string Status => message.Length > 0 ? message :
        Game.Language != Words.Active ? Words.LanguageName(Game.Language) :
        IsCross ? $"{Game.Completed} / {Game.Goal}" : Words[Label.FindWords];

    private static LinearGradientBrush Gradient(string top, string bottom) =>
        new(UI.ColorOf(top), UI.ColorOf(bottom), 90);

    private static void Box(DrawingContext dc, Rect rect, Brush fill, Brush? stroke = null, double r = 12, double width = 2) =>
        dc.DrawRoundedRectangle(fill, stroke == null ? null : new Pen(stroke, width), rect, r, r);

    private static void Text(DrawingContext dc, string text, double x, double y, double size, Brush color,
        double limit = 700, TextAlignment align = TextAlignment.Center, bool bold = true)
    {
        var face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal,
            bold ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal);
        var label = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, face, size, color, 1);
        if (label.Width > limit) label.SetFontSize(size * limit / label.Width);
        label.TextAlignment = align;
        dc.DrawText(label, new Point(x, y - label.Height / 2 - size * .04));
    }

    private void ActionButton(DrawingContext dc, Rect rect, string label, bool primary = false, string? icon = null)
    {
        bool hover = rect.Contains(Pointer);
        Brush ink = primary ? Ink : Brushes.White;
        Box(dc, rect, primary ? Primary : hover ? Press : Button, hover ? Brushes.White : primary ? Mint : Blue);
        double y = rect.Top + rect.Height / 2;
        if (icon != null)
        {
            dc.PushTransform(new TranslateTransform(rect.Left + 29, y - 16));
            dc.DrawGeometry(null, new Pen(ink, 3) { LineJoin = PenLineJoin.Round }, Geometry.Parse(icon));
            dc.Pop();
        }
        Text(dc, label, rect.Left + rect.Width / 2 + (icon == null ? 0 : 25), y, 29, ink, rect.Width - (icon == null ? 16 : 78));
    }

    private Rect Tile(int slot) => new(218 + slot % 4 * 165, (IsRack ? 215 : 52) + slot / 4 * 164, 159, 151);
    private Point Center(int tile)
    {
        var rect = Tile(Array.IndexOf(order, tile));
        return new Point(rect.X + rect.Width / 2, rect.Y + rect.Height / 2);
    }

    public override void Draw(DrawingContext dc)
    {
        if (IsCross) { DrawCrossword(dc); return; }
        IList<int> trail = Hint is Play h ? WordGames.Path(h) : path;
        if (IsRack)
        {
            Text(dc, Local("Use the letters in any order", "Utilise les lettres dans l’ordre de ton choix",
                "Usa las letras en cualquier orden"), 545, 137, 34, Brushes.White, 680);
            ActionButton(dc, Shuffle, Words[Label.Shuffle]);
        }
        for (int slot = 0; slot < order.Length; slot++)
        {
            Rect rect = Tile(slot), shadow = rect;
            bool active = trail.Contains(order[slot]);
            bool suggested = Hint != null && active;
            shadow.Offset(0, 10);
            Box(dc, shadow, Shadow, Shadow, 20, 7);
            shadow.Offset(0, -4);
            Box(dc, shadow, active ? Emerald : Edge, null, 19);
            Box(dc, rect, active ? Green : Ivory, suggested || focus == slot ? Gold :
                active ? Emerald : rect.Contains(Pointer) ? Mint : null, 19, active || focus == slot ? 5 : 3);
        }
        if (!IsRack)
        {
            var line = new Pen(Hint == null ? UI.Ink("#31E892") : Gold, 17)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            for (int i = 1; i < trail.Count; i++) dc.DrawLine(line, Center(trail[i - 1]), Center(trail[i]));
        }
        foreach (int tile in order)
        {
            Point center = Center(tile);
            Text(dc, Game.Letters[tile].ToString(), center.X, center.Y, 93, Ink);
            int rank = trail.IndexOf(tile);
            if (IsRack && rank >= 0)
                Text(dc, (rank + 1).ToString(), center.X - 55, center.Y - 51, 26, Ink);
        }

        Box(dc, new Rect(948, 58, 492, 642), Panel, Blue, 18);
        Text(dc, Local("Words found", "Mots trouvés", "Palabras encontradas"), 978, 103, 33,
            Brushes.White, 314, TextAlignment.Left);
        Text(dc, $"{Game.Completed} / {Game.Goal}", 1406, 103, 38, Mint, 110, TextAlignment.Right);
        Box(dc, new Rect(974, 142, 436, 306), Well, UI.Ink("#4679AA"), 14);
        double spacing = 290d / Math.Max(5, Game.Completed);
        for (int i = 0; i < Game.Completed; i++)
        {
            string word = Game.Found[i];
            double y = 151 + spacing * (i + .5);
            Text(dc, word, 1002, y, 32, Brushes.White, 300, TextAlignment.Left);
            Text(dc, word.Length.ToString(), 1382, y, 32, Brushes.White, 45, TextAlignment.Right);
        }
        Box(dc, new Rect(976, 486, 436, 82), Well, Hint != null ? Gold : message.Length > 0 ? Error : Blue);
        string input = Hint is Play hint ? Game.Read(WordGames.Path(hint)) : Game.Read(path);
        Text(dc, input, 1004, 527, 42, Hint == null ? Brushes.White : Gold, 381, TextAlignment.Left);
        ActionButton(dc, Clear, Words[Label.Clear], false, "M1,20 L19,2 Q21,0 23,2 L32,11 14,29 10,29 Z M10,11 L21,22 M10,29 H33");
        ActionButton(dc, Submit, Local("Submit", "Valider", "Enviar"), true, "M2,16 L13,27 34,4");
    }

    private static Rect Cell(int i) => new(92 + i % 9 * 75, 43 + i / 9 * 75, 72, 72);
    private Rect ClueArea(int index)
    {
        var clue = Game.Clues[index];
        int row = Game.Clues.Take(index).Count(c => c.Down == clue.Down);
        return new Rect(850, (clue.Down ? 331 : 112) + row * 40, 650, 39);
    }

    private void DrawCrossword(DrawingContext dc)
    {
        Box(dc, new Rect(83, 34, 690, 690), Panel, Blue, 16);
        for (int i = 0; i < Game.Entries.Count; i++)
        {
            if (Game.Entries[i] == '#') continue;
            Rect cell = Cell(i);
            bool hint = Hint?.From == i;
            Box(dc, cell, hint ? Gold : check && Game.Wrong(i) ? Error : i == selected ? Green :
                Clue.Cells.Contains(i) ? UI.Ink("#CBEBFF") : Ivory, i == selected ? Emerald :
                cell.Contains(Pointer) ? Blue : null, 6, 4);
            var first = Game.Clues.FirstOrDefault(c => c.Cells[0] == i);
            if (first != null) Text(dc, first.Number.ToString(), cell.X + 11, cell.Y + 12, 17, Ink);
            char letter = hint ? (char)Hint!.Value.To : Game.Entries[i];
            if (letter != ' ') Text(dc, letter.ToString(), cell.X + 37, cell.Y + 39, 43, Ink);
        }
        Box(dc, new Rect(831, 38, 689, 682), Panel, Blue, 18);
        Text(dc, Local("Across", "Horizontal", "Horizontales"), 865, 82, 31, Mint, 395, TextAlignment.Left);
        Text(dc, Local("Down", "Vertical", "Verticales"), 865, 302, 31, Mint, 395, TextAlignment.Left);
        ActionButton(dc, Check, Words[Label.Check], check);
        for (int i = 0; i < Game.Clues.Count; i++)
        {
            var clue = Game.Clues[i];
            var rect = ClueArea(i);
            if (i == clueIndex || rect.Contains(Pointer)) Box(dc, rect, i == clueIndex ? Button : Well, null, 7);
            Brush ink = Game.Solved(clue) ? Mint : Brushes.White;
            Text(dc, clue.Number.ToString(), rect.X + 24, rect.Y + 19, 24, ink);
            Text(dc, clue.Text, rect.X + 52, rect.Y + 19, 24, ink, 535, TextAlignment.Left, false);
            Text(dc, $"({clue.Cells.Count})", rect.Right - 26, rect.Y + 19, 21, ink);
        }
        foreach (var (letter, area) in keys)
        {
            Box(dc, area, Hint?.To == letter ? Gold : area.Contains(Pointer) ? Green : Ivory, null, 8);
            Text(dc, letter.ToString(), area.X + 29, area.Y + 28, 29, Ink);
        }
    }

    private void SelectClue(int index)
    {
        clueIndex = index;
        selected = Clue.Cells.FirstOrDefault(i => Game.Entries[i] == ' ', Clue.Cells[0]);
    }

    private void SelectCell(int cell, bool down)
    {
        if ((uint)cell >= Game.Entries.Count || Game.Entries[cell] == '#') return;
        selected = cell;
        clueIndex = Enumerable.Range(0, Game.Clues.Count).Where(i => Game.Clues[i].Cells.Contains(cell))
            .OrderByDescending(i => Game.Clues[i].Down == down).First();
    }

    private void EnterLetter(char letter)
    {
        if (letter is '⌫' or '\0')
        {
            int previous = Clue.Down ? selected - 9 : selected - 1;
            if (letter == '⌫' && Game.Entries[selected] == ' ' && Clue.Cells.Contains(previous)) selected = previous;
            Commit(new Play(selected, 0));
            return;
        }
        if (!Commit(new Play(selected, letter)) && Game.Entries[selected] != letter) return;
        int next = Clue.Cells.SkipWhile(i => i != selected).Skip(1).FirstOrDefault(i => Game.Entries[i] == ' ', -1);
        if (next >= 0) { selected = next; return; }
        for (int i = 0; i < Game.Clues.Count; i++)
        {
            int index = (clueIndex + i + 1) % Game.Clues.Count;
            if (!Game.Clues[index].Cells.Any(cell => Game.Entries[cell] == ' ')) continue;
            SelectClue(index);
            return;
        }
        check = true;
    }

    private void Accept()
    {
        if (Hint is Play hint)
        {
            if (IsCross) { SelectCell(hint.From, Clue.Down); EnterLetter((char)hint.To); }
            else { Commit(hint); path.Clear(); }
        }
        else if (IsCross) SelectClue((clueIndex + 1) % Game.Clues.Count);
        else if (Game.Spell(path) is Play move && Commit(move)) path.Clear();
        else if (path.Count < 3) message = Local("At least 3 letters", "3 lettres minimum", "Al menos 3 letras");
        else if (Game.Found.Contains(Game.Read(path))) message = Local("Already found", "Déjà trouvé", "Ya encontrada");
        else message = Local("Word not in list", "Mot hors liste", "Palabra no incluida");
    }

    private int Hit(Point p)
    {
        for (int i = 0; i < order.Length; i++)
            if (Tile(i).Contains(p)) return i;
        return -1;
    }

    private void Extend(int slot, bool tap)
    {
        int tile = order[slot], prior = path.IndexOf(tile);
        if (prior >= 0)
        {
            int keep = tap && prior == path.Count - 1 ? prior : prior + 1;
            path.RemoveRange(keep, path.Count - keep);
        }
        else if (Game.CanAppend(path, tile)) path.Add(tile);
        else if (tap) { path.Clear(); path.Add(tile); }
    }

    public override void Down(Point p)
    {
        if (IsCross || !Submit.Contains(p)) Hint = null;
        focus = -1;
        message = "";
        if (IsCross)
        {
            if (Check.Contains(p)) check = !check;
            for (int i = 0; i < Game.Clues.Count; i++) if (ClueArea(i).Contains(p)) SelectClue(i);
            for (int i = 0; i < 81; i++) if (Cell(i).Contains(p)) SelectCell(i, i == selected ? !Clue.Down : Clue.Down);
            foreach (var (letter, area) in keys) if (area.Contains(p)) EnterLetter(letter);
        }
        else if (Clear.Contains(p)) path.Clear();
        else if (Submit.Contains(p)) Accept();
        else if (IsRack && Shuffle.Contains(p)) Random.Shared.Shuffle(order);
        else if ((lastTile = Hit(p)) >= 0)
        {
            dragging = true;
            Extend(lastTile, true);
        }
        Refresh();
    }

    public override void Move(Point p)
    {
        int slot = dragging ? Hit(p) : -1;
        if (slot >= 0 && slot != lastTile)
        {
            lastTile = slot;
            Extend(slot, false);
        }
        Animate();
    }

    public override void Up(Point p) => dragging = false;
    public override void RightClick(Point p) => KeyDown(Key.Back);

    public override bool KeyDown(Key key)
    {
        message = "";
        if (key == Key.Enter) Accept();
        else if (key is >= Key.A and <= Key.Z || Game.Language == Language.Spanish && key is Key.Oem1 or Key.Oem3)
        {
            char c = key is Key.Oem1 or Key.Oem3 ? 'Ñ' : (char)('A' + (int)key - (int)Key.A);
            if (IsCross) EnterLetter(c);
            else if (Game.Trace(Game.Read(path) + c) is { } route)
            {
                path.Clear();
                path.AddRange(route);
                focus = -1;
            }
            else message = Local("Letter unavailable", "Lettre indisponible", "Letra no disponible");
        }
        else if (key is Key.Back or Key.Delete)
        {
            if (IsCross) EnterLetter(key == Key.Back ? '⌫' : '\0');
            else if (key == Key.Delete) path.Clear();
            else if (path.Count > 0) path.RemoveAt(path.Count - 1);
        }
        else if (key is Key.Up or Key.Down or Key.Left or Key.Right)
        {
            int width = IsCross ? 9 : 4;
            int step = key switch { Key.Up => -width, Key.Down => width, Key.Left => -1, _ => 1 };
            int origin = IsCross ? selected : focus;
            if (origin < 0) focus = 0;
            else for (int i = origin + step; (uint)i < (IsCross ? 81 : order.Length); i += step)
            {
                if (Math.Abs(step) == 1 && i / width != origin / width) break;
                if (IsCross && Game.Entries[i] == '#') continue;
                if (IsCross) SelectCell(i, Math.Abs(step) == 9);
                else focus = i;
                break;
            }
        }
        else if (key == Key.Space)
        {
            if (IsCross) SelectCell(selected, !Clue.Down);
            else if (focus >= 0) Extend(focus, true);
            else Accept();
        }
        else if (IsCross && key == Key.Tab)
            SelectClue((clueIndex + (Keyboard.Modifiers.HasFlag(ModifierKeys.Shift) ? Game.Clues.Count - 1 : 1)) % Game.Clues.Count);
        else if (key == Key.Escape && path.Count > 0) path.Clear();
        else return false;
        Refresh();
        return true;
    }

    public override void Cancel()
    {
        dragging = check = false;
        Hint = null;
        focus = -1;
        path.Clear();
        message = "";
    }
}
