using System.Numerics;
using Client.Core.Numeric;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.12 (TASK-0678): the sizes of the selected part, or of the sketch in hand, on their edges. A press and a release on one label open the pad of its size. The label is pending while that pad is open, or while a proposal changes its size.
internal sealed class SizeLabels(WindowTexts texts)
{
    // What the labels of one frame need. Room is the part of the window that no bar takes. Covers are the places where a
    // label must not go. Proposed holds the values of the shown proposal.
    internal sealed record SizeFrame(Vector4 Room, ImFontPtr Font, float FontSize, float Least, IReadOnlyList<EdgeValues.Value>? Values, bool Pad,
        IReadOnlyList<ProposedValue?>? Proposed, IReadOnlyList<Vector4> Covers, Func<Vector2, bool> Free, bool Sketching, string Unit);

    // The smallest side of the touch zone of a label on a computer. The caller gives the side of a phone.
    public const float Least = 44f;

    // The padding of the text in a pill, the length of an extension line past the dimension line, and its gap to the edge.
    public static readonly Vector2 Padding = new(10f, 5f);
    public const float Past = 6f, Gap = 4f;

    // The step of the search of a free place, and how far it goes from the part and along the edge.
    private const float Step = 12f;
    private const int StepsOut = 12, StepsAlong = 16;

    private List<(EdgeValues.Value Value, Vector4 Zone, Vector4 Pill)> _labels = [];
    private HashSet<string> _proposed = new(StringComparer.Ordinal);
    private List<(string Key, Vector2 From, Vector2 To, Vector4 Pill)> _lines = [];

    // The key of the size whose pad is open.
    public string? Pending { get; set; }

    // The host says if a visible part is under a point.
    public Func<double, double, bool>? OnPart { get; set; }

    // The window opens a pad: its action, and if it belongs to the sketch in hand.
    public Action<NumericPad, Func<double[], WindowAction>, bool> Open { get; set; } = (_, _, _) => { };

    public IReadOnlyList<EdgeValues.Value> Values => [.. _labels.Select(label => label.Value)];

    // The touch zones of the last frame.
    public IReadOnlyList<Vector4> Places => [.. _labels.Select(label => label.Zone)];

    // The key, the text and the pending style of each label, for a test.
    internal IReadOnlyList<(string Key, string Text, bool Pending)> Shown => [.. _labels.Select(label => (label.Value.Key, label.Value.Text, IsPending(label.Value.Key)))];

    // The dimension line and the drawn pill of each size with an edge, for a test: the two ends of the line, or the point and the pill of a radius.
    internal IReadOnlyList<(string Key, Vector2 From, Vector2 To, Vector4 Pill)> Lines => _lines;

    // The text of the name of a value of the scene, in the language file.
    public static string ValueKey(string name) => name switch
    {
        "Width" => "value.width",
        "Depth" => "value.depth",
        "Height" => "value.height",
        "Length" or "Distance" => "value.length",
        "Radius" => "value.radius",
        "Not fixed" => "value.not-fixed",
        _ => "value.value",
    };

    // The name of a value in the rows of the details. A label with no text in the language file is a name of the drawing, as "L1".
    public string RowName(EdgeValues.Value value) => value.Label switch
    {
        "Reference" => texts.Get("value.reference"),
        "Value" => texts.Get("value.value"),
        var label => ValueKey(label) is var key && key != "value.value" ? texts.Get(key) : label,
    };

    // The word of a key of the pad: a figure or a sign is its own word.
    public string KeyWord(string key) => key switch
    {
        "Apply" => texts.Get("pad.apply"),
        "Cancel" => texts.Get("pad.cancel"),
        "Clear" => texts.Get("pad.clear"),
        "Delete" => texts.Get("pad.delete"),
        "Next" => texts.Get("pad.next"),
        _ => key,
    };

    // The pad of a size. A number that the person typed starts it, else the size now.
    public void Use(EdgeValues.Value value, string? typed, bool sketching, string unit, ICollection<WindowAction> actions)
    {
        // A size that the design computes, and a length that nothing fixes, have no pad.
        if (value.Reference || value.Free)
            return;
        if (value.Constraint is { } constraint && (sketching || value.Sketch is not null))
        {
            var name = texts.Get(ValueKey(value.Label));
            Open(new NumericPad(name, unit, new PadField(name, typed ?? SketchText.Number(value.Number))),
                numbers => sketching ? new SetConstraintValueAction(constraint, numbers) : new SetBodyValueAction(value.Sketch!.Value, constraint, numbers[0]), sketching);
            Pending = value.Key;
        }
        else if (typed is not null)
            Distance(value.Body, typed, unit);
        else
            actions.Add(new EditDistanceAction(value.Body));
    }

    public void Distance(Guid body, string start, string unit)
    {
        Open(new NumericPad(texts.Get("tool.set-distance"), unit, new PadField(texts.Get("value.length"), start)), values => new SetDistanceAction(body, values[0]), false);
        Pending = EdgeValues.DistanceKey(body);
    }

    public void Hide() => _labels = [];

    public bool Covers(double x, double y) => At(new((float)x, (float)y)) is not null;

    // The size under a point. The zone is larger than the drawing: outside the drawing, a face of a part wins (screens.md 2.2, rule 1).
    public EdgeValues.Value? At(Vector2 point)
    {
        static bool Inside(Vector4 box, Vector2 at) => at.X >= box.X && at.X < box.Z && at.Y >= box.Y && at.Y < box.W;
        if (_labels.FirstOrDefault(label => Inside(label.Pill, point)).Value is { } drawn)
            return drawn;
        return _labels.FirstOrDefault(label => Inside(label.Zone, point)).Value is { } near && OnPart?.Invoke(point.X, point.Y) != true ? near : null;
    }

    // Draws the labels on the background list, and opens the pad of the size that the person pressed.
    public void Draw(SizeFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        (_labels, _lines, _proposed) = ([], [], new(StringComparer.Ordinal));
        if (!frame.Pad)
            Pending = null;
        // No label over the pad of another tool.
        if (frame.Values is not { Count: > 0 } values || (frame.Pad && Pending is null))
            return;

        var proposed = frame.Proposed is { } commands ? ProposedValues.Of(commands) : [];
        foreach (var value in values.Where(value => value.InView))
        {
            // A length that no constraint fixes says so.
            var shown = value.Free ? value with { Text = $"{value.Text} {texts.Get("size.not-fixed")}" } : value;
            if (proposed.FirstOrDefault(change => change.Keys.Contains(value.Key)) is { Number: var number })
            {
                _proposed.Add(value.Key);
                shown = value with { Text = EdgeValues.PendingText(value.Text, number) };
            }

            Add(frame, shown with { Text = WindowTexts.Number(shown.Text) });
        }

        var io = ImGui.GetIO();
        var pressed = !frame.Pad && ImGui.IsMouseReleased(ImGuiMouseButton.Left) && frame.Free(io.MousePos) && At(io.MousePos) is { } released && At(io.MouseClickedPos[0])?.Key == released.Key
            ? released : null;
        foreach (var (value, zone, pill) in _labels)
        {
            Paint(frame, value, new(pill.X, pill.Y), new(pill.Z, pill.W), !ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow) && At(io.MousePos)?.Key == value.Key);
            items[value.Key] = zone;
        }

        if (pressed is not null)
            Use(pressed, null, frame.Sketching, frame.Unit, actions);
    }

    private bool IsPending(string key) => key == Pending || _proposed.Contains(key);

    // A value has the font of a value, JetBrains Mono.
    private static Vector2 TextSize(SizeFrame frame, string text)
    {
        ImGui.PushFont(frame.Font);
        var size = new Vector2(Theme.ArrowTextWidth(frame.Font, frame.FontSize, text), ImGui.CalcTextSize(text).Y);
        ImGui.PopFont();
        return size;
    }

    // The half of the extent of a pill along a unit direction.
    public static float Half(Vector2 pill, Vector2 direction) => ((Math.Abs(direction.X) * pill.X) + (Math.Abs(direction.Y) * pill.Y)) / 2f;

    // The first free place of a label: on its dimension line, then farther from the part, then along its edge. Each of them is outside the
    // part. When the room has none, the label goes to the free place nearest to its own.
    private void Add(SizeFrame frame, EdgeValues.Value value)
    {
        var pill = TextSize(frame, value.Text) + (Padding * 2f);
        var size = Vector2.Max(pill, new(frame.Least));
        Vector4 Box(Vector2 middle) => new(middle.X - (size.X / 2f), middle.Y - (size.Y / 2f), middle.X + (size.X / 2f), middle.Y + (size.Y / 2f));
        var taken = frame.Covers.Concat(_labels.Select(label => label.Zone)).ToList();
        bool Fits(Vector4 box) => box.X >= frame.Room.X && box.Y >= frame.Room.Y && box.Z <= frame.Room.Z && box.W <= frame.Room.W
            && !taken.Any(other => box.X < other.Z && other.X < box.Z && box.Y < other.W && other.Y < box.W);

        Vector4? place = null;
        if (value.Line is { } line)
        {
            var start = EdgeValues.Placed(line) + (line.Normal * Half(pill, line.Normal));
            var along = new Vector2(-line.Normal.Y, line.Normal.X);
            for (var side = 0; side <= 2 * StepsAlong && place is null; side++)
            {
                var shift = along * ((side + 1) / 2 * Step * (side % 2 == 0 ? 1f : -1f));
                for (var step = 0; step <= StepsOut && place is null; step++)
                {
                    if (Box(start + shift + (line.Normal * (step * Step))) is var box && Fits(box))
                        place = box;
                }
            }

            value = value with { At = start };
        }

        // Above and below the part, and beside it, from the nearest place.
        if (place is null && value.Around is { } part)
        {
            var spots = new List<Vector4>();
            for (var away = 0; away <= StepsOut; away++)
            {
                var (up, down, left, right) = (part.Y - (pill.Y / 2f) - (away * Step), part.W + (pill.Y / 2f) + (away * Step), part.X - (pill.X / 2f) - (away * Step), part.Z + (pill.X / 2f) + (away * Step));
                for (var x = frame.Room.X + (size.X / 2f); x <= frame.Room.Z - (size.X / 2f); x += Step)
                    spots.AddRange([Box(new(x, up)), Box(new(x, down))]);
                for (var y = frame.Room.Y + (size.Y / 2f); y <= frame.Room.W - (size.Y / 2f); y += Step)
                    spots.AddRange([Box(new(left, y)), Box(new(right, y))]);
            }

            var own = Box(value.At);
            place = spots.Where(Fits).OrderBy(box => Vector4.DistanceSquared(box, own)).Cast<Vector4?>().FirstOrDefault();
            // Away from its line, a label has a leader from the middle of its edge.
            if (place is not null && value.Line is { } far)
                value = value with { Line = far with { A = (far.A + far.B) / 2f, B = (far.A + far.B) / 2f } };
        }

        if (place is null)
        {
            var corner = new Vector2(frame.Room.X, frame.Room.Y);
            var label = new DimensionOverlay.Label(value.At - (size / 2f) - corner, value.Text, DimensionOverlay.Mark.Selected);
            var placed = DimensionOverlay.Place([label], _ => size, new Vector2(frame.Room.Z, frame.Room.W) - corner,
                [.. taken.Select(box => new Vector4(box.X - corner.X, box.Y - corner.Y, box.Z - corner.X, box.W - corner.Y))])[0].At + corner;
            place = new(placed.X, placed.Y, placed.X + size.X, placed.Y + size.Y);
        }

        var zone = place.Value;
        var middle = new Vector2(zone.X + zone.Z, zone.Y + zone.W) / 2f;
        _labels.Add((value, zone, new(middle.X - (pill.X / 2f), middle.Y - (pill.Y / 2f), middle.X + (pill.X / 2f), middle.Y + (pill.Y / 2f))));
    }

    private void Paint(SizeFrame frame, EdgeValues.Value value, Vector2 min, Vector2 max, bool hovered)
    {
        var list = ImGui.GetBackgroundDrawList();
        var colours = ImGui.GetStyle().Colors;
        // A length that no constraint fixes is amber with a dashed border.
        var amber = IsPending(value.Key) || value.Free;
        var border = ImGui.GetColorU32(colours[(int)ImGuiCol.Border]);
        var ink = amber ? Theme.Amber : border;
        var middle = (min + max) / 2f;
        var round = (max.Y - min.Y) / 2f;

        // The extension lines from the ends of the edge and the dimension line through the pill. A radius has a leader from its curve.
        if (value.Line is { } line)
        {
            var shift = Vector2.Dot(middle - ((line.A + line.B) / 2f), line.Normal);
            var (from, to) = (line.A + (line.Normal * shift), line.B + (line.Normal * shift));
            if (line.Leader)
            {
                list.AddLine(line.A + (line.Normal * Gap), middle, ink, 1f);
                (from, to) = (line.A, middle);
            }
            else
            {
                list.AddLine(line.A + (line.Normal * Gap), from + (line.Normal * Past), ink, 1f);
                list.AddLine(line.B + (line.Normal * Gap), to + (line.Normal * Past), ink, 1f);
                list.AddLine(from, to, ink, 1f);
                // A label beside its edge keeps its line.
                var nearest = Vector2.DistanceSquared(middle, from) < Vector2.DistanceSquared(middle, to) ? from : to;
                if (Vector2.Dot(middle - from, to - from) is var at && (at < 0f || at > Vector2.DistanceSquared(from, to)))
                    list.AddLine(nearest, middle, ink, 1f);
            }

            _lines.Add((value.Key, from, to, new Vector4(min.X, min.Y, max.X, max.Y)));
        }

        list.AddRectFilled(min, max, Theme.Plate(0.85f), round);
        if (hovered)
            list.AddRectFilled(min, max, ImGui.GetColorU32(colours[(int)ImGuiCol.ButtonHovered]), round);
        if (amber)
            Dashed(list, min, max, Theme.Amber);
        else
            list.AddRect(min, max, border, round, ImDrawFlags.None, 1.5f);
        Theme.ArrowText(list, frame.Font, frame.FontSize, middle - (TextSize(frame, value.Text) / 2f), amber ? Theme.Amber : ImGui.GetColorU32(colours[(int)ImGuiCol.Text]), value.Text);
    }

    // The border of a pending label: dashes of 6 pixels with gaps of 4 pixels.
    public static void Dashed(ImDrawListPtr list, Vector2 min, Vector2 max, uint colour)
    {
        Vector2[] corners = [min, new(max.X, min.Y), max, new(min.X, max.Y)];
        for (var side = 0; side < 4; side++)
        {
            var (a, b) = (corners[side], corners[(side + 1) % 4]);
            var length = Vector2.Distance(a, b);
            for (var at = 0f; at < length; at += 10f)
                list.AddLine(a + ((b - a) * (at / length)), a + ((b - a) * (Math.Min(at + 6f, length) / length)), colour, 2f);
        }
    }
}
