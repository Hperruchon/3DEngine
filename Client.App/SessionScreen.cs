using System.Numerics;
using Design.Contracts.Sketch;
using SDL;
using Client.Core.Gizmo;
using Client.Core.Input;
using Client.Core.Measuring;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Core.Sketching;
using Client.App.Ui;
using Client.Vulkan;

namespace Client.App;

// The render loop of the desktop (roadmap phases R3 to R7). At each frame the scene
// renderer brings the live bodies of the session into the scene and draws it into the
// swapchain of the window (SceneRenderer). SdlInput turns each event of the window into
// samples, and the intent layer turns the samples of a frame into intents, which move the
// camera and keep the point of a selection (ADR-0026). Until R7 the host read a left drag
// and the wheel itself. The user interface takes each sample first, and the host draws its
// panel after the scene, in the same render pass (ADR-0027, TASK-0084).
public sealed class SessionScreen : IDisposable
{
    private readonly SdlInput _input = new();
    private readonly IntentMachine _intents;
    private readonly GestureFadeTimer _gesture = new();

    private readonly Window _window;
    private bool _writes;
    private readonly ISessionHost _host;

    // ADR-0030 item 3: the document folder and the open of the desktop, and the result
    // of the last save or open, which the panel shows.
    private readonly IDocumentFiles? _document;
    private readonly MessageLine _line = new();

    // ADR-0238 (phase P0.221, TASK-0551): the dispatch of the actions and of the armed taps, on the parts of Initialize.
    private WindowDispatch? _dispatch;

    // ADR-0102 (phase P9g, TASK-0316): the project path of the window, for a host with files.
    private readonly ProjectFiles? _projects;
    private GraphicsDevice? _graphicsDevice;
    private SceneRenderer? _renderer;
    private UiRenderer? _uiRenderer;
    private AppWindow? _ui;

    // ADR-0038: the drag of the translate gizmo, and the overlay pipeline that draws it.
    private readonly GizmoActions _gizmo = new();

    // ADR-0266 (phase R29, TASK-0582): the drag of the arrow of the selected face, the target that shows in this frame, and the
    // target kept with the body, its geometry key and the face, so that a frame does not query the size again.
    private readonly FaceDrag _faceDrag = new();
    private readonly SlideOrTurn _slideOrTurn = new();
    private FaceDrag.Target? _faceShown;
    private (Guid Body, Guid? Key, Design.Contracts.Sketch.DatumReference Face, FaceDrag.Target? Target)? _faceKept;

    // ADR-0199 (phase R23, TASK-0497): the joints of the session, the drag of the turn handle of a pivot, the read of its travel,
    // and the joint and the frame of the handle that shows now, or null.
    private SessionJoints? _joints;
    private TurnActions? _turn;
    private readonly TravelCache _travel = new();

    // ADR-0232 item 4 (phase R38a, TASK-0544): the scene of the marks of the constraints.
    private readonly ConstraintSceneCache _constraintScene = new();

    // ADR-0257 item 3 (row R51, TASK-0573): the screws, read again after each change of the log or of the shapes.
    private readonly ScrewsCache _screws = new();
    private (Design.Contracts.Joints.JointRecord Joint, TurnHandle.Axis Axis)? _turnShown;

    // ADR-0240 items 1 to 4 (phase R38b1, TASK-0553): the drag of the joint gizmo, the gizmo that shows now, and the free motions of the
    // last scene of the marks.
    private JointMoveActions? _jointMove;
    private JointGizmo.Shown? _jointShown;
    private Design.Core.Queries.FreeMotionsInfo? _motions;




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

    // ADR-0243 item 1 (phase R39, TASK-0556): the rule of the send of the context of the person.
    private readonly PersonContextSender _contextSender = new();

    // ADR-0243 item 2: the faces of each target body, kept with the geometry key of the body.
    private TargetFaces? _targetFaces;


    // ADR-0034: the active sketch, its tool, and the commands of the sketch mode.
    private SketchActions? _sketchActions;

    private TimeSpan _delta;

    // ADR-0046 items 2 to 4: the store of the assets, the live images, and the window of the images.
    private readonly Design.Core.Assets.AssetStore? _assets;
    private SessionImages? _images;
    private ImageActions? _imageActions;

    // ADR-0601 item 4 (row B2.3, TASK-1202): the settings that this device keeps.
    private readonly DeviceSettings? _device;
    private readonly MakingDialogs? _making;

    internal SessionScreen(Window window, ISessionHost host, IntentSettings? settings = null, bool synchronizationValidation = false, IDocumentFiles? document = null, Design.Core.Assets.AssetStore? assets = null, DeviceSettings? device = null)
    {
        _window = window;
        _document = document;
        _projects = document is { HasFolder: true } ? new ProjectFiles(host, document, new WindowDialogs(window), assets) : null;
        _assets = assets;
        _device = device;
        _making = _projects is null || device is null ? null : new MakingDialogs(host, new WindowDialogs(window), _projects, new MadeList(device.MadeFile), OperatingSystem.IsAndroid());
        _host = host;
        // ADR-0092 item 8 (TASK-0326): the host of the desktop gives the queue of the proposals with its session; the phone has
        // no HTTP surface, so it gives none.
        _proposalDesk = host as IProposalDesk;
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
    internal bool HomeShown => _ui?.Pieces.StartSheet.Shown == true;

    // Phase R35: true when the mesh of the body draws its edge lines.
    internal bool HasEdgeLines(Guid body) => _renderer?.HasEdgeLines(body) == true;

    private BodyActions? _actions;

    // ADR-0104 item 1 (phase R16q, TASK-0325): the steps of the history arc, which come again only for a new version of the
    // Document or a new selection.
    private readonly HistoryCache _history = new();

    // Row B2.18 (TASK-0681): the steps of the project, which the window reads only while « Histoire » is open.
    private readonly HistoryCache _projectHistory = new();

    // ADR-0166 item 2 (phase R30a, TASK-0406): the lines of the flat view, read off the thread of the frame.
    private readonly ViewLinesCache _viewLines = new();

    // ADR-0229 item 3 (phase R49, TASK-0541): the count of the overlaps of the status line, checked off the thread of the frame.
    private readonly OverlapCheck _overlaps = new();
    // ADR-0245 item 8 (phase P12, TASK-0558): the note of the last edit of a size, from the same checks.
    private SizeNote? _sizeNote;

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

    // Finding V242 (TASK-0553): the count of the events that can change a shape, a place or a joint, the key of the reads that hold
    // the serial section of the session.
    private readonly ShapeChanges _shapes = new();

    // Row B2.10 (TASK-0677): the shape that a drag draws now, and what a drag of this frame would draw.
    private readonly ShapeDrag _shapeDrag = new();
    private ShapeDrag.Target? _shapeShown;

    // ADR-0127 items 1 and 2 (phase R18g, TASK-0354): the count of the log and the text of the step that Undo reverses, and
    // the named proposals of the last frame, for the text of an accept.
    private readonly StepTexts _steps = new();
    private IDisposable? _stepsSubscription;

    // ADR-0092 items 6 and 7 (TASK-0326): the queue of the proposals of an agent, and the accept that applies now. The accept
    // runs on the thread pool, so the frame does not wait for the session; the frame reads its outcome when it is complete.
    private readonly IProposalDesk? _proposalDesk;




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
        _renderer = new SceneRenderer(_graphicsDevice, _graphicsDevice.Presenter!.RenderPass, _host) { Pace = new ShadowPace(() => Environment.TickCount64) };

        _uiRenderer = new UiRenderer(_graphicsDevice, _graphicsDevice.Presenter.RenderPass);
        _overlay = new OverlayRenderer(_graphicsDevice, _graphicsDevice.Presenter.RenderPass);
        // ADR-0221 items 1 and 2 (phase R47, TASK-0531): a phone gets the controls of a phone and letters at the pixels of its
        // display.
        _ui = new AppWindow(_host.Session.LengthUnit, OperatingSystem.IsAndroid(), _window.UiScale);
        _ui.Pieces.SizeLabels.OnPart = (x, y) => _dispatch?.Pick(x, y) is not null;
        if (_device is { } device)
        {
            _ui.Pieces.AnswerCard.Restore(device.AnswerCard);
            _ui.Pieces.RestoreLists(device.OpenLists);
            _ui.Pieces.WiringTool.Done.AddRange(device.WiringSteps);
            _ui.Pieces.RestoreChoices(device.WindowChoices);
        }

        var (width, height, rgba) = _ui.FontAtlas();
        _ui.SetFontTexture(_uiRenderer.CreateTexture(width, height, rgba));
        _actions = new BodyActions(_host.Session);
        _changesSubscription = _host.Subscribe(record =>
        {
            Interlocked.Increment(ref _changes);
            if (ViewLines.ChangesLines(record.Kind))
                Interlocked.Increment(ref _lineChanges);
            _shapes.Take(record);
        });
        // ADR-0127 item 1: the log at the start and each later event, in one read of the session, so no event is lost and no
        // event counts two times (DesignHost.Subscribe). A document that the host opened holds the log of its file.
        _stepsSubscription = _host.Session.Read((document, _) =>
        {
            _steps.Seed([.. document.Log.Select(entry => (entry.Command.Name, entry.Command.GroupId, entry.Command.CommandId))]);
            return _host.Subscribe(_steps.Take);
        }).GetAwaiter().GetResult();
        _sketches = new SessionSketches(_host);
        _sheets = new SessionSheets(_host);
        _joints = new SessionJoints(_host);
        _turn = new TurnActions(_host.Session);
        _jointMove = new JointMoveActions(_host.Session);
        _sheetActions = new SheetActions(_host.Session);
        _sketchActions = new SketchActions(_host.Session);
        _images = new SessionImages(_host, _assets);
        _imageActions = new ImageActions(_host.Session, _assets);
        _dispatch = new WindowDispatch(new WindowParts(_host, _renderer, new WindowPort(this), _ui, _actions, _line, _steps, _turn, _sketches,
            _sketchActions, _sheets, _sheetActions, _sheetQueue, _images, _imageActions, _proposalDesk, _projects, _document, _device, _making,
            view => ViewPicture.Make(_graphicsDevice, _host, _images, view)));
        _sizeNote = new SizeNote(_overlaps);
        _dispatch.SizeNote = _sizeNote;

        // ADR-0083 D1 and D6 (TASK-0259): a new part with an import applies it first; else the first session of the
        // program shows the home screen.
        if (_document is { } files)
        {
            if (files.TakeImport() is { } import)
                Import(import);
            else if (files.Home)
                ShowStartHome(_ui, files);
        }
    }

    // Row B2.10 (TASK-0677): the start at the beginning of an engine: the sheet over an empty document, or the page over another one.
    // Row P0.502 (TASK-0665): the start screen also offers the work that is not saved.
    internal static void ShowStartHome(AppWindow ui, IDocumentFiles files)
    {
        ui.Pieces.KeptWork.Show(files.Kept());
        ui.Pieces.StartSheet.Show(files.Recent(RecentCount), files.HasFolder);
    }

    // The count of the recent projects of the home screen: each one that the list keeps (ADR-0102 item 6, Q2 A). Until
    // TASK-0316 the home screen showed five files of the document folder.
    // The host keeps eight paths (RecentProjects.Capacity).
    internal const int RecentCount = 8;

    // ADR-0083 D1: the import of the new part document. The engine reads the bytes of the store again, so its refusal is
    // the message of the open.
    private void Import(StlImport import)
    {
        var (body, error) = StlOpening.Import(_host.Session, import).GetAwaiter().GetResult();
        if (body is { } imported)
        {
            _actions?.Select(imported);
            if (_ui is { } window)
                window.Commands.Dimensions = true;
            _line.Text = WindowTexts.Say("file.opened", import.Name);
        }
        else
            _ui?.Pieces.FileMessages.Show((error?.Code ?? string.Empty, WindowTexts.Say("file.name-reason", import.Name, ReasonTexts.Of(error))));
    }

    // ADR-0083 D1 and D3: the file that the dialog gave, read through SDL and checked with the reader of the engine. A
    // fault gives the message with "Choose another file" and no new document; a good file asks for a new part document
    // with its import.
    private void TakeOpenedFile()
    {
        var (done, path, failure, given) = Window.TakeOpenedFile();
        if (!done || _ui is null || _dispatch is null)
            return;
        // ADR-0224 item 1 (phase R41, TASK-0536): each dialog keeps its purpose. From TASK-0328 (ADR-0106) to TASK-0536 an STL
        // file from the dialog of "Open project..." went to the import below.
        var purpose = (DialogPurpose)given;
        // ADR-0170 items 2 and 3 (phase R30d, TASK-0412): the path of the export of a sheet; the file is read and written off the
        // frame thread, in the queue of the commands of the sheet page.
        if (SheetExports.FormatOf(purpose) is { } format)
        {
            var waiting = _dispatch.ExportWaiting;
            _dispatch.ExportWaiting = null;
            if (path is null)
            {
                if (failure is not null)
                    _line.Text = WindowTexts.Say("file.dialog-failed", failure);
                return;
            }

            if (waiting is { } export && export.Format == format)
            {
                var session = _host.Session;
                void Write(string target) => _sheetQueue.Send(() => SheetExports.Write(session, export.Sheet, format, target, Window.WriteFile));
                if (_projects is null)
                    Write(path);
                else
                    _projects.ExportSheet(format, path, Write, () => _dispatch.ExportWaiting = export);
            }

            return;
        }

        // ADR-0102 item 2 (TASK-0316): the result of the open of a project, of a save or of an export goes to the project path.
        if (purpose != DialogPurpose.ImportStl)
        {
            if (purpose == DialogPurpose.ExportMake)
                Report(_making?.Take(path, failure) ?? default);
            else if (_projects is not null)
                Report(_projects.Take(path, failure, purpose));
            return;
        }

        // Finding V131 of the codebase review of 2026-11-07 (b) (TASK-0271): a dialog that fails gives its reason; a dialog
        // that the person closes with no file gives nothing.
        if (path is null)
        {
            if (failure is not null)
                _ui.Pieces.FileMessages.Show((string.Empty, WindowTexts.Say("file.dialog-failed", failure)));
            return;
        }

        if (ImportFile(path, _assets, _document) is { } refusal)
        {
            _ui.Pieces.FileMessages.Show(refusal);
            return;
        }

        _ui.Pieces.FileMessages.Show(null);
        _document!.Home = false;
    }

    // ADR-0083 D1 and D3: the STL file at the path, read through SDL, checked with the reader of the engine and put in the store,
    // as the import of a new part document for the next session. The result is the message of a refusal, or null when the
    // next session imports the file. ADR-0106 (TASK-0328): a method apart from the window, so that a test gives it a path.
    internal static (string Code, string Text)? ImportFile(string path, Design.Core.Assets.AssetStore? assets, IDocumentFiles? document)
    {
        var name = StlOpening.FileName(path);
        if (StlOpening.TooLarge(name, Window.FileSize(path)) is { } tooLarge)
            return (tooLarge.Code, tooLarge.Message);

        // E183 (TASK-0281): the read stops after the limit, also when SDL does not know the size and FileSize gives -1.
        // E190 (TASK-0295): a stop at the limit gives the code of a file too large, as a known size does.
        var (content, readError, overLimit) = Window.LoadFile(path, StlOpening.MaximumBytes);
        if (content is null)
        {
            var over = StlOpening.OverLimit(name);
            return overLimit ? (over.Code, over.Message) : (string.Empty, WindowTexts.Say("file.read-failed", name, readError));
        }

        if (assets is null || document is null)
            return (string.Empty, WindowTexts.Say("file.no-store"));

        var (import, fault) = StlOpening.Prepare(path, content, assets).GetAwaiter().GetResult();
        if (import is null)
            return (fault?.Code ?? string.Empty, WindowTexts.Say("file.name-reason", name, ReasonTexts.Of(fault)));

        // V125 (TASK-0270): a request that an open of another file refuses gives its message, and the home screen stays.
        return document.RequestNew(import) is { } refused ? (refused.Code, WindowTexts.Say("file.other-open", name)) : null;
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

    // The ring opens around the finger, follows it, and gives its tool at the release. While it shows, a tap beside it only closes it, and a
    // turn of the view closes it. True: the intent is used.
    private bool TakeRing(WindowFrame pieces, Intent intent)
    {
        switch (intent)
        {
            case RingIntent ring:
                if (!pieces.RingMay)
                    return true;
                if (_intents.Mode == IntentMode.Scene)
                    _actions?.TakeForRing(Pick(ring.X, ring.Y)?.Id);
                else
                    _sketchActions?.TakeForRing(Camera, ring.X, ring.Y, _window.Extent.width, _window.Extent.height);
                pieces.ToolRing.Open(ring.X, ring.Y);
                return true;
            case RingAimIntent aim:
                pieces.ToolRing.Aim(aim.X, aim.Y);
                return true;
            case RingEndIntent end:
                pieces.ToolRing.End(end.X, end.Y);
                return true;
            case SelectIntent or SketchPointIntent or IsolateIntent when pieces.ToolRing.Shown:
                pieces.ToolRing.Close();
                return true;
            case OrbitIntent or PanIntent or ZoomIntent:
                pieces.ToolRing.Close();
                return false;
            default:
                return false;
        }
    }

    // The intents of the samples of one frame, applied to the camera and the selection.
    private void ApplyIntents()
    {
        _dispatch?.ShowSheet();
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
        var turnPicture = _turnShown is { } turnShown ? TurnHandle.Layout(Camera, window.width, window.height, turnShown.Joint, turnShown.Axis, turnShown.Joint.Value, null) : null;
        if (turnPicture is not null)
            _intents.HitTest = (x, y) => TurnHandle.Hit(turnPicture, x, y) ? GizmoHandle.Turn : null;
        // ADR-0240 items 1 and 3 (phase R38b1, TASK-0553): the joint gizmo of a held body. A free handle wins over the ring of the turn;
        // a locked handle takes no press.
        _jointShown = JointGizmoShown();
        if (_jointShown is { } jointShown && JointLayout() is { } jointLayout)
            _intents.HitTest = (x, y) => JointGizmo.Press(jointLayout, jointShown, turnPicture, x, y, (px, py) => BodyPoint(px, py) is not null);
        // ADR-0266 item 2 (phase R29, TASK-0582): the arrow of the selected face wins over each other handle.
        _faceShown = FaceShown();
        if (_faceShown is { } faceShown && FaceDrag.Arrow(faceShown, Camera, window.width, window.height) is { } faceArrow)
        {
            var under = _intents.HitTest;
            _intents.HitTest = (x, y) => FaceDrag.Hit(faceArrow, x, y) ? GizmoHandle.Face : under?.Invoke(x, y);
        }

        // Row B2.10 (TASK-0677): with a rectangle or a circle in the hand, one finger draws at once.
        _shapeShown = _dispatch?.ShapeTarget();
        if (_shapeShown is not null)
            _intents.HitTest = (_, _) => GizmoHandle.Draw;
        // Row S5.15 (TASK-1690): a point of the wire that the person draws wins over the handles of a body.
        if (_dispatch?.WireHit is { } wireHit)
            _intents.HitTest = wireHit;
        // ADR-0111 item 3 (TASK-0331): while an accept runs, an intent that changes the Document is held, and the end of a drag
        // of the gizmo is a cancel (finding V163). ADR-0114 item 4 (finding T181): AcceptHold.Pass makes the decision.
        var held = _dispatch?.ProposalAccept is not null;
        var intents = _intents.Step(_ui is null ? frame : _ui.Route(frame), SDL3.SDL_GetTicksNS());
        // ADR-0116 item 2 (phase R20a, TASK-0341): the ring and the history arc fade while an orbit, a pan or a zoom runs.
        _gesture.Step(intents, _delta.TotalSeconds);
        if (_ui is not null)
            _ui.CameraGesture = _gesture.Running;
        // Row S11.3: a drag of the part of a turning slide goes to the arrow or to the ring.
        foreach (var taken in _slideOrTurn.Of(intents, Camera, window.width, window.height, _jointShown))
        {
            var (passed, hold) = AcceptHold.Pass(taken, _dispatch?.ProposalAccept);
            if (hold)
                _line.Text = AcceptHold.Text;
            if (passed is not { } intent)
                continue;
            if (_dispatch?.TakeWire(intent, held) == true)
                continue;

            // Row B2.10 (TASK-0677): the end of the drag draws the shape.
            if (_dispatch is not null && _shapeDrag.Apply(intent, _shapeShown, Camera, window.width, window.height, _dispatch.StickPlaces, _dispatch.DrawShape, out var shapeText))
            {
                _line.Text = shapeText ?? _line.Text;
                continue;
            }

            // ADR-0266 item 3 (phase R29, TASK-0582): a drag of the arrow of a face moves its outline, and its end changes the value.
            if (_actions is not null && _faceDrag.Apply(intent, _faceShown, Camera, window.width, window.height, SendFace, out var faceRejection))
            {
                _line.Text = faceRejection ?? _line.Text;
                continue;
            }

            // ADR-0199 item 4 (phase R23, TASK-0497): a drag of the turn handle turns the drawing, and its end sends one SetJointValue.
            if (_turn is not null && _renderer is not null
                && _turn.Apply(intent, Camera, window.width, window.height, _turnShown, PreviewTurn, (joint, value) => _dispatch?.Pull(joint, value, out var said) == true ? said : _turn.Send(joint, value), out var turnRejection, BodyPoint))
            {
                _line.Text = turnRejection ?? _line.Text;
                continue;
            }

            // ADR-0240 item 4 (phase R38b1, TASK-0553): a drag of the joint gizmo moves the drawing, and its end sends one SetJointValue.
            if (_jointMove is not null && _renderer is not null
                && _jointMove.Apply(intent, Camera, window.width, window.height, _jointShown, PreviewMove, (joint, value) => _dispatch?.Pull(joint.Id, value, out var said) == true ? said : _jointMove.Send(joint, value), out var moveRejection, BodyPoint))
            {
                _line.Text = moveRejection ?? _line.Text;
                continue;
            }

            // ADR-0038 item 2: a drag of the gizmo moves the drawing, and its end sends one Translate.
            if (_actions is not null && _renderer is not null
                && _gizmo.Apply(intent, Camera, window.width, window.height, Selection, _renderer.Pivot, _renderer.Preview, _actions.Move, out var rejection))
            {
                _line.Text = rejection ?? _line.Text;
                continue;
            }

            // Row B2.8 (TASK-0673, ADR-0309 item 1): the ring around the finger, before a tool or a tap.
            if (_ui is not null && TakeRing(_ui.Pieces, intent))
                continue;

            // ADR-0046 item 4: during a calibration a tap of the scene is a point of the image, in each mode.
            if (_imageActions is not null && _images is not null
                && _imageActions.Tap(intent, Camera, window.width, window.height, _images.Live))
                continue;

            // ADR-0238 item 3 (phase P0.221, TASK-0551): the armed taps go to the dispatch of the window.
            if (_dispatch is not null && _dispatch.TakeTap(intent, held))
                continue;

            // ADR-0309 item 4: two taps show one part alone, and two more give the others back. The first of them already took the part.
            if (intent is IsolateIntent alone && _dispatch?.TakeTap(new SelectIntent(alone.X, alone.Y), held) != true)
                _actions?.Isolate(Pick(alone.X, alone.Y)?.Id);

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
                    _line.Text = _actions.Undo();
                    break;
                case RedoIntent when _actions is not null:
                    _line.Text = _actions.Redo();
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
    // ADR-0266 items 1 and 2 (phase R29, TASK-0582): the target of the selected face, where the gizmo would show: the mode Scene, no
    // pad, no home screen and no paper of the lines, a body that is not a mesh and has no fault.
    private FaceDrag.Target? FaceShown()
    {
        var window = _window.Extent;
        if (_renderer is null || _actions is null || _ui?.Pieces.NumberPad.Pad is not null || _sketchActions?.Active is not null || _dispatch?.Bending.WaitsForATap == true || Selection is not { } body
            || window.width == 0 || window.height == 0 || _ui?.Pieces.StartSheet.Page == true || ViewLines.PaperShows(_ui?.Pieces.LinePaper.On == true, Camera))
            return null;
        if (_renderer.LiveBodies.FirstOrDefault(live => live.Id == body) is not { Fault: null } live || !Design.Core.ExactSolid.HasExactSolid(live.Kind))
            return null;
        var key = _renderer.KeyOf(body);
        if (_actions.SelectedFace(key) is not { } face)
            return null;
        if (_faceKept is { } kept && kept.Body == body && kept.Key == key && key is not null && kept.Face == face.Reference)
            return kept.Target;
        var target = FaceDrag.Of(body, face, _actions.Size, live.Kind, live.Kind == "Extrude" ? _actions.DistanceOf(body, key) : null);
        _faceKept = (body, key, face.Reference, target);
        return target;
    }

    // ADR-0266 item 3: the end of a drag of a face, with the text of its step.
    private string? SendFace(FaceDrag.Target target, double next)
    {
        var text = target.Kind switch
        {
            FaceDrag.Extrude => StepTexts.DistanceText(next),
            FaceDrag.Cylinder => StepTexts.CylinderSizeText(target.Values["radius"], next),
            _ => StepTexts.BoxSizeText(
                target.Field == "sizeX" ? next : target.Values["sizeX"], target.Field == "sizeY" ? next : target.Values["sizeY"], target.Field == "sizeZ" ? next : target.Values["sizeZ"]),
        };
        return _actions!.ResizeFace(target, next, (commands, group) =>
        {
            if (group is { } unit)
                _steps.ExpectGroup(commands, unit, text);
            else
                _steps.Expect(commands[0], text);
        });
    }

    private GizmoLayout? GizmoLayout()
    {
        var window = _window.Extent;
        if (_renderer is null || _ui?.Pieces.NumberPad.Pad is not null || _sketchActions?.Active is not null || _dispatch?.Bending.WaitsForATap == true || Selection is not { } body
            || window.width == 0 || window.height == 0)
            return null;
        // Finding V130 of the codebase review of 2026-11-07 (b) (TASK-0271): no gizmo behind the home screen, and none on a
        // mesh body, which no move takes (ADR-0083 item 4).
        if (_ui?.Pieces.StartSheet.Page == true || _renderer.LiveBodies.FirstOrDefault(live => live.Id == body) is { } shown && !Design.Core.ExactSolid.HasExactSolid(shown.Kind))
            return null;
        // Finding V198 of the codebase review of 2026-11-18 (TASK-0410): no gizmo while the paper of the lines covers the body.
        if (ViewLines.PaperShows(_ui?.Pieces.LinePaper.On == true, Camera))
            return null;
        // ADR-0199 item 1 (phase R23, TASK-0497): no gizmo on a body that a joint holds; a Translate would consume it and leave the
        // joint.
        if (_joints is not null && TurnHandle.HolderOf(_joints.Live, _renderer.LiveBodies, body) is not null)
            return null;
        return _gizmo.Layout(Camera, window.width, window.height, _renderer.Pivot(body));
    }

    // ADR-0199 item 3 (phase R23, TASK-0497): the joint and the frame of the turn handle: the selected body is visible, a tight pivot
    // holds it, and the handle shows where the gizmo would show (the mode Scene, no pad, no home screen and no paper of the lines).
    // ADR-0240 item 3 (phase R38b1, TASK-0553): a planar joint whose turn is free gets the same ring, about the normal through the point
    // of its value (JointGizmo.Ring). Row S11.3: the ring of the own turn of a ball stands at the end of its axis (BallTurn.Ring).
    private (Design.Contracts.Joints.JointRecord Joint, TurnHandle.Axis Axis)? TurnShown()
    {
        if (HandleBody() is not { } body || TurnHandle.HolderOf(_joints!.Live, _renderer!.LiveBodies, body) is not { } joint)
            return null;
        var connector = TurnHandle.Of(joint, _renderer.PlacementOf(joint.ParentBodyId));
        var ring = BallTurn.Is(joint.Kind)
            ? BallTurn.Ring(Camera, _window.Extent.width, _window.Extent.height, connector, joint.Value)
            : JointGizmo.Ring(joint, connector, MotionsOf(body));
        return ring is { } axis ? (joint, axis) : null;
    }

    // ADR-0199 item 3 and ADR-0240 item 1: the selected body when a handle of a joint can show on it: the body is visible, the mode is
    // Scene, and no pad, home screen or paper of the lines shows.
    private Guid? HandleBody()
    {
        var window = _window.Extent;
        if (_renderer is null || _joints is null || _ui?.Pieces.NumberPad.Pad is not null || _sketchActions?.Active is not null || _dispatch?.Bending.WaitsForATap == true || Selection is not { } body
            || window.width == 0 || window.height == 0 || _ui?.Pieces.StartSheet.Page == true || ViewLines.PaperShows(_ui?.Pieces.LinePaper.On == true, Camera)
            || _renderer.Pivot(body) is null)
            return null;
        return body;
    }

    // ADR-0240 item 1 (phase R38b1, TASK-0553): the free motions of a body in the last scene of the marks; none before the first.
    private IReadOnlyList<Design.Core.Queries.FreeMotion> MotionsOf(Guid body)
        => _motions?.Bodies.FirstOrDefault(item => item.BodyId == body)?.Motions ?? [];

    // ADR-0240 item 1: the joint gizmo of the selected body, where the turn handle would show, for each body that a joint holds.
    private JointGizmo.Shown? JointGizmoShown()
        => HandleBody() is { } body ? JointGizmo.ForBody(body, _joints!.Live, _renderer!.LiveBodies, _renderer.PlacementOf, MotionsOf(body)) : null;

    // ADR-0241 item 1 (phase R38b2, TASK-0554): the point of the body of the joint gizmo under a pixel, or null.
    private (double X, double Y, double Z)? BodyPoint(double x, double y)
        => _jointShown is { } shown && _renderer is not null
            ? JointGizmo.PointOn(Camera, _window.Extent.width, _window.Extent.height, _renderer.PickBodies, shown.Joint.ChildBodyId, x, y)
            : null;

    // ADR-0240 items 1 and 4: the place of the handles of the joint gizmo; during a drag it moves with the drawing.
    private GizmoLayout? JointLayout()
        => _jointShown is { } shown
            ? JointGizmo.Layout(Camera, _window.Extent.width, _window.Extent.height, shown, _jointMove?.Joint == shown.Joint.Id ? _jointMove.Value : null)
            : null;

    // ADR-0240 item 4: the drawing of the child of the joint and of each body under it moves by the shift of the drag; null gives each
    // drawing back.
    private void PreviewMove(Design.Contracts.Joints.JointRecord joint, System.Numerics.Vector3? shift)
    {
        if (_renderer is null || _joints is null)
            return;
        foreach (var body in TurnHandle.Subtree(_joints.Live, joint.ChildBodyId))
            _renderer.Preview(body, shift ?? System.Numerics.Vector3.Zero);
    }

    // ADR-0199 item 5: the drawing of the child of the joint and of each body under it turns from the value of the joint to the
    // value of the drag; null gives each drawing back.
    private void PreviewTurn(Design.Contracts.Joints.JointRecord joint, TurnHandle.Axis axis, Design.Contracts.Joints.JointValue? value)
    {
        if (_renderer is null || _joints is null)
            return;
        var turn = value is null ? ((double W, double X, double Y, double Z)?)null
            : axis.Ball is { } ball ? BallTurn.Between(ball, joint.Value, value) : TurnHandle.Turn(axis, joint.Value, value);
        foreach (var body in TurnHandle.Subtree(_joints.Live, joint.ChildBodyId))
            _renderer.PreviewTurn(body, (axis.Ball ?? axis).Pivot, turn);
    }

    // ADR-0199 items 1 to 6: the joint that holds the selected body for the window, with the picture of the turn handle and the
    // travel of the joint, read off the frame thread one time for each version of the Document.
    private JointShown? JointOfSelection(long version)
    {
        // ADR-0309 item 5 (row B2.8, TASK-0673): with « Arrêter au contact », a pull by hand stops at the contact that the travel knows.
        if (_turn is not null)
            _turn.Contact = null;
        if (_renderer is null || _joints is null || Selection is not { } body
            || TurnHandle.HolderOf(_joints.Live, _renderer.LiveBodies, body) is not { } joint)
            return null;
        // ADR-0240 item 4 (phase R38b1, TASK-0553): the value of a move drag of the joint gizmo, in the unit of the Document.
        var (moveText, moveAt) = _jointMove?.Joint == joint.Id && _jointMove.Value is { } moved && JointLayout() is { } moveLayout
            ? (JointGizmo.Text(joint, moved, _host.Session.LengthUnit), (System.Numerics.Vector2?)moveLayout.Origin)
            : (null, null);
        if (_turnShown is not { } shown || shown.Joint.Id != joint.Id)
            return new JointShown(body, joint.Id, joint.Kind, joint.Value, MoveText: moveText, MoveAt: moveAt);

        var dragging = _turn?.Joint == joint.Id && _turn.Value is not null;
        var value = dragging ? _turn!.Value! : joint.Value;
        // Row S11.3: a ball and a turning slide show their values and the limit that they touch. Their travel is not asked, so no word says « libre ».
        if (Design.Core.Commands.JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: false, ball: true, turningSlide: true))
        {
            var now = _jointMove?.Joint == joint.Id ? _jointMove.Value ?? value : value;
            return new JointShown(body, joint.Id, joint.Kind, now, TurnHandle.Layout(Camera, _window.Extent.width, _window.Extent.height, joint, JointGizmo.Along(shown.Axis, now.Distance - joint.Value.Distance), now, null),
                Note: TurnHandle.ValueNote(joint, now, _host.Session.LengthUnit), Dragging: dragging, MoveText: moveText, MoveAt: moveAt) { Limits = joint.Limits };
        }

        var (travel, state, refusal) = (default(Design.Core.Queries.TravelInfo), TurnHandle.Travel.None, default(string));
        if (joint.Limits is not null)
        {
            var session = _host.Session;
            var (answer, pending) = _travel.Read(version, joint.Id, () => Task.Run<Design.Contracts.QueryResult<Design.Core.Queries.TravelInfo>?>(async () =>
                await session.Query<Design.Core.Queries.TravelInfo>(new Design.Core.Queries.CheckTravelQuery { JointId = joint.Id }).ConfigureAwait(false)));
            (travel, state, refusal) = TurnHandle.StateOf(answer, pending);
        }

        if (_turn is not null && _ui is { Pieces.StopAtContact: true } && state == TurnHandle.Travel.Contact)
            _turn.Contact = travel?.Contact;
        var window = _window.Extent;
        var picture = TurnHandle.Layout(Camera, window.width, window.height, shown.Axis, value, joint.Limits, travel);
        return new JointShown(body, joint.Id, joint.Kind, value, picture, state, TurnHandle.Note(state, travel, refusal, _renderer.LiveBodies), dragging, moveText, moveAt);
    }

    // ADR-0234 (phase R40, TASK-0546): the board flag and the gaps of the selected body, from the boxes of the scene.
    private (bool Board, IReadOnlyList<Client.Core.Measuring.Gaps.Gap>? Gaps) GapsOf(
        Guid selected, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box, bool hiddenToo)
        => _renderer is not { } renderer ? (false, null) : renderer.GapsOf(selected, box, hiddenToo);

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

    // The nearest visible body under a point of the window, or null (ADR-0029 item 1): WindowDispatch.Pick (ADR-0238).
    private PickHit? Pick(double x, double y) => _dispatch?.Pick(x, y);

    // The actions of the controls of the panel, as commands or as a change of the selection.
    private void ApplyPanel(IReadOnlyList<LiveBody> live)
    {
        if (_ui is null || _dispatch is null)
            return;

        // ADR-0053 item 6 and findings V77 and V84: the panel applies each action to the arm of the button Face.
        // ADR-0111 item 3 (TASK-0331): while an accept runs, a file that a dialog gave waits, and each action that changes the
        // Document is held; a pad stays open with the reason (finding V163).
        if (_dispatch.ProposalAccept is null)
            TakeOpenedFile();
        var actions = _ui.TakeActions();
        _line.Text = _ui.ArmMessage ?? _line.Text;
        // ADR-0238 item 1 (phase P0.221, TASK-0551): the dispatch applies each action.
        _dispatch.Apply(actions, live);
    }

    // ADR-0102 (TASK-0316): the line of the document, and a refusal in the message of the home screen (WindowDispatch.Report).
    private void Report(FileOutcome outcome) => _dispatch?.Report(outcome);

    // ADR-0219 item 4 (phase R46, TASK-0528): the test of the emulator opens the picker of "Import STL..." as a tap does.
    internal void OpenStlPicker() => _dispatch?.OpenStlPicker();

    // ADR-0082: the sizes of the selected extrude, or null for another body.
    internal static IReadOnlyList<EdgeValues.Value>? EdgeValuesOf(BodyActions? actions, IReadOnlyList<LiveBody> bodies, Func<Guid, Guid?> keyOf, IReadOnlyCollection<Design.Core.Queries.SketchInfo> live, Camera camera, double width, double height, string unit)
    {
        if (actions?.Selection is not { } body || bodies.FirstOrDefault(one => one.Id == body) is not { Kind: "Extrude", Fault: null })
            return null;
        var key = keyOf(body);
        return EdgeValues.Of(body, actions.DistanceOf(body, key), actions.Edges(key), live, camera, width, height, unit);
    }

    // ADR-0105 item 1 (TASK-0327): the values of the active sketch, as the person sees it: with the move under its body of
    // ADR-0085 item 2, as the overlay draws it. The record comes from the live sketches of the frame, so the frame reads no
    // state of the session. With no active sketch, there is no value.
    internal static IReadOnlyList<EdgeValues.Value> SketchValuesOf(SketchActions? actions, IReadOnlyCollection<Design.Core.Queries.SketchInfo> live, Camera camera, double width, double height, string unit)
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
    // ADR-0205 item 2 (phase R34, TASK-0508): a document with an origin shows "Save", and no folder, because its working file is
    // in the private folder of the phone.
    internal static DocumentLine LineOf(IDocumentFiles? files, string? fileName, string? message, string? folder = null, string? kind = null)
        => new(fileName, message, Files: files is { HasFolder: true }, Folder: fileName is null || files?.Origin is not null ? null : folder, Kind: kind, Save: files?.Origin is not null);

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
        _renderer.Section = _ui.Pieces.SectionControls.Section?.Cut;
        // ADR-0317 item 5: the light in the hand of the person.
        _renderer.Light = _ui.Pieces.CameraAndLight.Light;
        (_renderer.PartColours, _renderer.SelectedSolid) = _ui.Pieces.Colours;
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
        _ui.Commands.Focus = _actions?.Focus;
        // ADR-0184 item 2: the box of the visible bodies for the offset of a new section, and the named datums while a section
        // lasts.
        _ui.Pieces.SectionControls.SectionBox = _renderer.Union(hiddenToo: false);
        if (_ui.Pieces.SectionControls.Section is not null)
        {
            var host = _host;
            _ui.Pieces.SectionControls.ShowSectionDatums(_sectionDatums.Planes(version, () => Task.Run(() => host.Session.Read((document, _) => SectionDatums.Of(document.Datums), CancellationToken.None))));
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
            var record = _dispatch!.Lifted is { } lifted && sketchActions.Active == lifted.Sketch
                ? _sketches.Live.FirstOrDefault(live => live.SketchId == lifted.Sketch)
                : null;
            sketchActions.Lift = record is not null && SketchOverlay.PlaneOf(record) is { } recordPlane && _renderer.BoxOf(_dispatch!.Lifted!.Value.Body) is { } liftBox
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
                    (await _host.Session.Query<Design.Core.Queries.FeaturesInfo>(new Design.Core.Queries.GetFeaturesQuery()).ConfigureAwait(false)).Result,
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

        // Row B2.10 (TASK-0677): the shape under the finger, with its size.
        var drawn = _shapeDrag.Preview(Camera, window.width, window.height);
        _ui.Pieces.StartSheet.Drawing = drawn is not null || _ui.Pieces.WiringTool.Open || _ui.Pieces.DriveTool.Open is not null || _ui.Pieces.FloorTool.Open || _ui.Pieces.MaterialsTool.Open || _ui.Pieces.ShoppingTool.Open || _ui.Pieces.NamedSizes.Open;
        if (drawn is { } shape)
        {
            var strokes = sketches ?? new SketchOverlay.Strokes([], [], [], []);
            sketches = strokes with { Lines = [.. strokes.Lines, .. shape.Lines], Labels = [.. strokes.Labels, .. shape.Labels] };
        }

        // ADR-0056 items 3 to 6 (phase R13): the dimension overlay while its toggle in the panel is on.
        DimensionOverlay.Strokes? dimensions = null;
        string? size = null;
        if (_ui.Commands.Dimensions)
        {
            var unit = _host.Session.LengthUnit;
            var selectedBox = Selection is { } body ? _renderer.BoxOf(body) : null;
            // ADR-0083 D4 (TASK-0259): STL has no unit, so the size of a mesh body says that millimetres are assumed.
            var sizeUnit = Selection is { } meshBody && _renderer.LiveBodies.FirstOrDefault(live => live.Id == meshBody) is { } picked && !Design.Core.ExactSolid.HasExactSolid(picked.Kind)
                ? WindowTexts.Say("body.assumed-unit", unit)
                : unit;
            // ADR-0234 (phase R40, TASK-0546): the kind of each line, and the openings and the spacings of the selected body.
            var (board, gaps) = Selection is { } measured && selectedBox is { } measuredBox ? GapsOf(measured, measuredBox, _ui.Commands.HiddenToo) : (false, null);
            dimensions = DimensionOverlay.Of(_renderer.Union(_ui.Commands.HiddenToo), selectedBox, Camera, window.width, window.height, unit, board, gaps);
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
            // ADR-0266 item 2 (phase R29, TASK-0582): the outline of the face follows a drag of its arrow along the normal.
            if (_faceDrag.Active is { } dragged)
                drag = (dragged.Normal.X * _faceDrag.Offset, dragged.Normal.Y * _faceDrag.Offset, dragged.Normal.Z * _faceDrag.Offset);
            var arrowShown = _faceDrag.Active ?? _faceShown;
            var faceArrow = arrowShown is null ? null : FaceDrag.Arrow(arrowShown, Camera, window.width, window.height, _faceDrag.Active is null ? 0 : _faceDrag.Offset);
            var arrowText = _faceDrag.Active is { } moving ? FaceDrag.Text(FaceDrag.Next(moving, _faceDrag.Offset) ?? 0, _host.Session.LengthUnit) : null;
            var selectedEdge = _actions.SelectedEdge(_renderer.KeyOf(faceBody));
            faceLine = new FaceLine(FaceOverlay.Text(selectedFace, _host.Session.LengthUnit), selectedFace.Normal is not null,
                FaceOverlay.Of(selectedFace.Outline, Camera, window.width, window.height, drag),
                selectedEdge is null ? null : FaceOverlay.EdgeText(selectedEdge, _host.Session.LengthUnit),
                selectedEdge is null ? null : FaceOverlay.Of(selectedEdge.Segments, Camera, window.width, window.height, drag),
                // ADR-0100 item 1 (phase R17a, TASK-0314): the short names of the path line.
                $"Face {selectedFace.Reference.Element}",
                selectedEdge is null ? null : $"Edge {selectedEdge.First.Element} | {selectedEdge.Second.Element}",
                // ADR-0245 item 7 (phase P12, TASK-0558): the box or the cylinder that made the face, for "Set size".
                _actions.PrimitiveKind(selectedFace.Reference.FeatureId) is { } primitiveKind ? new FacePrimitive(selectedFace.Reference.FeatureId, primitiveKind) : null,
                faceArrow is { } shownArrow ? (shownArrow.Foot, shownArrow.Tip) : null, arrowText);
        }

        // ADR-0082 (TASK-0254): the values of the selected extrude on its edges, with no drag of the gizmo and no fault.
        var values = _gizmo.Active is null ? EdgeValuesOf(_actions, _renderer.LiveBodies, _renderer.KeyOf, _sketches?.Live ?? [], Camera, window.width, window.height, _host.Session.LengthUnit) : null;

        // ADR-0105 item 1 (TASK-0327): the values of the active sketch on its lines and its curves, from the sketches of the frame.
        var sketchValues = SketchValuesOf(_sketchActions, _sketches?.Live ?? [], Camera, window.width, window.height, _host.Session.LengthUnit);

        // ADR-0104 item 1: the steps that made the selected body, from GetFeatures, for the history arc. Finding V161 (TASK-0331):
        // the query runs on the thread pool with the bodies and the sketches of this frame, and the frame does not wait for it.
        var history = _history.Steps(version, Selection, () =>
        {
            var (bodies, sketched, selected) = (_renderer.LiveBodies.ToList(), (_sketches?.Live ?? []).ToList(), Selection);
            return Task.Run(async () => HistorySteps.Of(
                (await _host.Session.Query<Design.Core.Queries.FeaturesInfo>(new Design.Core.Queries.GetFeaturesQuery()).ConfigureAwait(false)).Result,
                bodies, sketched, selected));
        });
        var projectSteps = _projectHistory.Steps(version, _ui.Pieces.HistoryList.Open ? Guid.Empty : null, () =>
        {
            var (bodies, sketched, done) = (_renderer.LiveBodies.ToList(), (_sketches?.Live ?? []).ToList(), _steps.Done);
            return Task.Run(async () => HistorySteps.OfProject(await HistorySteps.Project(_host.Session, done).ConfigureAwait(false),
                (await _host.Session.Query<Design.Core.Queries.FeaturesInfo>(new Design.Core.Queries.GetFeaturesQuery()).ConfigureAwait(false)).Result, bodies, sketched));
        });
        _ui.Pieces.HistoryList.Show(projectSteps, _projectHistory.Waits);

        // ADR-0092 items 6 and 7 (TASK-0326): the outcome of a complete accept, and the waiting proposals, which the queue gives
        // with no read of the session.
        if (_dispatch?.ProposalAccept is { IsCompleted: true } accepted)
        {
            // ADR-0130 item 4: an applied proposal says the part that changed and gives « Annuler ». Finding V178 (TASK-0362):
            // the button holds the count of the log at the end of the accept. Finding V182 (TASK-0367): that count is the count
            // right after the last command of the proposal, from its events, not the count of this frame.
            // ADR-0243 item 3 (phase R39, TASK-0556): the accept of a question applied nothing, so its line has no button Undo.
            if (accepted.IsCompletedSuccessfully && accepted.Result is { State: "accepted", Count: > 0 } done)
                _ui.Pieces.ProposalPanel.Say(done.AppliedText(_dispatch.AcceptedBody, _dispatch.AcceptedBodyRemoved), undoAt: _dispatch.AcceptedCommands is { } commands ? _steps.CountAfter(commands) ?? _steps.LogCount : _steps.LogCount);
            else
                _ui.Pieces.ProposalPanel.Say(accepted.IsCompletedSuccessfully ? accepted.Result.Text : WindowTexts.Say("accept.failed", accepted.Exception?.GetBaseException().Message));
            _dispatch!.ProposalAccept = null;
            _steps.Forget();
        }

        // ADR-0110 item 3 (TASK-0334): the name, the label and the value now of each proposed value, from the sketches, the
        // bodies and the values of the frame.
        var proposals = ProposedValues.Named(_proposalDesk?.Waiting(), _sketches?.Live ?? [], _renderer.LiveBodies, values);

        // ADR-0243 item 2 (phase R39, TASK-0556): the targets of the shown proposal in amber.
        _targetFaces ??= new TargetFaces(_renderer.KeyOf, body => _host.Session.Query<Design.Core.Queries.FacesInfo>(new Design.Core.Queries.GetFacesQuery { BodyId = body }).GetAwaiter().GetResult().Result);
        var targets = proposals is [{ Targets: { Count: > 0 } shownTargets }, ..]
            ? TargetOverlay.Of(shownTargets, _targetFaces.Of, _renderer.BoxOf, Camera, window.width, window.height)
            : null;

        // Row B2.17: the axes X, Y, Z of the corner, and the origin of the view.
        var whole = _renderer.Union(false);
        _ui.Pieces.FrameAxes.Follow(new(Camera, new(window.width, window.height), _host.Session.LengthUnit, _renderer.LiveBodies,
            whole is { } all ? Math.Max(all.Max.X - all.Min.X, Math.Max(all.Max.Y - all.Min.Y, all.Max.Z - all.Min.Z)) : 0, _targetFaces.Of, _renderer.PlacementOf,
            Selection, Selection is { } inHand ? _actions?.SelectedFace(_renderer.KeyOf(inHand)) : null,
            Selection is { } edgeBody ? _actions?.SelectedEdge(_renderer.KeyOf(edgeBody))?.Segments : null,
            Selection is { } partInHand && _renderer.BoxOf(partInHand) is { } partBox
                ? new((partBox.Min.X + partBox.Max.X) / 2, (partBox.Min.Y + partBox.Max.Y) / 2, (partBox.Min.Z + partBox.Max.Z) / 2) : null,
            Selection is { } seen ? ScreenBox(seen) : null));

        // ADR-0243 item 1: the context of the person, sent on each change and at the end of an orbit, never once for each frame.
        if (_proposalDesk is { } contextDesk && _actions is { } contextActions)
        {
            var context = PersonContextSender.CardOf(contextActions, _renderer.LiveBodies, Camera,
                PersonContextSender.ToolOf(_dispatch?.SnapArm.Armed is not null, _dispatch?.JointArm.Child is not null, _dispatch?.JointArm.Kind is not null,
                    _dispatch?.FaceArm.Child is not null || _dispatch?.JoinArm.Body is not null || _dispatch?.HoleArm.Body is not null || _dispatch?.LidArm.Box is not null || _dispatch?.RepeatArm.Active == true || _dispatch?.HollowArm.Active == true || _dispatch?.RoundArm.Body is not null || _dispatch?.TongueArm.Body is not null, _ui.FaceArm.Armed, _sketchActions?.Active is not null),
                proposals);
            if (_contextSender.Next(context) is { } send)
                contextDesk.SendContext(send);
        }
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
                    async query => (await _host.Session.Query<Design.Core.Queries.ViewLinesInfo>(query).ConfigureAwait(false)).Result,
                    async body => (await _host.Session.Query<Design.Core.Queries.BodyInfo>(new Design.Core.Queries.GetBodyInfoQuery { BodyId = body }).ConfigureAwait(false)).Result?.Distance));
            });
        }
        _ui.Pieces.DrawingPage.ShowSheetProposal(sheetProposal);
        // ADR-0187 items 3 and 6 (phase R25, TASK-0462): the last preview of the shown proposal, with the names of the sketches
        // of this frame for the state of the solver.
        var preview = proposals is [{ } previewed, ..] && _proposalDesk?.Preview(previewed.Id) is { } kept
            ? kept with { SketchNames = (_sketches?.Live ?? []).Where(sketch => sketch.Name is not null).ToDictionary(sketch => sketch.SketchId, sketch => sketch.Name!) }
            : null;
        _ui.Pieces.ProposalView.Show(preview);
        // Row B2.13 (TASK-0680): the box on the screen of the parts that the proposal changes or names, or of the selected part.
        _ui.Pieces.ProposalPanel.Part = PartOf(proposals is [{ } waiting, ..] ? waiting : null, preview);
        _ui.Pieces.ProposalPanel.Listeners = _host.Listeners;
        // ADR-0220 item 5 (phase P27, TASK-0529): the count of the commands of the fork of the agent.
        _ui.Pieces.ProposalPanel.Working = _proposalDesk?.Working();
        // ADR-0223 item 4 (phase P17b, TASK-0533): a run in which the commands of an agent change the Document directly.
        _ui.Pieces.ProposalPanel.Direct = _proposalDesk?.AgentDirect == true;
        _dispatch!.ShownPreview = preview;
        // ADR-0218 item 3 (phase R43, TASK-0527): for each body that the proposal removes, the middle of the top edge of its box on
        // the screen, from the corners in front of the eye, for the word "goes" of the mode Both. A body with no corner in front
        // of the eye has no place.
        _ui.Pieces.ProposalView.ShowGoing(preview?.Bodies?.Removed
            .Select(record => (record.Handle.Id, Box: ScreenBox(record.Handle.Id)))
            .Where(gone => gone.Box is not null)
            .Select(gone => (gone.Id, new Vector2((gone.Box!.Value.X + gone.Box.Value.Z) / 2f, gone.Box.Value.Y)))
            .ToList());

        // ADR-0102 item 5 (Q3 A): the question shows while a change of project waits for its answer.
        _ui.Pieces.FileMessages.Ask(_projects?.Asking ?? false, _projects?.Replaces);
        _ui.Pieces.SaveNotice.Show(_document?.Notice);
        // ADR-0127 items 1 to 3 (phase R18g, TASK-0354): the log, the agent, the step of Undo, and "saved" when the document has
        // its own file; a host with no folder of documents says nothing of a save.
        // ADR-0138 (phase R21b, TASK-0370): the view of the camera, for the cell of the net that has the colour of a tool in use.
        _ui.Commands.View = Camera.Flat;
        // ADR-0167 item 2 (TASK-0407): the first live sheet, for the commands of a sheet.
        _sheets?.Apply();
        _ui.Pieces.DrawingPage.ShowSheets(_sheets?.Live ?? []);
        // ADR-0168 items 1 and 4 (TASK-0408): the texts of the ended commands of the page, and the read of the sheet of the page.
        foreach (var text in _sheetQueue.Poll())
            _line.Text = text;
        var pageShown = _ui.Pieces.PageOpen;
        // ADR-0177 item 4 (TASK-0422): the new sheet of a proposal is not in the Document, so the page reads no GetSheet for it.
        if (pageShown && _ui.Pieces.DrawingPage.PageSheetId is { } pageSheet && !_ui.Pieces.DrawingPage.PageProposedNew)
        {
            var (pageInfo, pagePending) = _sheetRead.Read(version, pageSheet, () => Task.Run(async () =>
                (await _host.Session.Query<Design.Core.Queries.SheetInfo>(new Design.Core.Queries.GetSheetQuery { SheetId = pageSheet }).ConfigureAwait(false)).Result));
            _ui.Pieces.DrawingPage.ShowPage(pageInfo, pagePending || _sheetQueue.Busy);
        }
        // ADR-0166 items 2 and 3 (phase R30a, TASK-0406): with the switch "Lines" on in a flat view, the lines of its exact frame
        // from GetViewLines, read on the thread pool; the frame does not wait, and keeps the last lines until the new ones come.
        if (_ui.Pieces.LinePaper.On && ViewLines.FrameOf(Camera) is { } lineFrame)
        {
            var query = ViewLines.Query(lineFrame);
            // Finding V196 (TASK-0410): a new read for a new version of the bodies only. Finding V201 (TASK-0410): the text of
            // each body that the view skips.
            var (lines, pending) = _viewLines.Lines(Interlocked.Read(ref _lineChanges), lineFrame, () => Task.Run(async () =>
                (await _host.Session.Query<Design.Core.Queries.ViewLinesInfo>(query).ConfigureAwait(false)).Result));
            _ui.Pieces.LinePaper.Show(lines is null ? [] : ViewLines.Of(lines, Camera, window.width, window.height), pending,
                lines is null ? [] : ViewLines.Notes(lines, _renderer.LiveBodies));
        }
        else
            _ui.Pieces.LinePaper.Show(null);
        // ADR-0199 (phase R23, TASK-0497): the joint of the selected body, its turn handle and its travel.
        _joints?.Apply();
        // Finding V242 (TASK-0553): the travel is read again only after a change of a shape, a place or a joint.
        _ui.Pieces.JointControls.Show(JointOfSelection(_shapes.Count));
        // ADR-0232 items 2 and 4 (phase R38a, TASK-0544): the tree of the structure view and the marks of the constraints. The
        // scene comes off the frame thread one time for each version of the bodies and of the joints.
        ConstraintScene? marksScene = null;
        if (_joints is { } sessionJoints)
        {
            var joints = sessionJoints.Live;
            var live = _renderer.LiveBodies;
            var constraintSession = _host.Session;
            marksScene = joints.Count == 0 ? null : _constraintScene.Read($"{_shapes.Count}:{sessionJoints.Changes}", () =>
            {
                var snapshot = joints.ToList();
                return Task.Run(() => ConstraintMarks.Read(constraintSession, snapshot));
            });
            _motions = marksScene?.Motions;
            // ADR-0240 item 5 (phase R38b1, TASK-0553) and ADR-0601: the answer "Status" of the body whose card is open.
            if (_ui.Pieces.AnswerCard.Body is { } statusBody)
                _ui.Pieces.AnswerCard.Show(ConstraintCard.Of(statusBody, joints, live, marksScene?.Motions, _host.Session.LengthUnit, _ui.Pieces.Texts), ScreenBox(statusBody));
            _ui.Pieces.PartsList.ShowTree(ConstraintTree.Of(joints, live, sessionJoints.Groups, marksScene?.Motions));
        }
        // ADR-0803 item 10 (row S4.1, TASK-1617): the question "does it hold" of the selected body, after the answer "Status".
        var askedBody = _renderer.LiveBodies.FirstOrDefault(live => live.Id == Selection);
        _dispatch!.Bending.Show(_ui.Pieces, _host.Session, _steps.LogCount, askedBody, askedBody is null ? Design.Contracts.BodyPlacement.Identity : _renderer.PlacementOf(askedBody.Id),
            Camera, window.width, window.height, askedBody is null ? null : ScreenBox(askedBody.Id));
        _renderer.Bent = _dispatch!.Bending.Whole.Drawing;
        _dispatch!.Orders.Refresh();
        if (OperatingSystem.IsAndroid() && (_ui.Pieces.CommandField.Writes || _ui.Pieces.OrdersTool.Writes) && !_writes)
            _window.ShowKeys();
        _writes = _ui.Pieces.CommandField.Writes || _ui.Pieces.OrdersTool.Writes;
        // Annex 4, "Window" (row B1.6, TASK-0669): the function of a gap and the counts of the check, which starts again only after an event
        // that changes a shape, a place or a function. ADR-0307: the walls too.
        _dispatch!.Fits.Show(_ui.Pieces, _host.Session, _shapes.Count, _renderer.LiveBodies, Selection, Camera, window.width, window.height, ScreenBox);
        // Row B7.7 (TASK-0687): the words of « Fabriquer », and its files when they are ready.
        _dispatch.Making.Show(_ui.Pieces, _host.Session, version, _renderer.LiveBodies, Selection, _making, ScreenBox);
        _dispatch.ShowWiring(version, ScreenBox);
        _dispatch.ShowDrives(version);
        _dispatch.ShowFloor(version, window.width, window.height);
        _dispatch.ShowMaterials(version);
        _dispatch.ShowShopping(version);
        _dispatch.ShowNamedSizes(version);
        var poses = _dispatch.ShowMotion(version, _turn?.Joint is not null || _jointMove?.Joint is not null, window.width, window.height);
        _renderer.PreviewMotion(poses);
        _ui.Pieces.AssemblyMarks.ShowConstraints(_joints?.Live is { Count: > 0 } links
            ? ConstraintMarks.Layout(Camera, window.width, window.height, links, _renderer.LiveBodies, _renderer.PlacementOf, marksScene, Selection, poses)
            : null);
        if (_making is not null)
            Report(_making.Next());
        _dispatch.ShowJoin(_ui.Pieces.FunctionTool);
        _dispatch.ShowLid(_ui.Pieces.FunctionTool, version);
        _dispatch.ShowRepeat(_ui.Pieces, Camera, window.width, window.height);
        _dispatch.ShowRound(_ui.Pieces, Camera, window.width, window.height);
        _dispatch.ShowTongue(_ui.Pieces, Camera, window.width, window.height);
        _dispatch.ShowHollow(_ui.Pieces, Camera, window.width, window.height);
        _dispatch.ShowJointKinds(_ui.Pieces);
        _dispatch.ShowCameraLight(version);
        _dispatch.ShowColours(version);
        _renderer.PreviewTilt(_dispatch.ShowCatch(_ui.Pieces, version, Camera, window.width, window.height, ScreenBox), _joints?.Live);
        // ADR-0309 item 5: each part of a refused collision has a red outline, never a red fill.
        var collided = _dispatch!.Fits.Collided(_renderer.LiveBodies);
        _ui.Pieces.AssemblyMarks.ShowCollisions(collided.Count == 0 ? null
            : TargetOverlay.Of(collided, _targetFaces.Of, _renderer.BoxOf, Camera, window.width, window.height)?.Body);
        // ADR-0257 items 1 to 3 (row R51, TASK-0573): the lines of the screws, from a read off the frame thread.
        // Finding V242, answer 8 of 2026-12-20 (TASK-0627): the read starts again only after an event that changes a shape, a place,
        // a joint or a screw. Until TASK-0627 its key held the count of the log too, so a hide, a rename, a sheet, a requirement and
        // a group started a read that holds the serial section of the session.
        var screwSession = _host.Session;
        _ui.Pieces.AssemblyMarks.ShowScrews(ScrewMarks.Layout(Camera, window.width, window.height,
            _screws.Read($"{_shapes.Count}", () => Task.Run(() => ScrewMarks.Read(screwSession)))));
        // ADR-0202 item 2 (phase R27, TASK-0503): the axis of the pad "Turn" of a body.
        // ADR-0212 item 5 (phase R36, TASK-0520): the child of the arm of "Joint" after its sixth tap, for the choice of the kind.
        _ui.Pieces.PlaceControls.Show(BodyTurn.ViewAxis(Camera), _dispatch!.JointArm.Ready ? _dispatch!.JointArm.Child : null);
        // ADR-0229 item 3 (phase R49, TASK-0541): the count of the overlaps after each change of the bodies.
        var session = _host.Session;
        // Finding V242 (TASK-0553): a hide, a rename, a sheet, a requirement and a group start no new check.
        // ADR-0245 item 8 (phase P12, TASK-0558): the check keeps the pairs, so the note of an edit of a size names the new pairs.
        _overlaps.Check(session, _shapes.Count, () => Task.Run(async () =>
            OverlapCheck.FaultPairs(await session.Query<Design.Core.Queries.InterferenceInfo>(OverlapCheck.Query).ConfigureAwait(false))));
        // ADR-0246 item 9 (phase P25, TASK-0559): the unresolved dependants of the removed bodies, for the structure view.
        _ui.Pieces.RemoveCard.ShowUnresolved(_actions?.Unresolved(_steps.LogCount));
        _ui.ShowStatus(new SessionStatus(_steps.LogCount, _projects is null ? null : _document!.Saved(_host.FileName, _steps.LogCount), !_overlaps.Current ? 0 : _overlaps.Stopped ? null : _overlaps.Pairs!.Count(pair => !_dispatch!.Fits.Names(pair)), _overlaps.Current)
        {
            Change = _sizeNote?.Text(id => _renderer.LiveBodies.FirstOrDefault(live => live.Id == id) is { } live ? live.Label : WindowTexts.Say("body.unnamed")),
        });
        _dispatch!.Cards = proposals;
        // ADR-0168 item 1: the sheet page replaces the scene, so the frame gets no selection, ring, values or dimensions of it.
        var panel = pageShown
            ? _ui.Frame((float)_delta.TotalSeconds, display, scale, _renderer.LiveBodies, null, LineOf(_document, _host.FileName, _line.Text, Path.GetDirectoryName(_host.Session.FilePath), _host.Session.Kind), null, null, null, null, null, null, Inset(_window.SafeInsets), null, null, proposals, null)
            : _ui.Frame((float)_delta.TotalSeconds, display, scale, _renderer.LiveBodies, Selection, LineOf(_document, _host.FileName, _line.Text, Path.GetDirectoryName(_host.Session.FilePath), _host.Session.Kind), sketches, sketchPanel, imagePanel, dimensions, size, faceLine, Inset(_window.SafeInsets), values, history, proposals, sketchValues, targets);
        ApplyPanel(_renderer.LiveBodies);
        // ADR-0101 item 2: a focus that an action of this frame started or ended shows in this frame.
        _renderer.Focus = _actions?.Focus;
        // ADR-0187 items 4 and 5: the scene draws the preview in the mode of the switch; the sheet page has no scene.
        _renderer.ProposalPreview = preview is null || pageShown ? null : new PreviewDraw(preview, _ui.Pieces.ProposalView.Mode);

        var ui = _uiRenderer;
        var selected = Selection;

        // ADR-0038 item 9: the gizmo after the scene and the highlight, and before the panels.
        // ADR-0240 item 2 (phase R38b1, TASK-0553): the joint gizmo of a held body, with its locked arrows in grey.
        var gizmo = GizmoLayout() is { } layout
            ? TranslateGizmo.Shapes(layout, _gizmo.Active).Select(shape => new OverlayDraw(shape.Triangles, shape.Colour)).ToArray()
            : _jointShown is { } jointGizmo && JointLayout() is { } jointLayout
                ? TranslateGizmo.Shapes(jointLayout, _jointMove?.Active, jointGizmo.Free).Select(shape => new OverlayDraw(shape.Triangles, shape.Colour)).ToArray()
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

    private Vector4? ScreenBox(Guid body) => _renderer?.BoxOf(body) is { } box ? ScreenBox(Camera, _window.Extent.width, _window.Extent.height, box) : null;

    // The parts of a proposal on the window: the boxes that change, or the parts that a question names; else the selected part.
    private Vector4? PartOf(ProposalCard? card, PreviewCard? preview)
    {
        if (card is null)
            return null;
        var boxes = (preview?.Measures ?? []).Select(measure => measure.After.Box ?? measure.Before?.Box).OfType<Design.Contracts.Geometry.Aabb>()
            .Select(box => ScreenBox(Camera, _window.Extent.width, _window.Extent.height, ((box.MinX, box.MinY, box.MinZ), (box.MaxX, box.MaxY, box.MaxZ))))
            .Concat((card.Targets ?? []).Select(target => ScreenBox(target.BodyId))).OfType<Vector4>().ToList();
        if (boxes.Count == 0)
            return Selection is { } selected ? ScreenBox(selected) : null;
        return new Vector4(boxes.Min(box => box.X), boxes.Min(box => box.Y), boxes.Max(box => box.Z), boxes.Max(box => box.W));
    }

    // A box on the window (left, top, right, bottom), from its corners in front of the eye, or null when no corner is there.
    internal static Vector4? ScreenBox(Camera camera, uint width, uint height, ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) box)
    {
        var corners = new[] { box.Min.X, box.Max.X }
            .SelectMany(x => new[] { box.Min.Y, box.Max.Y }.SelectMany(y => new[] { box.Min.Z, box.Max.Z }.Select(z => (x, y, z))))
            .Select(corner => SketchOverlay.Segment(camera, width, height, corner, corner)?.A)
            .OfType<Vector2>().ToList();
        return corners.Count == 0 ? null : new Vector4(corners.Min(at => at.X), corners.Min(at => at.Y), corners.Max(at => at.X), corners.Max(at => at.Y));
    }

    // The scene gives the camera when it holds one; else the camera keeps its state.
    public void LoadScene(Scene scene)
    {
        CurrentScene = scene;
        Camera = scene.Cameras.FirstOrDefault() ?? Camera;
        Console.WriteLine($"Loaded scene '{scene.Name}' with {scene.Entities.Count} entities.");
    }

    // Row B16.12 (TASK-1763): the PNG file of the 3D view for the assistant, between two frames. A null view is the view of the person, and the flat view
    // is null for the view from a corner. The lines of a tool, the selection and the texts are not in it. Null when the proposal has no preview.
    public byte[]? Picture((FlatView? Flat, bool Corner) view, int width, int height, Guid? proposal)
    {
        if (_graphicsDevice?.Presenter is not { } presenter || _renderer is null || _ui is null)
            throw new InvalidOperationException("Graphics device is not initialized.");
        PreviewCard? card = null;
        if (proposal is { } id && (card = _proposalDesk?.Preview(id)) is null)
            return null;
        var shown = new ViewPicture.Shown(_ui.Pieces.CameraAndLight.Light, _ui.Pieces.SectionControls.Section?.Cut, _ui.Pieces.Colours.Item1, _actions?.Focus, card);
        var (size, window) = (((uint)width, (uint)height), presenter.Swapchain.Extent);
        return view is (null, false)
            // A window with no area has no ratio of its sides: the view is then the one of a square.
            ? ViewPicture.Same(_graphicsDevice, _host, _images, size, shown, Camera, window.width > 0 && window.height > 0 ? (float)window.width / window.height : 1)
            : ViewPicture.Around(_graphicsDevice, _host, _images, size, shown, view.Flat);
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

    // ADR-0238 item 2: the port of the dispatch on the window: its size, the camera of the host now and the dialogs of SDL.
    private sealed class WindowPort(SessionScreen engine) : IWindowPort
    {
        private readonly WindowDialogs _dialogs = new(engine._window);

        public Vortice.Vulkan.VkExtent2D Extent => engine._window.Extent;

        public Camera Camera => engine.Camera;

        public IFileDialogs Dialogs => _dialogs;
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

    // ADR-0243 item 1 (phase R39, TASK-0556): sends the context of the person to the host, which keeps the last one and puts it on
    // the event stream. No read of the session and no wait, so the frame calls it.
    void SendContext(PersonContextCard context);
}
