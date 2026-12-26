using System.Numerics;
using Client.Core.Numeric;
using Client.Core.Sketching;
using Design.Contracts.Sketch;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.12 (TASK-0678, screens.md 2.2): the sketch in the hand. Its tools are in the bar (SpaceTools). This piece gives their commands, and
// the list « Contrainte »: the kinds that fit the selection, and a row for each constraint of the sketch. With no sketch in the hand on
// a computer it lists the sketches that can open again.
internal sealed class SketchControls(WindowTexts texts)
{
    // What one frame gives. Top is the lowest place of the bars at the top, Right the end of the room on a wide display, and FieldBottom the
    // end of the command field at the top right, or null. Others is true when nothing else holds the place of the list of the sketches.
    internal sealed record SketchFrame(Vector2 Display, Vector4 Inset, float Top, float Right, float? FieldBottom, ImFontPtr Mono, float FontSize, ImFontPtr Title, float TitleSize,
        float Least, string Unit, bool Pad, bool Others);

    public const string Name = "Sketch", MakesItem = "Sketch:makes", DeleteLabel = "Delete", MovePointLabel = "Move point", ValueLabel = "Value";
    public const string OnCurveLabel = "On curve", OnLineLabel = "On line", InsideTangentLabel = "Inside tangent";

    // ADR-0033 item 3, kind 14: the pad of an angle takes degrees, and the client gives the cosine and the sine to the command, so the log
    // holds no angle (determinism rule 2).
    public const string AngleUnit = "°";

    // The kinds of ADR-0033 item 3 in the order of the list: the name of the item of the window, the kind of the command, and the text.
    public static readonly (string Label, string Kind, string Text)[] ConstraintButtons =
    [
        ("Coincident", "coincident", "sketch.coincident"), ("Horizontal", "horizontal", "sketch.horizontal"), ("Vertical", "vertical", "sketch.vertical"),
        ("Distance", "distance", "sketch.distance"), ("Fixed", "fixed", "sketch.fixed"), (OnCurveLabel, "pointOn", "sketch.on-curve"),
        ("Tangent", "tangent", "sketch.tangent"), (InsideTangentLabel, "tangent", "sketch.inside-tangent"), ("Equal", "equal", "sketch.equal"),
        ("Radius", "radius", "sketch.radius"), (OnLineLabel, "pointOn", "sketch.on-line"), ("Midpoint", "midpoint", "sketch.midpoint"),
        ("Parallel", "parallel", "sketch.parallel"), ("Perpendicular", "perpendicular", "sketch.perpendicular"), ("Angle", "angle", "sketch.angle"),
        ("Symmetric", "symmetric", "sketch.symmetric"),
    ];

    // The tools of the sketch, with the command of each one.
    private static readonly (string Command, SketchToolKind Kind)[] Tools =
        [("Rectangle", SketchToolKind.Rectangle), ("Line", SketchToolKind.Line), ("Select", SketchToolKind.Select), ("Circle", SketchToolKind.Circle), ("Arc", SketchToolKind.Arc)];

    // Wide enough for the row of a constraint with its value.
    private const float Width = 480f, Gap = 12f, Edge = 16f;

    // The part of the free height that the list takes on a phone, so the drawing stays in view.
    private const float PhonePart = 0.45f;

    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings;

    private SketchPanel? _panel;
    private Guid? _sketch;
    private bool _small;
    private bool? _open;
    private float? _height;

    // True after « Percer » with several circles and none chosen: the list says it.
    private bool _whichCircle;

    // The window opens a pad: its action, and true when only the present sketch may take it.
    public Action<NumericPad, Func<double[], WindowAction>, bool> Open { get; set; } = (_, _, _) => { };

    // The rectangle of the window of the sketch in this frame, or null.
    public Vector4? Box { get; private set; }

    // True while a contour is open: the bar of a phone then gives the tools of a contour.
    public bool ChainOpen => _panel is { Active: not null, ChainOpen: true };

    // The tools that are on: the tool in the hand, and « Contrainte » while its list shows.
    public IEnumerable<string> On => _panel is not { Active: not null } panel ? []
        : [.. Tools.Where(tool => tool.Kind == panel.Tool).Select(tool => tool.Command), .. ListOpen && panel.Tool == SketchToolKind.Select ? ["Constraint"] : Array.Empty<string>()];

    // A phone shows the list only when the person asks for it with « Contrainte », and it needs the tool « Choisir un trait ».
    private bool ListOpen => _open ?? !_small;

    // The key of the rectangle of a control of the sketch.
    public static string Item(string name) => $"{Name} {name}";

    public static string EditItem(Guid sketch) => Item($"Edit {sketch:N}");

    public static string ConstraintRowItem(Guid constraint) => $"SketchRow:{constraint:N}";

    // The sketch of this frame, before the commands read it. Another sketch starts with the list as the display has it.
    public void Take(SketchPanel? panel, bool small)
    {
        (_panel, _small) = (panel, small);
        if (_sketch != panel?.Active?.SketchId)
            (_sketch, _open, _height, _whichCircle) = (panel?.Active?.SketchId, null, null, false);
        if (panel is { Selection.Count: > 0 } || panel?.Tool != SketchToolKind.Select)
            _whichCircle = false;
    }

    // The name of a sketch, or its place when it has none.
    public string Title(SketchInfo sketch) => sketch.Name
        ?? (Datums.Find(sketch.DatumId) is { } plane ? WindowTexts.Say("sketch.on-plane", plane.Name) : texts.Get("sketch.on-face"));

    // ADR-0035 item 8: if the solver satisfies each constraint, and the number of free degrees.
    public static string State(SketchInfo sketch) => sketch.Solved ? WindowTexts.Say("sketch.solved", sketch.Freedom) : WindowTexts.Say("sketch.not-solved");

    // The commands of the sketch in the hand. The key of each one has its place in SpaceTools. NextPoint opens the pad of the next point.
    public IEnumerable<(string Name, Action Run)> Commands(ICollection<WindowAction> actions, string unit, Action<bool> nextPoint)
    {
        if (_panel is not { Active: { } sketch } panel)
            yield break;
        foreach (var (command, kind) in Tools)
            yield return (command, () => actions.Add(new SketchToolAction(kind)));
        yield return ("Finish", () => actions.Add(new FinishSketchAction()));
        yield return ("Next point", () =>
        {
            // The point belongs to a contour, so the tool in the hand becomes « Ligne ».
            if (panel.Tool != SketchToolKind.Line)
                actions.Add(new SketchToolAction(SketchToolKind.Line));
            nextPoint(panel.ChainOpen);
        });
        if (panel.ChainOpen)
        {
            yield return ("End line", () => actions.Add(new EndChainAction()));
            yield return ("Close contour", () => actions.Add(new CloseChainAction()));
        }

        yield return ("Constraint", () => Constrain(panel, actions));
        yield return ("Extrude", () => Extrude("10", unit));
        // A circle on a face of a part becomes a hole. A circle on a plane of the origin has no part.
        if (sketch.Circles.Count > 0 && Datums.Find(sketch.DatumId) is null)
            yield return ("Drill circle", () => Drill(sketch, panel, actions));
    }

    // ADR-0036 item 9: the pad of one signed distance along the normal of the plane, also with a start that the command field gives.
    public void Extrude(string start, string unit)
        => Open(new NumericPad(texts.Get("tool.extrude"), unit, new PadField(texts.Get("sketch.distance"), start)), values => new ExtrudeAction(values[0]), true);

    private void Constrain(SketchPanel panel, ICollection<WindowAction> actions)
    {
        var shut = ListOpen && panel.Tool == SketchToolKind.Select;
        _open = !shut;
        if (panel.Tool != SketchToolKind.Select)
            actions.Add(new SketchToolAction(SketchToolKind.Select));
    }

    private void Drill(SketchInfo sketch, SketchPanel panel, ICollection<WindowAction> actions)
    {
        var chosen = sketch.Circles.Where(circle => panel.Selection.Contains(circle.Id)).ToList();
        if ((chosen.Count > 0 ? chosen : sketch.Circles) is [{ } only])
        {
            actions.Add(new DrillCircleAction(only.Id));
            return;
        }

        actions.Add(new SketchToolAction(SketchToolKind.Select));
        (_open, _whichCircle) = (true, true);
    }

    // The window of the sketch in the hand, or the list of the sketches.
    public void Draw(SketchFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        Box = null;
        if (_panel is not { } panel)
            return;
        if (panel.Active is { } sketch)
        {
            var shown = ListOpen && (!_small || (panel.Tool == SketchToolKind.Select && !frame.Pad));
            if (shown || panel.Message is not null)
                Active(frame, panel, sketch, shown, items, actions);
        }
        else if (panel.Live.Count > 0 && frame.Others && !frame.Pad)
        {
            Live(frame, panel.Live, items, actions);
        }
    }

    // The sketches that can open again, at the right under the command field. On a phone the list starts folded, because it covers the part.
    private void Live(SketchFrame frame, IReadOnlyCollection<SketchInfo> live, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        var top = frame.FieldBottom is { } field ? field + 8f : Edge + frame.Inset.Y;
        ImGui.SetNextWindowPos(new Vector2(frame.Display.X - Edge - frame.Inset.Z, top), ImGuiCond.Always, new Vector2(1f, 0f));
        var width = Math.Min(Width, Math.Max(frame.Display.X - (2 * Edge) - frame.Inset.X - frame.Inset.Z, 160f));
        var room = Math.Max(frame.Display.Y - top - Edge - frame.Inset.W, 0f);
        ImGui.SetNextWindowSizeConstraints(Vector2.Zero, new Vector2(width, room));
        ImGui.SetNextWindowSize(new Vector2(width, Math.Min(Math.Clamp(frame.Display.Y - 32f, 200f, 700f), room)), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowCollapsed(_small, ImGuiCond.FirstUseEver);
        if (ImGui.Begin($"{texts.Get("sketch.list")}###{Name}", ImGuiWindowFlags.NoMove))
        {
            foreach (var one in live)
            {
                var label = WindowTexts.Say("sketch.open", Title(one));
                if (ImGui.Button($"{Theme.Fit(label, ImGui.GetContentRegionAvail().X - 24f)}##{one.SketchId}", new Vector2(0f, frame.Least)))
                    actions.Add(new EditSketchAction(one.SketchId));
                items[EditItem(one.SketchId)] = Last();
            }
        }

        End();
    }

    // The window of the sketch in the hand, at the left under the top bar. Its height is its content of the last frame. When the list is shut it
    // holds only the refusal of the last command.
    private void Active(SketchFrame frame, SketchPanel panel, SketchInfo sketch, bool shown, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        ImGui.SetNextWindowPos(new Vector2(Edge + frame.Inset.X, frame.Top), ImGuiCond.Always);
        var width = Math.Min(Width, Math.Max(frame.Display.X - (2 * Edge) - frame.Inset.X - frame.Inset.Z, 160f));
        if (frame.Display.X >= frame.Display.Y)
            width = Math.Min(width, Math.Max(frame.Right - Edge - frame.Inset.X, 160f));
        var room = Math.Max(frame.Display.Y - frame.Top - Edge - frame.Inset.W, 0f);
        if (_small)
            room *= PhonePart;
        ImGui.SetNextWindowSizeConstraints(Vector2.Zero, new Vector2(width, room));
        ImGui.SetNextWindowSize(new Vector2(width, Math.Min(_height ?? room, room)), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0f);
        ImGui.PushStyleColor(ImGuiCol.ScrollbarBg, 0u);
        var open = ImGui.Begin($"###Active{Name}", Flags);
        ImGui.PopStyleColor();
        ImGui.PopStyleVar();
        if (open)
        {
            if (shown)
                Rows(frame, panel, sketch, items, actions);
            else if (panel.Message is { } message)
                Theme.Refusal(message);
            _height = ImGui.GetCursorPosY() + ImGui.GetStyle().WindowPadding.Y;
        }

        End();
    }

    private void End()
    {
        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        Box = new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y);
        ImGui.End();
    }

    private static Vector4 Last()
    {
        var (from, to) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        return new Vector4(from.X, from.Y, to.X, to.Y);
    }

    // The text of a row of a constraint at its left and at its right: "C3 distance P1 P2" and "60.000 mm", or "C1 horizontal
    // L1" and "r 0". An angle shows degrees; a constraint with no value shows its residual.
    internal (string Left, string Right) ConstraintRow(SketchInfo sketch, SketchConstraintInfo constraint, IReadOnlyDictionary<Guid, string> names, string unit)
    {
        var parts = string.Join(" ", constraint.Items.Select(item => names.TryGetValue(item, out var name) ? name : "?"));
        var name = constraint switch
        {
            { Kind: "pointOn" } => constraint.Items.Any(item => sketch.Lines.Any(line => line.Id == item)) ? OnLineLabel : OnCurveLabel,
            { Kind: "tangent", Values: [< 0] } => InsideTangentLabel,
            _ => null,
        };
        var said = constraint.Kind;
        foreach (var (label, kind, key) in ConstraintButtons)
        {
            if (name is null ? kind != constraint.Kind : label != name)
                continue;
            said = texts.Get(key).ToLowerInvariant();
            break;
        }

        var left = $"{names.GetValueOrDefault(constraint.Id, "C")} {said} {parts}";
        var right = constraint switch
        {
            { Kind: "angle", Values.Count: 2 } => $"{EdgeValues.Exact(Math.Atan2(constraint.Values[1], constraint.Values[0]) * 180 / Math.PI)} {AngleUnit}",
            { Kind: "tangent" } or { Values.Count: 0 } => $"r {SketchText.Short(constraint.Residual ?? 0)}",
            { Values.Count: 1 } => $"{EdgeValues.Exact(constraint.Values[0])} {unit}",
            _ => string.Join(" ; ", constraint.Values.Select(EdgeValues.Exact)) + $" {unit}",
        };
        return (left, WindowTexts.Number(right));
    }

    private void Rows(SketchFrame frame, SketchPanel panel, SketchInfo sketch, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        // The name and the state of the sketch on one line, the name in the font of a title, drawn a second time 1
        // pixel to the right, and the state in green or in red. A name with no room beside its state has the state under it.
        var list = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var title = Title(sketch);
        var titleWidth = frame.Title.CalcTextSizeA(frame.TitleSize, float.MaxValue, 0f, title).X;
        var state = State(sketch);
        var beside = titleWidth + Gap + ImGui.CalcTextSize(state).X <= ImGui.GetContentRegionAvail().X;
        ImGui.Dummy(new Vector2(titleWidth, frame.TitleSize));
        list.AddText(frame.Title, frame.TitleSize, start, ImGui.GetColorU32(ImGuiCol.Text), title);
        list.AddText(frame.Title, frame.TitleSize, start + new Vector2(1f, 0f), ImGui.GetColorU32(ImGuiCol.Text), title);
        if (beside)
        {
            ImGui.SameLine(0f, Gap);
            ImGui.SetCursorPosY(ImGui.GetCursorPosY() + frame.TitleSize - ImGui.GetTextLineHeight() - 2f);
        }

        ImGui.PushStyleColor(ImGuiCol.Text, sketch.Solved ? Theme.Correct : Theme.Wrong);
        ImGui.TextUnformatted(state);
        ImGui.PopStyleColor();

        // What the person must choose, for « Contrainte » and for « Percer ».
        if (_whichCircle)
            ImGui.TextWrapped(texts.Get("sketch.choose-circle"));
        else if (panel.Tool == SketchToolKind.Select && panel.Selection.Count == 0)
            ImGui.TextWrapped(texts.Get("sketch.choose"));
        SelectionButtons(frame, sketch, panel.Selection, items, actions);
        if (panel.Message is { } message)
            Theme.Refusal(message);

        // The rows are the constraints only, as the render, each with its value or its
        // residual at the right in the mono font, and a line under each; a tap on a row selects the constraint, as before. A
        // point, a line and a curve are selected on the sketch with the tool Select.
        var names = SketchText.Labels(sketch);
        var colours = ImGui.GetStyle().Colors;
        var separator = ImGui.GetColorU32(colours[(int)ImGuiCol.Separator]);
        var pad = (frame.Least - ImGui.GetTextLineHeight()) / 2f;
        foreach (var constraint in sketch.Constraints)
        {
            var (left, right) = ConstraintRow(sketch, constraint, names, frame.Unit);
            var selected = panel.Selection.Contains(constraint.Id);
            if (ImGui.Selectable($"##row{constraint.Id}", selected, ImGuiSelectableFlags.None, new Vector2(0f, frame.Least)))
                actions.Add(new ToggleSketchItemAction(constraint.Id));
            var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            list.AddText(new Vector2(min.X, min.Y + pad), ImGui.GetColorU32(ImGuiCol.Text), left);
            var width = frame.Mono.CalcTextSizeA(frame.FontSize, float.MaxValue, 0f, right).X;
            list.AddText(frame.Mono, frame.FontSize, new Vector2(max.X - width, min.Y + pad), ImGui.GetColorU32(constraint.Values.Count == 0 || constraint.Kind == "tangent" ? ImGuiCol.TextDisabled : ImGuiCol.Text), right);
            list.AddLine(new Vector2(min.X, max.Y), max, separator, 1f);
            items[ConstraintRowItem(constraint.Id)] = Last();
            items[Item(names.GetValueOrDefault(constraint.Id, "C"))] = Last();
        }

        // The row "Makes" with the bodies that the sketch makes, in the accent; a tap ends the sketch and
        // selects the body.
        var makes = texts.Get("sketch.makes");
        foreach (var made in panel.Makes ?? [])
        {
            if (ImGui.Selectable($"##makes{made.Id}", false, ImGuiSelectableFlags.None, new Vector2(0f, frame.Least)))
            {
                actions.Add(new FinishSketchAction());
                actions.Add(new SelectBodyAction(made.Id));
            }

            var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
            list.AddText(new Vector2(min.X, min.Y + pad), ImGui.GetColorU32(ImGuiCol.TextDisabled), makes);
            var name = Theme.Fit(made.Text, max.X - min.X - ImGui.CalcTextSize(makes).X - Gap);
            list.AddText(new Vector2(max.X - ImGui.CalcTextSize(name).X, min.Y + pad), Theme.Accent, name);
            list.AddLine(new Vector2(min.X, max.Y), max, separator, 1f);
            items[MakesItem] = Last();
        }
    }

    // Each kind of constraint that fits the selection, with what its button does: the action of
    // the constraint, or the pad of its value.
    private List<(string Label, string Text, Action Press)> FittingConstraints(SketchInfo sketch, IReadOnlyList<Guid> selection, string unit, ICollection<WindowAction> actions)
    {
        var list = new List<(string Label, string Text, Action Press)>();
        if (selection.Count == 0)
            return list;

        var points = sketch.Points.ToDictionary(point => point.Id);
        var lines = sketch.Lines.Select(line => line.Id).ToHashSet();
        var curves = sketch.Circles.Select(circle => circle.Id).Concat(sketch.Arcs.Select(arc => arc.Id)).ToHashSet();
        int Order(Guid item) => points.ContainsKey(item) ? 0 : lines.Contains(item) ? 1 : curves.Contains(item) ? 2 : 3;
        Guid[] items = [.. selection.OrderBy(Order)];
        var shape = string.Concat(items.Select(item => Order(item) switch { 0 => "P", 1 => "L", 2 => "A", _ => "C" }));
        var origin = selection.Contains(sketch.SketchId);

        foreach (var (label, kind, key) in ConstraintButtons)
        {
            var fits = (kind, shape) switch
            {
                ("coincident", "PP") => true,
                ("horizontal" or "vertical", "L") => true,
                ("distance", "PP" or "PL" or "L") => true,
                ("fixed", "P") => !origin,
                // Finding V59 of the codebase review of 2026-10-31 (TASK-0133): the engine refuses a point
                // that defines the curve and a line with an end at the centre (SketchConstraints.Refusal).
                ("pointOn", "PA") => label == OnCurveLabel && !CurvePoints(sketch, items[1]).Contains(items[0]),
                ("tangent", "LA") => label != InsideTangentLabel && !IsEnd(sketch, CurvePoints(sketch, items[1])[0], items[0]),
                ("tangent", "AA") => true,
                ("equal", "AA" or "LL") => true,
                ("radius", "A") => true,
                // The kinds of K2c on lines: a point of pointOn and of midpoint is not an end of its
                // line, as the engine requires (SketchConstraints.Refusal). Symmetric takes two points
                // that are not ends of the line, since the selection holds three items (K2g, TASK-0127).
                ("pointOn", "PL") => label == OnLineLabel && !IsEnd(sketch, items[0], items[1]),
                ("midpoint", "PL") => !IsEnd(sketch, items[0], items[1]),
                ("parallel" or "perpendicular" or "angle", "LL") => true,
                ("symmetric", "PPL") => !IsEnd(sketch, items[0], items[2]) && !IsEnd(sketch, items[1], items[2]),
                _ => false,
            };
            if (!fits)
                continue;

            var text = texts.Get(key);
            list.Add((label, text, () =>
            {
                switch (kind)
                {
                    case "distance":
                        var length = SketchText.Distance(sketch, items) ?? 0;
                        Open(new NumericPad(text, unit, new PadField(texts.Get("value.length"), SketchText.Number(length))), values => new AddConstraintAction(kind, items, values), false);
                        break;
                    case "fixed":
                        var at = points[items[0]];
                        Open(new NumericPad(text, unit, new("x", SketchText.Number(at.X)), new("y", SketchText.Number(at.Y))), values => new AddConstraintAction(kind, items, values), false);
                        break;
                    case "radius":
                        var radius = SketchText.Radius(sketch, items[0]) ?? 0;
                        Open(new NumericPad(text, unit, new PadField(texts.Get("value.radius"), SketchText.Number(radius))), values => new AddConstraintAction(kind, items, values), false);
                        break;
                    case "angle":
                        var degrees = SketchText.Angle(sketch, items[0], items[1]) ?? 0;
                        Open(new NumericPad(text, AngleUnit, new PadField(texts.Get("sketch.angle"), SketchText.Number(degrees))), values => new AddConstraintAction(kind, items, CosineAndSine(values[0])), false);
                        break;
                    case "tangent" when shape == "AA":
                        actions.Add(new AddConstraintAction(kind, items, [label == InsideTangentLabel ? -1 : 1]));
                        break;
                    default:
                        actions.Add(new AddConstraintAction(kind, items, []));
                        break;
                }
            }));
        }

        return list;
    }

    // ADR-0034 item 8: the buttons of the kinds that fit the selection, Move point, Value and
    // Delete. A kind with a value opens the pad with the current value. The items of a constraint
    // go in the order of its kind: the points first.
    private void SelectionButtons(SketchFrame frame, SketchInfo sketch, IReadOnlyList<Guid> selection, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        if (selection.Count == 0)
            return;

        var points = sketch.Points.ToDictionary(point => point.Id);
        var lines = sketch.Lines.Select(line => line.Id).ToHashSet();
        var curves = sketch.Circles.Select(circle => circle.Id).Concat(sketch.Arcs.Select(arc => arc.Id)).ToHashSet();
        var constraint = selection.Count == 1 ? sketch.Constraints.FirstOrDefault(item => item.Id == selection[0]) : null;
        // The points first, then the lines, then the curves (A), as the kinds take their items.
        int Order(Guid item) => points.ContainsKey(item) ? 0 : lines.Contains(item) ? 1 : curves.Contains(item) ? 2 : 3;
        Guid[] chosen = [.. selection.OrderBy(Order)];
        var shape = string.Concat(chosen.Select(item => Order(item) switch { 0 => "P", 1 => "L", 2 => "A", _ => "C" }));

        // Finding V43 of the codebase review of 2026-10-29: the origin O of the frame has the
        // identifier of its sketch, and the engine refuses to move it or to delete it (ADR-0033
        // item 2). A selection with O gives no Fixed, Move point or Delete.
        var origin = selection.Contains(sketch.SketchId);

        // The right edge of the content, left of the scroll bar.
        var right = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X;
        var first = true;
        void Flow(string label, string text, Action press)
        {
            // A button goes on the line of the last one when it fits in the window.
            var width = ImGui.CalcTextSize(text).X + 2 * ImGui.GetStyle().FramePadding.X;
            if (!first && ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X + width <= right)
                ImGui.SameLine();
            first = false;
            if (ImGui.Button($"{text}##{label}", new Vector2(Math.Max(width, frame.Least), frame.Least)))
                press();
            items[Item(label)] = Last();
        }

        foreach (var (label, text, press) in FittingConstraints(sketch, selection, frame.Unit, actions))
            Flow(label, text, press);

        if (shape == "P" && !origin)
        {
            var point = points[chosen[0]];
            Flow(MovePointLabel, texts.Get("sketch.move-point"), () => Open(
                new NumericPad(texts.Get("sketch.move-point"), frame.Unit, new("x", SketchText.Number(point.X)), new("y", SketchText.Number(point.Y))),
                values => new MoveSketchPointAction(point.Id, values[0], values[1]),
                false));
        }

        // Finding V56 of the codebase review of 2026-10-31 (TASK-0133): the Value pad of an angle showed
        // its cosine and its sine in millimetres. It takes degrees, as the pad of Angle does. A tangent of
        // two curves has the value 1 or −1, which Tangent and Inside tangent give, so it has no Value.
        if (constraint is { Kind: "angle", Values.Count: 2 })
        {
            var degrees = Math.Atan2(constraint.Values[1], constraint.Values[0]) * 180 / Math.PI;
            Flow(ValueLabel, texts.Get("value.value"), () => Open(
                new NumericPad(texts.Get("value.value"), AngleUnit, new PadField(texts.Get("sketch.angle"), SketchText.Number(degrees))),
                values => new SetConstraintValueAction(constraint.Id, CosineAndSine(values[0])),
                false));
        }
        else if (constraint is { Values.Count: > 0 } && constraint.Kind != "tangent")
        {
            string[] names = constraint.Values.Count == 1 ? [texts.Get("value.length")] : ["x", "y"];
            Flow(ValueLabel, texts.Get("value.value"), () => Open(
                new NumericPad(texts.Get("value.value"), frame.Unit, [.. constraint.Values.Select((value, index) => new PadField(names[index], SketchText.Number(value)))]),
                values => new SetConstraintValueAction(constraint.Id, values),
                false));
        }

        if (!origin)
            Flow(DeleteLabel, texts.Get("sketch.delete"), () => actions.Add(new DeleteSketchItemsAction([.. selection])));
    }

    // The centre of a curve first, then the start and the end of an arc.
    private static Guid[] CurvePoints(SketchInfo sketch, Guid curve)
        => sketch.Circles.FirstOrDefault(circle => circle.Id == curve) is { } circle
            ? [circle.Center]
            : sketch.Arcs.FirstOrDefault(arc => arc.Id == curve) is { } arc ? [arc.Center, arc.Start, arc.End] : [Guid.Empty];

    private static bool IsEnd(SketchInfo sketch, Guid point, Guid line)
        => sketch.Lines.FirstOrDefault(item => item.Id == line) is { } found && (found.Start == point || found.End == point);

    // The cosine and the sine of an angle in degrees. A multiple of 90 degrees gives exact numbers, so
    // an angle of 90 records (0, 1) and not (6.1e-17, 1).
    internal static double[] CosineAndSine(double degrees)
    {
        var turn = degrees % 360;
        if (turn < 0)
            turn += 360;
        return turn switch
        {
            0 => [1, 0],
            90 => [0, 1],
            180 => [-1, 0],
            270 => [0, -1],
            // Finding V60 (TASK-0133): the turn, not the degrees, so 1e20 gives the angle of its turn; a
            // value that is not finite gives NaN, which the engine refuses.
            _ => [Math.Cos(turn * Math.PI / 180), Math.Sin(turn * Math.PI / 180)],
        };
    }
}
