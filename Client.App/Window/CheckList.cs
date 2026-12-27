using System.Globalization;
using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0306 item 2 and ADR-0307 item 4 (rows B1.6 and B2.4): the one list of the checks. "Contrôles :" and three counts of the same size, then the
// words that say that no other check ran. A touch opens the lines of the gaps and of the walls. The list never says more than the checks say.
internal sealed class CheckList(WindowTexts texts)
{
    public enum Sign
    {
        Good,
        Refused,
        NotVerified,
    }

    // One line of the check, and what a touch on it does, or null.
    public sealed record Row(Sign Sign, string Text, WindowAction? Action);

    // The counts of the check. Current is false while a check runs, so no count of an older document shows. Whole is false when the
    // check did not end with an answer.
    public sealed record State(bool Current, bool Whole, IReadOnlyList<Row> Rows)
    {
        public int Count(Sign sign) => Rows.Count(row => row.Sign == sign);

        // Green is only for a check that ended and that has nothing but good lines.
        public bool Green => Current && Whole && Rows.Count > 0 && Rows.All(row => row.Sign == Sign.Good);
    }

    public const string CountsItem = "CheckList";

    // The height of the counts, with the words under them.
    public const float LeastHeight = 120f;

    private const float Gap = 12f;

    private State? _gaps;
    private IReadOnlyList<Row> _others = [];
    private bool _othersCurrent = true;
    private bool _open, _front, _changed;

    // Row B2.7: the open lines, which the frame opens with « Vérifier » and which the device keeps.
    public bool Open
    {
        get => _open;
        set => _open = value;
    }

    // The line of a question that is open on a card, or null.
    public Row? Asked { get; set; }

    // Row S7.13: the word of « Équilibre », or null with no floor.
    public Row? Balance { get; set; }

    // Row B2.9 (TASK-0676): the lines of each check: the gaps and the walls, the parts that failed, the overlaps, and the open question.
    // Null when the design has nothing to check.
    private State? All
    {
        get
        {
            if (_gaps is null && _others.Count == 0 && Balance is null)
                return null;
            var gaps = _gaps ?? new(true, true, []);
            var rows = gaps.Rows.Concat(_others).Concat(Balance is { } balance ? [balance] : []).Concat(Asked is { } asked ? [asked] : []);
            return new(gaps.Current && _othersCurrent, gaps.Whole, [.. rows.OrderBy(row => row.Sign switch { Sign.Refused => 0, Sign.NotVerified => 1, _ => 2 })]);
        }
    }

    // « Bilan ». A line that is refused shows while another check runs, because no other line can change that word.
    public ChecksSummary? Summary => All is not { } state ? null
        : state.Count(Sign.Refused) is > 0 and var refused ? new(SummaryWord.Refused, refused)
        : !state.Current ? new(SummaryWord.Running, 0)
        : state.Green ? new(SummaryWord.Good, state.Rows.Count)
        : new(SummaryWord.NotVerified, state.Count(Sign.NotVerified));

    // True one time after the person opened or closed the lines.
    public bool TakeChange()
    {
        var changed = _changed;
        _changed = false;
        return changed;
    }

    public Vector4? Rectangle { get; private set; }

    // For a test: the three counts as they show, and true when the good count is green.
    public IReadOnlyList<string> Shown { get; private set; } = [];

    public bool Green { get; private set; }

    // The counts and the line under them, without the open lines. A card beside a part leaves this place free (row B1.7).
    public Vector4? Head { get; private set; }

    // For a test: the texts of the lines that the open list drew last.
    public IReadOnlyList<string> Texts { get; private set; } = [];

    // For a test: the least place between the right end of a text and the edge of its line. Below zero, a text is cut.
    public float Spare { get; private set; }

    public static string Item(int index) => $"CheckList {index}";

    public void Show(State? state) => _gaps = state;

    // The checks that the list of the gaps does not hold: a part that failed, and two parts that go one into the other.
    public void ShowOthers(IReadOnlyList<LiveBody> bodies, SessionStatus status)
    {
        var overlaps = status.Overlaps is { } count ? count == 0 ? null : new Row(Sign.Refused, count == 1 ? texts.Get("state.overlap-one") : WindowTexts.Say("state.overlaps", count), null)
            : new Row(Sign.NotVerified, texts.Get("state.not-checked"), null);
        _others = [.. bodies.Where(body => body.Fault is not null).Select(body => new Row(Sign.Refused, texts.Get("state.failed").Replace("{0}", body.Label, StringComparison.Ordinal), new SelectBodyAction(body.Id))),
            .. overlaps is null ? Array.Empty<Row>() : [overlaps]];
        _othersCurrent = status.OverlapsCurrent;
    }

    // A question that takes the scene closes the lines.
    public void Fold() => _open = false;

    public bool Covers(double x, double y) => Rectangle is { } box && x >= box.X && x < box.Z && y >= box.Y && y < box.W;

    // The open lines go over the other controls down to the bottom, because a phone has no free place for them.
    public void Draw(Vector4? free, float bottom, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        if (All is not { } state || free is not { } room)
        {
            (Rectangle, Head, Shown, Green) = (null, null, [], false);
            return;
        }

        var padding = 2f * ImGui.GetStyle().WindowPadding.X;
        var width = Math.Min(room.Z - room.X, Math.Max(Title() + Cells() + padding, _open ? 360f : 320f));
        var most = _open ? Math.Max(bottom, room.W) : room.W;
        // The list can come while a finger is on a button, and the focus of a window ends the press of another one.
        if (_open && !_front && !ImGui.IsAnyItemActive())
        {
            ImGui.SetNextWindowFocus();
            _front = true;
        }
        _front &= _open;
        ImGui.SetNextWindowBgAlpha(1f);
        ImGui.SetNextWindowPos(new Vector2(room.X, room.Y), ImGuiCond.Always);
        ImGui.SetNextWindowSizeConstraints(new Vector2(width, 0f), new Vector2(width, Math.Max(most - room.Y, LeastHeight)));
        if (ImGui.Begin("###CheckList", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var inner = width - padding;
            Counts(state, inner, least, items);
            if (_open && state.Current)
                Lines(state, inner, Math.Max((most - room.Y) * 0.55f, 2f * least), least, actions, items);
            var (at, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
            Rectangle = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
            Head = Rectangle.Value with { W = items[CountsItem].W };
        }

        ImGui.End();
    }

    private string Word(Sign sign) => texts.Get(sign switch { Sign.Good => "gaps.good", Sign.Refused => "gaps.refused", _ => "gaps.not-verified" });

    private float Title() => ImGui.CalcTextSize(texts.Get("gaps.title")).X + 12f;

    // The place of one count: its word, or its sign and two digits.
    private float Cell(Sign sign) => Math.Max(ImGui.CalcTextSize(Word(sign)).X, ImGui.GetTextLineHeight() + 2f + ImGui.CalcTextSize("00").X) + Gap;

    private float Cells() => Enum.GetValues<Sign>().Sum(Cell) - Gap;

    private void Counts(State state, float width, float least, IDictionary<string, Vector4> items)
    {
        var (start, line, list) = (ImGui.GetCursorScreenPos(), ImGui.GetTextLineHeight(), ImGui.GetWindowDrawList());
        // A narrow screen has no title: a word of a count that is cut does not say its state, and one more line hides the part.
        var named = Title() + Cells() <= width;
        var height = Math.Max((3f * line) + 10f, least);
        if (ImGui.InvisibleButton(CountsItem, new Vector2(width, height)))
            (_open, _changed) = (!_open, true);
        items[CountsItem] = new Vector4(start.X, start.Y, start.X + width, start.Y + height);
        var ink = ImGui.GetColorU32(ImGuiCol.Text);
        if (named)
            list.AddText(start, ink, texts.Get("gaps.title"));
        var left = named ? Title() : 0f;
        Spare = width - left - Cells();
        var shown = new List<string>();
        foreach (var sign in Enum.GetValues<Sign>())
        {
            var count = state.Count(sign);
            var number = !state.Current ? "…" : !state.Whole ? "?" : count.ToString(CultureInfo.InvariantCulture);
            var word = Word(sign);
            var at = start + new Vector2(left, 0f);
            left += Cell(sign);
            var colour = sign switch
            {
                Sign.Good when state.Green => Theme.Correct,
                Sign.Refused when state.Current && count > 0 => Theme.Refused,
                Sign.NotVerified when state.Current && (count > 0 || !state.Whole) => ink,
                _ => Theme.Quiet,
            };
            Mark(list, sign, at + new Vector2(0f, 2f), line - 4f, colour);
            list.AddText(at + new Vector2(line + 2f, 0f), colour, number);
            list.AddText(at + new Vector2(0f, line + 2f), colour, word);
            shown.Add($"{number} {word}");
        }

        list.AddText(start + new Vector2(0f, (2f * line) + 8f), Theme.Quiet, texts.Get("gaps.others"));
        (Shown, Green) = (shown, state.Green);
    }

    private void Lines(State state, float width, float most, float least, ICollection<WindowAction> actions, IDictionary<string, Vector4> items)
    {
        var line = ImGui.GetTextLineHeight();
        var wrap = width - line - 22f - ImGui.GetStyle().ScrollbarSize;
        float Height(Row row) => Math.Max(least, ImGui.CalcTextSize(Theme.Lines(row.Text, wrap), false, wrap).Y + 12f);
        var rows = state.Rows.Count == 0 ? [new Row(Sign.NotVerified, texts.Get("gaps.none"), null)] : state.Rows;
        Texts = [.. rows.Select(row => row.Text)];
        var spacing = ImGui.GetStyle().ItemSpacing.Y;
        ImGui.BeginChild("Lines", new Vector2(width, Math.Min(most, rows.Sum(row => Height(row) + spacing))));
        // A finger moves the lines as it moves a page, and then the release opens no line.
        var moved = ImGui.GetIO().MouseDragMaxDistanceSqr[0] > 64f;
        if (moved && ImGui.IsMouseDown(ImGuiMouseButton.Left) && ImGui.IsWindowHovered(ImGuiHoveredFlags.AllowWhenBlockedByActiveItem))
            ImGui.SetScrollY(ImGui.GetScrollY() - ImGui.GetIO().MouseDelta.Y);
        var edge = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        var (low, high) = (ImGui.GetWindowPos().Y, ImGui.GetWindowPos().Y + ImGui.GetWindowSize().Y);
        for (var i = 0; i < rows.Count; i++)
        {
            var (row, at, size) = (rows[i], ImGui.GetCursorScreenPos(), new Vector2(width, Height(rows[i])));
            var next = ImGui.GetCursorPos() + new Vector2(0f, size.Y + spacing);
            if (ImGui.InvisibleButton(Item(i), size) && !moved && row.Action is { } action)
                actions.Add(action);
            if (row.Action is not null && ImGui.IsItemHovered())
                ImGui.GetWindowDrawList().AddRectFilled(at, at + size, ImGui.GetColorU32(ImGuiCol.HeaderHovered), 6f);
            if (at.Y >= low && at.Y + size.Y <= high + 1f)
                items[Item(i)] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
            var colour = row.Sign switch { Sign.Good => Theme.Correct, Sign.Refused => Theme.Refused, _ => Theme.Quiet };
            Mark(ImGui.GetWindowDrawList(), row.Sign, at + new Vector2(6f, 8f), line - 4f, colour);
            ImGui.SetCursorScreenPos(at + new Vector2(line + 12f, 6f));
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + wrap);
            ImGui.TextUnformatted(Theme.Lines(row.Text, wrap));
            ImGui.PopTextWrapPos();
            Spare = Math.Min(Spare, edge - ImGui.GetItemRectMax().X);
            ImGui.SetCursorPos(next);
        }

        ImGui.Dummy(Vector2.Zero);
        ImGui.EndChild();
    }

    private static void Mark(ImDrawListPtr list, Sign sign, Vector2 at, float size, uint colour)
        => Theme.Mark(list, sign switch { Sign.Good => true, Sign.Refused => false, _ => null }, at, size, colour);
}
