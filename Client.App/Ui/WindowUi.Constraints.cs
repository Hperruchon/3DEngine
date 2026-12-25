using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0232 (phase R38a, TASK-0544): the constraints in the view. The host gives the rows of the tree of the structure view and the
// picture of the marks in each frame; the switch "Constraints" of the views net hides the marks.
internal sealed partial class WindowUi
{
    // Item 5: the switch "Constraints" and its item. A portrait net has it in a fifth row, at the left; a landscape net, whose
    // height is short on a phone, has it in a fifth column, at the right of "Lines".
    public const string ConstraintsLabel = "Constraints";
    public const string ConstraintsItem = "View:Constraints";

    internal static (int Column, int Row) ConstraintsCellOf(Vector2 displaySize)
        => displaySize.X < displaySize.Y ? (0, 4) : (LinesColumn + 1, LinesRow);

    // Item 5: true while the marks show. The switch is on at the start, so the marks show as soon as the Document has a joint;
    // with no joint there is no mark to show.
    private bool _constraintMarks = true;

    internal bool ConstraintMarksOn => _constraintMarks;

    // Item 2: the rows of the tree, or null before the host gives them; then each body is a root with no words.
    private IReadOnlyList<ConstraintRow>? _constraintRows;

    // Item 4: the picture of the marks of the last frame.
    private ConstraintMarks.Picture _constraintPicture = ConstraintMarks.Picture.None;

    // Item 2: the depth and the words of each body row that the last frame drew, in the order of the rows, for a test.
    internal IReadOnlyList<(Guid Body, int Depth, string? Tag)> StructureRows { get; private set; } = [];

    // Item 2: the left end of the name of each body row of the last frame, in the order of the rows, for a test.
    internal IReadOnlyList<float> StructureLefts { get; private set; } = [];

    // Item 4: true when the last frame drew the marks, for a test.
    internal bool ConstraintMarksDrawn { get; private set; }

    public void ShowConstraints(IReadOnlyList<ConstraintRow>? rows, ConstraintMarks.Picture? picture)
    {
        _constraintRows = rows;
        _constraintPicture = picture ?? ConstraintMarks.Picture.None;
    }

    // Item 2: the rows of the structure view in the order of the tree, each with its depth and its words.
    // ADR-0235 item 9 (phase P18, TASK-0547): a row of a group has no body, and its name in Group.
    private IReadOnlyList<(LiveBody? Body, Guid Id, string? Group, int Depth, string? Tag)> TreeRows(IReadOnlyList<LiveBody> bodies)
    {
        if (_constraintRows is not { } rows)
            return [.. bodies.Select(body => ((LiveBody?)body, body.Id, (string?)null, 0, (string?)null))];
        var byId = bodies.ToDictionary(body => body.Id);
        var tree = rows.Where(row => row.Group is not null || byId.ContainsKey(row.Body))
            .Select(row => (row.Group is null ? byId[row.Body] : null, row.Body, row.Group, row.Depth, row.Tag)).ToList();
        // A body of a later frame than the rows goes at the end, as a root.
        tree.AddRange(bodies.Where(body => rows.All(row => row.Body != body.Id)).Select(body => ((LiveBody?)body, body.Id, (string?)null, 0, (string?)null)));
        return tree;
    }

    // ADR-0235 item 9: the text of the row of a group, for the filter and for the tests.
    public static string GroupRowText(string name) => $"{name}  ({ConstraintTree.GroupWords})";

    // Item 5: the switch "Constraints" has the colour of a tool in use while it is on. A tap changes it and closes the net, as a
    // tap on "Lines" does.
    private void ConstraintsCell(Vector2 cell, Vector4 accent, (int Column, int Row) at)
    {
        ImGui.SetCursorPos(new Vector2(at.Column * (cell.X + ViewGap), at.Row * (cell.Y + ViewGap)));
        var on = _constraintMarks;
        if (on)
            ImGui.PushStyleColor(ImGuiCol.Button, accent with { W = 0.3f });
        if (ImGui.Button($"{ConstraintsLabel}##View", cell))
        {
            _constraintMarks = !_constraintMarks;
            _viewsOpen = false;
        }

        if (on)
            ImGui.PopStyleColor();
        Item(ConstraintsItem);
        if (_items.TryGetValue(ConstraintsItem, out var box))
            ImGui.GetWindowDrawList().AddRect(new Vector2(box.X + 1f, box.Y + 1f), new Vector2(box.Z - 1f, box.W - 1f), ImGui.GetColorU32(on ? ImGuiCol.ButtonActive : ImGuiCol.Border), ImGui.GetStyle().FrameRounding, ImDrawFlags.None, Theme.OutlineWidth);
    }

    // The ink of the marks, of their outlines and of the arrows of the free motions.
    internal const uint ConstraintColour = Theme.Accent;
    private const float MarkHalf = 6f;
    private const float MarkWidth = 2f;
    private const float OutlineWidth = 1.5f;

    // Item 4: the marks under the outline of a selected face, the ring and the rows, over a casing so that each holds its contrast.
    private void ConstraintPicture()
    {
        ConstraintMarksDrawn = false;
        var picture = _constraintPicture;
        if (!_constraintMarks || (picture.Marks.Count == 0 && picture.Arrows.Count == 0))
            return;
        ConstraintMarksDrawn = true;
        var list = ImGui.GetBackgroundDrawList();
        foreach (var (a, b) in picture.Outlines)
            Theme.Cased(list, a, b, ConstraintColour, OutlineWidth);
        foreach (var (a, b) in picture.Axes)
            Theme.Cased(list, a, b, ConstraintColour, MarkWidth);
        foreach (var mark in picture.Marks)
            Symbol(list, mark);
        foreach (var arrow in picture.Arrows)
        {
            for (var i = 0; i + 1 < arrow.Path.Count; i++)
                Theme.Cased(list, arrow.Path[i], arrow.Path[i + 1], ConstraintColour, MarkWidth);
            Head(list, arrow.Path[^2], arrow.Path[^1]);
            if (!arrow.Turn)
                Head(list, arrow.Path[1], arrow.Path[0]);
        }
    }

    // The head of an arrow at to, from the direction from → to.
    private static void Head(ImDrawListPtr list, Vector2 from, Vector2 to)
    {
        var along = to - from;
        if (along.LengthSquared() < 1e-6f)
            return;
        var unit = Vector2.Normalize(along);
        var side = new Vector2(-unit.Y, unit.X) * 4f;
        list.AddTriangleFilled(to, to - (unit * 8f) + side, to - (unit * 8f) - side, ConstraintColour);
    }

    // Item 4: the symbol of the kind; a joint as placed has the outline of its symbol only.
    private static void Symbol(ImDrawListPtr list, ConstraintMarks.Mark mark)
    {
        var (c, h) = (mark.At, MarkHalf);
        switch (mark.Symbol)
        {
            case ConstraintMarks.Symbol.Square:
                list.AddRectFilled(c - new Vector2(h + 2f), c + new Vector2(h + 2f), Theme.Casing);
                if (mark.Hollow)
                {
                    list.AddRectFilled(c - new Vector2(h), c + new Vector2(h), Theme.Casing);
                    list.AddRect(c - new Vector2(h), c + new Vector2(h), ConstraintColour, 0f, ImDrawFlags.None, MarkWidth);
                }
                else
                    list.AddRectFilled(c - new Vector2(h), c + new Vector2(h), ConstraintColour);
                break;
            case ConstraintMarks.Symbol.Circle:
                list.AddCircleFilled(c, h + 2f, Theme.Casing);
                if (mark.Hollow)
                    list.AddCircle(c, h, ConstraintColour, 0, MarkWidth);
                else
                    list.AddCircleFilled(c, h, ConstraintColour);
                break;
            case ConstraintMarks.Symbol.DoubleArrow:
                var (a, b) = (c - (mark.Along * (h + 4f)), c + (mark.Along * (h + 4f)));
                Theme.Cased(list, a, b, ConstraintColour, MarkWidth);
                Head(list, c, b);
                Head(list, c, a);
                if (!mark.Hollow)
                    list.AddCircleFilled(c, 3f, ConstraintColour);
                break;
            default:
                var (u, v) = (mark.Along * h, mark.Across * h);
                var corners = new[] { c - u - v, c + u - v, c + u + v, c - u + v };
                if (!mark.Hollow)
                    list.AddConvexPolyFilled(ref corners[0], corners.Length, ConstraintColour);
                for (var i = 0; i < 4; i++)
                    Theme.Cased(list, corners[i], corners[(i + 1) % 4], ConstraintColour, MarkWidth);
                break;
        }
    }
}
