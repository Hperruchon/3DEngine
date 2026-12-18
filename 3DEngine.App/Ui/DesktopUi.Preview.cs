using System.Globalization;
using System.Numerics;
using Engine.Core.Preview;
using ImGuiNET;

namespace ThreeDEngine.Desktop.Ui;

// ADR-0187 items 4 and 6 (phase R25, TASK-0462): the preview of the shown proposal on a landscape display of at least 1024 by
// 600 (desktop first): a panel at the lower right, above the status line, with the switch "Before, After, Both", the table
// "measure, before, after" of the volume of each body that the proposal adds or changes, the state of the solver after the
// commands for each sketch that it adds or changes, and the checks that change state. The panel is a state of the client
// (ADR-0007): the switch sends nothing to the engine. A portrait display, a small window and the sheet page show no panel,
// and the scene then draws the preview in the mode Both. The amber is the colour of a proposal (DimensionColour).
internal sealed unsafe partial class DesktopUi
{
    public const string PreviewWindowName = "Preview";
    public const string PreviewTitleText = "Preview of the proposal";
    public const string PreviewUpdatingText = "updating";
    public const string PreviewTitleItem = "Preview:title";

    // ADR-0188 item 6 (phase P16, TASK-0463): the note of an accept that applied nothing because the result changed.
    public const string PreviewChangedItem = "Preview:changed";
    public const string PreviewChangedText = "The result changed: check it";

    // ADR-0218 item 2 (phase R43, TASK-0527): what the preview never checks, in the header of the panel under the title. The
    // line does not change, so it is not on Accept.
    public const string PreviewNeverItem = "Preview:never";
    public const string PreviewNeverText = "Never checked: strength, supports, the order of assembly";

    // ADR-0218 item 3: the word on each body that the proposal removes, in the mode Both.
    public const string PreviewGoesText = "goes";

    public static string PreviewGoesItem(Guid body) => $"Preview:goes:{body}";

    // ADR-0218 item 3: the middle of the top edge of the box on the screen of each body that the proposal removes, which the host
    // gives before each frame.
    private IReadOnlyList<(Guid Body, Vector2 At)> _going = [];

    public void ShowGoing(IReadOnlyList<(Guid Body, Vector2 At)>? going) => _going = going ?? [];

    // Item 6: the least display that shows the panel, and the most rows of each part of the panel.
    internal static readonly Vector2 PreviewLeast = new(1024f, 600f);
    public const int PreviewRows = 4;

    public static string PreviewSwitchItem(PreviewMode mode) => $"Preview:switch:{mode}";

    // Item 4: the word of each mode on the switch, in the order of the switch.
    internal static readonly (PreviewMode Mode, string Label)[] PreviewModes =
        [(PreviewMode.Before, "Before"), (PreviewMode.After, "After"), (PreviewMode.Both, "Both")];

    // The preview of this frame from the host, the mode of the switch, the proposal of the mode, and true when this frame
    // showed the panel.
    private PreviewCard? _preview;
    private PreviewMode _previewMode = PreviewMode.Both;
    private Guid? _previewProposal;
    private bool _previewShown;
    private readonly Dictionary<string, string> _previewTexts = new(StringComparer.Ordinal);

    // The text of each line of the panel of this frame, by its item, for a test.
    internal IReadOnlyDictionary<string, string> PreviewTexts => _previewTexts;

    // The rectangle of the panel of this frame, or null.
    internal Vector4? PreviewRectangle { get; private set; }

    // Item 4: the mode that the scene draws: the mode of the switch while the panel shows, else Both.
    internal PreviewMode PreviewMode => _previewShown ? _previewMode : PreviewMode.Both;

    // Item 3: the host gives the last preview of the shown proposal before each frame, or null. Another proposal starts in the
    // mode Both.
    public void ShowProposalPreview(PreviewCard? card)
    {
        _preview = card;
        if (card is not null && card.Proposal != _previewProposal)
            (_previewProposal, _previewMode) = (card.Proposal, PreviewMode.Both);
    }

    // Item 6: one line of the panel. A line with Before and After is a row of the table; a line with Quiet is in the colour of
    // a disabled text; a line with Amber is in the amber of a proposal.
    internal sealed record PreviewLine(string Item, string Text, string? Before = null, string? After = null, bool Amber = false, bool Quiet = false);

    // Item 6: the lines of the panel for a preview of the proposal, with the names of the live bodies of the frame.
    internal static IReadOnlyList<PreviewLine> PreviewLinesOf(PreviewCard card, ProposalCard proposal, IReadOnlyList<LiveBody> bodies, string unit)
    {
        ArgumentNullException.ThrowIfNull(card);
        ArgumentNullException.ThrowIfNull(proposal);
        ArgumentNullException.ThrowIfNull(bodies);
        var lines = new List<PreviewLine>();
        // ADR-0188 item 6 (phase P16, TASK-0463): the last accept applied nothing, because the result at the new version of the
        // Document is not the result that the person saw; this is the new result.
        if (card.Held is not null)
            lines.Add(new(PreviewChangedItem, PreviewChangedText, Amber: true));
        if (card.Error is { } error)
        {
            lines.Add(new("Preview:failed", "The preview failed", Amber: true));
            lines.Add(new("Preview:failed:code", error, Quiet: true));
            return lines;
        }

        // ADR-0188 item 7: the accept applies nothing when a command stops, so the preview says where.
        if (card.FailedIndex is { } failed)
            lines.Add(new("Preview:stop", $"Stops at command {failed + 1} of {proposal.Commands.Count}{(card.FailedCode is { } code ? $" ({code})" : string.Empty)}", Amber: true));

        string Name(Guid id) => card.BodyName(id) ?? (bodies.FirstOrDefault(body => body.Id == id) is { } live ? live.Name ?? live.ShownKind : id.ToString()[..8]);

        // The table "measure, before, after" (ADR-0187 item 6): the volume of each body that the commands add or change.
        if (card.Measures.Count == 0)
            lines.Add(new("Preview:measure:none", "No body changes", Quiet: true));
        else
        {
            lines.Add(new("Preview:header", "Measure", "Before", "After", Quiet: true));
            foreach (var (measure, index) in card.Measures.Take(PreviewRows).Select((measure, index) => (measure, index)))
            {
                var before = measure.Before is null ? "new" : Volume(measure.Before);
                var after = Volume(measure.After);
                lines.Add(new($"Preview:measure:{index}", Name(measure.BodyId), before, after, Amber: before != after));
                // ADR-0247 item 3 (phase R45, TASK-0560): the size of the body on its own line under its row, because three numbers
                // do not fit a column; a size that changes gives the size before it and an arrow.
                if (measure.After.Box is { } box)
                {
                    var (sizeBefore, sizeAfter) = (measure.Before?.Box is { } old ? Size(old) : null, Size(box));
                    lines.Add(new($"Preview:size:{index}", sizeBefore is null || sizeBefore == sizeAfter ? $"Size {sizeAfter}" : $"Size {sizeBefore} {Arrow} {sizeAfter}",
                        Amber: sizeBefore is not null && sizeBefore != sizeAfter));
                }
            }

            if (card.Measures.Count > PreviewRows)
                lines.Add(new("Preview:measure:more", $"and {card.Measures.Count - PreviewRows} more", Quiet: true));
            // The atlas of the fonts has no glyph for a cube sign, so the unit is in words.
            lines.Add(new("Preview:unit", $"Measure: volume in cubic {unit}, size in {unit}", Quiet: true));
        }

        if (card.Bodies is { Removed.Count: > 0 } removed)
            lines.Add(new("Preview:removed", removed.Removed.Count == 1 ? "1 body goes" : $"{removed.Removed.Count} bodies go", Quiet: true));

        // ADR-0246 item 6 (phase P25, TASK-0559): each dependant of a removal, in amber, as it becomes unresolved.
        if (card.Dependants.Count > 0)
        {
            lines.Add(new("Preview:unresolved", BecomeUnresolvedText, Quiet: true));
            foreach (var (dependant, index) in card.Dependants.Take(PreviewRows).Select((dependant, index) => (dependant, index)))
                lines.Add(new($"Preview:unresolved:{index}", DependantTexts.Of(dependant), Amber: true));
            if (card.Dependants.Count > PreviewRows)
                lines.Add(new("Preview:unresolved:more", $"and {card.Dependants.Count - PreviewRows} more", Quiet: true));
        }

        // ADR-0249 item 4 (phase K31, TASK-0564, the answer Q4 A of 2026-12-17): each joint whose limits change, in amber, as a
        // change of limits moves no body and the table of the measures does not show it.
        if (card.Limits.Count > 0)
        {
            lines.Add(new("Preview:limits", "Limits that change", Quiet: true));
            foreach (var (change, index) in card.Limits.Take(PreviewRows).Select((change, index) => (change, index)))
            {
                // The limits before go on a quiet line of their own under the row, as the size of a body, so the panel does not
                // cut them.
                var (now, was) = LimitText(change, Name(change.ChildBodyId), unit);
                lines.Add(new($"Preview:limits:{index}", now, Amber: true));
                lines.Add(new($"Preview:limits:{index}:was", was, Quiet: true));
            }

            if (card.Limits.Count > PreviewRows)
                lines.Add(new("Preview:limits:more", $"and {card.Limits.Count - PreviewRows} more", Quiet: true));
        }

        // The state of the solver after the commands (ADR-0187 item 6), as the gap G12 of the render: "solved, 2 free".
        if (card.Sketches.Count > 0)
        {
            lines.Add(new("Preview:solver", "Solver after", Quiet: true));
            foreach (var (sketch, index) in card.Sketches.Take(PreviewRows).Select((sketch, index) => (sketch, index)))
            {
                var name = card.SketchNames.TryGetValue(sketch.SketchId, out var known) ? known : "New sketch";
                var after = sketch.After;
                var residual = after.State == SketchStates.Over && after.Residual is { } value ? $", residual {Number(value)}" : string.Empty;
                lines.Add(new($"Preview:solver:{index}", $"{name}: {after.State}, {after.Freedom} free{residual}", Amber: after.State == SketchStates.Over));
            }

            if (card.Sketches.Count > PreviewRows)
                lines.Add(new("Preview:solver:more", $"and {card.Sketches.Count - PreviewRows} more", Quiet: true));
        }

        // The checks that change state (ADR-0187 item 6). A body that does not exist counts as apart.
        if (card.Checks.Count > 0)
        {
            lines.Add(new("Preview:checks", "Checks that change", Quiet: true));
            foreach (var (pair, index) in card.Checks.Take(PreviewRows).Select((pair, index) => (pair, index)))
            {
                var (before, after) = (pair.Before?.State ?? PairStates.Apart, pair.After?.State ?? PairStates.Apart);
                lines.Add(new($"Preview:check:{index}", $"{Name(pair.BodyIdA)} · {Name(pair.BodyIdB)}: {before} {Arrow} {after}",
                    Amber: after is PairStates.Overlapping or PairStates.Limit or PairStates.Refused));
            }

            if (card.Checks.Count > PreviewRows)
                lines.Add(new("Preview:checks:more", $"and {card.Checks.Count - PreviewRows} more", Quiet: true));
        }

        // Item 2: a shape above the bound of the triangles is not drawn.
        if (card.ShapesLeftOut > 0)
            lines.Add(new("Preview:left-out", card.ShapesLeftOut == 1 ? "1 body is too large to draw" : $"{card.ShapesLeftOut} bodies are too large to draw", Quiet: true));
        return lines;
    }

    // A volume with groups of three digits, "320 000 000", or "no value" when the query refused the body.
    private static string Volume(BodyMeasure measure) => measure.Mass is { } mass ? Number(mass.Volume) : "no value";

    // ADR-0247 item 3: the size of a box along x, y and z, each to at most two decimals with no group of digits, so "1164 x 394 x 18"
    // is not read as more numbers. The atlas of the fonts has no multiplication sign, so the sign is the letter x.
    internal static string Size(Engine.Contracts.Geometry.Aabb box)
    {
        static string Plain(double value) => Math.Round(value, 2, MidpointRounding.AwayFromZero).ToString("0.##", CultureInfo.InvariantCulture);
        return $"{Plain(box.MaxX - box.MinX)} x {Plain(box.MaxY - box.MinY)} x {Plain(box.MaxZ - box.MinZ)}";
    }

    // A number with groups of three digits: with no decimal from 100, so the column of a table stays narrow, and with at most two
    // decimals below 100. Presentation (ADR-0007): the preview keeps the value to the double.
    internal static string Number(double value)
        => Math.Round(value, Math.Abs(value) >= 100 ? 0 : 2, MidpointRounding.AwayFromZero).ToString("#,0.##", CultureInfo.InvariantCulture).Replace(',', ' ');

    // ADR-0249 item 4: the two lines of one change of limits, with the name of the child of the joint, for example "Joint Hip 1:
    // -40° to 40°" and "was none". The turns of a pivot are in degrees and the distances of a slider in the unit of the Document.
    internal static (string Now, string Was) LimitText(LimitChange change, string child, string unit)
    {
        ArgumentNullException.ThrowIfNull(change);
        string Range(Engine.Contracts.Joints.JointLimits? limits) => limits is null
            ? "none"
            : change.Kind == Engine.Contracts.Joints.JointRecord.Pivot
                ? $"{TurnHandle.Text(limits.Lower)} to {TurnHandle.Text(limits.Upper)}"
                : $"{Number(limits.Lower.Distance)} to {Number(limits.Upper.Distance)} {unit}";
        return ($"Joint {child}: {(change.After is null ? "no limits" : Range(change.After))}", $"was {Range(change.Before)}");
    }

    // Item 6: the least width of the panel.
    internal const float PreviewLeastWidth = 300f;

    // The state of the panel at the start of a frame: no panel until PreviewPanel shows one.
    private void BeginPreview()
    {
        _previewShown = false;
        PreviewRectangle = null;
        _previewTexts.Clear();
    }

    // Items 4 and 6: the panel of this frame, after the proposal.
    private void PreviewPanel(Vector2 displaySize, IReadOnlyList<LiveBody> bodies)
    {
        if (_proposals.Count == 0 || _preview is not { } card || card.Proposal != _proposals[0].Id || _portrait || PageOpen
            || displaySize.X < PreviewLeast.X || displaySize.Y < PreviewLeast.Y)
            return;

        var lines = PreviewLinesOf(card, _proposals[0], bodies, _unit).ToList();
        const float pad = 12f;
        const float size = ProposalTextSize;
        const float step = size + 6f;
        var width = CommandLineWidth(displaySize);
        var right = displaySize.X - 16f - _inset.Z;
        var bottom = (_items.TryGetValue(StatusLabel, out var status) ? status.Y : displaySize.Y - 16f - _inset.W - AnchorSize) - 6f;
        // ADR-0188 item 9 (phase P16, TASK-0463): the line of the outcome of an accept or a reject draws first in the frame, above
        // the status line; the panel then ends 6 pixels above that line, so the two never lie on each other. An accept whose
        // result changed keeps the proposal open, so its line and the panel show together.
        if (_proposalOutcome is not null && _items.TryGetValue(ProposalOutcomeItem, out var outcome))
            bottom = Math.Min(bottom, (_proposalUndo && _items.TryGetValue(ProposalUndoItem, out var undo) ? Math.Min(outcome.Y, undo.Y) : outcome.Y) - 6f);
        // The panel starts at least 8 pixels under the top bar and the command line, so the lines that do not fit go,
        // and the last line says how many.
        var least = 16f + _inset.Y + Math.Max(TopBarHeight, ImGui.GetFrameHeight()) + 8f;
        // ADR-0218 item 2 (TASK-0527): the lines of what the preview never checks, wrapped at its spaces to the width of the
        // panel, under the title. When the panel gets narrower beside a tool of the ring, the lines wrap again at the new width,
        // and the panel grows up by each added line.
        var never = Wrapped(ImGui.GetFont(), size, PreviewNeverText, width - (2f * pad));
        var fixedHeight = pad + ((1 + never.Count) * step) + LeastControlHeight + 8f + pad;
        var room = Math.Max(1, (int)((bottom - least - fixedHeight) / step));
        if (lines.Count > room)
            lines = [.. lines.Take(room - 1), new PreviewLine("Preview:more", $"and {lines.Count - room + 1} more lines", Quiet: true)];
        var height = fixedHeight + (lines.Count * step);
        var top = bottom - height;
        // Item 6: the panel ends left of each target of a tool of the ring at its height when the room right of the targets holds
        // the least width; else it keeps its width and covers them, as the arc of a proposal keeps its place.
        var beside = (_ringTargets?.Values ?? Enumerable.Empty<Vector4>()).Where(target => target.Y < bottom && top < target.W && target.Z > right - width).ToList();
        if (beside.Count > 0 && right - (beside.Max(target => target.Z) + 8f) >= PreviewLeastWidth)
            width = right - (beside.Max(target => target.Z) + 8f);
        var left = right - width;
        var narrower = Wrapped(ImGui.GetFont(), size, PreviewNeverText, width - (2f * pad));
        if (narrower.Count > never.Count)
            (top, height) = (top - ((narrower.Count - never.Count) * step), height + ((narrower.Count - never.Count) * step));
        never = narrower;

        ImGui.SetNextWindowPos(new Vector2(left, top), ImGuiCond.Always, Vector2.Zero);
        ImGui.SetNextWindowSize(new Vector2(width, height), ImGuiCond.Always);
        const ImGuiWindowFlags flags = ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings
            | ImGuiWindowFlags.NoFocusOnAppearing | ImGuiWindowFlags.NoScrollWithMouse;
        if (ImGui.Begin($"{PreviewWindowName}###ProposalPreview", flags))
        {
            _previewShown = true;
            var list = ImGui.GetWindowDrawList();
            var font = ImGui.GetFont();
            var colours = ImGui.GetStyle().Colors;
            var (text, quiet) = (ImGui.GetColorU32(colours[(int)ImGuiCol.Text]), ImGui.GetColorU32(colours[(int)ImGuiCol.TextDisabled]));
            var inner = width - (2f * pad);
            var y = top + pad;

            void Put(string item, string shown, Vector2 at, uint colour)
            {
                ArrowText(list, font, size, at, colour, shown);
                _items[item] = new Vector4(at.X, at.Y, at.X + ArrowTextWidth(font, size, shown), at.Y + size);
                _previewTexts[item] = shown;
            }

            string FitTo(string shown, float room) => FitWith(font, size, shown, room);

            // The title, with "updating" while a later version waits for its preview.
            Put(PreviewTitleItem, FitTo(card.Current ? PreviewTitleText : $"{PreviewTitleText} · {PreviewUpdatingText}", inner), new Vector2(left + pad, y), DimensionColour);
            y += step;
            for (var line = 0; line < never.Count; line++)
            {
                Put(line == 0 ? PreviewNeverItem : $"{PreviewNeverItem}:{line}", FitTo(never[line], inner), new Vector2(left + pad, y), quiet);
                y += step;
            }

            // Item 4: the switch, three segments of the height of a target (ADR-0027 item 6); the mode in use has the amber.
            var segment = inner / PreviewModes.Length;
            for (var i = 0; i < PreviewModes.Length; i++)
            {
                var (mode, label) = PreviewModes[i];
                var min = new Vector2(left + pad + (i * segment), y);
                var max = min + new Vector2(segment, LeastControlHeight);
                ImGui.SetCursorScreenPos(min);
                if (ImGui.InvisibleButton(PreviewSwitchItem(mode), max - min))
                    _previewMode = mode;
                Item(PreviewSwitchItem(mode));
                var inUse = mode == _previewMode;
                if (inUse)
                    list.AddRectFilled(min, max, Faded(DimensionColour, 0.25f), 6f);
                else if (ImGui.IsItemHovered())
                    list.AddRectFilled(min, max, ImGui.GetColorU32(colours[(int)ImGuiCol.ButtonHovered]), 6f);
                list.AddRect(min, max, inUse ? DimensionColour : ImGui.GetColorU32(colours[(int)ImGuiCol.Border]), 6f, ImDrawFlags.None, inUse ? 2f : Theme.OutlineWidth);
                var labelSize = font.CalcTextSizeA(size, float.MaxValue, 0f, label);
                list.AddText(font, size, (min + max - labelSize) / 2f, inUse ? DimensionColour : text, label);
                _previewTexts[PreviewSwitchItem(mode)] = label;
            }

            y += LeastControlHeight + 8f;

            // Item 6: the lines; a row of the table has three columns, the values at the right of their column.
            var (nameEnd, beforeEnd) = (left + pad + (inner * 0.42f), left + pad + (inner * 0.71f));
            foreach (var line in lines)
            {
                var colour = line.Quiet ? quiet : line.Amber && line.After is null ? DimensionColour : text;
                if (line.After is { } after)
                {
                    Put(line.Item, FitTo(line.Text, nameEnd - (left + pad) - 6f), new Vector2(left + pad, y), colour);
                    foreach (var (cell, end, key) in new[] { (line.Before ?? string.Empty, beforeEnd, ":before"), (after, left + pad + inner, ":after") })
                    {
                        var shown = FitTo(cell, (inner * 0.29f) - 6f);
                        var cellColour = line.Quiet ? quiet : key == ":after" && line.Amber ? DimensionColour : text;
                        Put(line.Item + key, shown, new Vector2(end - ArrowTextWidth(font, size, shown), y), cellColour);
                    }
                }
                else
                    Put(line.Item, FitTo(line.Text, inner), new Vector2(left + pad, y), colour);

                y += step;
            }

            AddPanelRectangle();
            PreviewRectangle = _panels[^1];
        }

        ImGui.End();
    }

    // ADR-0218 item 2: a text in lines that each fit the width, cut at its spaces; a word wider than the width is a line alone.
    internal static List<string> Wrapped(ImFontPtr font, float size, string text, float width)
    {
        var (lines, line) = (new List<string>(), string.Empty);
        foreach (var word in text.Split(' '))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length == 0 || font.CalcTextSizeA(size, float.MaxValue, 0f, longer).X <= width)
            {
                line = longer;
                continue;
            }

            lines.Add(line);
            line = word;
        }

        lines.Add(line);
        return lines;
    }

    // ADR-0218 item 3 (phase R43, TASK-0527): in the mode Both, the word "goes" over each body that the proposal removes, 6 pixels
    // above the middle of the top edge of its box on the screen, so the word does not hide the outline, in the grey of a disabled
    // text on a plate of the colour of the windows. The scene draws the outline (SceneRenderer); the words follow the mode of
    // this frame, so the words and the outline show together. No word on the sheet page, which replaces the scene.
    private void GoingWords()
    {
        if (_proposals.Count == 0 || _preview is not { Bodies.Removed: { Count: > 0 } removed } card || card.Proposal != _proposals[0].Id
            || PreviewMode != PreviewMode.Both || PageOpen)
            return;
        var list = ImGui.GetBackgroundDrawList();
        var colours = ImGui.GetStyle().Colors;
        var size = ImGui.CalcTextSize(PreviewGoesText);
        // ADR-0260 item 1 (phase P0.224, TASK-0576): the texts and the controls of the proposal are obstacles. A word whose plate
        // meets one goes up, to end 6 pixels above the highest obstacle that it meets, until it meets none. A word that then
        // passes the top of the display goes 6 pixels under the lowest obstacle in place of that. Register entry R-0102.
        var obstacles = _items.Where(entry => entry.Key.StartsWith("Proposal:", StringComparison.Ordinal)).Select(entry => entry.Value).ToList();
        foreach (var (body, at) in _going)
        {
            if (!removed.Any(record => record.Handle.Id == body))
                continue;
            var corner = new Vector2(at.X - (size.X / 2f), at.Y - 6f - size.Y);
            corner.Y = FreeHeight(corner, size, obstacles);
            list.AddRectFilled(corner - new Vector2(6f, 2f), corner + size + new Vector2(6f, 2f), ImGui.GetColorU32(colours[(int)ImGuiCol.WindowBg] with { W = 0.8f }), 6f);
            list.AddText(corner, ImGui.GetColorU32(colours[(int)ImGuiCol.TextDisabled]), PreviewGoesText);
            _items[PreviewGoesItem(body)] = new Vector4(corner.X, corner.Y, corner.X + size.X, corner.Y + size.Y);
            _previewTexts[PreviewGoesItem(body)] = PreviewGoesText;
        }
    }

    // ADR-0260 item 1: the top of a word with its plate of 6 by 2 pixels that meets no obstacle, from its first place up, or under
    // the obstacles when no place above them is in the display.
    internal static float FreeHeight(Vector2 corner, Vector2 size, IReadOnlyList<Vector4> obstacles)
    {
        static bool Meets(Vector4 a, Vector4 b) => a.X < b.Z && b.X < a.Z && a.Y < b.W && b.Y < a.W;
        Vector4 Plate(float y) => new(corner.X - 6f, y - 2f, corner.X + size.X + 6f, y + size.Y + 2f);
        var y = corner.Y;
        for (var i = 0; i <= obstacles.Count; i++)
        {
            var met = obstacles.Where(obstacle => Meets(Plate(y), obstacle)).ToList();
            if (met.Count == 0)
                return y;
            y = met.Min(obstacle => obstacle.Y) - 6f - size.Y - 2f;
            if (y - 2f < 0f)
                break;
        }

        y = corner.Y;
        for (var i = 0; i <= obstacles.Count; i++)
        {
            var met = obstacles.Where(obstacle => Meets(Plate(y), obstacle)).ToList();
            if (met.Count == 0)
                return y;
            y = met.Max(obstacle => obstacle.W) + 6f + 2f;
        }

        return y;
    }
}
