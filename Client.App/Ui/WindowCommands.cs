using Client.Core.Models;
using Client.Core.Numeric;
using Client.Core.Sketching;
using Design.Contracts.Joints;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;

namespace Client.App.Ui;

// Row B2.15 (TASK-0683): the commands of the window in its present state, for the bars, the ring and the command field, and what each
// one does. A command that needs a number opens the pad, so each value of the model goes through the pad and its evaluator.
internal sealed class WindowCommands(WindowFrame pieces, List<WindowAction> actions, string unit)
{
    public const string RenameLabel = "Rename";
    public const string EditSketchLabel = "Edit sketch";
    public const string HideLabel = "Hide";
    public const string ShowLabel = "Show";
    public const string ShowAllLabel = "Show all";
    public const string FocusLabel = "Focus";
    public const string OpenProjectLabel = "Open project...";
    public const string ImportStlLabel = "Import STL...";
    public const string SaveAsLabel = "Save as...";
    public const string SaveLabel = "Save";
    public const string ExportStlLabel = "Export STL...";
    public const string ExportStepLabel = "Export STEP...";
    public const string ExportCompleteLabel = "Complete project...";
    public const string UndoLabel = "Undo";
    public const string RedoLabel = "Redo";
    public const string NewBoxLabel = "New box";
    public const string NewCylinderLabel = "New cylinder";
    public const string NewConeLabel = "New cone";
    public const string NewSphereLabel = "New sphere";
    public const string NewTorusLabel = "New torus";
    public const string MoveLabel = "Move";
    public const string SetDistanceLabel = "Set distance";
    public const string SetSizeLabel = "Set size";
    public const string DimensionsLabel = "Dimensions";
    public const string HiddenTooLabel = "Hidden too";
    public const string SizeLabel = "Size";
    public const string FaceLabel = "Face";
    public const string EdgeLabel = "Edge";
    public static readonly (string Label, Guid Datum)[] NewSketchButtons =
        [("Sketch XY", Datums.XY.Id), ("Sketch XZ", Datums.XZ.Id), ("Sketch YZ", Datums.YZ.Id)];
    public const string SketchOnFaceLabel = "Sketch Face";
    public const string HomeViewCommand = "Home view";
    public const string PerspectiveViewLabel = "3D view";

    public static readonly IReadOnlyList<(string Label, FlatView? View)> FlatViews =
    [
        ("Front view", FlatView.Front),
        ("Back view", FlatView.Back),
        ("Left view", FlatView.Left),
        ("Right view", FlatView.Right),
        ("Top view", FlatView.Top),
        ("Bottom view", FlatView.Bottom),
        (PerspectiveViewLabel, null),
    ];

    private readonly WindowTexts _texts = pieces.Texts;

    // The overall sizes of the parts, and the sizes behind them: states of the window, off at each start.
    public bool Dimensions { get; set; }
    public bool HiddenToo { get; set; }

    // Row B5.3: true when the part in the hand is hollow and has no lid. The host gives it.
    public bool LidInDraw { get; set; }

    // What the host gives before each frame: the body of the focus, the flat view of the camera, the open sketch, the selected face, the
    // steps of the selected body, and what the document can do with files.
    public Guid? Focus { get; set; }
    public FlatView? View { get; set; }
    public SketchPanel? Sketch { get; private set; }
    public FaceLine? Face { get; private set; }
    public bool SketchActive => Sketch?.Active is not null;

    // The step of the sketch that made the selected body, or null.
    public HistoryStep? SketchStep { get; private set; }
    private bool Files { get; set; }
    private bool Save { get; set; }

    public void Take(SketchPanel? sketch, FaceLine? face, IReadOnlyList<HistoryStep>? history, DocumentLine? document)
    {
        (Sketch, Face, SketchStep) = (sketch, face, history?.FirstOrDefault(step => step.MadeFrom));
        (Files, Save) = (document is { Files: true }, document is { Files: true, Save: true });
    }

    // The commands of this state: of the open sketch, or of the document and of the selected body.
    public IReadOnlyList<(string Name, Action Run)> Of(IReadOnlyList<LiveBody> bodies, Guid? selection)
    {
        var commands = new List<(string Name, Action Run)>();
        if (SketchActive)
        {
            commands.AddRange(pieces.SketchControls.Commands(actions, unit, pieces.NumberPad.OpenNextPoint));
        }
        else
        {
            foreach (var label in new[] { NewBoxLabel, NewCylinderLabel, NewConeLabel, NewSphereLabel, NewTorusLabel })
                commands.Add((label, () => OpenNew(label)));
            if (Files)
            {
                commands.Add((OpenProjectLabel, () => actions.Add(new OpenProjectAction())));
                if (Save)
                    commands.Add((SaveLabel, () => actions.Add(new SaveAction())));
                commands.Add((SaveAsLabel, () => actions.Add(new SaveAsAction())));
                commands.Add((ExportStlLabel, () => actions.Add(new ExportStlAction())));
                commands.Add((ExportStepLabel, () => actions.Add(new ExportStepAction())));
                commands.Add((ExportCompleteLabel, () => actions.Add(new ExportCompleteAction())));
            }

            commands.Add((ImportStlLabel, () => actions.Add(new ImportStlAction())));
            if (pieces.ImageControls.Available)
                commands.Add((ImageControls.ImagesName, pieces.ImageControls.OpenImages));
            foreach (var (label, datum) in NewSketchButtons)
                commands.Add((label, () => actions.Add(new NewSketchAction(datum))));
            commands.Add((_texts.Get("tool.wire"), () =>
            {
                pieces.DriveTool.Close();
                pieces.WiringTool.Toggle(selection);
            }));
            if (bodies.Count > 0)
                commands.Add((_texts.Get("tool.balance"), pieces.FloorTool.Toggle));
            commands.Add((_texts.Get("tool.sizes"), () =>
            {
                pieces.SpaceBar.Go(Space.Draw);
                pieces.NamedSizes.Toggle();
            }));
            commands.Add((_texts.Get("tool.materials"), () =>
            {
                pieces.SpaceBar.Go(Space.Make);
                pieces.ShoppingTool.Close();
                pieces.MaterialsTool.Toggle();
            }));
            commands.Add((_texts.Get("tool.shopping"), () =>
            {
                pieces.SpaceBar.Go(Space.Make);
                pieces.MaterialsTool.Close();
                pieces.ShoppingTool.Toggle();
            }));
            commands.Add((SketchOnFaceLabel, () => actions.Add(new SketchOnFaceAction())));
            commands.Add((DimensionsLabel, () => Dimensions = !Dimensions));
            if (Dimensions)
                commands.Add((HiddenTooLabel, () => HiddenToo = !HiddenToo));
            if (bodies.FirstOrDefault(body => body.Id == selection) is { } body)
            {
                commands.Add((RenameLabel, () => pieces.PartFold.Rename(body)));
                if (SketchStep is { } sketch)
                    commands.Add((EditSketchLabel, () => actions.Add(new EditSketchAction(sketch.Id))));
                if (!PlaceControls.Mesh(body))
                    commands.AddRange([(_texts.Get("tool.hole"), () => actions.Add(new HoleAction(body.Id))), (_texts.Get("tool.repeat"), () => actions.Add(new RepeatAction(body.Id))), (_texts.Get("tool.round"), () => actions.Add(new RoundAction(body.Id))), (_texts.Get("tool.tongue"), () => actions.Add(new TongueAction(body.Id))), (_texts.Get("tool.hollow"), () => actions.Add(new HollowAction(body.Id))), (_texts.Get("tool.lid"), () => actions.Add(new LidAction(body.Id)))]);
                if (LidInDraw)
                    commands.Add((SpaceTools.LidInDraw, () => actions.Add(new LidAction(body.Id))));
                commands.Add((_texts.Get("tool.colour"), () => actions.Add(new ColourAction())));
                if (!PlaceControls.Mesh(body) && bodies.Any(other => other.Id != body.Id && other.Visible && !PlaceControls.Mesh(other)))
                    commands.Add((_texts.Get("tool.join"), () => actions.Add(new JoinAction(body.Id))));
                if (pieces.PlaceControls.Chooses(body.Id))
                    foreach (var (label, _) in PlaceControls.JointKinds)
                        commands.Add((_texts.Get(label), () => Use(label, body)));
                if (pieces.JointControls.Turns(body.Id))
                    commands.Add((_texts.Get(JointControls.TurnLabel), () => Use(JointControls.TurnLabel, body)));
                else if (!pieces.JointControls.Held(body.Id) && !PlaceControls.Mesh(body))
                    commands.Add((MoveLabel, () => Use(MoveLabel, body)));
                // Row S11.3: the pads of OpenJointPad, besides « Tourner ».
                if (pieces.JointControls.Held(body.Id) && JointKinds.Of(pieces.JointControls.Joint!.Kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: true))
                    commands.Add((_texts.Get(JointControls.LimitsLabel), () => Use(JointControls.LimitsLabel, body)));
                if (pieces.JointControls.Held(body.Id) && JointKinds.Of(pieces.JointControls.Joint!.Kind, @fixed: false, pivot: false, slider: false, planar: false, ball: false, turningSlide: true))
                    foreach (var own in new[] { JointControls.SlideLabel, JointControls.SlideLimitsLabel })
                        commands.Add((_texts.Get(own), () => Use(own, body)));
                // Row S3.7: the drives of a joint that moves one way.
                if (pieces.JointControls.Joint is { } held && JointKinds.Of(held.Kind, @fixed: false, pivot: true, slider: true, planar: false, ball: false, turningSlide: false))
                {
                    commands.Add((_texts.Get("tool.motor"), () => Drive("motor")));
                    commands.Add((_texts.Get("tool.spring"), () => Drive("spring")));
                    commands.Add((_texts.Get("tool.transmission"), () => Drive("transmission")));
                }

                void Drive(string name)
                {
                    pieces.WiringTool.Close();
                    pieces.DriveTool.Toggle(name);
                }

                if (pieces.JointControls.Held(body.Id))
                    commands.Add((ConstraintCard.Label(_texts), () => Use(ConstraintCard.Label(_texts), body)));
                if (!pieces.JointControls.Held(body.Id))
                {
                    commands.Add((_texts.Get(JointControls.TurnLabel), () => Use(JointControls.TurnLabel, body)));
                    if (Face is not null || PlaceControls.Mesh(body))
                        commands.Add((_texts.Get(PlaceControls.SnapLabel), () => Use(PlaceControls.SnapLabel, body)));
                    commands.Add((_texts.Get(PlaceControls.JointLabel), () => Use(PlaceControls.JointLabel, body)));
                    commands.Add((_texts.Get(PlaceControls.FixHereLabel), () => Use(PlaceControls.FixHereLabel, body)));
                    commands.Add((_texts.Get(PlaceControls.FaceOnFaceLabel), () => Use(PlaceControls.FaceOnFaceLabel, body)));
                }
                if (body.Kind == "Extrude")
                    commands.Add((SetDistanceLabel, () => Use(SetDistanceLabel, body)));
                if (Face?.Primitive is not null)
                    commands.Add((SetSizeLabel, () => Use(SetSizeLabel, body)));
                var visible = body.Visible ? HideLabel : ShowLabel;
                commands.Add((visible, () => Use(visible, body)));
                commands.Add((_texts.Get(RemoveCard.Label), () => Use(RemoveCard.Label, body)));
                commands.AddRange(PlaceControls.Mesh(body) ? [(FocusLabel, () => Use(FocusLabel, body))] : [(FocusLabel, () => Use(FocusLabel, body)), (BendingTool.Label(_texts), () => Use(BendingTool.Label(_texts), body)), (FunctionTool.Label(_texts), () => Use(FunctionTool.Label(_texts), body))]);
            }

            commands.Add((ShowAllLabel, () => actions.Add(new ShowAllAction())));
        }

        commands.Add((UndoLabel, () => actions.Add(new UndoAction())));
        commands.Add((RedoLabel, () => actions.Add(new RedoAction())));
        commands.Add(("Frame", () => actions.Add(new FrameAction())));
        commands.Add((TopBar.BackItem, () => actions.Add(new HomeAction())));
        commands.Add((HomeViewCommand, () => actions.Add(new HomeViewAction())));
        foreach (var (label, view) in FlatViews)
            commands.Add((label, () => actions.Add(new FlatViewAction(view))));
        if (View is { } flat)
            commands.Add((DrawingPage.AddViewToSheetLabel, () => actions.Add(new AddToSheetAction([flat]))));
        commands.Add((DrawingPage.StandardViewsLabel, () => actions.Add(new AddToSheetAction(SheetPlacement.Standard))));
        if (pieces.DrawingPage.First is { Views.Count: > 0 })
            commands.Add((DrawingPage.ScaleSheetLabel, () => pieces.DrawingPage.OpenScalePad()));
        if (pieces.DrawingPage.PageSheetId is { } exported)
        {
            foreach (var format in SheetExports.Formats)
                commands.Add((DrawingPage.ExportLabel(format), () => actions.Add(new SheetExportAction(exported, format))));
        }
        return commands;
    }

    // The commands of the bars that the field does not name: they follow a selected face, a focus, a view, a section and a sheet.
    public IReadOnlyList<(string Name, Action Run)> OfBars(IReadOnlyList<LiveBody> bodies, bool selected, bool page)
    {
        var bars = new List<(string Name, Action Run)>();
        if (Face is not null && !SketchActive)
            bars.Add(("Circle here", () => actions.Add(new SketchOnSelectedFaceAction())));
        if (Focus is not null && !selected)
            bars.Add((FocusLabel, () => actions.Add(new EndFocusAction())));
        if (View is not null)
            bars.Add(("Lines", () => pieces.LinePaper.On = !pieces.LinePaper.On));
        if (bodies.Count > 0 && !SketchActive)
            bars.AddRange([("Section", () => pieces.SectionControls.UseSection(SectionControls.SectionLabel)), ("Joints", () => pieces.AssemblyMarks.Shown = !pieces.AssemblyMarks.Shown), ("Colours", () => pieces.PartPalette.Shown = !pieces.PartPalette.Shown), ("Camera light", () => actions.Add(new CameraLightAction()))]);
        if (pieces.SectionControls.Section is not null)
            bars.AddRange([("Section plane", () => pieces.SectionControls.UseSection(SectionControls.SectionPlaneLabel)), ("Section offset", () => pieces.SectionControls.UseSection(SectionControls.SectionOffsetLabel)), ("Section flip", () => pieces.SectionControls.UseSection(SectionControls.SectionFlipLabel))]);
        if (pieces.DrawingPage.HasSheet)
            bars.Add(("Sheet page", () => { if (page) pieces.DrawingPage.ClosePage(); else pieces.DrawingPage.OpenPage(); }));
        return bars;
    }

    // The names of the commands that are on in this state.
    public string[] On(bool page)
    {
        string?[] on =
        [
            Dimensions ? DimensionsLabel : null, HiddenToo ? HiddenTooLabel : null, pieces.AssemblyMarks.Shown ? "Joints" : null, pieces.PartPalette.Shown ? "Colours" : null, pieces.LinePaper.On ? "Lines" : null,
            pieces.SectionControls.Section is null ? null : "Section", page ? "Sheet page" : null, pieces.CameraAndLight.Open ? "Camera light" : null, Focus is null ? null : FocusLabel,
            FlatViews.First(flat => flat.View == View).Label, pieces.StartSheet.InHand ? "Rectangle" : null, .. pieces.SketchControls.On,
        ];
        return [.. on.OfType<string>()];
    }

    // The pad of a new body. The first sizes of the torus keep the tube inside the ring.
    public void OpenNew(string label)
    {
        PadField[] round = [new(_texts.Get("value.radius"), "5"), new(_texts.Get("value.height"), "10")];
        (string Title, PadField[] Fields, Func<IReadOnlyList<double>, WindowAction> Apply) pad = label switch
        {
            NewBoxLabel => ("tool.new-box", [new("x", "10"), new("y", "10"), new("z", "10")], values => new CreateBoxAction(values[0], values[1], values[2])),
            NewCylinderLabel => ("tool.new-cylinder", round, values => new CreateCylinderAction(values[0], values[1])),
            NewConeLabel => ("tool.new-cone", round, values => new CreateConeAction(values[0], values[1])),
            NewSphereLabel => ("tool.new-sphere", [new(_texts.Get("value.radius"), "5")], values => new CreateSphereAction(values[0])),
            NewTorusLabel => ("tool.new-torus", [new(_texts.Get("value.radius"), "10"), new(_texts.Get("value.tube-radius"), "3")], values => new CreateTorusAction(values[0], values[1])),
            _ => throw new ArgumentOutOfRangeException(nameof(label), label, "No pad makes this body."),
        };
        pieces.NumberPad.Open(new NumericPad(_texts.Get(pad.Title), unit, pad.Fields), pad.Apply);
    }

    // A text that the evaluator of the pad reads as a number gives one command for each size that the frame shows, and the extrusion of
    // an open sketch. A word before the number keeps the sizes whose name holds it, as « rayon 5 ». A run opens the pad of that size with
    // the typed text. A comma is the decimal sign.
    public IReadOnlyList<FieldCommand> Values(string text)
    {
        var typed = text.Trim().Replace(',', '.');
        var first = Expression.Evaluate(typed) is { IsValue: true } ? 0 : typed.IndexOfAny([.. "0123456789"]);
        if (typed.Length == 0 || first < 0 || Expression.Evaluate(typed[first..]) is not { IsValue: true } result)
            return [];
        var (word, number) = (ClearOrder.Plain(typed[..first]), typed[first..]);
        var shown = $"{EdgeValues.Exact(result.Value)} {unit}";
        var commands = new List<FieldCommand>();
        foreach (var value in pieces.SizeLabels.Values)
        {
            var (name, own) = (ValueName(value), value.Name ?? value.Label);
            var said = name == own ? _texts.Get(SizeLabels.ValueKey(own)) : SketchText.Labels(Sketch!.Active!)[value.Constraint!.Value];
            commands.Add(new($"{name} = {shown}", $"{said} = {WindowTexts.Number(shown)}", () => pieces.SizeLabels.Use(value, number, SketchActive, unit, actions)));
        }

        if (SketchActive)
            commands.Add(new($"Extrude {shown}", $"{_texts.Get("tool.extrude")} {WindowTexts.Number(shown)}", () => pieces.SketchControls.Extrude(number, unit)));
        return [.. commands.Where(command => ClearOrder.Plain(command.Name).Contains(word, StringComparison.Ordinal) || ClearOrder.Plain(command.Key).Contains(word, StringComparison.Ordinal))];
    }

    // The name of a size in the list: its label in its sketch, or the word of its row.
    private string ValueName(EdgeValues.Value value)
        => value.Name
            ?? (value.Constraint is { } constraint && Sketch?.Active is { } active && SketchText.Labels(active).TryGetValue(constraint, out var label)
                ? label
                : value.Label);

    // A tool of the selected body, by its label.
    private void Use(string label, LiveBody body)
    {
        if (pieces.JointControls.Held(body.Id) && OpenJointPad(label))
            return;
        if (label == JointControls.TurnLabel && pieces.JointControls.Turns(body.Id) && pieces.JointControls.Joint is { } joint)
            pieces.NumberPad.Open(new NumericPad(_texts.Get("joint.turn"), JointControls.DegreeUnit, new PadField(_texts.Get("joint.angle"), SketchText.Number(Math.Round(TurnHandle.Degrees(joint.Value), 2, MidpointRounding.AwayFromZero) + 0.0))),
                values => { var value = TurnHandle.FromDegrees(values[0])!; return new SetJointValueAction(joint.JointId, value); }, NumberPad.Scope.Body);
        else if (label == JointControls.TurnLabel && !pieces.JointControls.Held(body.Id))
        {
            var axis = pieces.PlaceControls.ViewAxis;
            pieces.NumberPad.Open(new NumericPad(pieces.PlaceControls.TurnTitle, JointControls.DegreeUnit, new PadField(_texts.Get("joint.angle"), "0")), values => new TurnBodyAction(body.Id, axis, values[0]), NumberPad.Scope.Body);
        }
        else if (label == ConstraintCard.Label(_texts) && pieces.JointControls.Held(body.Id)) pieces.AnswerCard.Toggle(body.Id); else if (label == FunctionTool.Label(_texts)) actions.Add(new StartFunctionAction(body.Id));
        else if (label == BendingTool.Label(_texts)) pieces.NumberPad.Open(new NumericPad(BendingTool.Label(_texts), _texts.Get("strength.newton"), new PadField(_texts.Get("strength.force"), SketchText.Number(pieces.BendingTool.ForceN))), values => new AskBendingAction(body.Id, values[0]), NumberPad.Scope.Body);
        else if (label == PlaceControls.SnapLabel && !pieces.JointControls.Held(body.Id))
            actions.Add(new SnapBodyAction(body.Id));
        else if (label == PlaceControls.JointLabel && !pieces.JointControls.Held(body.Id))
            actions.Add(new JointArmAction(body.Id));
        else if (label == PlaceControls.FixHereLabel && !pieces.JointControls.Held(body.Id))
            actions.Add(new FixHereAction(body.Id));
        else if (label == PlaceControls.FaceOnFaceLabel && !pieces.JointControls.Held(body.Id))
            actions.Add(new FaceOnFaceAction(body.Id));
        else if (pieces.PlaceControls.Chooses(body.Id) && PlaceControls.JointKinds.FirstOrDefault(kind => kind.Label == label) is { Kind: { } jointKind })
            actions.Add(new JointKindAction(jointKind));
        else if (label == MoveLabel)
            pieces.NumberPad.Open(new NumericPad(_texts.Get("tool.move"), unit, new(_texts.Get("pad.step-x"), "0"), new(_texts.Get("pad.step-y"), "0"), new(_texts.Get("pad.step-z"), "0")), values => new MoveBodyAction(body.Id, values[0], values[1], values[2]), NumberPad.Scope.Body);
        else if (label == SetDistanceLabel)
            actions.Add(new EditDistanceAction(body.Id));
        else if (label == SetSizeLabel && Face?.Primitive is { } primitive)
            actions.Add(new EditSizeAction(primitive.Feature));
        else if (label == HideLabel || label == ShowLabel)
            actions.Add(new SetVisibleAction(body.Id, !body.Visible));
        else if (label == RemoveCard.Label)
            actions.Add(new RemoveBodyAction(body.Id));
        else if (label == FocusLabel)
            actions.Add(new FocusAction());
    }

    // Row S11.3: the pads of a ball and of a turning slide. A ball has its three angles in one pad. A turning slide has one pad for its turn
    // and one for its travel, because a pad has one unit. False for another kind or another command.
    private bool OpenJointPad(string label)
    {
        if (pieces.JointControls.Joint is not { } joint)
            return false;
        var (ball, slides) = (BallTurn.Is(joint.Kind), JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: false, ball: false, turningSlide: true));
        string Shown(double value) => SketchText.Number(Math.Round(value, 2, MidpointRounding.AwayFromZero) + 0.0);
        PadField Field(string name, double? value) => new(name, value is { } number ? Shown(number) : string.Empty, true);
        void Limits(string title, string padUnit, PadField[] fields, bool travel)
        {
            var pad = new NumericPad(title, padUnit, fields);
            pieces.NumberPad.Open(pad, values =>
            {
                double? Given(int index) => string.IsNullOrWhiteSpace(pad.Fields[index].Text) ? null : values[index];
                return ball ? new SetJointLimitsAction(joint, Given(0), Given(1), Given(2), false) : new SetJointLimitsAction(joint, null, Given(0), Given(1), travel);
            }, NumberPad.Scope.Body);
        }

        var turns = BallTurn.OwnLimits(joint.Limits);
        var (from, to) = (turns is null ? (double?)null : TurnHandle.Degrees(turns.Lower), turns is null ? (double?)null : TurnHandle.Degrees(turns.Upper));
        if (to < from)
            to += 360;
        switch (label)
        {
            case JointControls.TurnLabel when ball:
                var now = BallTurn.Of(joint.Value);
                pieces.NumberPad.Open(new NumericPad(_texts.Get("joint.turn"), JointControls.DegreeUnit, new(_texts.Get("joint.lean-field"), Shown(now.Lean)), new(_texts.Get("joint.toward-field"), Shown(now.Toward)), new(_texts.Get("joint.own-field"), Shown(now.Own))),
                    values => new SetJointValueAction(joint.JointId, BallTurn.From(new BallTurn.Parts(values[0], values[1], values[2]))!), NumberPad.Scope.Body);
                return true;
            case JointControls.SlideLabel when slides:
                pieces.NumberPad.Open(new NumericPad(_texts.Get(JointControls.SlideLabel), unit, new PadField(_texts.Get("joint.distance-field"), Shown(joint.Value.Distance))), values => new SetJointDistanceAction(joint.JointId, values[0]), NumberPad.Scope.Body);
                return true;
            case JointControls.LimitsLabel when ball:
                Limits(_texts.Get(JointControls.LimitsLabel), JointControls.DegreeUnit, [Field(_texts.Get("joint.lean-to"), joint.Limits?.TiltCos is { } cos ? Math.Acos(cos) * 180 / Math.PI : null), Field(_texts.Get("joint.own-from"), from), Field(_texts.Get("joint.to"), to)], false);
                return true;
            case JointControls.LimitsLabel when slides:
                Limits(_texts.Get(JointControls.LimitsLabel), JointControls.DegreeUnit, [Field(_texts.Get("joint.from"), from), Field(_texts.Get("joint.to"), to)], false);
                return true;
            case JointControls.SlideLimitsLabel when slides:
                var travel = joint.Limits is { Free: not JointLimits.FreeTravel } held ? held : null;
                Limits(_texts.Get(JointControls.SlideLimitsLabel), unit, [Field(_texts.Get("joint.from"), travel?.Lower.Distance), Field(_texts.Get("joint.to"), travel?.Upper.Distance)], true);
                return true;
            default:
                return false;
        }
    }
}
