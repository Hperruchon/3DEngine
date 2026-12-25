using System.Numerics;
using ImGuiNET;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;

namespace Client.App.Ui;

// ADR-0098 (the redesign, slice o, TASK-0312): the command line of the render "mix", at the upper right of a landscape
// display. Control and K give it the keys. A text lists the commands of this state whose name holds it; Enter, or a tap,
// runs the first one or the one that the arrows chose, as its button or its segment does. Escape empties it and gives
// the keys back to the scene. A command that needs a number opens its pad (ADR-0032), so each value of the model still
// goes through the pad and its evaluator.
internal sealed unsafe partial class WindowUi
{
    // The item of the field, the item of a listed command, and the text of the empty field.
    public const string CommandItem = "Command";
    // ADR-0108 item 4 (phase R18a, TASK-0332): the text of the render. A typed value is slice S8 (R18h); until then a number
    // finds no command. Until TASK-0332 the text was "Type a command".
    public const string CommandHint = "Type a command or a value";

    // ADR-0108 item 4: the text of a field too narrow for the text of the render, so no letter is cut.
    public const string CommandHintShort = "Type a command";

    // ADR-0108 item 4: the text of the empty field that fits in this width.
    private static string CommandHintFor(float width)
        => (2f * CommandTextLeft) + ImGui.CalcTextSize(CommandHint).X <= width ? CommandHint : CommandHintShort;

    // ADR-0108 item 4: the item of the keys that open the field, and their text. ADR-0150 item 2 (phase P0.154, TASK-0385):
    // macOS shows "Cmd K", because its Command key gives the modifier of the shortcuts (R-0060); the other platforms show
    // "Ctrl K".
    public const string CommandKeyItem = "Command:key";
    public static string CommandKeyText { get; } = CommandKeyTextFor(OperatingSystem.IsMacOS());

    public static string CommandKeyTextFor(bool macOS) => macOS ? "Cmd K" : "Ctrl K";

    // ADR-0108 item 4: the left room of the text of the field, which holds the search mark.
    private const float CommandTextLeft = 34f;

    // ADR-0108 item 4: the search mark at the left of the field, and the keys at its right while it is empty.
    private void CommandMarks(bool empty, string shown)
    {
        var (min, max) = (ImGui.GetItemRectMin(), ImGui.GetItemRectMax());
        var list = ImGui.GetWindowDrawList();
        // The field fills its window, whose clip cuts an outline on its edge; so the outline is 1 pixel inside the field.
        var hovered = ImGui.IsItemHovered() || ImGui.IsItemActive();
        list.AddRect(min + Vector2.One, max - Vector2.One, ImGui.GetColorU32(hovered ? Theme.Vector(0x30EAFFFF) : ImGui.GetStyle().Colors[(int)ImGuiCol.Border]), ((max.Y - min.Y) / 2f) - 1f, ImDrawFlags.None, Theme.OutlineWidth);
        var lens = new Vector2(min.X + 16f, ((min.Y + max.Y) / 2f) - 1.5f);
        list.AddCircle(lens, 5f, Theme.Accent, 0, 1.5f);
        list.AddLine(lens + new Vector2(3.6f, 3.6f), lens + new Vector2(7.5f, 7.5f), Theme.Accent, 1.5f);
        var hint = min.X + CommandTextLeft + ImGui.CalcTextSize(shown).X;
        ImGui.PushFont(_monoFont);
        var size = ImGui.CalcTextSize(CommandKeyText);
        ImGui.PopFont();
        var at = new Vector2(max.X - 18f - size.X, ((min.Y + max.Y) / 2f) - (size.Y / 2f));
        // The keys show on an empty field that has room for them right of the text, so they never cover a letter.
        if (!empty || at.X - 8f < hint)
            return;
        ImGui.PushFont(_monoFont);
        list.AddText(at, ImGui.GetColorU32(ImGui.GetStyle().Colors[(int)ImGuiCol.TextDisabled]), CommandKeyText);
        ImGui.PopFont();
        _items[CommandKeyItem] = new Vector4(at.X, at.Y, at.X + size.X, at.Y + size.Y);
    }

    public static string CommandListItem(string name) => $"Command:{name}";

    // Item 2: the width of the field, and the count of commands that the list shows at most. ADR-0108 item 4 (phase R18a,
    // TASK-0332): 400 pixels, so the search mark, the text of the render and "Ctrl K" fit in the font of the window. Until
    // TASK-0332 it was 300 pixels.
    internal const float CommandWidth = 400f;
    internal const int CommandListLength = 8;

    // ADR-0113 item 4 (phase R19, TASK-0336): on a narrow landscape display the field is 30 percent of the width, at least 200
    // pixels, so the top bar and the panel keep their room at its left. Until TASK-0336 it was 300 pixels at each width, and
    // at 640 by 360 it overlapped the top bar and the panel.
    internal static float CommandLineWidth(Vector2 display) => Math.Min(CommandWidth, Math.Max(display.X * 0.3f, 200f));

    // ADR-0113 item 4: the left side of the field on a landscape display.
    private float CommandLeft(Vector2 display) => display.X - 16f - _inset.Z - CommandLineWidth(display);

    private string _command = string.Empty;

    // The text of the empty field in the last frame, for a test.
    internal string? CommandHintShown { get; private set; }
    private int _commandIndex;
    private bool _focusCommand;

    // Item 1: Control and K, down, give the field the keys in the next frame. ADR-0309 item 3: and Space or a digit.
    private void WatchCommandKey(IReadOnlyList<InputSample> samples, bool scene)
    {
        if (Pieces.FieldKeys.Asks(samples, scene, _focusCommand))
            (_focusCommand, _quietViewKeys) = (true, 3);
    }

    // ADR-0127 item 4 (phase R18g, TASK-0354): F, down and with no Control, does what the command Frame does. The key is not
    // an intent, because a touch has no gesture for it (objective 9); the command line and a portrait display keep Frame. ADR-0309: not with Shift.
    private void WatchFrameKey(IReadOnlyList<InputSample> samples)
    {
        if (samples.Any(sample => sample is KeySample { Key: InputKey.F, Down: true } key && (key.Modifiers & (KeyModifiers.Control | KeyModifiers.Shift)) == 0))
            _actions.Add(new FrameAction());
    }

    // Item 3: the commands of this state, in the order of the list: the commands of the active sketch, or of the document
    // and of the selected body.
    internal IReadOnlyList<(string Name, Action Run)> Commands(IReadOnlyList<LiveBody> bodies, Guid? selection)
    {
        var commands = new List<(string Name, Action Run)>();
        if (_sketchActive)
        {
            foreach (var (label, _) in SketchRingTools)
                commands.Add((label, () => UseSketchTool(label)));
            commands.Add((NextPointLabel, () => OpenNextPointPad(_sketchPanel?.ChainOpen ?? false)));
            // ADR-0120 item 2 (phase R18f, TASK-0347): the pad of an extrude of the active sketch.
            commands.Add((ExtrudeLabel, OpenExtrudePad));
        }
        else
        {
            foreach (var label in new[] { NewBoxLabel, NewCylinderLabel, NewConeLabel, NewSphereLabel, NewTorusLabel })
                commands.Add((label, () => OpenNew(label)));
            // ADR-0102 item 1 (phase P9g, TASK-0316): the controls of a file, because the rows of a selected body hide the
            // panel (ADR-0099); a host with no files has none.
            if (_files)
            {
                commands.Add((OpenProjectLabel, () => _actions.Add(new OpenProjectAction())));
                if (_save)
                    commands.Add((SaveLabel, () => _actions.Add(new SaveAction())));
                commands.Add((SaveAsLabel, () => _actions.Add(new SaveAsAction())));
                commands.Add((ExportStlLabel, () => _actions.Add(new ExportStlAction())));
                commands.Add((ExportStepLabel, () => _actions.Add(new ExportStepAction())));
            }

            commands.Add((ImportStlLabel, () => _actions.Add(new ImportStlAction())));
            // ADR-0172 item 4 (TASK-0418): the command that opens the images, also while the rows of a body hide the panel.
            if (_imagesAvailable)
                commands.Add((ImagesName, () => _imagesOpen = true));
            foreach (var (label, datum) in NewSketchButtons)
                commands.Add((label, () => _actions.Add(new NewSketchAction(datum))));
            // ADR-0099 item 4 (the redesign, slice p, TASK-0313): the controls of the panel that the rows of a selected body
            // hide: the armed tap on a face, the toggles of the dimensions, and the name field of the selected body.
            commands.Add((SketchOnFaceLabel, () => _actions.Add(new SketchOnFaceAction())));
            commands.Add((DimensionsLabel, () => _dimensions = !_dimensions));
            if (_dimensions)
                commands.Add((HiddenTooLabel, () => _hiddenToo = !_hiddenToo));
            if (bodies.FirstOrDefault(body => body.Id == selection) is { } body)
            {
                commands.Add((RenameLabel, () => StartRename(body)));
                // ADR-0119 item 1 (phase R18e, TASK-0346): "Edit sketch" for a body that a sketch made.
                if (SketchStep is { } sketch)
                    commands.Add((EditSketchLabel, () => _actions.Add(new EditSketchAction(sketch.Id))));
                // Finding V153 of the codebase review of 2026-11-09 (TASK-0324): the name of a cut holds the text of the row of
                // its tool, as the list of a cut in the rows does, so two bodies with no name and of one kind give two names.
                // Until TASK-0324 the name held the kind only, and the list showed "Cut with Box" two times.
                foreach (var tool in bodies.Where(other => other.Id != body.Id && other.Visible))
                    commands.Add(($"{CutLabel} {RowText(tool)}", () => _actions.Add(new CutBodyAction(body.Id, tool.Id))));
                // ADR-0199 items 1 and 2 (phase R23, TASK-0497): no move for a body that a joint holds, and "Turn" for the child
                // of a pivot.
                // ADR-0212 items 1 and 5 (phase R36, TASK-0520): no move for a mesh body, which a Translate refuses (E-MESH-UNSUPPORTED);
                // until TASK-0520 the command line gave it "Move". After the sixth tap of "Joint", the three kinds of the joint.
                if (Pieces.PlaceControls.Chooses(body.Id))
                    foreach (var (label, _) in PlaceControls.JointKinds)
                        commands.Add((_texts.Get(label), () => Use(label, body)));
                if (Pieces.JointControls.Turns(body.Id))
                    commands.Add((_texts.Get(JointControls.TurnLabel), () => Use(JointControls.TurnLabel, body)));
                else if (!Pieces.JointControls.Held(body.Id) && !PlaceControls.Mesh(body))
                    commands.Add((MoveLabel, () => Use(MoveLabel, body)));
                // ADR-0240 item 5 (phase R38b1, TASK-0553): "Status" of a body that a joint holds, as on the ring.
                if (Pieces.JointControls.Held(body.Id))
                    commands.Add((ConstraintCard.Label(_texts), () => Use(ConstraintCard.Label(_texts), body)));
                // ADR-0202 items 1 and 3 (phase R27, TASK-0503): "Turn" and "Snap" of a body that no joint holds, as on the ring.
                // ADR-0212 item 1: "Snap" of a mesh body with no selected face, and "Joint".
                if (!Pieces.JointControls.Held(body.Id))
                {
                    commands.Add((_texts.Get(JointControls.TurnLabel), () => Use(JointControls.TurnLabel, body)));
                    if (_face is not null || PlaceControls.Mesh(body))
                        commands.Add((_texts.Get(PlaceControls.SnapLabel), () => Use(PlaceControls.SnapLabel, body)));
                    // ADR-0228 item 4 (phase P11c1, TASK-0540): "Joint" on each body that no joint holds.
                    commands.Add((_texts.Get(PlaceControls.JointLabel), () => Use(PlaceControls.JointLabel, body)));
                    // ADR-0233 item 1 (phase R38c, TASK-0545): the two shortcuts of a joint, as on the ring.
                    commands.Add((_texts.Get(PlaceControls.FixHereLabel), () => Use(PlaceControls.FixHereLabel, body)));
                    commands.Add((_texts.Get(PlaceControls.FaceOnFaceLabel), () => Use(PlaceControls.FaceOnFaceLabel, body)));
                }
                if (body.Kind == "Extrude")
                    commands.Add((SetDistanceLabel, () => Use(SetDistanceLabel, body)));
                // ADR-0245 item 7 (phase P12, TASK-0558): "Set size" of the box or the cylinder of the selected face, as on the ring.
                if (_face?.Primitive is not null)
                    commands.Add((SetSizeLabel, () => Use(SetSizeLabel, body)));
                var visible = body.Visible ? HideLabel : ShowLabel;
                commands.Add((visible, () => Use(visible, body)));
                // ADR-0246 item 8 (phase P25, TASK-0559): "Remove", as on the ring.
                commands.Add((_texts.Get(RemoveCard.Label), () => Use(RemoveCard.Label, body)));
                // ADR-0101 item 3 (phase R17b, TASK-0315): "Focus" starts a focus on the body, and ends it again.
                commands.AddRange(PlaceControls.Mesh(body) ? [(FocusLabel, () => Use(FocusLabel, body))] : [(FocusLabel, () => Use(FocusLabel, body)), (BendingTool.Label(_texts), () => Use(BendingTool.Label(_texts), body)), (FunctionTool.Label(_texts), () => Use(FunctionTool.Label(_texts), body))]);
            }

            commands.Add((ShowAllLabel, () => _actions.Add(new ShowAllAction())));
        }

        commands.Add((UndoLabel, () => _actions.Add(new UndoAction())));
        commands.Add((RedoLabel, () => _actions.Add(new RedoAction())));
        commands.Add((FrameLabel, () => _actions.Add(new FrameAction())));
        // ADR-0127 item 4 (phase R18g, TASK-0354): Home left the row of the anchors on a landscape display, so the command
        // line holds it, as it holds Frame. ADR-0222 items 1 and 2 (phase R48, TASK-0532): its word is "Start", and the home view
        // of the net of the views is a command too.
        commands.Add((StartLabel, () => _actions.Add(new HomeAction())));
        commands.Add((HomeViewCommand, () => _actions.Add(new HomeViewAction())));
        // ADR-0137 item 4 (phase R21a, TASK-0369): the six flat views and the return to the view with perspective.
        foreach (var (label, view) in FlatViews)
            commands.Add((label, () => _actions.Add(new FlatViewAction(view))));
        // ADR-0167 item 2 (phase R30b, TASK-0407): the commands of a sheet, as in the net of the views.
        if (_view is { } flat)
            commands.Add((AddViewToSheetLabel, () => _actions.Add(new AddToSheetAction([flat]))));
        commands.Add((StandardViewsLabel, () => _actions.Add(new AddToSheetAction(SheetPlacement.Standard))));
        if (_sheet is { Views.Count: > 0 })
            commands.Add((ScaleSheetLabel, OpenScalePad));
        // ADR-0170 item 1 (phase R30d, TASK-0412): "Export PDF", "Export SVG" and "Export DXF" of the sheet of the page.
        if (PageSheetId is { } exported)
        {
            foreach (var format in SheetExports.Formats)
                commands.Add((ExportLabel(format), () => _actions.Add(new SheetExportAction(exported, format))));
        }
        return commands;
    }

    // ADR-0137 item 4: the name of each flat view in the command line, and of the return to the view with perspective.
    public const string PerspectiveViewLabel = "3D view";

    internal static readonly IReadOnlyList<(string Label, FlatView? View)> FlatViews =
    [
        ("Front view", FlatView.Front),
        ("Back view", FlatView.Back),
        ("Left view", FlatView.Left),
        ("Right view", FlatView.Right),
        ("Top view", FlatView.Top),
        ("Bottom view", FlatView.Bottom),
        (PerspectiveViewLabel, null),
    ];

    // ADR-0128 item 1 (phase R18h, TASK-0357): a text that the evaluator of the pad reads as a number gives, first, one
    // command for each value that the frame shows, and "Extrude" while a sketch is active, each named with the result. A
    // run opens the pad of that value with the typed text, so the pad and its evaluator apply it (ADR-0032 item 1). The
    // values are the chips of the last frame, the ones that the person sees.
    // Finding V245 of the codebase reviews of 2026-11-29 and 2026-12-06 (phase R47, TASK-0531): a comma is the decimal sign, as
    // in the pad (NumericPad.Append, answer Q2 A of the owner), so "12,5" gives the commands of 12.5.
    internal IReadOnlyList<(string Name, Action Run)> ValueCommands(string text)
    {
        var typed = text.Trim().Replace(',', '.');
        if (typed.Length == 0 || Expression.Evaluate(typed) is not { IsValue: true } result)
            return [];
        var shown = $"{EdgeValues.Exact(result.Value)} {_unit}";
        var commands = new List<(string Name, Action Run)>();
        foreach (var (value, _) in _chips)
            commands.Add(($"{ValueName(value)} = {shown}", () => Use(value, typed)));
        if (_sketchActive)
            commands.Add(($"{ExtrudeLabel} {shown}", () => OpenExtrudePad(typed)));
        return commands;
    }

    // ADR-0128 item 1: the name of a value in the list: its label in its sketch ("C3"), else the word of its row ("Distance").
    private string ValueName(EdgeValues.Value value)
        => value.Name
            ?? (value.Constraint is { } constraint && _sketchPanel?.Active is { } active && SketchText.Labels(active).TryGetValue(constraint, out var label)
                ? label
                : value.Label);

    // Item 3: the commands whose name holds the text, with no regard to the case; a name that starts with it comes first.
    internal static IReadOnlyList<(string Name, Action Run)> Matches(IReadOnlyList<(string Name, Action Run)> commands, string text)
    {
        var query = text.Trim();
        if (query.Length == 0)
            return [];
        return [.. commands
            .Select((command, order) => (command, order, at: command.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase)))
            .Where(match => match.at >= 0)
            .OrderBy(match => match.at == 0 ? 0 : 1)
            .ThenBy(match => match.order)
            .Select(match => match.command)
            .Take(CommandListLength)];
    }

    // Items 1 to 4: the field at the upper right of a landscape display, and the list of the matches under it.
    private void CommandLine(Vector2 displaySize, IReadOnlyList<LiveBody> bodies, Guid? selection)
    {
        // Finding V157 of the codebase review of 2026-11-09 (TASK-0324): a field that does not show takes no request of the
        // focus, so Control and K on a portrait display does not give the field the keys later. Until TASK-0324 the request
        // stayed, and the field took the keys after a turn of the display. Row B2.7: also on a phone on its side, and while a proposal waits and nobody types, for the arc.
        if (Portrait(displaySize) || Theme.Low(displaySize) || (_proposals.Count > 0 && !ReasonsOpen && !_focusCommand && !ImGui.GetIO().WantTextInput))
        {
            _focusCommand = Pieces.FieldKeys.Forget();
            return;
        }

        var right = displaySize.X - 16f - _inset.Z;
        var width = Math.Min(CommandLineWidth(displaySize), Math.Max(right - 16f - _inset.X, 0f));
        ImGui.SetNextWindowPos(new Vector2(right - width, 16f + _inset.Y), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.Begin("##Command", FixedFlags))
        {
            if (_focusCommand)
                ImGui.SetKeyboardFocusHere();

            // ADR-0108 item 4 (phase R18a, TASK-0332): a round outlined field, with room for the search mark at its left.
            ImGui.SetNextItemWidth(width);
            ImGui.PushStyleVar(ImGuiStyleVar.FrameRounding, ImGui.GetFrameHeight() / 2f);
            ImGui.PushStyleVar(ImGuiStyleVar.FramePadding, new Vector2(CommandTextLeft, ImGui.GetStyle().FramePadding.Y));
            ImGui.PushStyleVar(ImGuiStyleVar.FrameBorderSize, 0f);
            // ADR-0217 item 3 (phase P26, TASK-0526): while the reasons of a reject show, the field takes the text of the reject, up
            // to 280 characters of four bytes, and lists no command.
            var shown = ReasonsOpen ? (2f * CommandTextLeft) + ImGui.CalcTextSize(RejectTextHint).X <= width ? RejectTextHint : RejectTextHintShort : CommandHintFor(width);
            CommandHintShown = shown;
            var enter = ImGui.InputTextWithHint("##CommandText", shown, ref _command, ReasonsOpen ? (uint)((4 * MostRejectText) + 1) : 128u, ImGuiInputTextFlags.EnterReturnsTrue);
            ImGui.PopStyleVar(3);
            var active = ImGui.IsItemActive();
            _focusCommand &= !active;
            Pieces.FieldKeys.Give(active);
            var left = ImGui.IsItemDeactivated();
            Item(CommandItem);
            CommandMarks(_command.Length == 0, shown);

            // ADR-0128 item 1: the values that the typed number can set come before the commands whose name holds it.
            IReadOnlyList<(string Name, Action Run)> matches = ReasonsOpen ? [] : [.. ValueCommands(_command).Concat(Matches(Commands(bodies, selection), _command)).Take(CommandListLength)];
            if (active && ImGui.IsKeyPressed(ImGuiKey.DownArrow))
                _commandIndex++;
            if (active && ImGui.IsKeyPressed(ImGuiKey.UpArrow))
                _commandIndex--;
            _commandIndex = matches.Count == 0 ? 0 : Math.Clamp(_commandIndex, 0, matches.Count - 1);

            (string Name, Action Run)? chosen = enter && matches.Count > 0 ? matches[_commandIndex] : null;
            for (var index = 0; index < matches.Count; index++)
            {
                // Finding V153 (TASK-0324): each listed command has an identifier of its own, also when two names are equal.
                // Until TASK-0324 two equal names shared one identifier, and a tap on the second one gave no action.
                if (ImGui.Selectable($"{matches[index].Name}##Command{index}", index == _commandIndex, ImGuiSelectableFlags.None, new Vector2(width, LeastControlHeight)))
                    chosen = matches[index];
                Item(CommandListItem(matches[index].Name));
            }

            if (chosen is { } run)
            {
                run.Run();
                (_command, _commandIndex, _dropFocus) = (string.Empty, 0, true);
            }
            else if ((active || left) && ImGui.IsKeyPressed(ImGuiKey.Escape))
            {
                (_command, _commandIndex, _dropFocus) = (string.Empty, 0, true);
            }

            AddWindowRectangle();
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }
}
