using System.Numerics;
using Engine.Contracts.Sketch;
using SDL;
using ThreeDEngine.Core.Abstractions;
using ThreeDEngine.Core.Gizmo;
using ThreeDEngine.Core.Input;
using ThreeDEngine.Core.Measuring;
using ThreeDEngine.Core.Models;
using ThreeDEngine.Core.Picking;
using ThreeDEngine.Core.Sketching;
using ThreeDEngine.Desktop.Ui;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.Desktop;

// The render loop of the desktop (roadmap phases R3 to R7). At each frame the scene
// renderer brings the live bodies of the session into the scene and draws it into the
// swapchain of the window (SceneRenderer). SdlInput turns each event of the window into
// samples, and the intent layer turns the samples of a frame into intents, which move the
// camera and keep the point of a selection (ADR-0026). Until R7 the host read a left drag
// and the wheel itself. The user interface takes each sample first, and the host draws its
// panel after the scene, in the same render pass (ADR-0027, TASK-0084).
public sealed class NativeThreeDEngine : IThreeDEngine, IDisposable
{
    private readonly SdlInput _input = new();
    private readonly IntentMachine _intents;
    private readonly GestureFadeTimer _gesture = new();

    private readonly Window _window;
    private readonly ISessionHost _host;

    // ADR-0030 item 3: the document folder and the open of the desktop, and the result
    // of the last save or open, which the panel shows.
    private readonly IDocumentFiles? _document;
    private string? _documentMessage;

    // ADR-0102 (phase P9g, TASK-0316): the project path of the window, for a host with files.
    private readonly ProjectFiles? _projects;
    private readonly string _address;
    private GraphicsDevice? _graphicsDevice;
    private SceneRenderer? _renderer;
    private UiRenderer? _uiRenderer;
    private DesktopUi? _ui;

    // ADR-0038: the drag of the translate gizmo, and the overlay pipeline that draws it.
    private readonly GizmoActions _gizmo = new();

    // ADR-0199 (phase R23, TASK-0497): the joints of the session, the drag of the turn handle of a pivot, the read of its travel,
    // and the joint and the frame of the handle that shows now, or null.
    private SessionJoints? _joints;
    private TurnActions? _turn;
    private readonly TravelCache _travel = new();

    // ADR-0232 item 4 (phase R38a, TASK-0544): the scene of the marks of the constraints.
    private readonly ConstraintSceneCache _constraintScene = new();
    private (Engine.Contracts.Joints.JointRecord Joint, TurnHandle.Axis Axis)? _turnShown;

    // ADR-0202 items 3 and 4 (phase R27, TASK-0503): the arm of "Snap".
    private readonly SnapArm _snap = new();

    // ADR-0212 item 5 (phase R36, TASK-0520): the arm of "Joint".
    private readonly JointArm _jointArm = new();

    // ADR-0233 item 3 (phase R38c, TASK-0545): the two taps of "Face on face".
    private readonly FaceOnFaceArm _faceArm = new();

    // ADR-0041 item 6 (phase R11b): the last point of the mouse with no button in the mode Sketch.
    private (double X, double Y)? _hover;
    private OverlayRenderer? _overlay;

    // ADR-0033 item 13: the live sketches, which the panel draws over the scene.
    private SessionSketches? _sketches;

    // ADR-0167 (phase R30b, TASK-0407): the live sheets, and the commands of "Add to sheet".
    private SessionSheets? _sheets;
    private SheetActions? _sheetActions;

    // ADR-0168 items 1 and 4 (phase R30c, TASK-0408): the read of the sheet page and its commands, off the frame thread.
    private readonly SheetReadCache _sheetRead = new();
    private readonly SheetCommandQueue _sheetQueue = new();

    // ADR-0177 item 2 (phase R30f, TASK-0422): the read of the sheet items of the waiting proposal, off the frame thread.
    private readonly SheetProposalCache _sheetProposal = new();

    // ADR-0170 item 2 (phase R30d, TASK-0412): the sheet and the format of the save dialog that is open, or null.
    private (Guid Sheet, SheetFormat Format)? _exportWaiting;

    // ADR-0034: the active sketch, its tool, and the commands of the sketch mode.
    private SketchActions? _sketchActions;

    private TimeSpan _delta;

    // ADR-0046 items 2 to 4: the store of the assets, the live images, and the window of the images.
    private readonly Engine.Core.Assets.AssetStore? _assets;
    private SessionImages? _images;
    private ImageActions? _imageActions;

    internal NativeThreeDEngine(Window window, ISessionHost host, IntentSettings? settings = null, bool synchronizationValidation = false, string address = "", IDocumentFiles? document = null, Engine.Core.Assets.AssetStore? assets = null)
    {
        _window = window;
        _document = document;
        _projects = document is { HasFolder: true } ? new ProjectFiles(host, document, new WindowDialogs(window)) : null;
        _assets = assets;
        _host = host;
        // ADR-0092 item 8 (TASK-0326): the host of the desktop gives the queue of the proposals with its session; the phone has
        // no HTTP surface, so it gives none.
        _proposalDesk = host as IProposalDesk;
        _address = address;
        _intents = new IntentMachine(settings);
        _synchronizationValidation = synchronizationValidation;
    }

    // The validation layer also checks the synchronization (finding V16 of the codebase
    // review of 2026-10-17, TASK-0079). Until TASK-0079 the desktop turned on the core
    // checks only, so the present path never ran under the checks of synchronization.
    private readonly bool _synchronizationValidation;

    // The selected body, a state of the client (ADR-0007, ADR-0029 item 1). Until R8b the
    // desktop kept the point of the last select intent and drew nothing for it.
    public Guid? Selection => _actions?.Selection;

    // Phase R35 (TASK-0505): the measure run of the phone selects the box, as the measure of the edges on the desktop (TASK-0333).
    internal void Select(Guid body) => _actions?.Select(body);

    // Phase R35: the measure run starts in a part document, not on the home screen, because "New part" starts a new session.
    internal bool HomeShown => _ui?.HomeShown == true;

    // Phase R35: true when the mesh of the body draws its edge lines.
    internal bool HasEdgeLines(Guid body) => _renderer?.HasEdgeLines(body) == true;

    private BodyActions? _actions;

    // ADR-0104 item 1 (phase R16q, TASK-0325): the steps of the history arc, which come again only for a new version of the
    // Document or a new selection.
    private readonly HistoryCache _history = new();

    // ADR-0166 item 2 (phase R30a, TASK-0406): the lines of the flat view, read off the thread of the frame.
    private readonly ViewLinesCache _viewLines = new();

    // ADR-0229 item 3 (phase R49, TASK-0541): the count of the overlaps of the status line, checked off the thread of the frame.
    private readonly OverlapCheck _overlaps = new();

    // ADR-0120 item 2 (phase R18f, TASK-0347): the bodies that the active sketch makes, read off the frame thread as the history.
    private readonly HistoryCache _makes = new();

    // ADR-0104 item 1: the count of the events that the session committed, which a subscription raises inside each commit, so
    // that the frame reads no version through the lock of the session. A long command does not stop the frame on it.
    private long _changes;
    private IDisposable? _changesSubscription;

    // ADR-0184 item 2 (phase R26, TASK-0447): the named datums of the document for the planes of a section.
    private readonly SectionDatums _sectionDatums = new();

    // Finding V196 of the codebase review of 2026-11-18 (TASK-0410): the count of the events that can change the lines of a
    // flat view (ViewLines.ChangesLines), so a command of a sheet does not start a new read of the lines.
    private long _lineChanges;

    // ADR-0127 items 1 and 2 (phase R18g, TASK-0354): the count of the log and the text of the step that Undo reverses, and
    // the named proposals of the last frame, for the text of an accept.
    private readonly StepTexts _steps = new();
    private IDisposable? _stepsSubscription;
    private IReadOnlyList<ProposalCard>? _cards;

    // ADR-0092 items 6 and 7 (TASK-0326): the queue of the proposals of an agent, and the accept that applies now. The accept
    // runs on the thread pool, so the frame does not wait for the session; the frame reads its outcome when it is complete.
    private readonly IProposalDesk? _proposalDesk;
    private Task<ProposalOutcome>? _proposalAccept;

    // ADR-0188 item 6 (phase P16, TASK-0463): the preview that the panel showed in the last frame, for the next accept.
    private PreviewCard? _shownPreview;

    // ADR-0130 item 4 (phase R18i, TASK-0358): the name of the body that was selected at the accept, for "Applied · Bracket rebuilt".
    private string? _acceptedBody;

    // Finding V182 (TASK-0367): the identifiers of the commands of the running accept, or null.
    private IReadOnlyList<Guid>? _acceptedCommands;

    // ADR-0056 item 6 (phase R13): the distance in effect of the selected body, for its box, so that GetBodyInfo runs one
    // time for each change of the selection or of its solid and not in each frame.
    private (Guid Body, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Still, double? Distance)? _sizeOf;

    // Finding V87 of the codebase review of 2026-11-05 (b) (TASK-0191): the key was the box with the offset of a preview,
    // so a drag of the gizmo queried GetBodyInfo in each frame, against ADR-0056 item 6. The key is the box with no
    // offset: a preview does not change the engine, so a drag queries one time.
    internal static (Guid Body, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Still, double? Distance) SizeOf(
        (Guid Body, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Still, double? Distance)? known, Guid body, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) rest, Func<Guid, double?> query)
        => known is { } kept && kept.Body == body && kept.Still == rest ? kept : (body, rest, query(body));

    public string Name => "3DEngine Desktop Runtime";

    public Scene? CurrentScene { get; private set; }

    public Camera Camera { get; private set; } = new();

    public void Initialize()
    {
        _graphicsDevice = new GraphicsDevice(Name, enableValidation: true, _window, _synchronizationValidation);
        Console.WriteLine($"Validation: {(_graphicsDevice.ValidationEnabled ? "on" : "off")}; synchronization validation: {(_graphicsDevice.SynchronizationValidationEnabled ? "on" : "off")}.");
        _renderer = new SceneRenderer(_graphicsDevice, _graphicsDevice.Presenter!.RenderPass, _host);

        _uiRenderer = new UiRenderer(_graphicsDevice, _graphicsDevice.Presenter.RenderPass);
        _overlay = new OverlayRenderer(_graphicsDevice, _graphicsDevice.Presenter.RenderPass);
        // ADR-0221 items 1 and 2 (phase R47, TASK-0531): a phone gets the controls of a phone and letters at the pixels of its
        // display.
        _ui = new DesktopUi(_address, _host.Session.LengthUnit, OperatingSystem.IsAndroid(), _window.UiScale);
        var (width, height, rgba) = _ui.FontAtlas();
        _ui.SetFontTexture(_uiRenderer.CreateTexture(width, height, rgba));
        _actions = new BodyActions(_host.Session);
        _changesSubscription = _host.Subscribe(record =>
        {
            Interlocked.Increment(ref _changes);
            if (ViewLines.ChangesLines(record.Kind))
                Interlocked.Increment(ref _lineChanges);
        });
        // ADR-0127 item 1: the log at the start and each later event, in one read of the session, so no event is lost and no
        // event counts two times (EngineHost.Subscribe). A document that the host opened holds the log of its file.
        _stepsSubscription = _host.Session.Read((document, _) =>
        {
            _steps.Seed([.. document.Log.Select(entry => (entry.Command.Name, entry.Command.GroupId))]);
            return _host.Subscribe(_steps.Take);
        }).GetAwaiter().GetResult();
        _sketches = new SessionSketches(_host);
        _sheets = new SessionSheets(_host);
        _joints = new SessionJoints(_host);
        _turn = new TurnActions(_host.Session);
        _sheetActions = new SheetActions(_host.Session);
        _sketchActions = new SketchActions(_host.Session);
        _images = new SessionImages(_host, _assets);
        _imageActions = new ImageActions(_host.Session, _assets);

        // ADR-0083 D1 and D6 (TASK-0259): a new part with an import applies it first; else the first session of the
        // program shows the home screen.
        if (_document is { } files)
        {
            if (files.TakeImport() is { } import)
                Import(import);
            else if (files.Home)
                _ui.ShowHome(files.Recent(RecentCount), files.HasFolder);
        }
    }

    // The count of the recent projects of the home screen: each one that the list keeps (ADR-0102 item 6, Q2 A). Until
    // TASK-0316 the home screen showed five files of the document folder.
    // The host keeps eight paths (RecentProjects.Capacity).
    private const int RecentCount = 8;

    // ADR-0083 D1: the import of the new part document. The engine reads the bytes of the store again, so its refusal is
    // the message of the open.
    private void Import(StlImport import)
    {
        var (body, error) = StlOpening.Import(_host.Session, import).GetAwaiter().GetResult();
        if (body is { } imported)
        {
            _actions?.Select(imported);
            _ui?.ShowDimensionsOn();
            _documentMessage = $"Opened {import.Name}";
        }
        else
            _ui?.ShowMessage((error?.Code ?? string.Empty, $"{import.Name}: {error?.Message}"));
    }

    // ADR-0083 D1 and D3: the file that the dialog gave, read through SDL and checked with the reader of the engine. A
    // fault gives the message with "Choose another file" and no new document; a good file asks for a new part document
    // with its import.
    private void TakeOpenedFile()
    {
        var (done, path, failure, given) = Window.TakeOpenedFile();
        if (!done || _ui is null)
            return;
        // ADR-0224 item 1 (phase R41, TASK-0536): each dialog keeps its purpose. From TASK-0328 (ADR-0106) to TASK-0536 an STL
        // file from the dialog of "Open project..." went to the import below.
        var purpose = (DialogPurpose)given;
        // ADR-0170 items 2 and 3 (phase R30d, TASK-0412): the path of the export of a sheet; the file is read and written off the
        // frame thread, in the queue of the commands of the sheet page.
        if (SheetExports.FormatOf(purpose) is { } format)
        {
            var waiting = _exportWaiting;
            _exportWaiting = null;
            if (path is null)
            {
                if (failure is not null)
                    _documentMessage = $"The file dialog did not open: {failure}";
                return;
            }

            if (waiting is { } export && export.Format == format)
            {
                var session = _host.Session;
                _sheetQueue.Send(() => SheetExports.Write(session, export.Sheet, format, path, Window.WriteFile));
            }

            return;
        }

        // ADR-0102 item 2 (TASK-0316): the result of the open of a project, of a save or of an export goes to the project path.
        if (purpose != DialogPurpose.ImportStl)
        {
            if (_projects is not null)
                Report(_projects.Take(path, failure, purpose));
            return;
        }

        // Finding V131 of the codebase review of 2026-11-07 (b) (TASK-0271): a dialog that fails gives its reason; a dialog
        // that the person closes with no file gives nothing.
        if (path is null)
        {
            if (failure is not null)
                _ui.ShowMessage((string.Empty, $"The file dialog did not open: {failure}"));
            return;
        }

        if (ImportFile(path, _assets, _document) is { } refusal)
        {
            _ui.ShowMessage(refusal);
            return;
        }

        _ui.ShowMessage(null);
        _document!.Home = false;
    }

    // ADR-0083 D1 and D3: the STL file at the path, read through SDL, checked with the reader of the engine and put in the store,
    // as the import of a new part document for the next session. The result is the message of a refusal, or null when the
    // next session imports the file. ADR-0106 (TASK-0328): a method apart from the window, so that a test gives it a path.
    internal static (string Code, string Text)? ImportFile(string path, Engine.Core.Assets.AssetStore? assets, IDocumentFiles? document)
    {
        var name = StlOpening.FileName(path);
        if (StlOpening.TooLarge(Window.FileSize(path)) is { } tooLarge)
            return (tooLarge.Code, $"{name}: {tooLarge.Message}");

        // E183 (TASK-0281): the read stops after the limit, also when SDL does not know the size and FileSize gives -1.
        // E190 (TASK-0295): a stop at the limit gives the code of a file too large, as a known size does.
        var (content, readError, overLimit) = Window.LoadFile(path, StlOpening.MaximumBytes);
        if (content is null)
        {
            var over = StlOpening.OverLimit($"The file has more than {StlOpening.MaximumBytes} bytes");
            return overLimit ? (over.Code, $"{name}: {over.Message}") : (string.Empty, $"The file {name} could not be read: {readError}");
        }

        if (assets is null || document is null)
            return (string.Empty, "This program has no store of the assets, so it opens no STL file.");

        var (import, fault) = StlOpening.Prepare(path, content, assets).GetAwaiter().GetResult();
        if (import is null)
            return (fault?.Code ?? string.Empty, $"{name}: {fault?.Message}");

        // V125 (TASK-0270): a request that an open of another file refuses gives its message, and the home screen stays.
        return document.RequestNew(import) is { } refused ? (refused.Code, $"{name}: {refused.Message}") : null;
    }

    // The frame of the camera on the live bodies, as the first body gives it (ADR-0029 item 8). ADR-0140 item 2 (phase R21c,
    // TASK-0372): in the free part of the scene of the last frame of the window.
    private void FrameBodies()
    {
        var window = _window.Extent;
        if (_renderer?.Bounds is { } box && window.height > 0)
            Camera.Frame(box.Min, box.Max, (float)window.width / window.height, _ui?.FreePart() ?? (-1.0, -1.0, 1.0, 1.0));
    }

    public void Update(TimeSpan deltaTime)
    {
        _delta = deltaTime;
    }

    // One event of the window becomes samples of the next frame.
    public void HandleEvent(in SDL_Event sdlEvent)
    {
        var size = _window.Extent;
        _input.Translate(sdlEvent, size.width, size.height, _window.UiScale);
    }

    // The intents of the samples of one frame, applied to the camera and the selection.
    private void ApplyIntents()
    {
        var frame = _input.TakeFrame();

        // ADR-0034 item 1: the intent layer is in the mode Sketch while a sketch is active.
        var mode = _sketchActions?.Active is null ? IntentMode.Scene : IntentMode.Sketch;
        // Finding V67 of the codebase review of 2026-10-31 (c) (TASK-0151): the mark stayed after a change
        // of mode, after a finger lifted and after a cancel; ADR-0041 item 6 shows it while the finger
        // is down.
        if (mode != _intents.Mode)
            _hover = null;
        _intents.Mode = mode;

        // ADR-0038 item 5: the hit test of the gizmo that shows now, or none.
        var window = _window.Extent;
        var layout = GizmoLayout();
        _intents.HitTest = layout is null ? null : (x, y) => TranslateGizmo.Hit(layout, x, y);
        // ADR-0199 item 3 (phase R23, TASK-0497): the turn handle of the child of a pivot takes the place of the gizmo. A press on it
        // starts a drag of the intent layer of the gizmo; the handle of that drag is not read, because one handle shows.
        _turnShown = TurnShown();
        if (_turnShown is { } turnShown && TurnHandle.Layout(Camera, window.width, window.height, turnShown.Axis, turnShown.Joint.Value, turnShown.Joint.Limits, null) is { } turnPicture)
            _intents.HitTest = (x, y) => TurnHandle.Hit(turnPicture, x, y) ? GizmoHandle.XY : null;
        // ADR-0111 item 3 (TASK-0331): while an accept runs, an intent that changes the Document is held, and the end of a drag
        // of the gizmo is a cancel (finding V163). ADR-0114 item 4 (finding T181): AcceptHold.Pass makes the decision.
        var held = _proposalAccept is not null;
        var intents = _intents.Step(_ui is null ? frame : _ui.Route(frame));
        // ADR-0116 item 2 (phase R20a, TASK-0341): the ring and the history arc fade while an orbit, a pan or a zoom runs.
        _gesture.Step(intents, _delta.TotalSeconds);
        if (_ui is not null)
            _ui.CameraGesture = _gesture.Running;
        foreach (var taken in intents)
        {
            var (passed, hold) = AcceptHold.Pass(taken, _proposalAccept);
            if (hold)
                _documentMessage = AcceptHold.Text;
            if (passed is not { } intent)
                continue;

            // ADR-0199 item 4 (phase R23, TASK-0497): a drag of the turn handle turns the drawing, and its end sends one SetJointValue.
            if (_turn is not null && _renderer is not null
                && _turn.Apply(intent, Camera, window.width, window.height, _turnShown, PreviewTurn, _turn.Send, out var turnRejection))
            {
                _documentMessage = turnRejection ?? _documentMessage;
                continue;
            }

            // ADR-0038 item 2: a drag of the gizmo moves the drawing, and its end sends one Translate.
            if (_actions is not null && _renderer is not null
                && _gizmo.Apply(intent, Camera, window.width, window.height, Selection, _renderer.Pivot, _renderer.Preview, _actions.Move, out var rejection))
            {
                _documentMessage = rejection ?? _documentMessage;
                continue;
            }

            // ADR-0046 item 4: during a calibration a tap of the scene is a point of the image, in each mode.
            if (_imageActions is not null && _images is not null
                && _imageActions.Tap(intent, Camera, window.width, window.height, _images.Live))
                continue;

            // ADR-0053 item 6: an armed tap of the mode Scene starts a sketch on the face under it.
            if (_ui is not null && _ui.FaceArm.Take(intent, out var face))
            {
                _documentMessage = held ? AcceptHold.Text : SketchOnFace(face.X, face.Y);
                continue;
            }

            // ADR-0202 items 3 and 4 (phase R27, TASK-0503): an armed tap of the mode Scene snaps the selected body to the face
            // under it; the key Escape ends the arm.
            // ADR-0212 item 4 (phase R36, TASK-0520): the snap of a mesh body takes a first tap on the body and keeps the arm, so the
            // method Snap ends the arm after a tap.
            if (_snap.Armed is { } armed && _snap.Take(intent, out var snapTap))
            {
                if (snapTap is null || held)
                    _snap.End();
                _documentMessage = snapTap is null ? null : held ? AcceptHold.Text : Snap(armed, snapTap.X, snapTap.Y);
                continue;
            }

            // ADR-0212 item 5 (phase R36, TASK-0520): an armed tap of "Joint" is a point of a rim; the key Escape ends the arm.
            if (_jointArm.Take(intent, out var jointTap))
            {
                if (jointTap is null || held)
                    _jointArm.End();
                _documentMessage = jointTap is null ? null : held ? AcceptHold.Text : JointTap(jointTap.X, jointTap.Y);
                continue;
            }

            // ADR-0233 item 3 (phase R38c, TASK-0545): an armed tap of "Face on face" is a face; the key Escape ends the arm.
            if (_faceArm.Take(intent, out var faceTap))
            {
                if (faceTap is null || held)
                    _faceArm.End();
                _documentMessage = faceTap is null ? null : held ? AcceptHold.Text : FaceTap(faceTap.X, faceTap.Y);
                continue;
            }

            // A select, a hide and a show all go to the selection and to the session (ADR-0029). ADR-0077 item 3: near an
            // edge of the selected face, a select gives the edge.
            if (_actions is not null && _renderer is not null && _actions.Apply(intent, Pick, _renderer.LiveBodies, EdgeAt))
                continue;

            switch (intent)
            {
                case OrbitIntent orbit:
                    Camera.Orbit(orbit.YawDegrees, orbit.PitchDegrees);
                    break;
                case PanIntent pan:
                    Camera.Pan(pan.DxPixels, pan.DyPixels, Math.Max(1, _window.Extent.height));
                    break;
                case ZoomIntent zoom:
                    Camera.Zoom(zoom.Factor);
                    break;

                // ADR-0032 item 9: the keys and the taps of undo and redo act as the buttons.
                case UndoIntent when _actions is not null:
                    _documentMessage = _actions.Undo();
                    break;
                case RedoIntent when _actions is not null:
                    _documentMessage = _actions.Redo();
                    break;
                // ADR-0034 items 2 to 4: a tap or a click of the mode Sketch goes to the active tool.
                case SketchPointIntent point when _sketchActions is not null:
                    _sketchActions.Tap(Camera, point.X, point.Y, _window.Extent.width, _window.Extent.height);
                    break;

                // ADR-0041 item 6 (phase R11b): the mouse with no button, for the mark of the snap.
                case SketchHoverIntent hover:
                    _hover = (hover.X, hover.Y);
                    break;
            }
        }

        _hover = HoverMark.After(_hover, frame);
    }

    // ADR-0038 item 7: the gizmo shows on the selected body when the body is live and visible,
    // the mode is Scene, and no pad is open.
    private GizmoLayout? GizmoLayout()
    {
        var window = _window.Extent;
        if (_renderer is null || _ui?.Pad is not null || _sketchActions?.Active is not null || Selection is not { } body
            || window.width == 0 || window.height == 0)
            return null;
        // Finding V130 of the codebase review of 2026-11-07 (b) (TASK-0271): no gizmo behind the home screen, and none on a
        // mesh body, which no move takes (ADR-0083 item 4).
        if (_ui?.HomeShown == true || _renderer.LiveBodies.FirstOrDefault(live => live.Id == body)?.Kind == Engine.Core.Commands.ImportStlCommandHandler.MeshKind)
            return null;
        // Finding V198 of the codebase review of 2026-11-18 (TASK-0410): no gizmo while the paper of the lines covers the body.
        if (ViewLines.PaperShows(_ui?.LinesOn == true, Camera))
            return null;
        // ADR-0199 item 1 (phase R23, TASK-0497): no gizmo on a body that a joint holds; a Translate would consume it and leave the
        // joint.
        if (_joints is not null && TurnHandle.HolderOf(_joints.Live, _renderer.LiveBodies, body) is not null)
            return null;
        return _gizmo.Layout(Camera, window.width, window.height, _renderer.Pivot(body));
    }

    // ADR-0199 item 3 (phase R23, TASK-0497): the joint and the frame of the turn handle: the selected body is visible, a tight pivot
    // holds it, and the handle shows where the gizmo would show (the mode Scene, no pad, no home screen and no paper of the lines).
    private (Engine.Contracts.Joints.JointRecord Joint, TurnHandle.Axis Axis)? TurnShown()
    {
        var window = _window.Extent;
        if (_renderer is null || _joints is null || _ui?.Pad is not null || _sketchActions?.Active is not null || Selection is not { } body
            || window.width == 0 || window.height == 0 || _ui?.HomeShown == true || ViewLines.PaperShows(_ui?.LinesOn == true, Camera)
            || _renderer.Pivot(body) is null)
            return null;
        if (TurnHandle.HolderOf(_joints.Live, _renderer.LiveBodies, body) is not { Kind: Engine.Contracts.Joints.JointRecord.Pivot } joint)
            return null;
        return (joint, TurnHandle.Of(joint, _renderer.PlacementOf(joint.ParentBodyId)));
    }

    // ADR-0199 item 5: the drawing of the child of the joint and of each body under it turns from the value of the joint to the
    // value of the drag; null gives each drawing back.
    private void PreviewTurn(Engine.Contracts.Joints.JointRecord joint, TurnHandle.Axis axis, Engine.Contracts.Joints.JointValue? value)
    {
        if (_renderer is null || _joints is null)
            return;
        var turn = value is null ? ((double W, double X, double Y, double Z)?)null : TurnHandle.Turn(axis, joint.Value, value);
        foreach (var body in TurnHandle.Subtree(_joints.Live, joint.ChildBodyId))
            _renderer.PreviewTurn(body, axis.Pivot, turn);
    }

    // ADR-0199 items 1 to 6: the joint that holds the selected body for the window, with the picture of the turn handle and the
    // travel of the joint, read off the frame thread one time for each version of the Document.
    private JointShown? JointOfSelection(long version)
    {
        if (_renderer is null || _joints is null || Selection is not { } body
            || TurnHandle.HolderOf(_joints.Live, _renderer.LiveBodies, body) is not { } joint)
            return null;
        if (_turnShown is not { } shown || shown.Joint.Id != joint.Id)
            return new JointShown(body, joint.Id, joint.Kind, joint.Value);

        var dragging = _turn?.Joint == joint.Id && _turn.Value is not null;
        var value = dragging ? _turn!.Value! : joint.Value;
        var (travel, state, refusal) = (default(Engine.Core.Queries.TravelInfo), TurnHandle.Travel.None, default(string));
        if (joint.Limits is not null)
        {
            var session = _host.Session;
            var (answer, pending) = _travel.Read(version, joint.Id, () => Task.Run<Engine.Contracts.QueryResult<Engine.Core.Queries.TravelInfo>?>(async () =>
                await session.Query<Engine.Core.Queries.TravelInfo>(new Engine.Core.Queries.CheckTravelQuery { JointId = joint.Id }).ConfigureAwait(false)));
            (travel, state, refusal) = TurnHandle.StateOf(answer, pending);
        }

        var window = _window.Extent;
        var picture = TurnHandle.Layout(Camera, window.width, window.height, shown.Axis, value, joint.Limits, travel);
        return new JointShown(body, joint.Id, joint.Kind, value, picture, state, TurnHandle.Note(state, travel, refusal, _renderer.LiveBodies), dragging);
    }

    // ADR-0053 item 6: the pick under the tap, then the face, the datum and the sketch. It gives the message of a tap
    // that hits no body or of a refusal, or null.
    // ADR-0202 item 4: the snap of a tap. A change of the armed body since the arm, a tap on no body and a tap on the armed body
    // send nothing (SnapArm.Refusal).
    // ADR-0212 item 4 (phase R36, TASK-0520): the first tap of the snap of a mesh body gives the connector of the child, and the arm
    // waits for the next tap; a side on a mesh body gives the connector of its tap (MeshTap.Frame) in place of a face.
    private string? Snap((Guid Body, Engine.Contracts.Sketch.DatumReference? Face, Engine.Contracts.BodyPlacement Placement) armed, double x, double y)
    {
        var child = _snap.WaitsForChild;
        var childMesh = _snap.ChildMesh;
        if (!child)
            _snap.End();
        if (_actions is null || _renderer is null)
        {
            _snap.End();
            return null;
        }

        var live = _renderer.LiveBodies.Any(body => body.Id == armed.Body);
        var placement = live ? _renderer.PlacementOf(armed.Body) : (Engine.Contracts.BodyPlacement?)null;
        var hit = Pick(x, y);
        if (child)
        {
            if (SnapArm.ChildRefusal(armed, _actions.Selection, placement, hit?.Id) is { } stopped)
            {
                _snap.End();
                return stopped;
            }

            return _snap.TakeChild(MeshTap.Frame(hit!.Value, placement!.Value));
        }

        if (SnapArm.Refusal(armed, _actions.Selection, _actions.Face, placement, hit?.Id) is { } refusal)
            return refusal;
        var parentMesh = IsMesh(hit!.Value.Id) ? MeshTap.Frame(hit.Value, _renderer.PlacementOf(hit.Value.Id)) : null;
        return _actions.Snap(armed.Body, armed.Face, hit.Value, childMesh, parentMesh);
    }

    // ADR-0234 (phase R40, TASK-0546): the board flag and the gaps of the selected body, from the boxes of the scene.
    private (bool Board, IReadOnlyList<ThreeDEngine.Core.Measuring.Gaps.Gap>? Gaps) GapsOf(
        Guid selected, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, bool hiddenToo)
        => _renderer is not { } renderer ? (false, null) : DimensionOverlay.GapsOf(selected, box, renderer.LiveBodies, renderer.BoxOf, renderer.PlacementOf, hiddenToo);

    // ADR-0202 item 3: "Snap" arms the next tap with the selected body, its selected face and its placement now. ADR-0212 item 4: a
    // mesh body arms with no face, and the first tap is on the body; each arm ends the arm of "Joint".
    private string? ArmSnap(Guid body)
    {
        if (_actions is null || _renderer is null)
            return null;
        _jointArm.End();
        _faceArm.End();
        var selected = _actions.Selection == body ? body : (Guid?)null;
        return IsMesh(body)
            ? _snap.ArmMesh(selected, _renderer.PlacementOf(body))
            : _snap.Arm(selected, _actions.Face, _renderer.PlacementOf(body));
    }

    // ADR-0212 item 1: true for a live mesh body.
    private bool IsMesh(Guid body)
        => _renderer?.LiveBodies.FirstOrDefault(live => live.Id == body)?.Kind == Engine.Core.Commands.ImportStlCommandHandler.MeshKind;

    // ADR-0212 item 5: "Joint" arms the six taps for the selected mesh body, and ends the arm of "Snap". ADR-0228 item 4 (phase
    // P11c1, TASK-0540): and a joint as placed for each selected body.
    private string? ArmJoint(Guid body)
    {
        if (_actions?.Selection != body)
            return null;
        _snap.End();
        _faceArm.End();
        return _jointArm.Arm(body, IsMesh(body));
    }

    // ADR-0233 item 2 (phase R38c, TASK-0545): "Fix here" arms a fixed joint as placed for the selected body; each arm ends the others.
    private string? ArmFixHere(Guid body)
    {
        if (_actions?.Selection != body)
            return null;
        _snap.End();
        _faceArm.End();
        return _jointArm.ArmFixHere(body);
    }

    // ADR-0233 item 3: "Face on face" arms the two taps for the selected body.
    private string? ArmFaceOnFace(Guid body)
    {
        if (_actions?.Selection != body)
            return null;
        _snap.End();
        _jointArm.End();
        return _faceArm.Arm(body);
    }

    // ADR-0233 item 3: a tap of the arm of "Face on face": the hit under it, whether its body is a mesh body, its placement now, and
    // the named face under a hit on a native body. The second tap sends one AddJoint of the kind "planar".
    private string? FaceTap(double x, double y)
    {
        var window = _window.Extent;
        if (_actions is null || _renderer is null || window.width == 0 || window.height == 0)
        {
            _faceArm.End();
            return null;
        }

        var ray = Picker.RayThrough(Camera, x, y, window.width, window.height);
        var hit = Picker.Nearest(ray, _renderer.PickBodies);
        var mesh = hit is { } on && IsMesh(on.Id);
        var face = hit is { } native && !mesh ? _actions.FaceAt(native) : null;
        var message = _faceArm.Tap(hit, mesh, hit is { } at ? _renderer.PlacementOf(at.Id) : Engine.Contracts.BodyPlacement.Identity, face);
        if (!_faceArm.Ready)
            return message;
        return _faceArm.Send() is { } joint
            ? _actions.AddFaceOnFace(joint.Child, joint.ChildFace, joint.ChildMesh, joint.Parent, joint.ParentFace, joint.ParentMesh)
            : null;
    }

    // ADR-0212 items 5 and 6: a tap of the arm of "Joint": the hit under it, whether its body is a mesh body, its placement now, and
    // the direction to the eye, the ray of the tap reversed.
    private string? JointTap(double x, double y)
    {
        var window = _window.Extent;
        if (_renderer is null || window.width == 0 || window.height == 0)
        {
            _jointArm.End();
            return null;
        }

        var ray = Picker.RayThrough(Camera, x, y, window.width, window.height);
        var hit = Picker.Nearest(ray, _renderer.PickBodies);
        var mesh = hit is { } on && IsMesh(on.Id);
        // ADR-0228 item 4: the face under a first tap on another native body, for a joint as placed.
        var face = hit is { } other && !mesh && other.Id != _jointArm.Child ? _actions?.FaceAt(other) : null;
        var message = _jointArm.Tap(hit, mesh, hit is { } at ? _renderer.PlacementOf(at.Id) : Engine.Contracts.BodyPlacement.Identity,
            (-ray.Direction.X, -ray.Direction.Y, -ray.Direction.Z), face);
        // ADR-0233 item 2 (phase R38c, TASK-0545): the arm of "Fix here" has its kind, so its parent connector sends the joint.
        return _jointArm.Ready && _jointArm.Kind is { } kind ? SendJoint(kind) : message;
    }

    // ADR-0212 item 5: the kind after the sixth tap sends one AddJoint of the two rims; the arm ends. ADR-0228 item 4: the kind of a
    // joint as placed sends one AddJoint with the option asPlaced.
    private string? SendJoint(string kind)
    {
        if (_actions is null)
            return null;
        if (_jointArm.AsPlaced)
            return _jointArm.SendAsPlaced() is { } placed ? _actions.AddJointAsPlaced(kind, placed.Child, placed.Parent, placed.ParentFace, placed.ParentRim) : null;
        return _jointArm.Send() is { } joint ? _actions.AddJoint(kind, joint.Child, joint.ChildRim, joint.Parent, joint.ParentRim) : null;
    }

    // ADR-0202 item 2: the turn of the pad. The centre is the centre of the box of the body, the pivot of the gizmo; a hidden body
    // has none, and a turn of a whole number of turns sends nothing.
    private string? TurnBody(TurnBodyAction turn)
    {
        if (_actions is null || _renderer is null || _renderer.Pivot(turn.Body) is not { } centre)
            return null;
        return BodyTurn.Turned(_renderer.PlacementOf(turn.Body), centre, turn.Axis, turn.Degrees) is { } placement
            ? _actions.Place(turn.Body, placement)
            : null;
    }

    private string? SketchOnFace(double x, double y)
    {
        var window = _window.Extent;
        if (_renderer is null || _sketchActions is null || window.width == 0 || window.height == 0)
            return null;
        if (Picker.Nearest(Picker.RayThrough(Camera, x, y, window.width, window.height), _renderer.PickBodies) is not { } hit)
            return "No body is under the tap, so no sketch started.";
        if (_sketchActions.CreateOnFace(hit.Id, hit.Point, hit.Normal) is not { } created)
            return _sketchActions.Message;
        Face(created.Frame);
        return null;
    }

    // ADR-0075 item 3: a sketch on the selected face, from the point and the normal of its entry of GetFaces, as the armed
    // tap of ADR-0053 item 6 makes it. A curved face has no normal and no button.
    private string? SketchOnSelectedFace()
    {
        if (_sketchActions is null || _renderer is null || Selection is not { } body || _actions?.SelectedFace(_renderer.KeyOf(body)) is not { Normal: { } normal } face)
            return null;
        if (_sketchActions.CreateOnFace(body, (face.Point.X, face.Point.Y, face.Point.Z), (normal.X, normal.Y, normal.Z)) is not { } created)
            return _sketchActions.Message;
        Face(created.Frame);
        return null;
    }

    // ADR-0077 item 3 (phase R12b, TASK-0245): the edge of the selected face nearest the point, at most 12 pixels away.
    private (DatumReference First, DatumReference Second)? EdgeAt(double x, double y)
    {
        var window = _window.Extent;
        if (_actions is null || _renderer is null || Selection is not { } body || window.width == 0 || window.height == 0)
            return null;
        return FaceOverlay.Nearest(_actions.EdgesOfFace(_renderer.KeyOf(body)), Camera, window.width, window.height, x, y) is { } edge
            ? (edge.First, edge.Second)
            : null;
    }

    // Finding V118 (TASK-0252): the insets of the safe area of the window, for the panel and the fixed controls.
    private static Vector4 Inset((float Left, float Top, float Right, float Bottom) inset)
        => new(inset.Left, inset.Top, inset.Right, inset.Bottom);

    // The nearest visible body under a point of the window, or null (ADR-0029 item 1), with the point and the normal of
    // the hit, so that a second tap names the face (ADR-0075 item 2).
    private PickHit? Pick(double x, double y)
    {
        var window = _window.Extent;
        if (_renderer is null || window.width == 0 || window.height == 0)
            return null;

        return Picker.Nearest(Picker.RayThrough(Camera, x, y, window.width, window.height), _renderer.PickBodies);
    }

    // The actions of the controls of the panel, as commands or as a change of the selection.
    private void ApplyPanel(IReadOnlyList<LiveBody> live)
    {
        if (_ui is null || _actions is null)
            return;

        // ADR-0053 item 6 and findings V77 and V84: the panel applies each action to the arm of the button Face.
        // ADR-0111 item 3 (TASK-0331): while an accept runs, a file that a dialog gave waits, and each action that changes the
        // Document is held; a pad stays open with the reason (finding V163).
        if (_proposalAccept is null)
            TakeOpenedFile();
        var actions = _ui.TakeActions();
        _documentMessage = _ui.ArmMessage ?? _documentMessage;
        foreach (var action in actions)
        {
            if (AcceptHold.Held(action, _proposalAccept))
            {
                _documentMessage = AcceptHold.Text;
                _ui.EndPad(AcceptHold.Text);
                continue;
            }

            switch (action)
            {
                case SelectBodyAction select:
                    _actions.Select(select.Body);
                    break;
                // ADR-0100 item 2 (phase R17a, TASK-0314): a tap on a segment of the path line selects that level.
                case PathAction path:
                    _actions.Up(path.Level);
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
                // ADR-0102 (phase P9g, TASK-0316): the project path. A change of project asks first while the document has no
                // file (item 5, Q3 A). Finding V127 of the codebase review of 2026-11-07 (b) (TASK-0271): the home screen hides
                // the line of the document, so a refusal shows in its message there (Report).
                case OpenProjectAction when _projects is not null:
                    Report(_projects.Change(_projects.OpenProject));
                    break;
                case OpenRecentAction recent when _projects is not null:
                    Report(_projects.Change(() => _projects.OpenPath(recent.Path)));
                    break;
                case SaveAsAction when _projects is not null:
                    Report(_projects.SaveAs());
                    break;
                case ExportStlAction when _projects is not null:
                    Report(_projects.Export());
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
                    // ADR-0222 item 3 (phase R48, TASK-0532): the home screen over a document goes back to it.
                    _ui.ShowHome(_document.Recent(RecentCount), _document.HasFolder, back: true);
                    break;
                case CloseHomeAction when _document is not null:
                    _document.Home = false;
                    _ui.ShowHome(null);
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
                    _sheets?.Apply();
                    if (_renderer?.SheetBox is not { } bounds)
                        _documentMessage = "A view of a sheet needs a body that is not a mesh.";
                    else if (_sheets?.Live.FirstOrDefault() is { } first)
                        _sheetQueue.Send(() => addToSheet.Add(first, add.Views, bounds));
                    else
                        _ui.OpenSheetPad(add.Views, bounds);
                    break;
                case CreateSheetAction create when _sheetActions is { } createSheet && _renderer?.SheetBox is { } box:
                    var sheetName = $"Sheet {(_sheets?.Live.Count ?? 0) + 1}";
                    _sheetQueue.Send(() => createSheet.Create(sheetName, create.Paper, create.Landscape,
                        (create.ScaleNumerator, create.ScaleDenominator), create.Views, box));
                    break;
                // ADR-0168 items 2 to 5 (phase R30c, TASK-0408): the commands of the sheet page and of the pad of the scale go to
                // the queue, which sends them on the thread pool (finding V196 of the codebase review of 2026-11-18).
                case ScaleSheetAction { Sheet: { } sheetOfView, View: { } scaledView } scale when _sheetActions is { } viewActions:
                    _sheetQueue.Send(() => viewActions.ScaleView(sheetOfView, scaledView, (scale.ScaleNumerator, scale.ScaleDenominator)));
                    break;
                case ScaleSheetAction scale when _sheetActions is { } scaleActions && _sheets?.Live.FirstOrDefault() is { } scaled:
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
                    var exportName = _sheets?.Live.FirstOrDefault(live => live.Id == export.Sheet)?.Name ?? "Sheet";
                    var (exportFilter, exportPattern) = SheetExports.Filter(export.Format);
                    var exportProject = _host.FileName is not null ? _host.Session.FilePath : null;
                    if (_window.SaveFile(exportFilter, exportPattern, (int)SheetExports.Purpose(export.Format), SheetExports.Location(exportProject, exportName, export.Format)))
                        _exportWaiting = (export.Sheet, export.Format);
                    else
                        _documentMessage = ProjectFiles.Busy;
                    break;
                case SheetAddAtAction addAt when _sheetActions is { } addActions:
                    var addBox = _renderer?.SheetBox;
                    _sheetQueue.Send(() => addActions.AddAt(addAt.Sheet, addAt.View, addAt.X, addAt.Y, addBox));
                    break;
                // ADR-0176 item 5 (phase R30e, TASK-0421): "Put on sheet" goes to the queue of the sheet, off the frame thread.
                case PutOnSheetAction put when _sheetActions is { } valueActions:
                    _sheetQueue.Send(() => valueActions.PutOnSheet(put.View, put.Value));
                    break;
                case FrameAction:
                    FrameBodies();
                    break;
                // ADR-0137 item 4 (phase R21a, TASK-0369): a flat view, or the return to the view with perspective.
                case FlatViewAction { View: { } view }:
                    Camera.ShowFlat(view);
                    break;
                case FlatViewAction:
                    Camera.ShowPerspective();
                    break;
                // ADR-0092 item 6 (TASK-0326): the person accepts or rejects the waiting proposal; one accept at a time.
                case AcceptProposalAction accept when _proposalDesk is { } desk && _proposalAccept is null:
                    // ADR-0127 item 2: each named value of the card gives the text of its step.
                    if (_cards?.FirstOrDefault(card => card.Id == accept.Proposal) is { } card)
                    {
                        foreach (var (command, text) in StepTexts.ProposalTexts(card))
                            _steps.Expect(command, text);
                        // ADR-0188 item 3 (phase P16, TASK-0463): the commands of the proposal are one step of undo, with the
                        // identifier of the proposal as their group; a step of several commands has the summary as its text.
                        if (card.CommandIds is { } ids)
                            _steps.ExpectGroup(ids, card.Id, ids.Count > 1 ? card.Summary : null);
                    }

                    _acceptedBody = _renderer?.LiveBodies.FirstOrDefault(live => live.Id == Selection) is { } chosen ? chosen.Name ?? chosen.Kind : null;
                    _acceptedCommands = _cards?.FirstOrDefault(card => card.Id == accept.Proposal)?.CommandIds;
                    // ADR-0188 items 6 and 9: the version of the preview that the last frame showed, so the accept compares with the
                    // result that the person saw; null when the frame showed no preview of this proposal. The frame draws the shapes
                    // of "Both" also when no panel shows (a portrait display, under 1024 by 600, the sheet page), and the shapes count
                    // (finding V237 of the codebase review of 2026-11-25, TASK-0473).
                    var seen = _shownPreview is { } shown && shown.Proposal == accept.Proposal ? shown.Version : (long?)null;
                    _proposalAccept = Task.Run(() => desk.Accept(accept.Proposal, seen));
                    break;
                case RejectProposalAction reject when _proposalDesk is { } desk && _proposalAccept is null:
                    _ui.ShowProposalOutcome(desk.Reject(reject.Proposal, reject.Reason, reject.Text).Text);
                    break;
                case UndoAction:
                    _documentMessage = _actions.Undo();
                    break;
                case RedoAction:
                    _documentMessage = _actions.Redo();
                    break;
                case CreateBoxAction box:
                    _ui.EndPad(_actions.CreateBox(box.X, box.Y, box.Z));
                    break;
                case CreateCylinderAction cylinder:
                    _ui.EndPad(_actions.CreateCylinder(cylinder.Radius, cylinder.Height));
                    break;
                case CreateConeAction cone:
                    _ui.EndPad(_actions.CreateCone(cone.Radius, cone.Height));
                    break;
                case CreateSphereAction sphere:
                    _ui.EndPad(_actions.CreateSphere(sphere.Radius));
                    break;
                case CreateTorusAction torus:
                    _ui.EndPad(_actions.CreateTorus(torus.Radius, torus.TubeRadius));
                    break;
                case MoveBodyAction move:
                    _ui.EndPad(_actions.Move(move.Body, move.Dx, move.Dy, move.Dz));
                    break;
                case CutBodyAction cut:
                    _documentMessage = _actions.Cut(cut.Body, cut.Tool);
                    break;
                case SketchOnSelectedFaceAction:
                    _documentMessage = SketchOnSelectedFace();
                    break;
                case EditDistanceAction editDistance when _actions.Distance(editDistance.Body) is { } distance:
                    _ui.OpenDistancePad(editDistance.Body, distance);
                    break;
                // ADR-0127 item 2: a value of the window gives the text of its step, as "C3 = 75". ADR-0129 item 3 (V177): for the
                // identifier of its command.
                // ADR-0199 item 2 (phase R23, TASK-0497): the pad of the angle of a pivot sends one SetJointValue.
                case SetJointValueAction setJoint when _turn is not null:
                    _ui.EndPad(_turn.Send(setJoint.Joint, new Engine.Contracts.Joints.JointValue(setJoint.Cos, setJoint.Sin, 0)));
                    break;
                // ADR-0202 items 2 and 3 (phase R27, TASK-0503): the pad "Turn" of a body sends one PlaceBody, and "Snap" arms the
                // next tap.
                case TurnBodyAction turnBody:
                    _ui.EndPad(TurnBody(turnBody));
                    break;
                case SnapBodyAction snapBody:
                    _documentMessage = ArmSnap(snapBody.Body);
                    break;
                // ADR-0212 item 5 (phase R36, TASK-0520): "Joint" arms the six taps, and a kind after them sends one AddJoint.
                case JointArmAction jointArm:
                    _documentMessage = ArmJoint(jointArm.Body);
                    break;
                case JointKindAction jointKind:
                    _documentMessage = SendJoint(jointKind.Kind);
                    break;
                // ADR-0233 items 2 and 3 (phase R38c, TASK-0545): "Fix here" and "Face on face" arm their taps.
                case FixHereAction fixHere:
                    _documentMessage = ArmFixHere(fixHere.Body);
                    break;
                case FaceOnFaceAction faceOnFace:
                    _documentMessage = ArmFaceOnFace(faceOnFace.Body);
                    break;
                case SetDistanceAction setDistance:
                    var distanceCommand = Guid.NewGuid();
                    _steps.Expect(distanceCommand, StepTexts.DistanceText(setDistance.Distance));
                    _ui.EndPad(_actions.SetDistance(setDistance.Body, setDistance.Distance, distanceCommand));
                    _steps.Forget();
                    break;
                case SetBodyValueAction bodyValue when _sketchActions is not null:
                    var bodyCommand = Guid.NewGuid();
                    if (StepTexts.ValueText(_sketches?.Live ?? [], bodyValue.Constraint, [bodyValue.Value]) is { } bodyText)
                        _steps.Expect(bodyCommand, bodyText);
                    _ui.EndPad(_sketchActions.SetValueOf(bodyValue.Sketch, bodyValue.Constraint, bodyValue.Value, bodyCommand));
                    _steps.Forget();
                    break;
                case PlaceImageAction place:
                    _imageActions?.Place(place.Path, place.Datum);
                    break;
                case StartCalibrationAction start:
                    _imageActions?.StartCalibration(start.Image);
                    break;
                case CalibrateImageAction calibrate:
                    _imageActions?.Calibrate(calibrate.Distance);
                    break;
                case CancelCalibrationAction:
                    _imageActions?.Cancel();
                    break;
                case ProposeContourAction propose when _images is not null:
                    _imageActions?.Propose(propose.Image, _images.Live);
                    break;
                // ADR-0047 item 4: an accept makes the new sketch the active sketch, so the person edits it.
                case AcceptContourAction when _images is not null:
                    if (_imageActions?.Accept(_images.Live) is { } accepted && _sketchActions is { } editing)
                    {
                        editing.Edit(accepted.Sketch);
                        Face(accepted.Datum);
                    }
                    break;
                case RejectContourAction:
                    _imageActions?.Reject();
                    break;
                default:
                    ApplySketch(action);
                    break;
            }
        }
    }

    // ADR-0034 items 4 to 8: the actions of the window of the sketch and of its pads.
    private void ApplySketch(PanelAction action)
    {
        if (_ui is null || _sketchActions is not { } sketch)
            return;

        switch (action)
        {
            case SketchOnFaceAction:
                // The panel applied the action to the arm (DesktopUi.TakeActions).
                break;
            case NewSketchAction create:
                if (sketch.Create(create.Datum) is not null)
                    Face(create.Datum);
                break;
            case EditSketchAction edit:
                sketch.Edit(edit.Sketch);
                // ADR-0085 items 1 and 2 (TASK-0273): a sketch that makes a live extrude moves under its body, and the camera
                // does not move; another sketch turns the camera to its plane, as before (ADR-0053 item 6).
                _lifted = BodyOf(edit.Sketch) is { } made ? (edit.Sketch, made) : null;
                if (_lifted is null && _sketches?.Live.FirstOrDefault(live => live.SketchId == edit.Sketch) is { } info && SketchOverlay.PlaneOf(info) is { } plane)
                    Face(plane);
                break;
            case FinishSketchAction:
                sketch.Finish();
                _lifted = null;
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
                _ui.EndPad(rejection);
                if (rejection is null && sketch.Tool.Last is not null)
                    _ui.OpenNextPointPad(chainOpen: true);
                break;
            case ToggleSketchItemAction toggle:
                sketch.Tool.Toggle(toggle.Item);
                break;
            case AddConstraintAction constraint:
                var refused = sketch.AddConstraint(constraint.Kind, constraint.Items, constraint.Values);
                if (constraint.Values.Count > 0)
                    _ui.EndPad(refused);
                break;
            case SetConstraintValueAction value:
                var valueCommand = Guid.NewGuid();
                if (StepTexts.ValueText(_sketches?.Live ?? [], value.Constraint, value.Values) is { } valueText)
                    _steps.Expect(valueCommand, valueText);
                _ui.EndPad(sketch.SetValue(value.Constraint, value.Values, valueCommand));
                _steps.Forget();
                break;
            case MoveSketchPointAction move:
                _ui.EndPad(sketch.MovePoint(move.Point, move.X, move.Y));
                break;
            case DeleteSketchItemsAction delete:
                sketch.Delete(delete.Items);
                break;
            case ExtrudeAction extrude:
                // ADR-0036 item 9: a success ends the mode, and the new body becomes the selection.
                var (extrudeRejection, body) = sketch.Extrude(extrude.Distance);
                _ui.EndPad(extrudeRejection);
                if (body is { } extruded)
                    _actions?.Select(extruded);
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

    // ADR-0085 item 1 (TASK-0273): the sketch and the body of the edit of a sketch that makes a live extrude, or null.
    private (Guid Sketch, Guid Body)? _lifted;

    // ADR-0085 item 1: the live extrude that the sketch makes, or null: the feature of the kind Extrude that reads the
    // sketch, in effect, not consumed, and with a body that the renderer holds.
    private Guid? BodyOf(Guid sketch)
    {
        var features = _host.Session.Query<Engine.Core.Queries.FeaturesInfo>(new Engine.Core.Queries.GetFeaturesQuery()).GetAwaiter().GetResult().Result;
        var extrude = features?.Features.FirstOrDefault(feature => feature.Kind == "Extrude" && feature.Inputs.Contains(sketch)
            && feature.ConsumedBy is null && feature.State == "correct");
        return extrude is not null && _renderer?.BoxOf(extrude.FeatureId) is not null ? extrude.FeatureId : null;
    }

    // ADR-0053 item 6: the camera looks along the normal of a frame of the Document too, from the side of its plane
    // where the eye is (finding V76).
    private void Face(DatumFrame frame)
        => SketchCamera.Face(Camera, (frame.Normal.X, frame.Normal.Y, frame.Normal.Z), (frame.Origin.X, frame.Origin.Y, frame.Origin.Z));

    // ADR-0102 (TASK-0316): the line of the document, and a refusal in the message of the home screen while it shows.
    private void Report(FileOutcome outcome)
    {
        if (outcome.Line is { } line)
            _documentMessage = line;
        if (outcome.Refusal is { } refusal && _ui?.HomeShown == true)
            _ui.ShowMessage(refusal, outcome.Project);
    }

    // ADR-0083 D1: the dialog of an STL file, for a host with no project path (the phone).
    // ADR-0219 item 4 (phase R46, TASK-0528): the test of the emulator opens the picker of "Import STL..." as a tap does.
    internal void OpenStlPicker() => Report(_projects is not null ? _projects.Change(_projects.ImportStl) : ImportStl());

    private FileOutcome ImportStl()
        => _window.OpenFile(ProjectFiles.StlFilter, ProjectFiles.StlPattern, (int)DialogPurpose.ImportStl)
            ? default
            : new FileOutcome(ProjectFiles.Busy, (string.Empty, ProjectFiles.Busy));

    // ADR-0083 D1: a new part document for the next session; a refusal shows in the message, as before TASK-0316.
    private FileOutcome NewPart()
    {
        if (_document is null)
            return default;
        if (_document.RequestNew(null) is { } refused)
            _ui?.ShowMessage((refused.Code, refused.Message));
        else
            _document.Home = false;
        return default;
    }

    // ADR-0105 item 1 (TASK-0327): the values of the active sketch, as the person sees it: with the move under its body of
    // ADR-0085 item 2, as the overlay draws it. The record comes from the live sketches of the frame, so the frame reads no
    // state of the session. With no active sketch, there is no value.
    internal static IReadOnlyList<EdgeValues.Value> SketchValuesOf(SketchActions? actions, IReadOnlyCollection<Engine.Core.Queries.SketchInfo> live, Camera camera, double width, double height, string unit)
    {
        ArgumentNullException.ThrowIfNull(live);
        if (actions?.Active is not { } active || live.FirstOrDefault(sketch => sketch.SketchId == active) is not { } record)
            return [];
        return SketchValues.Of(actions.Lift?.Apply(record) ?? record, camera, width, height, unit);
    }

    // ADR-0041 item 6: the mark shows where a tap goes. Finding V74 of the codebase review of 2026-11-03 (TASK-0170):
    // during a calibration a tap goes to the image as the raw pixel under it, and not to the snap of the sketch tool,
    // so the mark does not show.
    internal static (double X, double Y)? MarkPoint((double X, double Y)? hover, ImageActions? images)
        => images?.Calibrating is null ? hover : null;

    // The line of the document in the panel. Finding V99 of the codebase review of 2026-11-06 (c) (TASK-0232): with no
    // IDocumentFiles the panel had no line, so the rejection of a cut, of an Undo or of a sketch on a face showed nothing
    // on the phone, although ADR-0073 item 2 sends it to the line of the document.
    // ADR-0102 item 7 (TASK-0316): and the folder of the file of a project, which the top bar shows after its name.
    // ADR-0100 item 4 (phase R17a, TASK-0314): and the kind of the document, for the rows of the document.
    internal static DocumentLine LineOf(IDocumentFiles? files, string? fileName, string? message, string? folder = null, string? kind = null)
        => new(fileName, message, Files: files is { HasFolder: true }, Folder: fileName is null ? null : folder, Kind: kind);

    // V106 (TASK-0243): true when the last Render submitted a frame.
    public bool Drew => _graphicsDevice?.Presenter?.Drew ?? false;

    public void Render()
    {
        if (_graphicsDevice?.Presenter is not { } presenter || _renderer is null || _ui is null || _uiRenderer is null || CurrentScene is null)
        {
            throw new InvalidOperationException("Graphics device is not initialized.");
        }

        ApplyIntents();
        // ADR-0163 item 3 (TASK-0404): the swapchain follows a new size before the frame reads its extent.
        presenter.Follow();
        var extent = presenter.Swapchain.Extent;
        var scene = CurrentScene;
        var renderer = _renderer;
        _images?.Apply((asset, picture) => renderer.Upload(asset, (uint)picture.Width, (uint)picture.Height, picture.Rgba));
        var images = _images?.Quads();

        // ADR-0104 item 1 (TASK-0325): the count of the committed events before the live bodies and the sketches take the events
        // of the frame, so a commit after this read gives new steps in the next frame. The frame takes no lock of the session.
        var version = Interlocked.Read(ref _changes);

        // ADR-0184 items 1 and 4 (phase R26, TASK-0447): the plane of the section of the last frame of the window.
        _renderer.Section = _ui.Section?.Cut;
        // Finding V86 of the codebase review of 2026-11-05 (b) (TASK-0191): the far plane holds the live images too.
        _renderer.Update(scene, Camera, (float)extent.width / extent.height, images);

        // The samples are in pixels of the window; the swapchain can have more pixels.
        var window = _window.Extent;
        var display = new Vector2(window.width, window.height);
        var scale = window.width > 0 && window.height > 0
            ? new Vector2((float)extent.width / window.width, (float)extent.height / window.height)
            : Vector2.One;
        _actions?.Forget(_renderer.LiveBodies);
        // ADR-0101 item 2 (phase R17b, TASK-0315): the renderer draws and picks the body of the focus only, and the window shows
        // the focus on the ring, in the command line and in the path line.
        _renderer.Focus = _actions?.Focus;
        _ui.Focus = _actions?.Focus;
        // ADR-0184 item 2: the box of the visible bodies for the offset of a new section, and the named datums while a section
        // lasts.
        _ui.SectionBox = _renderer.Union(hiddenToo: false);
        if (_ui.Section is not null)
        {
            var host = _host;
            _ui.ShowSectionDatums(_sectionDatums.Planes(version, () => Task.Run(() => host.Session.Read((document, _) => SectionDatums.Of(document.Datums), CancellationToken.None))));
        }
        _sketches?.Apply();
        var imagePanel = _images is not null && _imageActions is { } imageActions
            ? new ImagePanel(_images.Live, imageActions.Calibrating, imageActions.Points.Count, imageActions.Message, imageActions.Proposal?.Pixels.Count ?? 0)
            : null;
        SketchOverlay.Strokes? sketches = null;
        SketchPanel? sketchPanel = null;
        if (_sketches is not null && _sketchActions is { } sketchActions)
        {
            sketchActions.Follow(_sketches.Live);
            var tool = sketchActions.Tool;
            var focus = sketchActions.Active is { } active ? new SketchOverlay.Focus(active, [.. tool.Selection], tool.First) : null;
            // ADR-0085 items 2 to 4 (TASK-0273): the move of the active sketch from the box of its body now, the sketches
            // with the moved plane, and a line from each moved point to its place on the plane of the record.
            var record = _lifted is { } lifted && sketchActions.Active == lifted.Sketch
                ? _sketches.Live.FirstOrDefault(live => live.SketchId == lifted.Sketch)
                : null;
            sketchActions.Lift = record is not null && SketchOverlay.PlaneOf(record) is { } recordPlane && _renderer.BoxOf(_lifted!.Value.Body) is { } liftBox
                ? SketchLift.Under(record.SketchId, recordPlane, liftBox.Min, liftBox.Max)
                : null;
            var lift = sketchActions.Lift;
            sketches = SketchOverlay.Of(lift is null ? _sketches.Live : [.. _sketches.Live.Select(lift.Apply)], Camera, window.width, window.height, focus);
            if (lift is not null && record is not null)
                sketches = sketches with { Lines = [.. sketches.Lines, .. lift.Links(record, Camera, window.width, window.height)], Under = true };
            if (MarkPoint(_hover, _imageActions) is { } hover && sketchActions.Mark(Camera, hover.X, hover.Y, window.width, window.height) is { } mark)
                sketches = sketches with { Snap = mark };
            // ADR-0120 item 2 (phase R18f, TASK-0347): the bodies that the active sketch makes, for its row "Makes".
            var activeSketch = sketchActions.Active;
            var makes = _makes.Steps(version, activeSketch, () =>
            {
                var bodies = _renderer.LiveBodies.ToList();
                return Task.Run(async () => HistoryCache.Makes(
                    (await _host.Session.Query<Engine.Core.Queries.FeaturesInfo>(new Engine.Core.Queries.GetFeaturesQuery()).ConfigureAwait(false)).Result,
                    bodies, activeSketch));
            });
            sketchPanel = new SketchPanel(
                _sketches.Live,
                _sketches.Live.FirstOrDefault(sketch => sketch.SketchId == sketchActions.Active),
                tool.Kind,
                tool.Last is not null,
                tool.Selection,
                sketchActions.Message,
                makes);
        }

        // ADR-0047 item 3: the lines of a proposal over the scene, as the lines of a sketch.
        if (_images is not null && _imageActions?.ProposalLines(_images.Live, Camera, window.width, window.height) is { Count: > 0 } proposal)
        {
            var strokes = sketches ?? new SketchOverlay.Strokes([], [], [], []);
            sketches = strokes with { Lines = [.. strokes.Lines, .. proposal] };
        }

        // ADR-0056 items 3 to 6 (phase R13): the dimension overlay while its toggle in the panel is on.
        DimensionOverlay.Strokes? dimensions = null;
        string? size = null;
        if (_ui.ShowDimensions)
        {
            var unit = _host.Session.LengthUnit;
            var selectedBox = Selection is { } body ? _renderer.BoxOf(body) : null;
            // ADR-0083 D4 (TASK-0259): STL has no unit, so the size of a mesh body says that millimetres are assumed.
            var sizeUnit = Selection is { } meshBody && _renderer.LiveBodies.FirstOrDefault(live => live.Id == meshBody)?.Kind == Engine.Core.Commands.ImportStlCommandHandler.MeshKind
                ? $"{unit} (assumed)"
                : unit;
            // ADR-0234 (phase R40, TASK-0546): the kind of each line, and the openings and the spacings of the selected body.
            var (board, gaps) = Selection is { } measured && selectedBox is { } measuredBox ? GapsOf(measured, measuredBox, _ui.HiddenToo) : (false, null);
            dimensions = DimensionOverlay.Of(_renderer.Union(_ui.HiddenToo), selectedBox, Camera, window.width, window.height, unit, board, gaps);
            if (Selection is { } chosen && selectedBox is { } box && _renderer.RestBoxOf(chosen) is { } rest && _actions is { } actions)
            {
                _sizeOf = SizeOf(_sizeOf, chosen, rest, actions.Distance);
                size = DimensionOverlay.SizeText(box, _sizeOf.Value.Distance, sizeUnit);
            }
        }

        // ADR-0075 item 3 (phase R12a, TASK-0236): the outline and the line of the selected face.
        // V109 (TASK-0243): the entry comes again only for a new geometry key of the body; V107: the outline follows a drag.
        FaceLine? faceLine = null;
        if (Selection is { } faceBody && _actions?.SelectedFace(_renderer.KeyOf(faceBody)) is { } selectedFace)
        {
            var drag = _gizmo.Active is null ? default : _gizmo.Offset;
            var selectedEdge = _actions.SelectedEdge(_renderer.KeyOf(faceBody));
            faceLine = new FaceLine(FaceOverlay.Text(selectedFace, _host.Session.LengthUnit), selectedFace.Normal is not null,
                FaceOverlay.Of(selectedFace.Outline, Camera, window.width, window.height, drag),
                selectedEdge is null ? null : FaceOverlay.EdgeText(selectedEdge, _host.Session.LengthUnit),
                selectedEdge is null ? null : FaceOverlay.Of(selectedEdge.Segments, Camera, window.width, window.height, drag),
                // ADR-0100 item 1 (phase R17a, TASK-0314): the short names of the path line.
                $"Face {selectedFace.Reference.Element}",
                selectedEdge is null ? null : $"Edge {selectedEdge.First.Element} | {selectedEdge.Second.Element}");
        }

        // ADR-0081 (TASK-0253): the centre of the box of the selected body on the screen, for the tool ring. ADR-0086 item 1
        // (TASK-0275): while a sketch is active, the centre of its points as the person sees them, or the middle of the
        // window for a sketch with no point.
        Vector2? ringCentre = null;
        var ringSize = 0f;
        if (_sketchActions?.Active is { } ringSketch && _sketches?.Live.FirstOrDefault(live => live.SketchId == ringSketch) is { } ringRecord)
        {
            var seen = _sketchActions.Lift?.Apply(ringRecord) ?? ringRecord;
            var pixels = seen.Points.Select(point => SketchOverlay.Pixel(seen, Camera, window.width, window.height, (point.X, point.Y))).OfType<Vector2>().ToList();
            if (pixels.Count == 0)
                ringCentre = new Vector2(window.width / 2f, window.height / 2f);
            else
            {
                var (low, high) = (pixels.Aggregate(Vector2.Min), pixels.Aggregate(Vector2.Max));
                ringCentre = (low + high) / 2f;
                ringSize = Vector2.Distance(low, high) / 2f;
            }
        }
        // ADR-0174 item 1 (phase R31a, TASK-0419): with no selection, the box of the visible live bodies, for the ring of the part.
        else if ((Selection is { } ringBody ? _renderer.BoxOf(ringBody) : _renderer.Union(hiddenToo: false)) is { } ringBox)
        {
            var middle = ((ringBox.Min.X + ringBox.Max.X) / 2, (ringBox.Min.Y + ringBox.Max.Y) / 2, (ringBox.Min.Z + ringBox.Max.Z) / 2);
            ringCentre = SketchOverlay.Segment(Camera, window.width, window.height, middle, middle)?.A;
            // The half of the diagonal of the box on the screen, so the ring stays outside the body.
            if (SketchOverlay.Segment(Camera, window.width, window.height, ringBox.Min, ringBox.Max) is { } diagonal)
                ringSize = Vector2.Distance(diagonal.A, diagonal.B) / 2f;
        }

        // ADR-0082 (TASK-0254): the values of the selected extrude on its edges, with no drag of the gizmo and no fault.
        IReadOnlyList<EdgeValues.Value>? values = null;
        if (_actions is not null && _gizmo.Active is null && Selection is { } valueBody
            && _renderer.LiveBodies.FirstOrDefault(body => body.Id == valueBody) is { Kind: "Extrude", Fault: null })
        {
            var key = _renderer.KeyOf(valueBody);
            values = EdgeValues.Of(valueBody, _actions.DistanceOf(valueBody, key), _actions.Edges(key), _sketches?.Live ?? [],
                Camera, window.width, window.height, _host.Session.LengthUnit);
        }

        // ADR-0105 item 1 (TASK-0327): the values of the active sketch on its lines and its curves, from the sketches of the frame.
        var sketchValues = SketchValuesOf(_sketchActions, _sketches?.Live ?? [], Camera, window.width, window.height, _host.Session.LengthUnit);

        // ADR-0104 item 1: the steps that made the selected body, from GetFeatures, for the history arc. Finding V161 (TASK-0331):
        // the query runs on the thread pool with the bodies and the sketches of this frame, and the frame does not wait for it.
        var history = _history.Steps(version, Selection, () =>
        {
            var (bodies, sketched, selected) = (_renderer.LiveBodies.ToList(), (_sketches?.Live ?? []).ToList(), Selection);
            return Task.Run(async () => HistorySteps.Of(
                (await _host.Session.Query<Engine.Core.Queries.FeaturesInfo>(new Engine.Core.Queries.GetFeaturesQuery()).ConfigureAwait(false)).Result,
                bodies, sketched, selected));
        });

        // ADR-0092 items 6 and 7 (TASK-0326): the outcome of a complete accept, and the waiting proposals, which the queue gives
        // with no read of the session.
        if (_proposalAccept is { IsCompleted: true } accepted)
        {
            // ADR-0130 item 4: an applied proposal gives "Applied · Bracket rebuilt" and the button Undo. Finding V178 (TASK-0362):
            // the button holds the count of the log at the end of the accept. Finding V182 (TASK-0367): that count is the count
            // right after the last command of the proposal, from its events, not the count of this frame.
            if (accepted.IsCompletedSuccessfully && accepted.Result is { State: "accepted" } done)
                _ui.ShowProposalOutcome(done.AppliedText(_acceptedBody), undoAt: _acceptedCommands is { } commands ? _steps.CountAfter(commands) ?? _steps.LogCount : _steps.LogCount);
            else
                _ui.ShowProposalOutcome(accepted.IsCompletedSuccessfully ? accepted.Result.Text : $"The accept failed: {accepted.Exception?.GetBaseException().Message}");
            _proposalAccept = null;
            _steps.Forget();
        }

        // ADR-0110 item 3 (TASK-0334): the name, the label and the value now of each proposed value, from the sketches, the
        // bodies and the values of the frame.
        var proposals = ProposedValues.Named(_proposalDesk?.Waiting(), _sketches?.Live ?? [], _renderer.LiveBodies, values);
        // ADR-0177 item 2 (phase R30f, TASK-0422): the boxes and the values of the sheet items of the proposal that the arc shows, from
        // GetViewLines, GetBodyInfo and the sketches of this frame, read on the thread pool; the frame does not wait. R-0071
        // (TASK-0453): a value that the same proposal changes shows its proposed number.
        SheetProposal? sheetProposal = null;
        if (proposals is [{ } shownProposal, ..] && ProposedSheet.OfCard(shownProposal) is { } proposedSheet)
        {
            sheetProposal = _sheetProposal.Read(version, shownProposal.Id, () =>
            {
                var sketched = (_sketches?.Live ?? []).ToList();
                return Task.Run(() => SheetProposal.Read(shownProposal.Id, proposedSheet, sketched,
                    async query => (await _host.Session.Query<Engine.Core.Queries.ViewLinesInfo>(query).ConfigureAwait(false)).Result,
                    async body => (await _host.Session.Query<Engine.Core.Queries.BodyInfo>(new Engine.Core.Queries.GetBodyInfoQuery { BodyId = body }).ConfigureAwait(false)).Result?.Distance));
            });
        }
        _ui.ShowSheetProposal(sheetProposal);
        // ADR-0187 items 3 and 6 (phase R25, TASK-0462): the last preview of the shown proposal, with the names of the sketches
        // of this frame for the state of the solver.
        var preview = proposals is [{ } previewed, ..] && _proposalDesk?.Preview(previewed.Id) is { } kept
            ? kept with { SketchNames = (_sketches?.Live ?? []).Where(sketch => sketch.Name is not null).ToDictionary(sketch => sketch.SketchId, sketch => sketch.Name!) }
            : null;
        _ui.ShowProposalPreview(preview);
        // ADR-0220 item 5 (phase P27, TASK-0529): the count of the commands of the fork of the agent, for "AGENT IS WORKING".
        _ui.ShowWorking(_proposalDesk?.Working());
        // ADR-0223 item 4 (phase P17b, TASK-0533): a run in which the commands of an agent change the Document directly.
        _ui.ShowDirect(_proposalDesk?.AgentDirect == true);
        _shownPreview = preview;
        // ADR-0218 item 3 (phase R43, TASK-0527): for each body that the proposal removes, the middle of the top edge of its box on
        // the screen, from the corners in front of the eye, for the word "goes" of the mode Both. A body with no corner in front
        // of the eye has no place.
        _ui.ShowGoing(preview?.Bodies?.Removed
            .Select(record => (record.Handle.Id, Box: _renderer.BoxOf(record.Handle.Id)))
            .Select(gone => (gone.Id, Corners: gone.Box is not { } box ? [] : new[] { box.Min.X, box.Max.X }
                .SelectMany(x => new[] { box.Min.Y, box.Max.Y }.SelectMany(y => new[] { box.Min.Z, box.Max.Z }.Select(z => (x, y, z))))
                .Select(corner => SketchOverlay.Segment(Camera, window.width, window.height, corner, corner)?.A)
                .OfType<Vector2>().ToList()))
            .Where(gone => gone.Corners.Count > 0)
            .Select(gone => (gone.Id, new Vector2((gone.Corners.Min(corner => corner.X) + gone.Corners.Max(corner => corner.X)) / 2f, gone.Corners.Min(corner => corner.Y))))
            .ToList());

        // ADR-0102 item 5 (Q3 A): the question shows while a change of project waits for its answer.
        _ui.ShowQuestion(_projects?.Asking ?? false);
        // ADR-0127 items 1 to 3 (phase R18g, TASK-0354): the log, the agent, the step of Undo, and "saved" when the document has
        // its own file; a host with no folder of documents says nothing of a save.
        // ADR-0138 (phase R21b, TASK-0370): the view of the camera, for the cell of the net that has the colour of a tool in use.
        _ui.ShowView(Camera.Flat);
        // ADR-0167 item 2 (TASK-0407): the first live sheet, for the commands of a sheet.
        _sheets?.Apply();
        _ui.ShowSheets(_sheets?.Live ?? []);
        // ADR-0168 items 1 and 4 (TASK-0408): the texts of the ended commands of the page, and the read of the sheet of the page.
        foreach (var text in _sheetQueue.Poll())
            _documentMessage = text;
        var pageShown = _ui.PageOpen;
        // ADR-0177 item 4 (TASK-0422): the new sheet of a proposal is not in the Document, so the page reads no GetSheet for it.
        if (pageShown && _ui.PageSheetId is { } pageSheet && !_ui.PageProposedNew)
        {
            var (pageInfo, pagePending) = _sheetRead.Read(version, pageSheet, () => Task.Run(async () =>
                (await _host.Session.Query<Engine.Core.Queries.SheetInfo>(new Engine.Core.Queries.GetSheetQuery { SheetId = pageSheet }).ConfigureAwait(false)).Result));
            _ui.ShowPage(pageInfo, pagePending || _sheetQueue.Busy);
        }
        // ADR-0166 items 2 and 3 (phase R30a, TASK-0406): with the switch "Lines" on in a flat view, the lines of its exact frame
        // from GetViewLines, read on the thread pool; the frame does not wait, and keeps the last lines until the new ones come.
        if (_ui.LinesOn && ViewLines.FrameOf(Camera) is { } lineFrame)
        {
            var query = ViewLines.Query(lineFrame);
            // Finding V196 (TASK-0410): a new read for a new version of the bodies only. Finding V201 (TASK-0410): the text of
            // each body that the view skips.
            var (lines, pending) = _viewLines.Lines(Interlocked.Read(ref _lineChanges), lineFrame, () => Task.Run(async () =>
                (await _host.Session.Query<Engine.Core.Queries.ViewLinesInfo>(query).ConfigureAwait(false)).Result));
            _ui.ShowLines(lines is null ? [] : ViewLines.Of(lines, Camera, window.width, window.height), pending,
                lines is null ? [] : ViewLines.Notes(lines, _renderer.LiveBodies));
        }
        else
            _ui.ShowLines(null);
        // ADR-0199 (phase R23, TASK-0497): the joint of the selected body, its turn handle and its travel.
        _joints?.Apply();
        _ui.ShowJoint(JointOfSelection(version));
        // ADR-0232 items 2 and 4 (phase R38a, TASK-0544): the tree of the structure view and the marks of the constraints. The
        // scene comes off the frame thread one time for each version of the bodies and of the joints.
        if (_joints is { } sessionJoints)
        {
            var joints = sessionJoints.Live;
            var live = _renderer.LiveBodies;
            var constraintSession = _host.Session;
            var marksScene = joints.Count == 0 ? null : _constraintScene.Read($"{Interlocked.Read(ref _lineChanges)}:{sessionJoints.Changes}", () =>
            {
                var snapshot = joints.ToList();
                return Task.Run(() => ConstraintMarks.Read(constraintSession, snapshot));
            });
            _ui.ShowConstraints(ConstraintTree.Of(joints, live, sessionJoints.Groups, marksScene?.Motions),
                joints.Count == 0 ? null : ConstraintMarks.Layout(Camera, window.width, window.height, joints, live, _renderer.PlacementOf, marksScene, Selection));
        }
        // ADR-0202 item 2 (phase R27, TASK-0503): the axis of the pad "Turn" of a body.
        _ui.ShowViewAxis(BodyTurn.ViewAxis(Camera));
        // ADR-0212 item 5 (phase R36, TASK-0520): the child of the arm of "Joint" after its sixth tap, for the choice of the kind.
        _ui.ShowJointChoice(_jointArm.Ready ? _jointArm.Child : null);
        // ADR-0229 item 3 (phase R49, TASK-0541): the count of the overlaps after each change of the bodies, with the version of
        // the lines (ViewLines.ChangesLines), so a command of a sheet starts no check.
        var session = _host.Session;
        var overlaps = _overlaps.Overlaps(session, Interlocked.Read(ref _lineChanges), () => Task.Run(async () =>
            OverlapCheck.Count(await session.Query<Engine.Core.Queries.InterferenceInfo>(OverlapCheck.Query).ConfigureAwait(false))));
        _ui.ShowStatus(new SessionStatus(_steps.LogCount, _host.Listeners > 0, _steps.Undo, _projects is null ? null : _host.FileName is not null, overlaps));
        _cards = proposals;
        // ADR-0168 item 1: the sheet page replaces the scene, so the frame gets no selection, ring, values or dimensions of it.
        var panel = pageShown
            ? _ui.Frame((float)_delta.TotalSeconds, display, scale, _renderer.LiveBodies, null, LineOf(_document, _host.FileName, _documentMessage, Path.GetDirectoryName(_host.Session.FilePath), _host.Session.Kind), null, null, null, null, null, null, null, 0f, Inset(_window.SafeInsets), null, null, proposals, null)
            : _ui.Frame((float)_delta.TotalSeconds, display, scale, _renderer.LiveBodies, Selection, LineOf(_document, _host.FileName, _documentMessage, Path.GetDirectoryName(_host.Session.FilePath), _host.Session.Kind), sketches, sketchPanel, imagePanel, dimensions, size, faceLine, ringCentre, ringSize, Inset(_window.SafeInsets), values, history, proposals, sketchValues);
        ApplyPanel(_renderer.LiveBodies);
        // ADR-0101 item 2: a focus that an action of this frame started or ended shows in this frame.
        _renderer.Focus = _actions?.Focus;
        // ADR-0187 items 4 and 5: the scene draws the preview in the mode of the switch; the sheet page has no scene.
        _renderer.ProposalPreview = preview is null || pageShown ? null : new PreviewDraw(preview, _ui.PreviewMode);

        var ui = _uiRenderer;
        var selected = Selection;

        // ADR-0038 item 9: the gizmo after the scene and the highlight, and before the panels.
        var gizmo = GizmoLayout() is { } layout
            ? TranslateGizmo.Shapes(layout, _gizmo.Active).Select(shape => new OverlayDraw(shape.Triangles, shape.Colour)).ToArray()
            : [];
        var overlayRenderer = _overlay;
        presenter.RenderFrame((commandBuffer, framebuffer, frameExtent) =>
            _renderer.Record(commandBuffer, framebuffer, frameExtent, scene, Camera,
                overlay =>
                {
                    overlayRenderer?.Record(overlay, frameExtent, display, gizmo, presenter.CurrentImage);
                    ui.Record(overlay, frameExtent, panel, presenter.CurrentImage);
                }, selected, images));
    }

    // The scene gives the camera when it holds one; else the camera keeps its state.
    public void LoadScene(Scene scene)
    {
        CurrentScene = scene;
        Camera = scene.Cameras.FirstOrDefault() ?? Camera;
        Console.WriteLine($"Loaded scene '{scene.Name}' with {scene.Entities.Count} entities.");
    }

    public void Dispose()
    {
        // The scene renderer waits until the device is idle, so the renderer of the user
        // interface can go after it.
        _renderer?.Dispose();
        _renderer = null;
        _uiRenderer?.Dispose();
        _uiRenderer = null;
        _overlay?.Dispose();
        _overlay = null;
        _sketches?.Dispose();
        _sketches = null;
        _sheets?.Dispose();
        _sheets = null;
        _joints?.Dispose();
        _joints = null;
        _changesSubscription?.Dispose();
        _changesSubscription = null;
        _stepsSubscription?.Dispose();
        _stepsSubscription = null;
        _images?.Dispose();
        _images = null;
        _ui?.Dispose();
        _ui = null;
        _graphicsDevice?.Dispose();
        _graphicsDevice = null;
    }
}

// ADR-0092 items 6 to 8 (TASK-0326): the queue of the proposals of an agent, as the window uses it. A host that serves the
// HTTP surface gives it with its session (ISessionHost); the phone has no HTTP surface (ADR-0019), so it gives none.
internal interface IProposalDesk
{
    // The open proposals and the proposal that applies now, the oldest first, with no read of the session.
    IReadOnlyList<ProposalCard> Waiting();

    // ADR-0220 item 5 (phase P27, TASK-0529): the count of the commands of the fork of the agent while it is open and not in
    // review, else null, with no read of a session.
    int? Working();

    // ADR-0223 item 4 (phase P17b, TASK-0533): true when the commands of an agent change the Document directly in this run (the
    // setting "Desktop:AgentDirect"); else they go to the fork of the agent.
    bool AgentDirect { get; }

    // Applies the commands of the proposal in their order, as the commands of a person. The window calls it off the thread of
    // the frame. ADR-0188 item 6 (phase P16, TASK-0463): seen is the version of the preview that the panel showed, or null; the
    // accept applies only when the result at the version of its apply equals that preview, as one step of undo.
    Task<ProposalOutcome> Accept(Guid id, long? seen);

    // Closes the proposal with no command. ADR-0217 item 1 (phase P26, TASK-0526): with the reason and the text of the person, or
    // null for each.
    ProposalOutcome Reject(Guid id, string? reason, string? text);

    // ADR-0187 item 3 (phase R25, TASK-0462): the last preview of the proposal on a fork of the Document, with the shapes after
    // its commands, or null before its first preview. No read of the session and no wait, so the frame calls it.
    PreviewCard? Preview(Guid id);
}
