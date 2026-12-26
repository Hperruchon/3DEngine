using System.Globalization;
using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0601 (row B2.3, TASK-1202, docs/design/screens.md section 5): the one card that shows an answer near the part. A person moves it by its
// bar, docks it at the right or at the bottom, folds it and closes it. The device keeps the place and the folded state. The card never
// opens over the part: with no free place beside the part it docks, and the host frames the part again in the room that stays.
internal sealed class AnswerCard(WindowTexts texts)
{
    // One line of the evidence, and true for a line that fails, which has a cross.
    public sealed record Row(string Text, bool Fails);

    // The title of the bar, the one sentence, and the lines of the evidence.
    public sealed record Answer(string Title, string Sentence, IReadOnlyList<Row> Rows)
    {
        // The one thing that the person can do with this answer, or null (ADR-0309 item 5).
        public (string Label, WindowAction Action)? Does { get; init; }

        // The buttons under the answer, side by side, when there is more than one thing to do: « Voir », « Corriger » (row S3.10).
        public IReadOnlyList<(string Label, WindowAction Action)> Foot { get; init; } = [];

        // The proposals of « Corriger ». They have the place of the evidence.
        public IReadOnlyList<Offer> Offers { get; init; } = [];

        internal IReadOnlyList<(string Label, WindowAction Action)> Buttons => Does is { } does ? [does, .. Foot] : Foot;
    }

    // One proposal: its name, then before, after and its cost, then the button that takes it.
    public sealed record Offer(string Title, IReadOnlyList<string> Lines, string Label, WindowAction Action);

    // What the window gives in each frame: the display and its safe insets, the free part of the scene, the boxes of the tools around the
    // part, the boxes of the windows, true on a phone, and true while the camera moves.
    public sealed record Around(Vector2 Display, Vector4 Inset, Vector4 Free, IReadOnlyList<Vector4> Tools, IReadOnlyList<Vector4> Windows, bool Phone, bool Gesture);

    // The keys of ItemRectangles.
    public const string Bar = "bar", PlaceButton = "place", FoldButton = "fold", CloseButton = "close", DoesButton = "does", SentenceItem = "sentence";

    public static string FootItem(int index) => "foot " + index;

    public static string OfferItem(int index) => "offer " + index;

    // screens.md 5.2: the sizes.
    internal const float TextSize = 17f;
    private const float NearWidth = 340f, RightWidth = 320f, RowsHeight = 318f, PlainHeight = 260f;
    private const float Left = 14f, Right = 12f, Gap = 6f, EdgeWidth = 3f, SignWidth = 20f;
    internal const int MostRows = 4;

    // screens.md 5.2: the heights while « Corriger » shows its proposals.
    private const float OffersHeight = 420f, OffersPart = 0.62f, OffersBottom = 276f, PhoneOffers = 320f, PhonePart = 0.54f;

    // screens.md 5.3 and 5.4: the distance to the part, the room at an edge where a release docks, and the move that frees a docked card.
    private const float FromPart = 12f, DockRoom = 48f, FreeMove = 24f, DragStart = 4f;

    // screens.md 5.2: the right place takes a display of 640 at least, and the bottom place a height of 500 at least. An upright phone and a
    // phone on its side do not have them. Under the third number a complete card leaves less than 200 of the view, so it starts folded.
    private const float LeastForRight = 640f, LeastForBottom = 500f, LeastForOpen = 690f;

    private readonly Dictionary<string, Vector4> _items = new(StringComparer.Ordinal);
    private ImFontPtr _font;

    // The band of a bent part has the letters of the card.
    public ImFontPtr Font => _font;
    private Answer? _answer;
    private Vector4? _part;

    // The choice that the device keeps, and the place and the fold of this answer.
    private (AnswerPlace Place, bool Folded) _choice;
    private AnswerPlace _place;
    private bool _folded, _menu, _fresh;

    // The frames that a new answer waits before it docks: the other windows get their place two frames after a selection (row B1.7).
    private int _wait;

    // The place near the part, the place that the person gave, and the display of the last frame.
    private Vector2? _near, _moved;
    private Vector2 _nearSize;
    private Vector2 _display;

    // The drag of the bar: the pointer at the press, the pointer in the card, and true after the first real move.
    private Vector2 _press, _grab;
    private bool _dragging;

    // True after the camera of the person took the room near the part: the card docks, and the camera stays.
    private bool _pushed;

    // The top of the bars at the bottom, and the room that the docked card takes from the view.
    private float _bottom;
    private Vector4? _docked;
    private (AnswerPlace, bool, Vector2, float)? _framed;

    // The body whose answer shows, or null.
    public Guid? Body { get; private set; }

    // The rectangle of the card in the last frame, or null, and its controls.
    public Vector4? Rectangle { get; private set; }

    public IReadOnlyDictionary<string, Vector4> ItemRectangles => _items;

    // The place where a release docks the card now, or null.
    public AnswerPlace? DockTarget { get; private set; }

    // The place of the card in the last frame, and the choice of the person.
    public AnswerPlace Place { get; private set; }

    // The font of the card, in the atlas of the window.
    public void LoadFont(ImGuiIOPtr io, (nint Pointer, int Length) data, ImFontConfigPtr font) => _font = io.Fonts.AddFontFromMemoryTTF(data.Pointer, data.Length, TextSize, font);

    // The place and the fold that the device kept.
    public void Restore((AnswerPlace Place, bool Folded) choice) => (_choice, _fresh) = (choice, true);

    public void Toggle(Guid body)
    {
        if (Body == body)
            Close();
        else
            (Body, _fresh, _menu, _answer) = (body, true, false, null);
    }

    public void Close()
    {
        if (_dragging)
            _moved = null;
        (Body, _answer, _docked, _framed, Rectangle, _dragging, DockTarget) = (null, null, null, null, null, false, null);
    }

    // The answer closes when its body is no longer the one that has it.
    public void Keep(Guid? body)
    {
        if (Body is not null && Body != body)
            Close();
    }

    // The answer of this frame, and the box of its part on the display, or null for a part outside the picture.
    public void Show(Answer? answer, Vector4? part) => (_answer, _part) = (answer, part);

    public bool Covers(double x, double y) => Rectangle is { } box && x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    // screens.md 5.4: a docked card pushes the view, so it takes its room from the free part of the scene.
    public Vector4 Room(Vector4 free)
    {
        if (_docked is not { } docked)
            return free;
        if (Place == AnswerPlace.Bottom)
            return free with { W = Math.Min(free.W, docked.Y - 8f) };
        // On a low display the folded card also takes its column: under it no room stays for the part and its tools.
        return _folded && free.W - docked.W > LeastForOpen / 2f ? free with { Y = Math.Max(free.Y, docked.W + 8f) } : free with { Z = Math.Min(free.Z, docked.X - 16f) };
    }

    // Draws the card, and gives its rectangle, or null when no answer shows.
    public Vector4? Draw(Around around, ICollection<WindowAction> actions)
    {
        _items.Clear();
        _bottom = around.Display.Y - 16f - around.Inset.W;
        if (Body is null || _answer is not { } answer)
        {
            (Rectangle, _docked) = (null, null);
            return null;
        }

        ImGui.PushFont(_font);
        Start(around);
        var size = SizeOf(answer, around, Place);
        if (PlaceCard(size, answer, around) is not { } box)
        {
            ImGui.PopFont();
            (Rectangle, _docked) = (null, null);
            return null;
        }

        Rectangle = box;
        _docked = _moved is null && Place != AnswerPlace.Near ? box : null;
        // The host frames the scene again when a docked card comes over the part or its tools, and not while the person holds the card. A view
        // that the person zoomed stays when nothing is under the card.
        // The answer can be higher than the line that says that the calculation runs, so the height counts too.
        (AnswerPlace, bool, Vector2, float)? framed = _docked is null ? null : (Place, _folded, around.Display, box.W - box.Y);
        if (framed != _framed && !_dragging)
        {
            if (framed is not null && !_pushed && (_part is not { } under || Touch(box, under, 0f) || around.Tools.Any(tool => Touch(box, tool, 0f))))
                actions.Add(new FrameAction());
            (_framed, _pushed) = (framed, false);
        }

        if (_docked is null && _part is { } part)
            Leader(box, part);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1.5f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(0f, Gap));
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.Accent);
        ImGui.SetNextWindowPos(new Vector2(box.X, box.Y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(box.Z - box.X, box.W - box.Y), ImGuiCond.Always);
        if (ImGui.Begin("##AnswerCard", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var fails = answer.Rows.Any(row => row.Fails);
            ImGui.GetWindowDrawList().AddRectFilled(new Vector2(box.X, box.Y + 8f), new Vector2(box.X + EdgeWidth, box.W - 8f), fails ? Theme.Refused : Theme.Quiet, EdgeWidth);
            TopBar(box, answer, fails, around, actions);
            if (_menu)
                Menu(box, around, actions);
            else if (!_folded)
            {
                var foot = answer.Buttons.Count == 0 ? 0f : FootHeight(around);
                Evidence(box with { W = box.W - foot }, answer, around, actions);
                // The place that the labels leave is shared, so a long label beside two short ones stays complete.
                var free = box.Z - box.X - Left - Right - (Gap * (answer.Buttons.Count - 1)) - answer.Buttons.Sum(button => ImGui.CalcTextSize(button.Label).X);
                var left = box.X + Left;
                for (var i = 0; i < answer.Buttons.Count; i++)
                {
                    var wide = ImGui.CalcTextSize(answer.Buttons[i].Label).X + (free / answer.Buttons.Count);
                    ImGui.SetCursorScreenPos(new Vector2(left, box.W - foot));
                    if (ImGui.Button(answer.Buttons[i].Label, new Vector2(wide, foot - 10f)))
                        actions.Add(answer.Buttons[i].Action);
                    left += wide + Gap;
                    Keep(answer.Does is null ? FootItem(i) : DoesButton);
                }
            }
        }

        ImGui.End();
        ImGui.PopStyleColor();
        ImGui.PopStyleVar(4);
        if (DockTarget is { } target)
            Outline(target, answer, around);
        ImGui.PopFont();
        return Rectangle;
    }

    private static float BarHeight(Around around) => around.Phone ? 48f : 34f;

    private static float ButtonHeight(Around around) => FootHeight(around) - 10f;

    private static float ButtonSize(Around around) => around.Phone ? 48f : 30f;

    private static float FootHeight(Around around) => (around.Phone ? Theme.Finger : Theme.Pointer) + 10f;

    private static bool Offered(AnswerPlace place, Around around)
        => Offered(place, around.Display);

    // A new answer, or a new size of the display: the choice of the person, or the nearest place that this display has.
    private void Start(Around around)
    {
        if (_display != around.Display)
            (_fresh, _near, _display) = (_fresh || _moved is null, null, around.Display);
        if (_fresh)
        {
            (_place, _folded, _near, _fresh, _wait) = (_choice.Place, _choice.Folded, null, false, 2);
            if (!Offered(AnswerPlace.Right, around) && around.Display.Y < LeastForOpen && Offered(AnswerPlace.Bottom, around))
                (_place, _folded) = (AnswerPlace.Bottom, true);
            // screens.md 5.3, item 6: the place that the person gave stays for the next answer only when it does not hide its part.
            if (_moved is { } kept && _part is { } part && _answer is { } answer && Touch(Box(kept, SizeOf(answer, around, AnswerPlace.Near)), part, 0f))
                _moved = null;
        }

        Place = _moved is not null || Offered(_place, around) ? _place : _place == AnswerPlace.Right ? AnswerPlace.Near : AnswerPlace.Right;
        if (_moved is not null)
            Place = AnswerPlace.Near;
    }

    private Vector2 SizeOf(Answer answer, Around around, AnswerPlace place)
    {
        var free = around.Display.X - around.Inset.X - around.Inset.Z;
        var width = place switch
        {
            AnswerPlace.Right => RightWidth,
            AnswerPlace.Bottom => free,
            _ => around.Phone && !Offered(AnswerPlace.Right, around) ? free - 16f : Math.Min(NearWidth, free - 16f),
        };
        if (_menu)
            return new Vector2(width, BarHeight(around) + (Places(around).Count() * ButtonSize(around)) + 8f);
        if (_folded)
            return new Vector2(width, around.Phone ? 48f : 32f);
        if (place == AnswerPlace.Right)
            return new Vector2(width, Math.Max(_bottom - 8f - RightTop(around), BarHeight(around)));
        var foot = answer.Buttons.Count == 0 ? 0f : FootHeight(around);
        var most = answer.Offers.Count > 0
            ? around.Phone ? Offered(AnswerPlace.Bottom, around) ? Math.Min(PhoneOffers, PhonePart * around.Display.Y) : around.Display.Y
                : place == AnswerPlace.Bottom ? OffersBottom : Math.Min(OffersHeight, OffersPart * around.Display.Y)
            : place == AnswerPlace.Bottom ? around.Phone ? 260f : 226f : answer.Rows.Count > 0 ? RowsHeight : PlainHeight;
        return new Vector2(width, Math.Min(BarHeight(around) + ContentHeight(answer, width, around) + foot, most));
    }

    // The top of the card at the right: under the windows of the upper band that reach its column.
    private static float RightTop(Around around)
        => around.Windows.Where(box => box.Z > around.Display.X - around.Inset.Z - RightWidth && box.W < around.Display.Y / 3f)
            .Select(box => box.W + 8f).Append(around.Inset.Y + 8f).Max();

    private float ContentHeight(Answer answer, float width, Around around)
    {
        var room = width - Left - Right;
        var height = Tall(answer.Sentence, room) + Lines(answer).Sum(row => Gap + Tall(row.Text, room - SignWidth))
            + answer.Offers.Sum(offer => (Gap * (offer.Lines.Count + 5)) + Tall(offer.Title, room) + offer.Lines.Sum(line => Tall(line, room)) + ButtonHeight(around));
        return height + 14f;

        static float Tall(string text, float room) => ImGui.CalcTextSize(Theme.Lines(text, room), false, room).Y;
    }

    // screens.md 5.1: at most four lines, the lines that fail first, then the count of the others.
    private IEnumerable<Row> Lines(Answer answer)
    {
        var shown = answer.Rows.OrderByDescending(row => row.Fails).Take(MostRows);
        return answer.Rows.Count > MostRows
            ? shown.Append(new Row(string.Format(CultureInfo.CurrentUICulture, texts.Get("answer.more"), answer.Rows.Count - MostRows), false))
            : shown;
    }

    // Null for a card that waits for the place of the other windows.
    private Vector4? PlaceCard(Vector2 size, Answer answer, Around around)
    {
        var waits = _wait > 0;
        _wait = Math.Max(0, _wait - 1);
        if (_moved is { } moved)
            return Box((_moved = Inside(moved, size, around)).Value, size);
        if (Place == AnswerPlace.Near)
        {
            // screens.md 5.3, item 5: a turn of the view that puts the part under the card moves the card after the end of the gesture.
            var still = around.Gesture || ImGui.IsMouseDown(ImGuiMouseButton.Left);
            var seen = _near is not null;
            if (_near is not { } kept || (!still && !Free(Box(kept, size), around)))
                _near = Search(size, around);
            if (_near is { } near)
            {
                _nearSize = size;
                return Box(near, size);
            }

            if (waits && !seen)
                return null;
            // Item 3: no place beside the part, so the card docks for this answer.
            // A card that grew with its answer took the room itself, so the view goes away from it.
            _pushed = seen && size == _nearSize;
            Place = _place = Offered(AnswerPlace.Bottom, around) ? AnswerPlace.Bottom : AnswerPlace.Right;
            size = SizeOf(answer, around, Place);
        }

        return Dock(Place, size, around);
    }

    private Vector4 Dock(AnswerPlace place, Vector2 size, Around around)
        => place == AnswerPlace.Right
            ? Box(new Vector2(around.Display.X - around.Inset.Z - size.X, RightTop(around)), size)
            : Box(new Vector2(around.Inset.X, _bottom - 8f - size.Y), size);

    private static Vector4 Box(Vector2 at, Vector2 size) => new(at.X, at.Y, at.X + size.X, at.Y + size.Y);

    private static bool Touch(Vector4 a, Vector4 b, float gap) => a.X < b.Z + gap && b.X < a.Z + gap && a.Y < b.W + gap && b.Y < a.W + gap;

    private Vector2 Inside(Vector2 at, Vector2 size, Around around)
        => Vector2.Max(new Vector2(around.Inset.X, around.Inset.Y), Vector2.Min(at, new Vector2(around.Display.X - around.Inset.Z, around.Display.Y - around.Inset.W) - size));

    // The room of a card near the part: the free part of the scene, and on a narrow display the width less 8 on each side.
    private static Vector4 Zone(Vector2 size, Around around)
        => size.X > around.Free.Z - around.Free.X ? around.Free with { X = around.Inset.X + 8f, Z = around.Display.X - around.Inset.Z - 8f } : around.Free;

    private bool Free(Vector4 box, Around around)
    {
        var zone = Zone(new Vector2(box.Z - box.X, box.W - box.Y), around);
        return box.X >= zone.X - 1f && box.Y >= zone.Y - 1f && box.Z <= zone.Z + 1f && box.W <= zone.W + 1f
            && (_part is not { } part || !Touch(box, part, 0f)) && !around.Tools.Any(tool => Touch(box, tool, 0f));
    }

    // screens.md 5.3, item 2: right, left, above and below the part, 12 away, then farther, then the corners of the free room.
    private Vector2? Search(Vector2 size, Around around)
    {
        var zone = Zone(size, around);
        var last = new Vector2(zone.Z, zone.W) - size;
        if (last.X < zone.X - 1f || last.Y < zone.Y - 1f)
            return null;
        var low = new Vector2(zone.X, zone.Y);
        List<Vector2> places = [];
        if (_part is { } part)
        {
            var middle = Vector2.Max(low, Vector2.Min(((new Vector2(part.X, part.Y) + new Vector2(part.Z, part.W)) / 2f) - (size / 2f), last));
            foreach (var away in new[] { FromPart, 60f, 130f })
                places.AddRange([new(part.Z + away, middle.Y), new(part.X - away - size.X, middle.Y), new(middle.X, part.Y - away - size.Y), new(middle.X, part.W + away)]);
        }

        places.AddRange([new(last.X, zone.Y), low, last, new(zone.X, last.Y)]);
        return places.Where(place => Free(Box(place, size), around)).Select(place => (Vector2?)place).FirstOrDefault();
    }

    // screens.md 5.3, item 4: a thin line from the card to the part.
    private static void Leader(Vector4 box, Vector4 part)
    {
        var to = new Vector2((part.X + part.Z) / 2f, (part.Y + part.W) / 2f);
        var from = Vector2.Clamp(to, new Vector2(box.X, box.Y), new Vector2(box.Z, box.W));
        if (from == to)
            return;
        var list = ImGui.GetBackgroundDrawList();
        Theme.Cased(list, from, to, Theme.Accent, 1f);
        list.AddCircleFilled(to, 4f, Theme.Casing);
        list.AddCircleFilled(to, 3f, Theme.Accent);
    }

    private void Outline(AnswerPlace target, Answer answer, Around around)
    {
        var box = Dock(target, SizeOf(answer, around, target), around);
        var list = ImGui.GetForegroundDrawList();
        list.AddRectFilled(new Vector2(box.X, box.Y), new Vector2(box.Z, box.W), (Theme.Accent & 0x00FFFFFF) | 0x24000000, 6f);
        list.AddRect(new Vector2(box.X + 1f, box.Y), new Vector2(box.Z - 1f, box.W), Theme.Accent, 6f, ImDrawFlags.None, 2f);
    }

    private void TopBar(Vector4 box, Answer answer, bool fails, Around around, ICollection<WindowAction> actions)
    {
        var height = _folded && !_menu ? box.W - box.Y : BarHeight(around);
        var button = Math.Min(ButtonSize(around), height);
        var end = box.Z - (3f * button) - 3f;
        ImGui.SetCursorScreenPos(new Vector2(box.X, box.Y));
        ImGui.InvisibleButton("##bar", new Vector2(end - box.X, height));
        Keep(Bar);
        Drag(box, answer, around, actions);
        if (ImGui.IsItemHovered() || _dragging)
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeAll);

        var list = ImGui.GetWindowDrawList();
        var x = box.X + Left;
        var line = ImGui.GetTextLineHeight();
        if (fails)
        {
            Cross(list, new Vector2(x + 5f, box.Y + (height / 2f)));
            x += SignWidth;
        }

        var ink = ImGui.GetColorU32(ImGuiCol.Text);
        var room = end - 6f - x;
        var two = _folded && !_menu && around.Phone;
        var top = box.Y + ((height - (two ? (2f * line) + 2f : line)) / 2f);
        var title = Fit(answer.Title, room);
        list.AddText(new Vector2(x, top), ink, title);
        if (two)
            list.AddText(new Vector2(x, top + line + 2f), Theme.Quiet, Fit(answer.Sentence, room));
        else if (_folded && !_menu && ImGui.CalcTextSize(title).X + 14f is var after && room - after > 40f)
            list.AddText(new Vector2(x + after, top), Theme.Quiet, Fit(answer.Sentence, room - after));

        var at = new Vector2(end, box.Y + ((height - button) / 2f));
        if (Press(PlaceButton, ref at, button, out var middle))
            _menu = !_menu;
        PlaceIcon(list, middle, Place);
        if (Press(FoldButton, ref at, button, out middle))
        {
            (_folded, _menu) = (!_folded, false);
            _choice = _choice with { Folded = _folded };
            actions.Add(new KeepAnswerPlaceAction(_choice.Place, _choice.Folded));
        }

        var up = _folded ? 3f : -3f;
        list.AddLine(middle + new Vector2(-6f, up), middle - new Vector2(0f, up), ink, 1.5f);
        list.AddLine(middle - new Vector2(0f, up), middle + new Vector2(6f, up), ink, 1.5f);
        if (Press(CloseButton, ref at, button, out middle))
            Close();
        list.AddLine(middle - new Vector2(5f, 5f), middle + new Vector2(5f, 5f), ink, 1.5f);
        list.AddLine(middle + new Vector2(-5f, 5f), middle + new Vector2(5f, -5f), ink, 1.5f);
    }

    // A button of the bar at the place, with its light fill; the place goes to the next button.
    private bool Press(string item, ref Vector2 at, float side, out Vector2 middle)
    {
        ImGui.SetCursorScreenPos(at);
        var pressed = ImGui.InvisibleButton("##" + item, new Vector2(side, side));
        Keep(item);
        Light();
        middle = at + new Vector2(side / 2f, side / 2f);
        at.X += side;
        return pressed;
    }

    private static void Light()
    {
        if (ImGui.IsItemHovered() || ImGui.IsItemActive())
            ImGui.GetWindowDrawList().AddRectFilled(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), ImGui.GetColorU32(ImGui.IsItemActive() ? ImGuiCol.ButtonActive : ImGuiCol.ButtonHovered), 4f);
    }

    private void Keep(string item)
    {
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        _items[item] = new Vector4(min.X, min.Y, max.X, max.Y);
    }

    // screens.md 5.4: the drag of the bar.
    private void Drag(Vector4 box, Answer answer, Around around, ICollection<WindowAction> actions)
    {
        var pointer = ImGui.GetIO().MousePos;
        if (ImGui.IsItemActivated())
            (_press, _grab) = (pointer, pointer - new Vector2(box.X, box.Y));
        if (ImGui.IsItemActive())
        {
            if (!_dragging && Vector2.Distance(pointer, _press) > (_docked is null ? DragStart : FreeMove))
                (_dragging, _menu, _grab.X) = (true, false, Math.Min(_grab.X, SizeOf(answer, around, AnswerPlace.Near).X / 2f));
            if (_dragging)
            {
                _moved = pointer - _grab;
                DockTarget = pointer.X > around.Display.X - around.Inset.Z - DockRoom && Offered(AnswerPlace.Right, around) ? AnswerPlace.Right
                    : pointer.Y > _bottom - DockRoom && Offered(AnswerPlace.Bottom, around) ? AnswerPlace.Bottom : null;
            }
        }
        else if (_dragging)
        {
            var free = _moved;
            Choose(DockTarget ?? AnswerPlace.Near, actions);
            if (DockTarget is null)
                _moved = free;
            (_dragging, DockTarget) = (false, null);
        }
    }

    // Row B2.9 (ADR-0601 item 5): the command field gives the three places to the keyboard.
    public static bool Offered(AnswerPlace place, Vector2 display)
        => place switch { AnswerPlace.Right => display.X >= LeastForRight, AnswerPlace.Bottom => display.Y >= LeastForBottom, _ => true };

    public static string TextOf(AnswerPlace place)
        => place switch { AnswerPlace.Right => "answer.place-right", AnswerPlace.Bottom => "answer.place-bottom", _ => "answer.place-near" };

    public void Choose(AnswerPlace place, ICollection<WindowAction> actions)
    {
        (_place, _near, _moved, _docked, _menu) = (place, null, null, null, false);
        _choice = (place, _choice.Folded);
        actions.Add(new KeepAnswerPlaceAction(_choice.Place, _choice.Folded));
    }

    private static IEnumerable<AnswerPlace> Places(Around around)
        => new[] { AnswerPlace.Near, AnswerPlace.Right, AnswerPlace.Bottom }.Where(place => Offered(place, around));

    // The three places, in the room of the content.
    private void Menu(Vector4 box, Around around, ICollection<WindowAction> actions)
    {
        var (at, height) = (box.Y + BarHeight(around), ButtonSize(around));
        var list = ImGui.GetWindowDrawList();
        foreach (var place in Places(around).ToList())
        {
            ImGui.SetCursorScreenPos(new Vector2(box.X + 6f, at));
            var pressed = ImGui.InvisibleButton("##" + PlaceItem(place), new Vector2(box.Z - box.X - 12f, height));
            Keep(PlaceItem(place));
            Light();
            var ink = place == Place ? Theme.Accent : ImGui.GetColorU32(ImGuiCol.Text);
            PlaceIcon(list, new Vector2(box.X + Left + 9f, at + (height / 2f)), place);
            list.AddText(new Vector2(box.X + Left + 30f, at + ((height - ImGui.GetTextLineHeight()) / 2f)), ink,
                texts.Get(TextOf(place)));
            if (pressed)
                Choose(place, actions);
            at += height;
        }
    }

    public static string PlaceItem(AnswerPlace place) => $"place {(int)place}";

    private void Evidence(Vector4 box, Answer answer, Around around, ICollection<WindowAction> actions)
    {
        var bar = BarHeight(around);
        ImGui.SetCursorScreenPos(new Vector2(box.X, box.Y + bar));
        if (ImGui.BeginChild("##answer", new Vector2(box.Z - box.X, box.W - box.Y - bar)))
        {
            var width = box.Z - box.X;
            // The text does not go under the scroll bar of a long answer (row B7.7). The height of the answer decides, not the bar of
            // the last frame: that bar makes the text narrower, and the narrower text keeps the bar (row S3.9).
            var edge = width - (ContentHeight(answer, width, around) > box.W - box.Y - bar + 1f ? ImGui.GetStyle().ScrollbarSize + 4f : Right);
            ImGui.PushTextWrapPos(edge);
            ImGui.SetCursorPosX(Left);
            ImGui.TextUnformatted(Theme.Lines(answer.Sentence, edge - Left));
            Keep(SentenceItem);
            var index = 0;
            foreach (var row in Lines(answer))
            {
                var at = ImGui.GetCursorScreenPos() + new Vector2(Left + 5f, ImGui.GetTextLineHeight() / 2f);
                if (row.Fails)
                    Cross(ImGui.GetWindowDrawList(), at);
                else
                    ImGui.GetWindowDrawList().AddCircleFilled(at, 2.5f, Theme.Quiet);
                ImGui.SetCursorPosX(Left + SignWidth);
                ImGui.TextUnformatted(Theme.Lines(row.Text, edge - Left - SignWidth));
                Keep(RowItem(index++));
            }

            for (var i = 0; i < answer.Offers.Count; i++)
            {
                var offer = answer.Offers[i];
                ImGui.SetCursorPosY(ImGui.GetCursorPosY() + Gap);
                var line = ImGui.GetCursorScreenPos();
                ImGui.GetWindowDrawList().AddLine(line + new Vector2(Left, 0f), line + new Vector2(edge, 0f), Theme.Quiet);
                ImGui.SetCursorPos(new Vector2(Left, ImGui.GetCursorPosY() + Gap));
                ImGui.TextColored(ImGui.ColorConvertU32ToFloat4(Theme.Accent), Theme.Lines(offer.Title, edge - Left));
                foreach (var text in offer.Lines)
                {
                    ImGui.SetCursorPosX(Left);
                    ImGui.TextUnformatted(Theme.Lines(text, edge - Left));
                }

                ImGui.SetCursorPosX(Left);
                ImGui.PushID(i);
                if (ImGui.Button(offer.Label, new Vector2(edge - Left, ButtonHeight(around))))
                    actions.Add(offer.Action);
                ImGui.PopID();
                Keep(OfferItem(i));
            }

            ImGui.PopTextWrapPos();
        }

        ImGui.EndChild();
    }

    public static string RowItem(int index) => $"row {index}";

    private static void Cross(ImDrawListPtr list, Vector2 at)
    {
        list.AddLine(at - new Vector2(5f, 5f), at + new Vector2(5f, 5f), Theme.Refused, 2f);
        list.AddLine(at + new Vector2(-5f, 5f), at + new Vector2(5f, -5f), Theme.Refused, 2f);
    }

    // The window, with the card in it.
    private static void PlaceIcon(ImDrawListPtr list, Vector2 at, AnswerPlace place)
    {
        var ink = ImGui.GetColorU32(ImGuiCol.Text);
        var half = new Vector2(8f, 6.5f);
        list.AddRect(at - half, at + half, ink, 2f, ImDrawFlags.None, 1.5f);
        var (low, high) = place switch
        {
            AnswerPlace.Right => (new Vector2(2f, -6.5f), half),
            AnswerPlace.Bottom => (new Vector2(-8f, 1.5f), half),
            _ => (new Vector2(-1f, -3.5f), new Vector2(5f, 1f)),
        };
        list.AddRectFilled(at + low, at + high, ink, 1f);
    }

    // The text, or its start and "…", in the width.
    private static string Fit(string text, float width)
    {
        if (ImGui.CalcTextSize(text).X <= width)
            return text;
        var length = text.Length - 1;
        while (length > 0 && ImGui.CalcTextSize(text[..length] + "…").X > width)
            length--;
        return text[..length].TrimEnd() + "…";
    }
}
