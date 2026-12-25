using SolitaireCollection.Core;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace SolitaireCollection.Desktop;

internal sealed class WordGamesBoard : Board
{
    private static readonly Brush Ink = UI.Ink("#23242B"), Aqua = UI.Ink("#82F0FA"), Border = UI.Ink("#998C79"),
        Shadow = UI.Ink("#543D230E"), Edge = UI.Ink("#C4B49E"), Cyan = UI.Ink("#05BBCF"),
        Gold = UI.Ink("#FFD16B"), Error = UI.Ink("#FFB2A6"), Well = UI.Ink("#211F1F"),
        Panel = Gradient("#423D38", "#2B2826"), Ivory = Gradient("#FFFDF6", "#F2EBDB"),
        Selected = Gradient("#D3FAFE", "#8FE5F3"), Button = Gradient("#605B55", "#48433E"),
        Press = Gradient("#797169", "#514C46"), Primary = Gradient("#A3F4FC", "#53D3E5");
    private static readonly Rect Clear = new(206, 548, 202, 65), Submit = new(422, 548, 230, 65),
        Reorder = new(206, 628, 446, 65), Check = new(1295, 57, 198, 48);
    private readonly List<int> path = [];
    private readonly int[] order;
    private readonly List<(char Letter, Rect Area)> keys = [];
    private int selected, clueIndex, focus = -1, lastTile = -1;
    private bool dragging, swept, check;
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
        Box(dc, rect, primary ? Primary : hover ? Press : Button, hover ? Brushes.White : primary ? Aqua : Border, 8);
        double y = rect.Top + rect.Height / 2;
        if (icon != null)
        {
            dc.PushTransform(new TranslateTransform(rect.Left + 29, y - 16));
            dc.DrawGeometry(null, new Pen(ink, 3) { LineJoin = PenLineJoin.Round }, Geometry.Parse(icon));
            dc.Pop();
        }
        Text(dc, label, rect.Left + rect.Width / 2 + (icon == null ? 0 : 25), y, 29, ink, rect.Width - (icon == null ? 16 : 78));
    }

    private Rect Tile(int slot) => new(734 + slot % 4 * 173, (IsRack ? 211 : 41) + slot / 4 * 171, 164, 162);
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
            Text(dc, Local("Use the letters in any order", "Utilise les lettres dans l’ordre de ton choix",
                "Usa las letras en cualquier orden"), 1075, 143, 34, Ink, 680);
        for (int slot = 0; slot < order.Length; slot++)
        {
            Rect rect = Tile(slot), shadow = rect;
            bool active = trail.Contains(order[slot]);
            bool suggested = Hint != null && active;
            shadow.Offset(0, 8);
            Box(dc, shadow, Shadow, Shadow, 9, 4);
            shadow.Offset(0, -4);
            Box(dc, shadow, active ? Cyan : Edge, null, 8);
            Box(dc, rect, active ? Selected : Ivory, suggested || focus == slot ? Gold :
                active || rect.Contains(Pointer) ? Cyan : Brushes.White, 8, active || focus == slot ? 4 : 1.5);
        }
        if (!IsRack)
        {
            var line = new Pen(Hint == null ? Cyan : Gold, 13)
                { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            var arrow = new Pen(line.Brush, 8) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            for (int i = 1; i < trail.Count; i++)
            {
                var from = Center(trail[i - 1]);
                var to = Center(trail[i]);
                var direction = to - from;
                direction.Normalize();
                dc.DrawLine(line, from + direction * 49, to - direction * 49);
                var tip = to - direction * 41;
                var wing = new Vector(-direction.Y, direction.X) * 10;
                dc.DrawLine(arrow, tip, tip - direction * 13 + wing);
                dc.DrawLine(arrow, tip, tip - direction * 13 - wing);
            }
        }
        foreach (int tile in order)
        {
            Point center = Center(tile);
            char letter = Game.Letters[tile];
            Text(dc, letter.ToString(), center.X, center.Y + 2, 95, Ink);
            int rank = trail.IndexOf(tile);
            if (IsRack && rank < 0) continue;
            var corner = center - new Vector(59, 58);
            if (!IsRack && rank >= 0)
            {
                // Keep point values clear of both incoming and outgoing diagonals.
                bool Crossed(int i)
                {
                    if ((uint)i >= trail.Count) return false;
                    var delta = Center(trail[i]) - center;
                    return delta.X * (corner.X - center.X) > 0 && delta.Y * (corner.Y - center.Y) > 0;
                }
                if (Crossed(rank - 1) || Crossed(rank + 1)) corner.X += 118;
                if (Crossed(rank - 1) || Crossed(rank + 1)) corner.Y += 116;
                dc.DrawEllipse(Aqua, null, corner, 18, 18);
            }
            Text(dc, (IsRack ? rank + 1 : WordGames.LetterValue(letter)).ToString(), corner.X, corner.Y, 25, Ink);
        }

        Box(dc, new Rect(182, 47, 494, 678), Shadow, Shadow, 15, 5);
        Box(dc, new Rect(182, 41, 494, 678), Panel, Border, 14);
        Text(dc, Local("Words", "Mots", "Palabras"), 208, 85, 29, Brushes.White, 126, TextAlignment.Left);
        Text(dc, $"{Game.Completed} / {Game.Goal}", 409, 85, 30, Aqua, 72, TextAlignment.Right);
        Text(dc, Local("Points", "Points", "Puntos"), 458, 85, 29, Brushes.White, 99, TextAlignment.Left);
        Text(dc, Game.Score.ToString(), 648, 85, 30, Aqua, 82, TextAlignment.Right);
        if (!IsRack)
        {
            void Bonus(int y, string title, int progress, int target)
            {
                bool won = progress >= target;
                Text(dc, won ? "★" : "☆", 227, y, 29, won ? Gold : Edge);
                Text(dc, title, 255, y, 23, Brushes.White, 274, TextAlignment.Left);
                Text(dc, $"{Math.Min(progress, target)} / {target}", 640, y, 23, won ? Gold : Aqua, 98, TextAlignment.Right);
            }
            int n = Game.BonusLength;
            Bonus(140, Local($"{n}-letter words", $"Mots de {n} lettres", $"Palabras de {n} letras"), Game.ShortWords, Game.ShortGoal);
            Bonus(180, Local("Points", "Points", "Puntos"), Game.Score, Game.PointGoal);
            Bonus(220, Game.UseEdge ? Local("Words on an edge", "Mots sur un bord", "Palabras en un borde") :
                Local("Words using a corner", "Mots passant par un coin", "Palabras con una esquina"),
                Game.CornerWords, Game.CornerGoal);
        }
        Box(dc, IsRack ? new Rect(206, 128, 446, 314) : new Rect(206, 253, 446, 189), Well, null, 8);
        var divider = new Pen(UI.Ink("#4B443C"), 1);
        if (!IsRack) dc.DrawLine(divider, new Point(429, 263), new Point(429, 432));
        for (int i = 0; i < Game.Goal; i++)
        {
            double y = IsRack ? 152 + i * 38 : 281 + i % 4 * 44;
            int x = IsRack ? 227 : 218 + i / 4 * 223;
            if (IsRack && i > 0) dc.DrawLine(divider, new Point(225, y - 19), new Point(631, y - 19));
            if (i >= Game.Completed) continue;
            string word = Game.Found[i];
            Text(dc, word, x, y, IsRack ? 27 : 23, Brushes.White, IsRack ? 300 : 155, TextAlignment.Left);
            Text(dc, Game.Points(word).ToString(), IsRack ? 630 : x + 199, y, IsRack ? 27 : 23, Aqua, 74, TextAlignment.Right);
        }
        Box(dc, new Rect(206, 456, 446, 78), Well, Hint != null ? Gold : message.Length > 0 ? Error : Border, 8);
        string input = Hint is Play hint ? Game.Read(WordGames.Path(hint)) : Game.Read(path);
        if (input.Length == 0 || message.Length > 0 && Hint == null)
        {
            string prompt = IsRack ? Local("Select or type letters", "Choisis ou saisis des lettres", "Elige o escribe letras") :
                Local("Trace or type a word", "Trace ou saisis un mot", "Traza o escribe una palabra");
            Text(dc, message.Length > 0 ? message : prompt, 429, 495, 24, message.Length > 0 ? Error : Edge, 405);
        }
        else
        {
            Text(dc, input, 227, 495, 40, Hint == null ? Brushes.White : Gold, 308, TextAlignment.Left);
            if (input.Length >= 3)
                Text(dc, $"+{Game.Points(input)}", 630, 495, 30, Aqua, 83, TextAlignment.Right);
        }
        ActionButton(dc, Clear, Words[Label.Clear], false, "M1,20 L19,2 Q21,0 23,2 L32,11 14,29 10,29 Z M10,11 L21,22 M10,29 H33");
        ActionButton(dc, Submit, Local("Submit", "Valider", "Enviar"), true, "M2,16 L13,27 34,4");
        ActionButton(dc, Reorder, IsRack ? Words[Label.Shuffle] : Local("Rotate", "Tourner", "Girar") + "  ·  Ctrl+R", false,
            "M29,14 A13,13 0 1 0 27,23 M29,2 L29,14 17,14");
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
        Box(dc, new Rect(83, 34, 690, 690), Panel, Border, 12);
        for (int i = 0; i < Game.Entries.Count; i++)
        {
            if (Game.Entries[i] == '#') continue;
            Rect cell = Cell(i);
            bool hint = Hint?.From == i;
            Box(dc, cell, hint ? Gold : check && Game.Wrong(i) ? Error : i == selected ? Selected :
                Clue.Cells.Contains(i) ? UI.Ink("#DBF3F7") : Ivory, i == selected ? Cyan :
                cell.Contains(Pointer) ? Aqua : null, 4, 4);
            var first = Game.Clues.FirstOrDefault(c => c.Cells[0] == i);
            if (first != null) Text(dc, first.Number.ToString(), cell.X + 11, cell.Y + 12, 17, Ink);
            char letter = hint ? (char)Hint!.Value.To : Game.Entries[i];
            if (letter != ' ') Text(dc, letter.ToString(), cell.X + 37, cell.Y + 39, 43, Ink);
        }
        Box(dc, new Rect(831, 38, 689, 682), Panel, Border, 12);
        Text(dc, Local("Across", "Horizontal", "Horizontales"), 865, 82, 31, Aqua, 395, TextAlignment.Left);
        Text(dc, Local("Down", "Vertical", "Verticales"), 865, 302, 31, Aqua, 395, TextAlignment.Left);
        ActionButton(dc, Check, Words[Label.Check], check);
        for (int i = 0; i < Game.Clues.Count; i++)
        {
            var clue = Game.Clues[i];
            var rect = ClueArea(i);
            if (i == clueIndex || rect.Contains(Pointer)) Box(dc, rect, i == clueIndex ? Button : Well, null, 7);
            Brush ink = Game.Solved(clue) ? Aqua : Brushes.White;
            Text(dc, clue.Number.ToString(), rect.X + 24, rect.Y + 19, 24, ink);
            Text(dc, clue.Text, rect.X + 52, rect.Y + 19, 24, ink, 535, TextAlignment.Left, false);
            Text(dc, $"({clue.Cells.Count})", rect.Right - 26, rect.Y + 19, 21, ink);
        }
        foreach (var (letter, area) in keys)
        {
            Box(dc, Rect.Offset(area, 0, 3), Edge, null, 6);
            Box(dc, area, Hint?.To == letter ? Gold : area.Contains(Pointer) ? Selected : Ivory, null, 6);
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

    private void ReorderTiles()
    {
        int tile = focus < 0 ? -1 : order[focus];
        if (IsRack) Random.Shared.Shuffle(order);
        else
        {
            // Only the presentation rotates. Paths and saved moves keep their original tile IDs.
            int[] before = (int[])order.Clone();
            for (int i = 0; i < order.Length; i++) order[i % 4 * 4 + 3 - i / 4] = before[i];
        }
        focus = Array.IndexOf(order, tile);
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
        else if (Reorder.Contains(p)) ReorderTiles();
        else if ((lastTile = Hit(p)) >= 0)
        {
            dragging = true;
            swept = false;
            Extend(lastTile, true);
        }
        Refresh();
    }

    public override void Move(Point p)
    {
        int slot = dragging ? Hit(p) : -1;
        if (slot >= 0 && slot != lastTile)
        {
            if (IsRack) Extend(slot, false);
            else foreach (int next in WordGames.Swipe(lastTile, slot))
            {
                Extend(next, false);
                if (path.Count == 0 || path[^1] != order[next]) break;
                lastTile = next;
                swept = true;
            }
            if (IsRack) lastTile = slot;
        }
        Animate();
    }

    public override void Up(Point p)
    {
        if (dragging) Move(p);
        bool submit = dragging && swept && !IsRack;
        dragging = swept = false;
        if (!submit) return;
        Accept();
        path.Clear();
        Refresh();
    }
    public override void RightClick(Point p) => KeyDown(Key.Back);

    public override bool KeyDown(Key key)
    {
        message = "";
        if (key == Key.Enter) Accept();
        else if (!IsCross && !IsRack && key == Key.R && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
            ReorderTiles();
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
