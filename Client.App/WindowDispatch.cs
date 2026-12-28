using Design.Contracts.Sketch;
using Design.Contracts.View;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Client.Core.Picking;
using Client.Core.Sketching;
using Client.App.Ui;
using Client.Vulkan;
using Design.Core.Commands;
using Vortice.Vulkan;

namespace Client.App;

// ADR-0238 (phase P0.221, TASK-0551, finding V246 of the codebase review of 2026-12-13): the state of the scene that the actions
// and the taps of the window read. SceneRenderer gives it in the window, and SessionBodies gives it with no GPU in a test.
internal interface IWindowScene
{
    IReadOnlyList<LiveBody> LiveBodies { get; }

    IEnumerable<PickBody> PickBodies { get; }

    Design.Contracts.BodyPlacement PlacementOf(Guid bodyId);

    (double X, double Y, double Z)? Pivot(Guid bodyId);

    Guid? KeyOf(Guid bodyId);

    ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId);

    // The box with no offset of a preview.
    ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? RestBoxOf(Guid bodyId) => BoxOf(bodyId);

    ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds { get; }

    SheetPlacement.Box? SheetBox { get; }
}

// ADR-0238 item 2 (the answer of 2026-12-13, "Real state, small port"): the window effects of the actions and the taps: the size of
// the window, its camera and the dialogs of the system. A test gives a camera and records the dialogs.
internal interface IWindowPort
{
    VkExtent2D Extent { get; }

    Camera Camera { get; }

    IFileDialogs Dialogs { get; }
}

// ADR-0238 item 2: the line of the document, one text that the host and the dispatch both write.
internal sealed class MessageLine
{
    public string? Text { get; set; }
}

// ADR-0238 item 1: the parts of the window that the dispatch uses. Each one is the object that the host uses, so the dispatch and
// the frame see one state.
internal sealed record WindowParts(
    ISessionHost Host,
    IWindowScene Scene,
    IWindowPort Port,
    AppWindow Ui,
    BodyActions Actions,
    MessageLine Line,
    StepTexts Steps,
    TurnActions Turn,
    SessionSketches Sketches,
    SketchActions SketchActions,
    SessionSheets Sheets,
    SheetActions SheetActions,
    SheetCommandQueue SheetQueue,
    SessionImages Images,
    ImageActions ImageActions,
    IProposalDesk? Desk = null,
    ProjectFiles? Projects = null,
    IDocumentFiles? Document = null,
    DeviceSettings? Device = null,
    MakingDialogs? Making = null,
    Func<SavedViewRecord, byte[]>? Picture = null);

// ADR-0238 (phase P0.221, TASK-0551, finding V246 of the codebase review of 2026-12-13, the answer "Actions and taps"): the dispatch
// of the actions of the panel and the flow of the armed taps of the window. Until P0.221 this code was in SessionScreen,
// which no test runs. A test builds the dispatch on a session with SessionBodies and a fake port, sends an action or a tap, and
// reads the log of the Document.
internal sealed partial class WindowDispatch(WindowParts parts)
{
    private readonly ISessionHost _host = parts.Host;
    private readonly IWindowScene _scene = parts.Scene;
    private readonly IWindowPort _port = parts.Port;
    private readonly AppWindow _ui = parts.Ui;
    private readonly BodyActions _actions = Joined(parts);
    private readonly MessageLine _line = parts.Line;
    private readonly StepTexts _steps = parts.Steps;
    private readonly TurnActions _turn = parts.Turn;
    private readonly SessionSketches _sketches = parts.Sketches;
    private readonly SketchActions _sketchActions = parts.SketchActions;
    private readonly SessionSheets _sheets = parts.Sheets;
    private readonly SheetActions _sheetActions = parts.SheetActions;
    private readonly SheetCommandQueue _sheetQueue = parts.SheetQueue;
    private readonly SessionImages _images = parts.Images;
    private readonly ImageActions _imageActions = parts.ImageActions;
    private readonly IProposalDesk? _proposalDesk = parts.Desk;
    private readonly ProjectFiles? _projects = parts.Projects;
    private readonly IDocumentFiles? _document = parts.Document;
    private readonly DeviceSettings? _device = parts.Device;

    // ADR-0202 item 3 (phase R27, TASK-0503): the arm of "Snap".
    public SnapArm SnapArm { get; } = new();

    // ADR-0212 item 5 (phase R36, TASK-0520): the arm of "Joint". The frame reads it for the choice of the kind.
    public JointArm JointArm { get; } = new();

    // ADR-0233 item 3 (phase R38c, TASK-0545): the arm of "Face on face".
    public FaceOnFaceArm FaceArm { get; } = new();

    // ADR-0803 item 10 (row S4.1, TASK-1617): the question "does it hold". The frame shows its answer.
    public BendingChecks Bending { get; } = new();

    // Row B2.5 (TASK-0674): the one tap of « Réunir » and of « Trou ».
    internal JoinArm JoinArm { get; } = new();

    internal PartArm HoleArm { get; } = new();

    // Annex 4, "Window" (row B1.6, TASK-0669): the function of a gap and the counts of the check of the gaps.
    public FitChecks Fits { get; } = new();

    // Row B7.7 (TASK-0687): what « Fabriquer » says of each part.
    public MakingChecks Making { get; } = new();

    // ADR-0092 item 6 (TASK-0326): the accept that runs, or null. The frame shows its outcome and sets it to null.
    public Task<ProposalOutcome>? ProposalAccept { get; set; }

    // ADR-0130 item 4: the name of the selected body and the commands of the proposal of the last accept, for its outcome.
    public string? AcceptedBody { get; private set; }

    // R45 run of 2026-12-17 (TASK-0561): true when the preview of the last accept removes the selected body.
    public bool AcceptedBodyRemoved { get; private set; }

    public IReadOnlyList<Guid>? AcceptedCommands { get; private set; }

    // The cards of the waiting proposals and the preview that the last frame showed; the frame sets them.
    public IReadOnlyList<ProposalCard>? Cards { get; set; }

    // ADR-0245 item 8 (phase P12, TASK-0558): the note of an edit of a size, which the host gives; null gives no note.
    public SizeNote? SizeNote { get; set; }

    public PreviewCard? ShownPreview { get; set; }

    // ADR-0170 item 2 (phase R30d, TASK-0412): the export of a sheet that waits for the save dialog.
    public (Guid Sheet, SheetFormat Format)? ExportWaiting { get; set; }

    // ADR-0085 item 1 (TASK-0273): the sketch and the body of the edit of a sketch that makes a live extrude, or null.
    public (Guid Sketch, Guid Body)? Lifted { get; private set; }

    private Camera Camera => _port.Camera;

    private Guid? Selection => _actions.Selection;

    // Row B2.9 (TASK-0676): the orders of the command field. An order ends each arm and each open pad, because the part changes under them.
    internal OrderRun Orders => _orders ??= new OrderRun(_host, _actions, _sketchActions, _sketches, _steps, _ui.Pieces.CommandField, () =>
    {
        EndArms();
        _ui.Pieces.NumberPad.End(null);
        _ui.Pieces.AnswerCard.Close();
        SizeNote?.Start();
    }, text => _line.Text = text);

    private OrderRun? _orders;

    // Row B1.6: a new question ends each other question and each arm.
    private void EndArms()
    {
        SnapArm.End();
        JointArm.End();
        FaceArm.End();
        Bending.End();
        JoinArm.End();
        HoleArm.End();
        LidArm.End();
        RepeatArm.End();
        HollowArm.End();
        RoundArm.End();
        TongueArm.End();
        Catch.End();
        ColourCard.Open = false;
        _line.Text = null;
    }

    // One step for the person: the sheet of the library and the choice of the part.
    // A value of a part in « Fabriquer »: the pad asks it, then its commands go as one group.
    private void Set(SetMakingAction set)
    {
        if (set.Values is null)
        {
            _ui.Pieces.NumberPad.Open(Making.Pad(set), values => set with { Values = values }, NumberPad.Scope.Body);
            return;
        }

        // The same numbers again change nothing.
        if (Making.Pad(set).Fields.Select(field => field.Text).SequenceEqual(set.Values.Select(SessionDrives.Text)))
        {
            _ui.Pieces.NumberPad.End(null);
            return;
        }

        var group = Guid.NewGuid();
        _ui.Pieces.NumberPad.End(Making.Set(set, group) is { Count: > 0 } commands ? SendUnit(commands, group, WindowTexts.Say(MakingChecks.TextOf(set.Key))) : WindowTexts.Say("making.field-refused"));
    }

    private void Choose(ChooseMakingAction choice)
    {
        var group = Guid.NewGuid();
        var commands = Making.Choose(choice, group);
        if (commands.Count == 0)
            return;
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say(choice.Family == Design.Contracts.Data.DataSheetRecord.Process ? "making.step-process" : "making.step-material"));
        _line.Text = _actions.SendGroup(commands);
    }

    private string? ReportAgain(ReportAgainAction pair)
    {
        var group = Guid.NewGuid();
        var commands = Fits.Report(pair.BodyA, pair.BodyB, group);
        if (commands.Count == 0)
            return null;
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say("step.remove-intended-contact"));
        if (_actions.SendGroup(commands) is not { } refused)
            return null;
        _steps.Forget();
        return refused;
    }

    // Row B1.6: "rest" for each contact of the list, as one step of Undo.
    private string? RestContacts()
    {
        var group = Guid.NewGuid();
        var commands = Fits.Rest(group);
        if (commands.Count == 0)
            return null;
        _steps.ExpectGroup([.. commands.Select(command => command.CommandId)], group, WindowTexts.Say("step.rest-contacts"));
        if (_actions.SendGroup(commands) is not { } refused)
        {
            Fits.End();
            return null;
        }

        _steps.Forget();
        return refused;
    }

    // ADR-0238 item 3: an armed tap of the mode Scene: a sketch on a face, "Snap", "Joint" and "Face on face". True when an arm
    // took the intent. While an accept runs (held), a tap sends nothing.
    public bool TakeTap(Intent intent, bool held)
    {
        // ADR-0053 item 6: an armed tap of the mode Scene starts a sketch on the face under it.
        if (_ui.FaceArm.Take(intent, out var face))
        {
            _line.Text = held ? AcceptHold.Text : SketchOnFace(face.X, face.Y);
            return true;
        }

        // ADR-0202 items 3 and 4 (phase R27, TASK-0503): an armed tap of the mode Scene snaps the selected body to the face
        // under it; the key Escape ends the arm.
        // ADR-0212 item 4 (phase R36, TASK-0520): the snap of a mesh body takes a first tap on the body and keeps the arm, so the
        // method Snap ends the arm after a tap.
        if (SnapArm.Armed is { } armed && SnapArm.Take(intent, out var snapTap))
        {
            if (snapTap is null || held)
                SnapArm.End();
            _line.Text = snapTap is null ? null : held ? AcceptHold.Text : Snap(armed, snapTap.X, snapTap.Y);
            return true;
        }

        // ADR-0212 item 5 (phase R36, TASK-0520): an armed tap of "Joint" is a point of a rim; the key Escape ends the arm.
        if (JointArm.Take(intent, out var jointTap))
        {
            if (jointTap is null || held)
                JointArm.End();
            _line.Text = jointTap is null ? null : held ? AcceptHold.Text : JointTap(jointTap.X, jointTap.Y);
            return true;
        }

        // ADR-0233 item 3 (phase R38c, TASK-0545): an armed tap of "Face on face" is a face; the key Escape ends the arm.
        if (FaceArm.Take(intent, out var faceTap))
        {
            if (faceTap is null || held)
                FaceArm.End();
            _line.Text = faceTap is null ? null : held ? AcceptHold.Text : FaceTap(faceTap.X, faceTap.Y);
            return true;
        }

        // Row B2.5 (TASK-0674): the tap of the other part of « Réunir », and the tap of the place of « Trou ». A refused tap ends the arm.
        if (JoinArm.Body is { } first && JoinArm.Take(intent, out var joinTap))
        {
            JoinArm.End();
            _line.Text = joinTap is null ? null : held ? AcceptHold.Text : JoinTap(first, joinTap.X, joinTap.Y);
            return true;
        }

        if (HoleArm.Body is { } drilled && HoleArm.Take(intent, out var holeTap))
        {
            HoleArm.End();
            _line.Text = holeTap is null ? null : held ? AcceptHold.Text : HoleTap(drilled, holeTap.X, holeTap.Y);
            return true;
        }

        if (LidArm.Box is not null && intent is CancelIntent { ByKey: true })
        {
            LidArm.End();
            return true;
        }

        if (TakeTongueTap(intent, held) || TakeRoundTap(intent, held) || TakeHollowTap(intent, held) || TakeRepeatTap(intent, held))
            return true;

        // ADR-0803 item 10: a tap of the question "does it hold". It sends no command, so it needs no wait for an accept.
        if (Bending.Take(intent, out var bendingTap))
        {
            _line.Text = bendingTap is null ? null : TapBending(bendingTap);
            return true;
        }

        // Row B1.6: a tap of the question "Fonction". The tap of the last opposite face sends one SetFit.
        if (Fits.Take(intent, out var fitTap))
        {
            _line.Text = fitTap is null ? null : held ? AcceptHold.Text : Fits.Tap(Pick(fitTap.X, fitTap.Y), _actions.FaceAt, _host.Session, _actions.Send);
            if (fitTap is not null && Fits.Body is { } next)
                _actions.Select(next);
            return true;
        }

        return false;
    }

    // ADR-0238 item 1: the actions of the controls of the panel, as commands or as a change of the selection.
    public void Apply(IReadOnlyList<WindowAction> actions, IReadOnlyList<LiveBody> live)
    {
        ArgumentNullException.ThrowIfNull(actions);
        foreach (var action in actions)
        {
            // Row B1.6: a tool that takes the next tap ends the question "Fonction".
            if (action is SketchOnFaceAction or SnapBodyAction or JointArmAction or FixHereAction or FaceOnFaceAction or JoinAction or HoleAction or RepeatAction or HollowAction or RoundAction or TongueAction)
            {
                Fits.End();
                LidArm.End();
                JoinArm.End();
                HoleArm.End();
                if (action is not RepeatAction)
                    RepeatArm.End();
                HollowArm.End();
                RoundArm.End();
                TongueArm.End();
            }
            // A sketch takes the next taps, so the arms of « Réunir » and « Trou » end at its start.
            if (action is NewSketchAction or EditSketchAction or SketchOnSelectedFaceAction)
            {
                LidArm.End();
                if (HoleArm.Body is not null || RepeatArm.Tap.Body is not null)
                    _line.Text = null;
                RepeatArm.End();
                HollowArm.End();
                RoundArm.End();
                TongueArm.End();
                JoinArm.End();
                HoleArm.End();
                // A number pad that is open would send its command during the sketch.
                _ui.Pieces.NumberPad.End(null);
            }

            if (AcceptHold.Held(action, ProposalAccept))
            {
                _line.Text = AcceptHold.Text;
                _ui.Pieces.NumberPad.End(AcceptHold.Text);
                continue;
            }

            switch (action)
            {
                // Row B2.5: while « Réunir » waits, a choice of another part in a list gives the other part, as a tap does.
                case SelectBodyAction { Body: { } second } when JoinArm.Body is { } joined && second != joined:
                    // A join writes, so it waits for the accept of a proposal, as the tap does.
                    _line.Text = ProposalAccept is null ? _actions.Join(joined, second, JoinArm.Mode) : AcceptHold.Text;
                    JoinArm.End();
                    break;
                case SelectBodyAction select:
                    _actions.Select(select.Body);
                    break;
                // ADR-0101 items 3 and 5 (phase R17b, TASK-0315): a focus is a state of the client, so it gives no command.
                case FocusAction:
                    _actions.ToggleFocus();
                    break;
                case EndFocusAction:
                    _actions.EndFocus();
                    break;
                case RenameBodyAction rename:
                    _actions.Rename(rename.Body, rename.Name);
                    break;
                case SetVisibleAction visible:
                    _actions.SetVisible(visible.Body, visible.Visible, live);
                    break;
                case ShowAllAction:
                    _actions.ShowAll(live);
                    break;
                // ADR-0246 item 8 (phase P25, TASK-0559): a body with no dependant goes at once; else the card names them.
                case RemoveBodyAction remove:
                    RemoveBody(remove.Body);
                    break;
                case ConfirmRemoveAction confirm:
                {
                    // R45 run of 2026-12-17 (TASK-0561): the joints and the body are one step of Undo, with the name of the body.
                    var name = live.FirstOrDefault(body => body.Id == confirm.Body) is { } gone ? gone.Name ?? gone.Kind : null;
                    _line.Text = _actions.RemoveBody(confirm.Body, confirm.WithJoints,
                        (commands, group) => _steps.ExpectGroup(commands, group, StepTexts.RemoveWithJointsText(name)));
                    break;
                }
                // ADR-0246 item 9: "Remove" on a row of an unresolved dependant.
                case RemoveDependantAction dependant:
                    _line.Text = _actions.RemoveDependant(dependant.Dependant);
                    break;
                // ADR-0102 (phase P9g, TASK-0316): the project path. A change of project asks first while the document has no
                // file (item 5, Q3 A). Finding V127 of the codebase review of 2026-11-07 (b) (TASK-0271): the home screen hides
                // the line of the document, so a refusal shows in its message there (Report).
                case OpenProjectAction when _projects is not null:
                    Report(_projects.Change(_projects.OpenProject));
                    break;
                case OpenRecentAction recent when _projects is not null:
                    Report(_projects.Change(() => _projects.OpenPath(recent.Path)));
                    break;
                // Row P0.502 (TASK-0665): the work that is not saved, on the start screen, and the notice on a file.
                case OpenKeptAction kept when _projects is not null:
                    Report(_projects.Change(() => _projects.OpenKept(kept.Path)));
                    break;
                case DeleteKeptAction gone when _document is not null:
                    _document.Delete(gone.Path);
                    _ui.Pieces.KeptWork.Show(_document.Kept());
                    break;
                case CloseNoticeAction close:
                    _document?.CloseNotice(close.Notice);
                    break;
                case SaveAsAction when _projects is not null:
                    Report(_projects.SaveAs());
                    break;
                // ADR-0205 item 2 (phase R34, TASK-0508): the phone writes the document to its content address.
                case SaveAction when _projects is not null:
                    Report(_projects.Save());
                    break;
                case MakeFilesAction when parts.Making is not null:
                    Report(parts.Making.Make());
                    break;
                case MakePictureAction when _projects is not null && parts.Picture is { } picture:
                    Report(MakePicture(_projects, picture));
                    break;
                case ShowMakingAction why:
                    EndArms();
                    Making.Ask(why.Body);
                    break;
                case WiringAction wiring:
                    Wire(wiring);
                    break;
                case ChangeOrdersAction change:
                    SessionMotion.Ask(change);
                    break;
                case DriveAction drive:
                    Drive(drive);
                    break;
                case FloorAction floor:
                    Floor(floor);
                    break;
                case AddMaterialAction material:
                    AddMaterial(material);
                    break;
                case ExportShoppingAction shopping:
                    if (_projects is not null)
                        Report(_projects.ExportShopping(shopping.Table));
                    break;
                case NamedSizeAction size:
                    SendNamedSize(size.Work);
                    break;
                case OpenBalanceAction:
                    if (!_ui.Pieces.FloorTool.Open)
                        _ui.Pieces.FloorTool.Toggle();
                    break;
                case SetMakingAction set:
                    Set(set);
                    break;
                case ChooseMakingAction choice:
                    Choose(choice);
                    break;
                case ExportStlAction when _projects is not null:
                    Report(_projects.Export());
                    break;
                // ADR-0268 item 1 (phase K6c, TASK-0584).
                case ExportStepAction when _projects is not null:
                    Report(_projects.ExportStep());
                    break;
                case ExportCompleteAction when _projects is not null:
                    Report(_projects.ExportComplete());
                    break;
                case AnswerAction answer when _projects is not null:
                    Report(_projects.Answer(answer.Answer));
                    break;
                // ADR-0083 D1 and D6 (TASK-0259): the dialog of the system, a new part, the home screen and the frame.
                case ImportStlAction:
                    Report(_projects is not null ? _projects.Change(_projects.ImportStl) : ImportStl());
                    break;
                case NewPartAction when _document is not null:
                    Report(_projects is not null ? _projects.Change(NewPart) : NewPart());
                    break;
                case HomeAction when _document is not null:
                    _document.Home = true;
                    SessionScreen.ShowStartHome(_ui, _document);
                    break;
                case ExampleAction example:
                    _line.Text = AddExample(example.Example) ?? _line.Text;
                    break;
                case CloseHomeAction when _document is not null:
                    _document.Home = false;
                    _ui.Pieces.StartSheet.Hide();
                    break;
                // ADR-0222 item 2: the camera of a new document (SessionScene), framed on the bodies.
                case HomeViewAction:
                    SessionScene.ShowHomeView(Camera);
                    FrameBodies();
                    break;
                // ADR-0167 items 2 and 5 (phase R30b, TASK-0407): a view to the first live sheet, or the pad of a new sheet; the
                // pad gives the new sheet or the scale of each view. Finding V196 of the codebase review of 2026-11-18
                // (TASK-0410): "Add to sheet" and the new sheet of the pad go to the queue too. Finding V197 (TASK-0410): the box
                // is that of the bodies that the sheet draws.
                case AddToSheetAction add when _sheetActions is { } addToSheet:
                    _sheets.Apply();
                    if (_scene.SheetBox is not { } bounds)
                        _line.Text = WindowTexts.Say("sheet.needs-body");
                    else if (_sheets.Live.FirstOrDefault() is { } first)
                        _sheetQueue.Send(() => addToSheet.Add(first, add.Views, bounds));
                    else
                        _ui.Pieces.DrawingPage.OpenSheetPad(add.Views, bounds);
                    break;
                case CreateSheetAction create when _sheetActions is { } createSheet && _scene.SheetBox is { } box:
                    var sheetName = WindowTexts.Say("sheet.name", _sheets.Live.Count + 1);
                    _sheetQueue.Send(() => createSheet.Create(sheetName, create.Paper, create.Landscape,
                        (create.ScaleNumerator, create.ScaleDenominator), create.Views, box));
                    break;
                // ADR-0168 items 2 to 5 (phase R30c, TASK-0408): the commands of the sheet page and of the pad of the scale go to
                // the queue, which sends them on the thread pool (finding V196 of the codebase review of 2026-11-18).
                case ScaleSheetAction { Sheet: { } sheetOfView, View: { } scaledView } scale when _sheetActions is { } viewActions:
                    _sheetQueue.Send(() => viewActions.ScaleView(sheetOfView, scaledView, (scale.ScaleNumerator, scale.ScaleDenominator)));
                    break;
                case ScaleSheetAction scale when _sheetActions is { } scaleActions && _sheets.Live.FirstOrDefault() is { } scaled:
                    _sheetQueue.Send(() => scaleActions.Scale(scaled, (scale.ScaleNumerator, scale.ScaleDenominator)));
                    break;
                case SheetMoveAction move when _sheetActions is { } moveActions:
                    _sheetQueue.Send(() => moveActions.Move(move.Sheet, move.View, move.X, move.Y, move.Aligned));
                    break;
                case SheetRemoveAction remove when _sheetActions is { } removeActions:
                    _sheetQueue.Send(() => removeActions.Remove(remove.Sheet, remove.View));
                    break;
                case SheetLinesAction lines when _sheetActions is { } lineActions:
                    _sheetQueue.Send(() => lineActions.Lines(lines.Sheet, lines.View, lines.HiddenLines, lines.CentreLines));
                    break;
                // ADR-0171 item 4 (TASK-0413): "Section" of the sheet page, off the frame thread.
                case SheetSectionAction section when _sheetActions is { } sectionActions:
                    _sheetQueue.Send(() => sectionActions.Section(section.Sheet, section.View, section.Look, (section.PointX, section.PointY, section.PointZ), section.X, section.Y));
                    break;
                // ADR-0170 item 2 (phase R30d, TASK-0412): the save dialog of the system for the file of the sheet, also on the phone,
                // where it is the document picker of Android.
                case SheetExportAction export:
                    var exportName = _sheets.Live.FirstOrDefault(live => live.Id == export.Sheet)?.Name ?? "Sheet";
                    var (exportFilter, exportPattern) = SheetExports.Filter(export.Format);
                    var exportProject = _host.FileName is not null ? _host.Session.FilePath : null;
                    if (_port.Dialogs.Save(exportFilter, exportPattern, SheetExports.Purpose(export.Format), SheetExports.Location(exportProject, exportName, export.Format)))
                        ExportWaiting = (export.Sheet, export.Format);
                    else
                        _line.Text = ProjectFiles.Busy;
                    break;
                case SheetAddAtAction addAt when _sheetActions is { } addActions:
                    var addBox = _scene.SheetBox;
                    _sheetQueue.Send(() => addActions.AddAt(addAt.Sheet, addAt.View, addAt.X, addAt.Y, addBox));
                    break;
                // ADR-0176 item 5 (phase R30e, TASK-0421): "Put on sheet" goes to the queue of the sheet, off the frame thread.
                case PutOnSheetAction put when _sheetActions is { } valueActions:
                    _sheetQueue.Send(() => valueActions.PutOnSheet(put.View, put.Value));
                    break;
                case FrameAction:
                    FrameBodies();
                    break;
                // ADR-0601 item 4 (row B2.3, TASK-1202): the place of the answer card is a setting of the device.
                case KeepAnswerPlaceAction keep:
                    if (_device is not null)
                        _device.AnswerCard = (keep.Place, keep.Folded);
                    break;
                // Row B2.7 (TASK-0672): the open lists are a setting of the device.
                case KeepListsAction keep:
                    if (_device is not null)
                        _device.OpenLists = keep.Lists;
                    break;
                // Row B2.8 (TASK-0673): the choices of the bar, of the ring and of the contact are a setting of the device.
                case KeepChoicesAction keep:
                    if (_device is not null)
                        _device.WindowChoices = keep.Choices;
                    break;
                // ADR-0137 item 4 (phase R21a, TASK-0369): a flat view, or the return to the view with perspective.
                case FlatViewAction { View: { } view }:
                    Camera.ShowFlat(view);
                    break;
                case FlatViewAction:
                    Camera.ShowPerspective();
                    break;
                // ADR-0092 item 6 (TASK-0326): the person accepts or rejects the waiting proposal; one accept at a time.
                case AcceptProposalAction accept when _proposalDesk is { } desk && ProposalAccept is null:
                    // ADR-0127 item 2: each named value of the card gives the text of its step.
                    if (Cards?.FirstOrDefault(card => card.Id == accept.Proposal) is { } card)
                    {
                        foreach (var (command, text) in StepTexts.ProposalTexts(card))
                            _steps.Expect(command, text);
                        // ADR-0188 item 3 (phase P16, TASK-0463): the commands of the proposal are one step of undo, with the
                        // identifier of the proposal as their group; a step of several commands has the summary as its text.
                        if (card.CommandIds is { } ids)
                            _steps.ExpectGroup(ids, card.Id, ids.Count > 1 ? card.Summary : null);
                    }

                    AcceptedBody = _scene.LiveBodies.FirstOrDefault(live => live.Id == Selection) is { } chosen ? chosen.Name ?? chosen.Kind : null;
                    // R45 run of 2026-12-17 (TASK-0561): the preview that the person saw removes the selected body.
                    AcceptedBodyRemoved = Selection is { } picked && ShownPreview is { Bodies: { } previewed } previewCard
                        && previewCard.Proposal == accept.Proposal && previewed.Removed.Any(body => body.Handle.Id == picked);
                    AcceptedCommands = Cards?.FirstOrDefault(card => card.Id == accept.Proposal)?.CommandIds;
                    // ADR-0188 items 6 and 9: the version of the preview that the last frame showed, so the accept compares with the
                    // result that the person saw; null when the frame showed no preview of this proposal. The frame draws the shapes
                    // of "Both" also when no panel shows (a folded card, the sheet page), and the shapes count
                    // (finding V237 of the codebase review of 2026-11-25, TASK-0473).
                    var seen = ShownPreview is { } shown && shown.Proposal == accept.Proposal ? shown.Version : (long?)null;
                    ProposalAccept = Task.Run(() => desk.Accept(accept.Proposal, seen));
                    break;
                case RejectProposalAction reject when _proposalDesk is { } desk && ProposalAccept is null:
                    var refusal = desk.Reject(reject.Proposal, reject.Reason, reject.Text);
                    // Row B2.13 (TASK-0680): a refusal with a reason or with words asks the assistant for a change.
                    var asked = refusal.State == "rejected" && (reject.Text is not null || reject.Reason is not null and not "later");
                    _ui.Pieces.ProposalPanel.Say(asked ? WindowTexts.Say("proposal.asked") : refusal.Text);
                    break;
                case OrderAction order:
                    Orders.Run(order.Text, live);
                    break;
                case OrderChoiceAction choice:
                    Orders.Choose(choice.Index);
                    break;
                case OrderAgainAction again:
                    Orders.Again(again.Part);
                    break;
                case UndoAction:
                    _line.Text = _actions.Undo();
                    break;
                case RedoAction:
                    _line.Text = _actions.Redo();
                    break;
                case CreateBoxAction box:
                    _ui.Pieces.NumberPad.End(_actions.CreateBox(box.X, box.Y, box.Z));
                    break;
                case CreateCylinderAction cylinder:
                    _ui.Pieces.NumberPad.End(_actions.CreateCylinder(cylinder.Radius, cylinder.Height));
                    break;
                case CreateConeAction cone:
                    _ui.Pieces.NumberPad.End(_actions.CreateCone(cone.Radius, cone.Height));
                    break;
                case CreateSphereAction sphere:
                    _ui.Pieces.NumberPad.End(_actions.CreateSphere(sphere.Radius));
                    break;
                case CreateTorusAction torus:
                    _ui.Pieces.NumberPad.End(_actions.CreateTorus(torus.Radius, torus.TubeRadius));
                    break;
                case MoveBodyAction move:
                    _ui.Pieces.NumberPad.End(_actions.Move(move.Body, move.Dx, move.Dy, move.Dz));
                    break;
                case JoinAction join:
                    EndArms();
                    _actions.Select(join.Body);
                    JoinArm.Mode = JoinMode.Union;
                    JoinArm.Arm(join.Body);
                    break;
                case JoinModeAction way:
                    JoinArm.Mode = way.Mode;
                    break;
                case CloseJoinAction:
                    JoinArm.End();
                    _line.Text = null;
                    break;
                case CatchAction question:
                    AskCatch(question.Body);
                    break;
                // Row B7.13 (TASK-0695): the tool « Caméra et lumière ».
                case ColourAction when ColourCard.Open:
                    ColourCard.Open = false;
                    break;
                case ColourAction:
                    OpenColour();
                    break;
                case ChooseColourAction choose:
                    ChooseColour(choose.Colour);
                    break;
                case CopyColourAction:
                    CopyColour();
                    break;
                case CameraLightAction when CameraLight.Open:
                    CameraLight.Open = false;
                    break;
                case CameraLightAction:
                    OpenCameraLight();
                    break;
                case ShowViewAction recalled:
                    ShowView(recalled.View);
                    break;
                case KeepViewAction kept:
                    _line.Text = KeepView(kept.View, kept.Name);
                    break;
                case RenameViewAction renamed:
                    _line.Text = RenameView(renamed.View, renamed.Name);
                    break;
                case RemoveViewAction gone:
                    _line.Text = RemoveView(gone.View);
                    break;
                case FollowAction follow:
                    SetFollowed(follow.Body);
                    break;
                case LensAction lens:
                    SetLens(lens.Lens);
                    break;
                case TiltBoxAction tilt:
                    Catch.Turn(tilt.Degrees);
                    break;
                case AddCatchAction:
                    AddCatch();
                    break;
                case ChooseCatchMaterialAction choose:
                    _actions.Select(choose.Body);
                    _ui.Pieces.SpaceBar.Go(Space.Make);
                    break;
                case FillingAction filling:
                    Fill(filling);
                    break;
                case LidAction lid:
                    OpenLid(lid.Body);
                    break;
                case LidFieldAction field:
                    OpenLidField(field.Field);
                    break;
                case SlantLipAction slant:
                    SlantLip(slant.Box);
                    break;
                case LidChoiceAction choice:
                    ChooseLid(choice);
                    break;
                case TurnLidAction turned:
                    TurnLid(turned.Open);
                    break;
                case CloseLidAction:
                    LidArm.End();
                    break;
                case HoleAction drill:
                    EndArms();
                    _actions.Select(drill.Body);
                    HoleArm.Arm(drill.Body);
                    _line.Text = WindowTexts.Say("hole.armed");
                    break;
                case DrillAction hole:
                    _ui.Pieces.NumberPad.End(_scene.PlacementOf(hole.Body) != hole.At ? WindowTexts.Say("hole.moved")
                        : _actions.Hole(hole.Body, hole.Face, hole.Point, hole.Diameter, hole.Depth));
                    break;
                case RepeatAction repeat:
                    OpenRepeat(repeat);
                    break;
                case RepeatFieldAction ribField:
                    OpenRepeatField(ribField.Field);
                    break;
                case RepeatNumberAction number:
                    ChooseRepeat(number);
                    break;
                case RepeatChoiceAction ribChoice:
                    RepeatArm.Choose(ribChoice.Choice);
                    break;
                case RepeatButtonAction pressed:
                    PressRepeat(pressed.Button);
                    break;
                case TongueAction tongue:
                    OpenTongue(tongue);
                    break;
                case TongueFunctionAction function:
                    TongueArm.Function = function.Function;
                    break;
                case TongueNumberAction number:
                    _ui.Pieces.NumberPad.End(TongueArm.Give(number.Height, number.Value) ? null : WindowTexts.Say("hollow.number"));
                    break;
                case TongueButtonAction pressed:
                    PressTongue(pressed.Button);
                    break;
                case RoundAction round:
                    OpenRound(round);
                    break;
                case RoundKindAction kind:
                    (RoundArm.Bevel, RoundArm.Note) = (kind.Bevel, null);
                    break;
                case RoundNumberAction size:
                    RoundArm.Note = null;
                    _ui.Pieces.NumberPad.End(RoundArm.Give(size.Value) ? null : WindowTexts.Say("hollow.number"));
                    break;
                case RoundButtonAction rounded:
                    PressRound(rounded.Button);
                    break;
                case HollowAction hollow:
                    OpenHollow(hollow);
                    break;
                case HollowFieldAction inside:
                    OpenHollowField(inside.Field);
                    break;
                case HollowNumberAction given:
                    ChooseHollow(given);
                    break;
                case HollowChoiceAction emptied when HollowArm.Active:
                    HollowArm.Choose(emptied.Choice);
                    break;
                case HollowButtonAction hollowed:
                    PressHollow(hollowed.Button);
                    break;
                case SketchOnSelectedFaceAction:
                    _line.Text = SketchOnSelectedFace();
                    break;
                case EditDistanceAction editDistance when _actions.Distance(editDistance.Body) is { } distance:
                    _ui.Pieces.SizeLabels.Distance(editDistance.Body, SketchText.Number(distance), _host.Session.LengthUnit);
                    break;
                // ADR-0245 item 7 (phase P12, TASK-0558): the pad of the size in effect, and the new size from it.
                case EditSizeAction editSize when _actions.Size(editSize.Feature) is { } size:
                    _ui.Pieces.NumberPad.OpenSize(editSize.Feature, size.Kind, size.Values);
                    break;
                case SetBoxSizeAction setBox:
                    SendSize(StepTexts.BoxSizeText(setBox.SizeX, setBox.SizeY, setBox.SizeZ),
                        command => _actions.SetBoxSize(setBox.Box, setBox.SizeX, setBox.SizeY, setBox.SizeZ, command));
                    break;
                case SetCylinderSizeAction setCylinder:
                    SendSize(StepTexts.CylinderSizeText(setCylinder.Radius, setCylinder.Height),
                        command => _actions.SetCylinderSize(setCylinder.Cylinder, setCylinder.Radius, setCylinder.Height, command));
                    break;
                case SetConeSizeAction setCone:
                    SendSize(StepTexts.CylinderSizeText(setCone.Radius, setCone.Height), command => _actions.SetConeSize(setCone.Cone, setCone.Radius, setCone.Height, command));
                    break;
                case SetSphereSizeAction setSphere:
                    SendSize(StepTexts.SphereSizeText(setSphere.Radius), command => _actions.SetSphereSize(setSphere.Sphere, setSphere.Radius, command));
                    break;
                // ADR-0127 item 2: a value of the window gives the text of its step, as "C3 = 75". ADR-0129 item 3 (V177): for the
                // identifier of its command.
                // ADR-0199 item 2 (phase R23, TASK-0497): the pad of the angle of a pivot sends one SetJointValue.
                case SetJointValueAction setJoint:
                    _ui.Pieces.NumberPad.End(_turn.Send(setJoint.Joint, setJoint.Value));
                    break;
                case SetJointDistanceAction setSlide:
                    _ui.Pieces.NumberPad.End(_turn.SendDistance(setSlide.Joint, setSlide.Distance));
                    break;
                case SetJointLimitsAction setLimits:
                    _ui.Pieces.NumberPad.End(_turn.SendLimits(setLimits.Joint, setLimits.Lean, setLimits.From, setLimits.To, setLimits.Travel));
                    break;
                // ADR-0202 items 2 and 3 (phase R27, TASK-0503): the pad "Turn" of a body sends one PlaceBody, and "Snap" arms the
                // next tap.
                case TurnBodyAction turnBody:
                    _ui.Pieces.NumberPad.End(TurnBody(turnBody));
                    break;
                case AskStrengthAction whole:
                    AskStrength(whole.Body);
                    break;
                case ExaggerateAction exaggerate:
                    Bending.Whole.Exaggerate(exaggerate.Factor);
                    break;
                case StopMotionAction:
                    MotionChecks.Stop();
                    break;
                case ProgramAction program:
                    Program(program);
                    break;
                case KeepRunAction:
                    KeepRun();
                    break;
                case SeeMotionAction see:
                    if (see.Time is { } time)
                        _ui.Pieces.PlayBar.Go(time);
                    if (see.Body is { } ofLine)
                        _actions.Select(ofLine);
                    break;
                case FixMotionAction:
                    MotionChecks.Fix();
                    break;
                case ApplyMotionFixAction take:
                    TakeFix(take.Number);
                    break;
                case StrengthDetailAction:
                    Bending.Whole.Turn();
                    break;
                case AskBendingAction ask:
                    var valid = ask.ForceN is > 0 and <= 1e6;
                    _ui.Pieces.NumberPad.End(valid ? null : WindowTexts.Say("strength.force-invalid"));
                    if (valid)
                    {
                        SnapArm.End();
                        JointArm.End();
                        FaceArm.End();
                        Fits.End();
                        JoinArm.End();
                        HoleArm.End();
                        LidArm.End();
                        RepeatArm.End();
                        HollowArm.End();
                        RoundArm.End();
                        TongueArm.End();
                        Catch.End();
                        _line.Text = null;
                        Bending.Ask(ask.Body, ask.ForceN, _scene.PlacementOf(ask.Body));
                    }

                    break;
                // Annex 4, "Window" (row B1.6): the steps of the question "Fonction". A choice sends one command, as an agent sends it.
                case StartFunctionAction start:
                    EndArms();
                    Fits.Start(start.Body, Selection == start.Body ? _actions.Face : null);
                    break;
                case ChooseFunctionAction choose:
                    _line.Text = Fits.Choose(choose.Function, _host.Session, _actions.Send);
                    break;
                case UseOppositeFacesAction:
                    _line.Text = Fits.UseOpposite(_host.Session, _actions.Send);
                    break;
                case TouchOppositeFacesAction:
                    _line.Text = null;
                    if (Fits.TouchOpposite() is { } firstBody)
                        _actions.Select(firstBody);
                    break;
                case OpenFitLineAction open:
                    EndArms();
                    if (Fits.Open(open.Line, live) is { } opened)
                        _actions.Select(opened);
                    break;
                case OpenWallAction wall:
                    EndArms();
                    if (Fits.OpenWall(wall.Body))
                        _actions.Select(wall.Body);
                    break;
                // ADR-0309 item 5: « C'est voulu » and « Signaler de nouveau » are one step of Undo each.
                case OpenKeptPairAction kept:
                    EndArms();
                    if (Fits.OpenKept(kept.BodyA, kept.BodyB, live) is { } keptBody)
                        _actions.Select(keptBody);
                    break;
                case KeepContactAction keep:
                    _line.Text = _actions.Send(new AddIntendedContactCommand { CommandId = Guid.NewGuid(), BodyIdA = keep.BodyA, BodyIdB = keep.BodyB, Note = "" });
                    break;
                case ReportAgainAction again:
                    _line.Text = ReportAgain(again);
                    break;
                case ListContactsAction:
                    EndArms();
                    Fits.ListContacts();
                    break;
                case RestContactsAction:
                    _line.Text = RestContacts();
                    break;
                case CloseFunctionAction:
                    if (JointArm.Ready)
                        _line.Text = JointArm.StoppedMessage;
                    EndArms();
                    Fits.End();
                    break;
                case SnapBodyAction snapBody:
                    _line.Text = ArmSnap(snapBody.Body);
                    break;
                // ADR-0212 item 5 (phase R36, TASK-0520): "Joint" arms the six taps, and a kind after them sends one AddJoint.
                case JointArmAction jointArm:
                    _line.Text = ArmJoint(jointArm.Body);
                    break;
                case JointKindAction jointKind:
                    _line.Text = SendJoint(jointKind.Kind);
                    break;
                // ADR-0233 items 2 and 3 (phase R38c, TASK-0545): "Fix here" and "Face on face" arm their taps.
                case FixHereAction fixHere:
                    _line.Text = ArmFixHere(fixHere.Body);
                    break;
                case FaceOnFaceAction faceOnFace:
                    _line.Text = ArmFaceOnFace(faceOnFace.Body);
                    break;
                case SetDistanceAction setDistance:
                    var distanceCommand = Guid.NewGuid();
                    _steps.Expect(distanceCommand, StepTexts.DistanceText(setDistance.Distance));
                    _ui.Pieces.NumberPad.End(_actions.SetDistance(setDistance.Body, setDistance.Distance, distanceCommand));
                    _steps.Forget();
                    break;
                case SetBodyValueAction bodyValue:
                    var bodyCommand = Guid.NewGuid();
                    if (StepTexts.ValueText(_sketches.Live, bodyValue.Constraint, [bodyValue.Value]) is { } bodyText)
                        _steps.Expect(bodyCommand, bodyText);
                    _ui.Pieces.NumberPad.End(_sketchActions.SetValueOf(bodyValue.Sketch, bodyValue.Constraint, bodyValue.Value, bodyCommand));
                    _steps.Forget();
                    break;
                case PlaceImageAction place:
                    _imageActions.Place(place.Path, place.Datum);
                    break;
                case StartCalibrationAction start:
                    _imageActions.StartCalibration(start.Image);
                    break;
                case CalibrateImageAction calibrate:
                    _imageActions.Calibrate(calibrate.Distance);
                    break;
                case CancelCalibrationAction:
                    _imageActions.Cancel();
                    break;
                case ProposeContourAction propose:
                    _imageActions.Propose(propose.Image, _images.Live);
                    break;
                // ADR-0047 item 4: an accept makes the new sketch the active sketch, so the person edits it.
                case AcceptContourAction:
                    if (_imageActions.Accept(_images.Live) is { } accepted && _sketchActions is { } editing)
                    {
                        editing.Edit(accepted.Sketch);
                        Face(accepted.Datum);
                    }
                    break;
                case RejectContourAction:
                    _imageActions.Reject();
                    break;
                default:
                    ApplySketch(action);
                    break;
            }
        }
    }

    // The frame of the camera on the live bodies, as the first body gives it (ADR-0029 item 8). ADR-0140 item 2 (phase R21c,
    // TASK-0372): in the free part of the scene of the last frame of the window.
    public void FrameBodies()
    {
        var window = _port.Extent;
        if (_scene.Bounds is { } box && window.height > 0)
        {
            Camera.Frame(box.Min, box.Max, (float)window.width / window.height, _ui.FreePart());
            WithFollowed();
        }
    }

    // The nearest visible body under a point of the window, or null (ADR-0029 item 1), with the point and the normal of
    // the hit, so that a second tap names the face (ADR-0075 item 2).
    public PickHit? Pick(double x, double y)
    {
        var window = _port.Extent;
        if (window.width == 0 || window.height == 0)
            return null;

        return Picker.Nearest(Picker.RayThrough(Camera, x, y, window.width, window.height), _scene.PickBodies);
    }

    private string? JoinTap(Guid first, double x, double y)
        => Pick(x, y) is { } other && other.Id != first ? _actions.Join(first, other.Id, JoinArm.Mode) : WindowTexts.Say("join.not-other");

    // Row B2.5: a hole starts on a plane face of the part in the hand, and the pad asks its diameter and its depth.
    private string? HoleTap(Guid body, double x, double y)
    {
        if (Pick(x, y) is not { } hit || hit.Id != body)
            return WindowTexts.Say("hole.not-part");
        if (_actions.FaceAt(hit) is not { } face)
            return WindowTexts.Say("hole.not-face");
        // The face and the point are in the coordinates of the world at this placement. The apply compares it (DrillAction).
        var (placement, point) = (_scene.PlacementOf(body), hit.Point);
        _ui.Pieces.NumberPad.Open(new NumericPad(WindowTexts.Say("tool.hole"), _host.Session.LengthUnit, new(WindowTexts.Say("hole.diameter"), "5"), new(WindowTexts.Say("hole.depth"), "0")),
            values => new DrillAction(body, face, point, values[0], values[1], placement), NumberPad.Scope.Body);
        return null;
    }

    // Row B2.5: each arm ends with its part, and the card of « Réunir » shows while its arm waits.
    public void ShowJoin(FunctionTool card)
    {
        if (HoleArm.Body is { } holed && (Selection != holed || !_scene.LiveBodies.Any(live => live.Id == holed && live.Visible)))
        {
            HoleArm.End();
            _line.Text = null;
        }

        if (JoinArm.Body is not { } body)
            return;
        if (Selection != body || _scene.LiveBodies.FirstOrDefault(live => live.Id == body) is not { } part)
            JoinArm.End();
        else
            card.Show(body, JoinArm.Sheet(), []);
    }

    // ADR-0245 items 7 and 8 (phase P12, TASK-0558): a new size from the pad, with the text of its step. An applied edit starts
    // the note of what it changed; a rejection stays on the pad.
    // ADR-0246 item 8: the dependants of the body, read when the person taps "Remove".
    private void RemoveBody(Guid body)
    {
        var dependants = _actions.DependantsOf(body);
        if (dependants.Count == 0)
        {
            _line.Text = _actions.RemoveBody(body, false);
            return;
        }

        var joints = BodyActions.JointsOf(dependants, _actions.GroupJoints()).Count > 0;
        _ui.Pieces.AnswerCard.Close();
        _ui.Pieces.RemoveCard.Ask(body, [.. dependants.Select(DependantTexts.Of)], joints);
    }

    private void SendSize(string text, Func<Guid, string?> send)
    {
        var command = Guid.NewGuid();
        var rows = Selection is { } sized ? RepeatPlace.Rows(_host.Session, sized) : new Dictionary<Guid, int>();
        _steps.Expect(command, text);
        var rejection = send(command);
        if (rejection is null)
        {
            SizeNote?.Start();
            _line.Text = Followed(rows) ?? _line.Text;
        }

        _ui.Pieces.NumberPad.End(rejection);
        // The number has a formula: the page says which size it follows, and offers to change it or to detach the number.
        if (rejection?.Contains(Design.Core.DiagnosticCodes.NamedSizeLinked, StringComparison.Ordinal) == true)
        {
            _ui.Pieces.NumberPad.Close();
            _ui.Pieces.OpenSizes(true);
        }

        _steps.Forget();
    }

    // ADR-0053 item 6: the pick under the tap, then the face, the datum and the sketch. It gives the message of a tap
    // that hits no body or of a refusal, or null.
    // ADR-0202 item 4: the snap of a tap. A change of the armed body since the arm, a tap on no body and a tap on the armed body
    // send nothing (SnapArm.Refusal).
    // ADR-0212 item 4 (phase R36, TASK-0520): the first tap of the snap of a mesh body gives the connector of the child, and the arm
    // waits for the next tap; a side on a mesh body gives the connector of its tap (MeshTap.Frame) in place of a face.
    private string? Snap((Guid Body, Design.Contracts.Sketch.DatumReference? Face, Design.Contracts.BodyPlacement Placement) armed, double x, double y)
    {
        var child = SnapArm.WaitsForChild;
        var childMesh = SnapArm.ChildMesh;
        if (!child)
            SnapArm.End();
        var live = _scene.LiveBodies.Any(body => body.Id == armed.Body);
        var placement = live ? _scene.PlacementOf(armed.Body) : (Design.Contracts.BodyPlacement?)null;
        var hit = Pick(x, y);
        if (child)
        {
            if (SnapArm.ChildRefusal(armed, _actions.Selection, placement, hit?.Id) is { } stopped)
            {
                SnapArm.End();
                return stopped;
            }

            return SnapArm.TakeChild(MeshTap.Frame(hit!.Value, placement!.Value));
        }

        if (SnapArm.Refusal(armed, _actions.Selection, _actions.Face, placement, hit?.Id) is { } refusal)
            return refusal;
        var parentMesh = IsMesh(hit!.Value.Id) ? MeshTap.Frame(hit.Value, _scene.PlacementOf(hit.Value.Id)) : null;
        return _actions.Snap(armed.Body, armed.Face, hit.Value, childMesh, parentMesh);
    }

    // ADR-0202 item 3: "Snap" arms the next tap with the selected body, its selected face and its placement now. ADR-0212 item 4: a
    // mesh body arms with no face, and the first tap is on the body; each arm ends the arm of "Joint".
    private string? ArmSnap(Guid body)
    {
        JointArm.End();
        FaceArm.End();
        var selected = _actions.Selection == body ? body : (Guid?)null;
        return IsMesh(body)
            ? SnapArm.ArmMesh(selected, _scene.PlacementOf(body))
            : SnapArm.Arm(selected, _actions.Face, _scene.PlacementOf(body));
    }

    // ADR-0212 item 1: true for a live mesh body.
    private bool IsMesh(Guid body)
        => _scene.LiveBodies.FirstOrDefault(live => live.Id == body) is { } shown && !Design.Core.ExactSolid.HasExactSolid(shown.Kind);

    // ADR-0212 item 5: "Joint" arms the six taps for the selected mesh body, and ends the arm of "Snap". ADR-0228 item 4 (phase
    // P11c1, TASK-0540): and a joint as placed for each selected body.
    private string? ArmJoint(Guid body)
    {
        if (_actions.Selection != body)
            return null;
        SnapArm.End();
        FaceArm.End();
        return JointArm.Arm(body, IsMesh(body));
    }

    // ADR-0233 item 2 (phase R38c, TASK-0545): "Fix here" arms a fixed joint as placed for the selected body; each arm ends the others.
    private string? ArmFixHere(Guid body)
    {
        if (_actions.Selection != body)
            return null;
        SnapArm.End();
        FaceArm.End();
        return JointArm.ArmFixHere(body);
    }

    // ADR-0233 item 3: "Face on face" arms the two taps for the selected body.
    private string? ArmFaceOnFace(Guid body)
    {
        if (_actions.Selection != body)
            return null;
        SnapArm.End();
        JointArm.End();
        return FaceArm.Arm(body);
    }

    // ADR-0233 item 3: a tap of the arm of "Face on face": the hit under it, whether its body is a mesh body, its placement now, and
    // the named face under a hit on a native body. The second tap sends one AddJoint of the kind "planar".
    private string? FaceTap(double x, double y)
    {
        var window = _port.Extent;
        if (window.width == 0 || window.height == 0)
        {
            FaceArm.End();
            return null;
        }

        var ray = Picker.RayThrough(Camera, x, y, window.width, window.height);
        var hit = Picker.Nearest(ray, _scene.PickBodies);
        var mesh = hit is { } on && IsMesh(on.Id);
        var face = hit is { } native && !mesh ? _actions.JointFaceAt(native) : null;
        var message = FaceArm.Tap(hit, mesh, hit is { } at ? _scene.PlacementOf(at.Id) : Design.Contracts.BodyPlacement.Identity, face);
        if (!FaceArm.Ready)
            return message;
        return FaceArm.Send() is { } joint
            ? _actions.AddFaceOnFace(joint.Child, joint.ChildFace, joint.ChildMesh, joint.Parent, joint.ParentFace, joint.ParentMesh)
            : null;
    }

    // ADR-0212 items 5 and 6: a tap of the arm of "Joint": the hit under it, whether its body is a mesh body, its placement now, and
    // the direction to the eye, the ray of the tap reversed.
    private string? JointTap(double x, double y)
    {
        var window = _port.Extent;
        if (window.width == 0 || window.height == 0)
        {
            JointArm.End();
            return null;
        }

        var ray = Picker.RayThrough(Camera, x, y, window.width, window.height);
        var hit = Picker.Nearest(ray, _scene.PickBodies);
        var mesh = hit is { } on && IsMesh(on.Id);
        // ADR-0228 item 4: the face under a first tap on another native body, for a joint as placed.
        var face = hit is { } other && !mesh && other.Id != JointArm.Child ? _actions.JointFaceAt(other) : null;
        var message = JointArm.Tap(hit, mesh, hit is { } at ? _scene.PlacementOf(at.Id) : Design.Contracts.BodyPlacement.Identity,
            (-ray.Direction.X, -ray.Direction.Y, -ray.Direction.Z), face);
        // ADR-0233 item 2 (phase R38c, TASK-0545): the arm of "Fix here" has its kind, so its parent connector sends the joint.
        return JointArm.Ready && JointArm.Kind is { } kind ? SendJoint(kind) : message;
    }

    // Row S11.3: the card of the kinds, after the taps. The command field alone had them, and each other press ends the arm.
    public void ShowJointKinds(WindowFrame pieces)
    {
        ArgumentNullException.ThrowIfNull(pieces);
        if (!JointArm.Ready || JointArm.Child is not { } child || pieces.NumberPad.Pad is not null)
            return;
        var kinds = new List<FunctionTool.Choice>();
        foreach (var (label, kind) in PlaceControls.JointKinds)
            kinds.Add(new(WindowTexts.Say(label), new JointKindAction(kind)));
        pieces.FunctionTool.Show(child, new(WindowTexts.Say(PlaceControls.JointLabel), [], kinds[3..])
        {
            Cross = new CloseFunctionAction(), Rows = [new(null, kinds[..3])],
        }, []);
    }

    // ADR-0212 item 5: the kind after the sixth tap sends one AddJoint of the two rims; the arm ends. ADR-0228 item 4: the kind of a
    // joint as placed sends one AddJoint with the option asPlaced.
    private string? SendJoint(string kind)
    {
        if (JointArm.AsPlaced)
            return JointArm.SendAsPlaced() is { } placed ? _actions.AddJointAsPlaced(kind, placed.Child, placed.Parent, placed.ParentFace, placed.ParentRim) : null;
        return JointArm.Send() is { } joint ? _actions.AddJoint(kind, joint.Child, joint.ChildRim, joint.Parent, joint.ParentRim) : null;
    }

    // ADR-0202 item 2: the turn of the pad. The centre is the centre of the box of the body, the pivot of the gizmo; a hidden body
    // has none, and a turn of a whole number of turns sends nothing. Finding V247 of the codebase review of 2026-12-06 (TASK-0558):
    // the turn starts from the placement of the body in the session at the apply, not from the placement that the scene took from
    // the last event, so a PlaceBody of an agent that committed after the update of the scene is not written over.
    private string? TurnBody(TurnBodyAction turn)
    {
        if (_scene.Pivot(turn.Body) is not { } centre || _actions.PlacementOf(turn.Body) is not { } now)
            return null;
        return BodyTurn.Turned(now, centre, turn.Axis, turn.Degrees) is { } placement
            ? _actions.Place(turn.Body, placement)
            : null;
    }

    private string? SketchOnFace(double x, double y)
    {
        var window = _port.Extent;
        if (window.width == 0 || window.height == 0)
            return null;
        if (Picker.Nearest(Picker.RayThrough(Camera, x, y, window.width, window.height), _scene.PickBodies) is not { } hit)
            return WindowTexts.Say("face-arm.no-body");
        if (_sketchActions.CreateOnFace(hit.Id, hit.Point, hit.Normal) is not { } created)
            return _sketchActions.Message;
        // The touch of a face starts a sketch with no sketch action, so a number pad that is open ends here.
        _ui.Pieces.NumberPad.End(null);
        Face(created.Frame);
        return null;
    }

    // ADR-0075 item 3: a sketch on the selected face, from the point and the normal of its entry of GetFaces, as the armed
    // tap of ADR-0053 item 6 makes it. A curved face has no normal and no button.
    private string? SketchOnSelectedFace()
    {
        if (Selection is not { } body || _actions.SelectedFace(_scene.KeyOf(body)) is not { Normal: { } normal } face)
            return null;
        if (_sketchActions.CreateOnFace(body, (face.Point.X, face.Point.Y, face.Point.Z), (normal.X, normal.Y, normal.Z)) is not { } created)
            return _sketchActions.Message;
        Face(created.Frame);
        return null;
    }

    // ADR-0034 items 4 to 8: the actions of the window of the sketch and of its pads.
    private void ApplySketch(WindowAction action)
    {
        var sketch = _sketchActions;
        switch (action)
        {
            case SketchOnFaceAction:
                // The panel applied the action to the arm (AppWindow.TakeActions).
                break;
            case NewSketchAction create:
                if (sketch.Create(create.Datum) is not null)
                    Face(create.Datum);
                break;
            case EditSketchAction edit:
                sketch.Edit(edit.Sketch);
                // ADR-0085 items 1 and 2 (TASK-0273): a sketch that makes a live extrude moves under its body, and the camera
                // does not move; another sketch turns the camera to its plane, as before (ADR-0053 item 6).
                Lifted = BodyOf(edit.Sketch) is { } made ? (edit.Sketch, made) : null;
                if (Lifted is null && _sketches.Live.FirstOrDefault(live => live.SketchId == edit.Sketch) is { } info && SketchOverlay.PlaneOf(info) is { } plane)
                    Face(plane);
                break;
            case FinishSketchAction:
                sketch.Finish();
                Lifted = null;
                break;
            case SketchToolAction tool:
                sketch.Tool.Kind = tool.Kind;
                break;
            case EndChainAction:
                sketch.Tool.End();
                break;
            case CloseChainAction:
                sketch.Close();
                break;
            case NextPointAction next:
                // The pad stays open for the next point of the chain.
                var rejection = sketch.Next(next.A, next.B);
                _ui.Pieces.NumberPad.End(rejection);
                if (rejection is null && sketch.Tool.Last is not null)
                    _ui.Pieces.NumberPad.OpenNextPoint(chainOpen: true);
                break;
            case ToggleSketchItemAction toggle:
                sketch.Tool.Toggle(toggle.Item);
                break;
            case AddConstraintAction constraint:
                var refused = sketch.AddConstraint(constraint.Kind, constraint.Items, constraint.Values);
                if (constraint.Values.Count > 0)
                    _ui.Pieces.NumberPad.End(refused);
                break;
            case SetConstraintValueAction value:
                var valueCommand = Guid.NewGuid();
                var valueText = StepTexts.ValueText(_sketches.Live, value.Constraint, value.Values);
                if (valueText is not null)
                    _steps.Expect(valueCommand, valueText);
                _ui.Pieces.NumberPad.End(sketch.SetValue(value.Constraint, value.Values, valueCommand, (commands, group) => _steps.ExpectGroup(commands, group, valueText)));
                _steps.Forget();
                break;
            case MoveSketchPointAction move:
                _ui.Pieces.NumberPad.End(sketch.MovePoint(move.Point, move.X, move.Y));
                break;
            case DeleteSketchItemsAction delete:
                sketch.Delete(delete.Items);
                break;
            case DrillCircleAction drill:
                var drilled = sketch.Drill(drill.Circle, (commands, group) => _steps.ExpectGroup(commands, group, WindowTexts.Say("step.hole")));
                if (drilled is { } part)
                    _actions.Select(part);
                else
                    _steps.Forget();
                if (sketch.Active is null)
                    Lifted = null;
                break;
            case ExtrudeAction extrude:
                // ADR-0036 item 9: a success ends the mode, and the new body becomes the selection.
                var (extrudeRejection, body) = sketch.Extrude(extrude.Distance);
                _ui.Pieces.NumberPad.End(extrudeRejection);
                if (body is { } extruded)
                    _actions.Select(extruded);
                break;
        }
    }

    // ADR-0034 item 6 (Q4 A): the camera looks along the normal of the datum of a new active sketch. An origin plane
    // goes through the origin.
    private void Face(Guid datum)
    {
        if (Datums.Find(datum) is { } plane)
            SketchCamera.Face(Camera, (plane.Normal.X, plane.Normal.Y, plane.Normal.Z), (0, 0, 0));
    }

    // ADR-0085 item 1: the live extrude that the sketch makes, or null: the feature of the kind Extrude that reads the
    // sketch, in effect, not consumed, and with a body that the renderer holds.
    private Guid? BodyOf(Guid sketch)
    {
        var features = _host.Session.Query<Design.Core.Queries.FeaturesInfo>(new Design.Core.Queries.GetFeaturesQuery()).GetAwaiter().GetResult().Result;
        var extrude = features?.Features.FirstOrDefault(feature => feature.Kind == "Extrude" && feature.Inputs.Contains(sketch)
            && feature.ConsumedBy is null && feature.State == "correct");
        return extrude is not null && _scene.BoxOf(extrude.FeatureId) is not null ? extrude.FeatureId : null;
    }

    // ADR-0053 item 6: the camera looks along the normal of a frame of the Document too, from the side of its plane
    // where the eye is (finding V76).
    private void Face(DatumFrame frame)
        => SketchCamera.Face(Camera, (frame.Normal.X, frame.Normal.Y, frame.Normal.Z), (frame.Origin.X, frame.Origin.Y, frame.Origin.Z));

    // ADR-0102 (TASK-0316): the line of the document, and a refusal in the message of the home screen while it shows.
    public void Report(FileOutcome outcome)
    {
        if (outcome.Line is { } line)
            _line.Text = line.Length == 0 ? null : line;
        // P0.502: a failed save has its own notice.
        if (outcome.Refusal is { } refusal && _ui.Pieces.StartSheet.Shown && (refusal.Code != Design.Core.DiagnosticCodes.IoSaveFailed || _document?.Notice is null))
            _ui.Pieces.FileMessages.Show(refusal, outcome.Project);
    }

    // ADR-0083 D1: the dialog of an STL file, for a host with no project path (the phone).
    // ADR-0219 item 4 (phase R46, TASK-0528): the test of the emulator opens the picker of "Import STL..." as a tap does.
    public void OpenStlPicker() => Report(_projects is not null ? _projects.Change(_projects.ImportStl) : ImportStl());

    private FileOutcome ImportStl()
        => _port.Dialogs.Open([(ProjectFiles.StlFilter, ProjectFiles.StlPattern)], DialogPurpose.ImportStl)
            ? default
            : new FileOutcome(ProjectFiles.Busy, (string.Empty, ProjectFiles.Busy));

    // ADR-0083 D1: a new part document for the next session; a refusal shows in the message, as before TASK-0316.
    private FileOutcome NewPart()
    {
        if (_document is null)
            return default;
        if (_document.RequestNew(null) is { } refused)
            _ui.Pieces.FileMessages.Show((refused.Code, WindowTexts.Say("file.wait")));
        else
            _document.Home = true; // Row B2.10: the new part begins on the start sheet.
        return default;
    }
}
