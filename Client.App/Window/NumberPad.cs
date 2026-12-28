using System.Globalization;
using System.Numerics;
using Client.Core.Models;
using Client.Core.Input;
using Client.Core.Numeric;
using Client.Core.Sketching;
using Design.Core.Queries;
using ImGuiNET;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the pad of numbers . It takes the place of the rows while it is open, and its keys fill its
// width.
internal sealed class NumberPad(WindowTexts texts)
{
    // The selection that the open pad names. The pad closes when that selection changes, or a value that it shows.
    internal enum Scope { None, Body, Sketch, Chain, Active }

    // What the frame gives to place the pad: the display, its insets, the top under the bars, the left side of the command field on a
    // wide display, the box of the tools of the sketch, the least height of a control, and the value that a flat view can put on a sheet.
    internal readonly record struct PadFrame(Vector2 Display, Vector4 Inset, float Top, float FieldLeft, Vector4? Sketch, float Least, FlatView? Flat, EdgeValues.Value? OnSheet)
    {
        public bool Portrait => Display.X < Display.Y;

        // The bottom of the command field on a wide display, and the gap under it.
        public float FieldBottom => 16f + Inset.Y + Least + 8f;

        public float Bottom => Display.Y - 16f - Inset.W;
    }

    internal const string SheetKey = "Put on sheet";
    internal const string FormulaKey = "Pad formula";
    private const string Name = "Pad", DeleteKey = "Delete", ClearKey = "Clear", NextKey = "Next", ApplyKey = "Apply", CancelKey = "Cancel";
    private const float WideWidth = 620f, KeyMargin = 2f, LeastScale = 0.66f;

    // The least width of a pad beside another thing, five keys of 52 pixels.
    private const float LeastWidth = (5f * 52f) + (4f * 12f) + (2f * 14f);

    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize
        | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoSavedSettings;

    public static readonly string[][] Keys =
    [
        ["7", "8", "9", "(", ")"],
        ["4", "5", "6", "*", "pi"],
        ["1", "2", "3", "-", "sqrt("],
        ["0", ".", "+", "/", DeleteKey],
        [ClearKey, NextKey, ApplyKey, CancelKey],
    ];

    // The keys on three lines, for a wide display with little height.
    private static readonly string[][] ShortKeys =
    [
        [.. Keys[0], .. Keys[1]],
        [.. Keys[2], .. Keys[3][..^1]],
        [DeleteKey, .. Keys[4]],
    ];

    private readonly Dictionary<Scope, string> _keys = [];
    private Func<double[], WindowAction>? _apply;
    private Action<double[]>? _local;
    private bool _bySketch, _applied, _compact;
    private Scope _scope;
    private string? _key;
    private WindowAction? _sent;
    private Vector4? _box;

    // The open pad, or null.
    public NumericPad? Pad { get; private set; }

    // The unit of the lengths of the document.
    public string Unit { get; set; } = string.Empty;

    // One pad at a time: what closes when this pad opens.
    public Action Opened { get; set; } = () => { };

    // Shows the numbers of the part, where one takes a formula (B17.15).
    public Action Formula { get; set; } = () => { };

    // True when the open pad changes a value of the selected body, which can go on a sheet.
    public bool OfBody => Pad is not null && _scope == Scope.Body;

    // The last frame had a selected body.
    public bool BodySelected => _keys.GetValueOrDefault(Scope.Body, string.Empty).Length > 0;

    // The name of the rectangle of a control of the pad.
    public static string Item(string label) => $"{Name} {label}";

    // A new pad ends the state of the pad before it.
    public void Open(NumericPad pad, Func<double[], WindowAction> apply, Scope scope = Scope.None)
    {
        Opened();
        (Pad, _apply, _local, _applied, _bySketch, _scope, _key) = (pad, apply, null, false, scope is Scope.Sketch or Scope.Chain or Scope.Active, scope, scope == Scope.None ? null : _keys.GetValueOrDefault(scope, string.Empty));
    }

    // A pad that changes only the state of the window. It closes at its apply and sends nothing.
    public void OpenLocal(NumericPad pad, Action<double[]> apply)
    {
        Open(pad, _ => throw new InvalidOperationException("A local pad gives no action."));
        _local = apply;
    }

    // The next point of a chain, an offset from the last point while a chain is open, else a position.
    public void OpenNextPoint(bool chainOpen)
    {
        var (a, b) = chainOpen ? (texts.Get("pad.step-x"), texts.Get("pad.step-y")) : ("x", "y");
        Open(new NumericPad(texts.Get("tool.next-point"), Unit, new(a, "0"), new(b, "0")), values => new NextPointAction(values[0], values[1]), Scope.Chain);
        // The key comes from the state that names the fields: the host opens the pad again in the frame of an apply, before this pad
        // sees the new chain.
        _key = ChainKey(_keys.GetValueOrDefault(Scope.Active, string.Empty), SketchToolKind.Line, chainOpen);
    }

    // The size of the box, the cylinder, the cone or the sphere. A round one shows its diameter, and the action sends half of it.
    public void OpenSize(Guid feature, string kind, IReadOnlyDictionary<string, double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        PadField Field(string key, double value) => new(texts.Get(key), SketchText.Number(value));
        if (kind == PartSizes.Box)
            Open(new NumericPad(texts.Get("tool.set-size"), Unit, Field("value.width", values["sizeX"]), Field("value.depth", values["sizeY"]), Field("value.height", values["sizeZ"])),
                entered => new SetBoxSizeAction(feature, entered[0], entered[1], entered[2]), Scope.Body);
        else if (kind == PartSizes.Cylinder)
            Open(new NumericPad(texts.Get("tool.set-size"), Unit, Field("value.diameter", 2 * values["radius"]), Field("value.height", values["height"])),
                entered => new SetCylinderSizeAction(feature, entered[0] / 2, entered[1]), Scope.Body);
        else if (kind == PartSizes.Cone)
            Open(new NumericPad(texts.Get("tool.set-size"), Unit, Field("value.diameter", 2 * values["radius"]), Field("value.height", values["height"])),
                entered => new SetConeSizeAction(feature, entered[0] / 2, entered[1]), Scope.Body);
        else if (kind == PartSizes.Sphere)
            Open(new NumericPad(texts.Get("tool.set-size"), Unit, Field("value.diameter", 2 * values["radius"])),
                entered => new SetSphereSizeAction(feature, entered[0] / 2), Scope.Body);
    }

    // The result of the command of an apply. Null closes the pad, and a refusal stays in the pad.
    public void End(string? refusal)
    {
        _applied = false;
        if (refusal is null)
            Close();
        else
            Pad?.Fail(refusal);
    }

    public void Close() => (Pad, _apply, _local, _scope, _key, _applied, _box) = (null, null, null, Scope.None, null, false, null);

    // Findings V32, V40, V41 and V46: the keys of the selection of this frame. A pad whose selection or shown value changed closes, and
    // an apply of this frame, which read the old numbers, goes away (V47).
    public void Follow(IReadOnlyList<LiveBody> bodies, Guid? selection, SketchPanel? sketch, ICollection<WindowAction> actions)
    {
        var active = sketch?.Active?.SketchId.ToString() ?? string.Empty;
        _keys[Scope.Body] = selection is { } id && bodies.Any(body => body.Id == id) ? id.ToString() : string.Empty;
        _keys[Scope.Sketch] = sketch?.Active is { } shown ? active + ":" + string.Join(",", sketch.Selection.Order()) + ":" + ShownValues(shown, sketch.Selection) : string.Empty;
        _keys[Scope.Active] = active;
        _keys[Scope.Chain] = sketch?.Active is null ? string.Empty : ChainKey(active, sketch.Tool, sketch.ChainOpen);
        if (Pad is not null && _key is not null && _keys.GetValueOrDefault(_scope) != _key)
        {
            if (_sent is { } stale)
                actions.Remove(stale);
            Close();
        }

        _sent = null;
    }

    private static string ChainKey(string active, SketchToolKind tool, bool chainOpen) => $"{active}:{tool}:{chainOpen}";

    // The positions and the values that a pad of the selection shows, in the order of the selection.
    private static string ShownValues(SketchInfo sketch, IReadOnlyCollection<Guid> selection)
    {
        var values = new List<string>();
        foreach (var id in selection.Order())
        {
            if (sketch.Points.FirstOrDefault(point => point.Id == id) is { } point)
                values.Add(Exact(point.X) + " " + Exact(point.Y));
            else if (sketch.Lines.FirstOrDefault(line => line.Id == id) is { } line)
                values.AddRange(sketch.Points.Where(p => p.Id == line.Start || p.Id == line.End).Select(p => Exact(p.X) + " " + Exact(p.Y)));
            else if (sketch.Constraints.FirstOrDefault(constraint => constraint.Id == id) is { } constraint)
                values.Add(string.Join(" ", constraint.Values.Select(Exact)));
        }
        return string.Join(";", values);

        static string Exact(double value) => value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);
    }

    // A key or a text of the frame while the pad is open.
    public void Take(InputSample sample, ICollection<WindowAction> actions)
    {
        if (Pad is not { } pad)
            return;
        if (sample is TextSample text)
            pad.Append(text.Text);
        else if (sample is KeySample { Down: true } key && key.Key switch { InputKey.Backspace => DeleteKey, InputKey.Tab => NextKey, InputKey.Enter => ApplyKey, InputKey.Escape => CancelKey, _ => null } is { } name)
            Press(pad, name, actions);
    }

    // Row B2.17: a press outside the pad applies a typed number and does nothing else. A wrong number stays with its reason. True takes the
    // press. While an apply waits for its answer, or with no typed number, the press goes on.
    public bool TakesPress(double x, double y, ICollection<WindowAction> actions)
    {
        if (Pad is not { Changed: true } pad || _applied || _box is not { } box || Theme.Within(box, x, y))
            return false;
        Apply(pad, actions);
        return true;
    }

    // A button of the pad: an edit, an apply, a cancel, or the text of the key.
    private void Press(NumericPad pad, string key, ICollection<WindowAction> actions)
    {
        switch (key)
        {
            case DeleteKey: pad.Delete(); break;
            case ClearKey: pad.Clear(); break;
            case NextKey: pad.Next(); break;
            case ApplyKey: Apply(pad, actions); break;
            case CancelKey: Close(); break;
            default: pad.Append(key); break;
        }
    }

    // The numbers go to the host, and the pad stays open until End. A second apply before End does nothing (V34).
    private void Apply(NumericPad pad, ICollection<WindowAction> actions)
    {
        if (_applied || pad.Apply() is not { } values)
            return;
        if (_local is { } local)
        {
            local(values);
            Close();
        }
        else if (_apply is { } apply)
        {
            _sent = apply(values);
            actions.Add(_sent);
            _applied = true;
        }
    }

    private string WordOf(string key) => key switch
    {
        ApplyKey => texts.Get("pad.apply"),
        CancelKey => texts.Get("pad.cancel"),
        ClearKey => texts.Get("pad.clear"),
        DeleteKey => texts.Get("pad.delete"),
        NextKey => texts.Get("pad.next"),
        "pi" => texts.Get("pad.pi"),
        "sqrt(" => texts.Get("pad.root"),
        _ => key[0].ToString(),
    };

    // The pad has a fixed place under the bars. It gives its rectangle, or null when it is closed.
    public Vector4? Draw(PadFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        if (Pad is not { } pad)
            return null;
        // A pad with no room for its lines has its fields on one line, and three long lines of keys on a wide display.
        var place = Place(frame, compact: false);
        _compact = place.Top + Need(pad, frame, Keys.Length, place.Width, false) > frame.Bottom;
        if (_compact)
            place = Place(frame, compact: true);
        var rows = _compact && !frame.Portrait ? ShortKeys : Keys;
        ImGui.SetNextWindowPos(new Vector2(place.Left, place.Top), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new Vector2(place.Width, Math.Max(Math.Min(Need(pad, frame, rows.Length, place.Width, _compact), frame.Bottom - place.Top), frame.Least)), ImGuiCond.Always);
        if (ImGui.Begin("###" + Name, Flags))
        {
            Fields(pad, frame, items, actions);
            var preview = pad.Preview;
            var value = preview.IsValue ? $"= {preview.Value.ToString("G15", CultureInfo.InvariantCulture)} {pad.Unit}" : pad.Changed && !(pad.Fields[pad.Active] is { MayBeEmpty: true, Text: "" }) ? preview.Error! : string.Empty;
            ImGui.TextUnformatted(_compact ? $"{pad.Title}   {value}" : value);
            if (pad.Message is { } message)
                ImGui.TextWrapped(message.Replace("%", "%%"));
            ImGui.Separator();
            var avail = ImGui.GetContentRegionAvail().X;
            var gap = ImGui.GetStyle().ItemSpacing.X;
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(KeyMargin, ImGui.GetStyle().FramePadding.Y));
            foreach (var row in rows)
            {
                var key = MathF.Floor((avail - ((row.Length - 1) * gap)) / row.Length);
                for (var column = 0; column < row.Length; column++)
                {
                    if (column > 0)
                        ImGui.SameLine();
                    // A text wider than its key is smaller, to the least scale at least.
                    var word = WordOf(row[column]);
                    ImGui.SetWindowFontScale(Math.Clamp((key - (2f * KeyMargin)) / Math.Max(ImGui.CalcTextSize(word).X, 1f), LeastScale, 1f));
                    if (ImGui.Button(word, new Vector2(key, frame.Least)))
                        Press(pad, row[column], actions);
                    ImGui.SetWindowFontScale(1f);
                    Mark(items, row[column]);
                }
            }

            ImGui.PopStyleVar();
        }

        var (position, size) = (ImGui.GetWindowPos(), ImGui.GetWindowSize());
        ImGui.End();
        // A key of this frame can close the pad.
        var box = new Vector4(position.X, position.Y, position.X + size.X, position.Y + size.Y);
        _box = Pad is null ? null : box;
        return box;
    }

    // A tap on a row selects its field. "Put on sheet" is under the fields, or beside them in a compact pad.
    private void Fields(NumericPad pad, PadFrame frame, IDictionary<string, Vector4> items, ICollection<WindowAction> actions)
    {
        if (!_compact)
            ImGui.TextUnformatted(pad.Title);
        var fields = pad.Fields;
        var columns = fields.Count + (frame.OnSheet is null ? 0 : 1) + (OfBody ? 1 : 0);
        var width = _compact ? MathF.Floor((ImGui.GetContentRegionAvail().X - ((columns - 1) * ImGui.GetStyle().ItemSpacing.X)) / columns) : 0f;
        for (var index = 0; index < fields.Count; index++)
        {
            if (_compact && index > 0)
                ImGui.SameLine();
            if (ImGui.Selectable($"{fields[index].Name} = {fields[index].Text}  {pad.Unit}##field{index}", pad.Active == index, ImGuiSelectableFlags.None, new Vector2(width, frame.Least)))
                pad.Select(index);
            Mark(items, fields[index].Name);
        }

        if (OfBody)
        {
            if (_compact)
                ImGui.SameLine();
            var pressed = ImGui.Button(texts.Get("sizes.formula"), new Vector2(_compact ? width : ImGui.GetContentRegionAvail().X, frame.Least));
            Mark(items, FormulaKey);
            if (pressed)
            {
                Close();
                Formula();
            }
        }

        if (frame is not { OnSheet: { } sheetValue, Flat: { } flat })
            return;
        if (_compact)
            ImGui.SameLine();
        if (ImGui.Button(texts.Get("sheet.put-value"), new Vector2(_compact ? width : ImGui.GetContentRegionAvail().X, frame.Least)))
            actions.Add(new PutOnSheetAction(flat, sheetValue));
        Mark(items, SheetKey);
    }

    private static void Mark(IDictionary<string, Vector4> items, string label)
    {
        var (low, high) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        items[Item(label)] = new Vector4(low.X, low.Y, high.X, high.Y);
    }

    // The pad of a sketch opens beside the tools of the sketch when it has room there, else under them; on a wide display another pad
    // ends left of the command field, or opens under it. A compact pad has the whole width under the field.
    private (float Left, float Top, float Width) Place(PadFrame frame, bool compact)
    {
        var (left, right) = (16f + frame.Inset.X, frame.Display.X - 16f - frame.Inset.Z);
        var top = compact && !frame.Portrait ? Math.Max(frame.Top, frame.FieldBottom) : frame.Top;
        if (_bySketch && frame.Sketch is { } sketch)
            (left, top) = right - (sketch.Z + 16f) >= LeastWidth ? (sketch.Z + 16f, top) : (left, sketch.W + 8f);
        if (frame.Portrait || compact)
            return (left, top, right - left);
        var beside = Math.Min(WideWidth, frame.FieldLeft - 12f - left);
        return beside >= LeastWidth ? (left, top, beside) : (left, Math.Max(top, frame.FieldBottom), right - left);
    }

    // The height of the pad with a number of lines of keys.
    private float Need(NumericPad pad, PadFrame frame, int lines, float width, bool compact)
    {
        var style = ImGui.GetStyle();
        var (gap, row) = (style.ItemSpacing.Y, frame.Least + style.ItemSpacing.Y);
        var text = ImGui.GetTextLineHeight() + gap;
        return (2f * style.WindowPadding.Y) + (compact ? row : text + (pad.Fields.Count * row)) + text
            + (pad.Message is null ? 0f : ImGui.CalcTextSize(pad.Message, false, width - (2f * style.WindowPadding.X)).Y + gap)
            + (compact || frame.OnSheet is null ? 0f : row) + (compact || !OfBody ? 0f : row) + 1f + gap + (lines * row) - gap;
    }
}
