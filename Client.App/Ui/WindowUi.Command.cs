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
    // ADR-0113 item 4: the left side of the field on a landscape display.
    private float CommandLeft(Vector2 display) => display.X - 16f - _inset.Z - CommandField.WidthOf(display);

    // Item 1: Control and K, down, give the field the keys in the next frame. ADR-0309 item 3: and Space or a digit.
    private void WatchCommandKey(IReadOnlyList<InputSample> samples, bool scene)
    {
        if (!Pieces.FieldKeys.Asks(samples, scene, Pieces.CommandField.Asked))
            return;
        Pieces.CommandField.Ask();
        _quietViewKeys = 3;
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
                // Row B2.5 (TASK-0674): « Trou » and « Réunir ». A mesh body takes no part in them.
                if (!PlaceControls.Mesh(body))
                    commands.AddRange([(_texts.Get("tool.hole"), () => _actions.Add(new HoleAction(body.Id))), (_texts.Get("tool.repeat"), () => _actions.Add(new HoleAction(body.Id, true)))]);
                if (!PlaceControls.Mesh(body) && bodies.Any(other => other.Id != body.Id && other.Visible && !PlaceControls.Mesh(other)))
                    commands.Add((_texts.Get("tool.join"), () => _actions.Add(new JoinAction(body.Id))));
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
        commands.Add(("Frame", () => _actions.Add(new FrameAction())));
        // ADR-0127 item 4 (phase R18g, TASK-0354): Home left the row of the anchors on a landscape display, so the command
        // line holds it, as it holds Frame. ADR-0222 items 1 and 2 (phase R48, TASK-0532): its word is "Start", and the home view
        // of the net of the views is a command too.
        commands.Add((TopBar.BackItem, () => _actions.Add(new HomeAction())));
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
    // values are the chips of the last frame, the ones that the person sees. Finding V245 (TASK-0531): a comma is the decimal sign.
    // Row B2.9: a word before the number takes the values whose name holds it, as « rayon 5 ».
    internal IReadOnlyList<FieldCommand> ValueCommands(string text)
    {
        var typed = text.Trim().Replace(',', '.');
        var first = Expression.Evaluate(typed) is { IsValue: true } ? 0 : typed.IndexOfAny([.. "0123456789"]);
        if (typed.Length == 0 || first < 0 || Expression.Evaluate(typed[first..]) is not { IsValue: true } result)
            return [];
        var (word, number) = (ClearOrder.Plain(typed[..first]), typed[first..]);
        var shown = $"{EdgeValues.Exact(result.Value)} {_unit}";
        var commands = new List<FieldCommand>();
        foreach (var value in Pieces.SizeLabels.Values)
        {
            var (name, own) = (ValueName(value), value.Name ?? value.Label);
            // The same name in the language of the person. A value of the open sketch has its label, as C3.
            var said = name == own ? _texts.Get(SizeLabels.ValueKey(own)) : SketchText.Labels(_sketchPanel!.Active!)[value.Constraint!.Value];
            commands.Add(new($"{name} = {shown}", $"{said} = {WindowTexts.Number(shown)}", () => Pieces.SizeLabels.Use(value, number, _sketchActive, _unit, _actions)));
        }

        if (_sketchActive)
            commands.Add(new($"{ExtrudeLabel} {shown}", $"{_texts.Get("tool.extrude")} {WindowTexts.Number(shown)}", () => OpenExtrudePad(number)));
        return [.. commands.Where(command => ClearOrder.Plain(command.Name).Contains(word, StringComparison.Ordinal) || ClearOrder.Plain(command.Key).Contains(word, StringComparison.Ordinal))];
    }

    // ADR-0128 item 1: the name of a value in the list: its label in its sketch ("C3"), else the word of its row ("Distance").
    private string ValueName(EdgeValues.Value value)
        => value.Name
            ?? (value.Constraint is { } constraint && _sketchPanel?.Active is { } active && SketchText.Labels(active).TryGetValue(constraint, out var label)
                ? label
                : value.Label);
}
