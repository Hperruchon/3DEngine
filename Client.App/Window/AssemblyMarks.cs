using System.Numerics;
using ImGuiNET;

namespace Client.App.Ui;

// ADR-0257 (row R51, TASK-0573): the lines of the screws over the view. The switch "Constraints" shows and hides them with the
// marks of the constraints, because both are marks of the assembly.
// ADR-0232 (phase R38a, TASK-0544) and row B2.18 (TASK-0681): the marks of the joints and of the constraints.
// ADR-0802 item 7 (row P0.289, TASK-1604): the first piece of the new window.
internal sealed class AssemblyMarks
{
    private const float ScrewWidth = 1.5f;
    private const float MarkHalf = 6f;
    private const float MarkWidth = 2f;
    private const float OutlineWidth = 1.5f;

    private ConstraintMarks.Picture _constraints = ConstraintMarks.Picture.None;

    // The switch is on at the start, so the marks show as soon as the design has a joint.
    public bool Shown { get; set; } = true;

    // True when the last frame drew the marks of the constraints, for a test.
    internal bool ConstraintsDrawn { get; private set; }

    public void ShowConstraints(ConstraintMarks.Picture? picture) => _constraints = picture ?? ConstraintMarks.Picture.None;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _screwLines = [];

    // The number of lines of screws that the last frame drew, for a test.
    internal int ScrewLinesDrawn { get; private set; }

    // The lines of the outlines of the parts that go one into the other (ADR-0309 item 5).
    private const float CollisionWidth = 2f;

    private IReadOnlyList<(Vector2 A, Vector2 B)> _collisions = [];

    // The number of lines of collisions that the last frame drew, for a test.
    internal int CollisionLinesDrawn { get; private set; }

    public void ShowCollisions(IReadOnlyList<(Vector2 A, Vector2 B)>? lines) => _collisions = lines ?? [];

    public void ShowScrews(IReadOnlyList<(Vector2 A, Vector2 B)>? lines) => _screwLines = lines ?? [];

    // The ink of a screw is the ink of the marks of the constraints: the accent.
    public void Draw()
    {
        (ScrewLinesDrawn, ConstraintsDrawn) = (0, Shown && (_constraints.Marks.Count > 0 || _constraints.Arrows.Count > 0));
        var list = ImGui.GetBackgroundDrawList();
        if (ConstraintsDrawn)
            Constraints(list);
        // A collision is an answer and not a mark, so the switch does not hide it.
        foreach (var (a, b) in _collisions)
            Theme.Cased(list, a, b, Theme.Refused, CollisionWidth);
        CollisionLinesDrawn = _collisions.Count;
        if (!Shown)
            return;
        foreach (var (a, b) in _screwLines)
            Theme.Cased(list, a, b, Theme.Accent, ScrewWidth);
        ScrewLinesDrawn = _screwLines.Count;
    }

    // ADR-0232 item 4: the marks under the ring and the lines, over a casing so that each holds its contrast.
    private void Constraints(ImDrawListPtr list)
    {
        foreach (var (a, b) in _constraints.Outlines)
            Theme.Cased(list, a, b, Theme.Accent, OutlineWidth);
        foreach (var (a, b) in _constraints.Axes)
            Theme.Cased(list, a, b, Theme.Accent, MarkWidth);
        foreach (var mark in _constraints.Marks)
            Symbol(list, mark);
        foreach (var arrow in _constraints.Arrows)
        {
            for (var i = 0; i + 1 < arrow.Path.Count; i++)
                Theme.Cased(list, arrow.Path[i], arrow.Path[i + 1], Theme.Accent, MarkWidth);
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
        list.AddTriangleFilled(to, to - (unit * 8f) + side, to - (unit * 8f) - side, Theme.Accent);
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
                    list.AddRect(c - new Vector2(h), c + new Vector2(h), Theme.Accent, 0f, ImDrawFlags.None, MarkWidth);
                }
                else
                    list.AddRectFilled(c - new Vector2(h), c + new Vector2(h), Theme.Accent);
                break;
            case ConstraintMarks.Symbol.Circle:
                list.AddCircleFilled(c, h + 2f, Theme.Casing);
                if (mark.Hollow)
                    list.AddCircle(c, h, Theme.Accent, 0, MarkWidth);
                else
                    list.AddCircleFilled(c, h, Theme.Accent);
                break;
            // Row S11.3: the outline of a ball with a point at its centre; as placed, the outline and the point are thin.
            case ConstraintMarks.Symbol.Ball:
                list.AddCircleFilled(c, h + 2f, Theme.Casing);
                list.AddCircle(c, h, Theme.Accent, 0, mark.Hollow ? MarkWidth / 2f : MarkWidth);
                list.AddCircleFilled(c, mark.Hollow ? 1.5f : 3f, Theme.Accent);
                break;
            case ConstraintMarks.Symbol.DoubleArrow or ConstraintMarks.Symbol.TurningSlide:
                var (a, b) = (c - (mark.Along * (h + 4f)), c + (mark.Along * (h + 4f)));
                Theme.Cased(list, a, b, Theme.Accent, MarkWidth);
                Head(list, c, b);
                Head(list, c, a);
                if (mark.Symbol == ConstraintMarks.Symbol.TurningSlide)
                {
                    list.AddCircle(c, h - 1f, Theme.Casing, 0, MarkWidth + 2f);
                    list.AddCircle(c, h - 1f, Theme.Accent, 0, MarkWidth);
                }

                if (!mark.Hollow)
                    list.AddCircleFilled(c, 3f, Theme.Accent);
                break;
            default:
                var (u, v) = (mark.Along * h, mark.Across * h);
                var corners = new[] { c - u - v, c + u - v, c + u + v, c - u + v };
                if (!mark.Hollow)
                    list.AddConvexPolyFilled(ref corners[0], corners.Length, Theme.Accent);
                for (var i = 0; i < 4; i++)
                    Theme.Cased(list, corners[i], corners[(i + 1) % 4], Theme.Accent, MarkWidth);
                break;
        }
    }
}
