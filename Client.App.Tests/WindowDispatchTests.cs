using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Numeric;
using Client.App;
using Client.App.Ui;
using Client.Vulkan;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0238 (phase P0.221, TASK-0551, finding V246 of the codebase review of 2026-12-13): the dispatch of the actions of the panel and
// the flow of the armed taps, out of the window. Each test sends an action or a tap to WindowDispatch on a real session, and reads
// the command in the log of the Document or the effect on the port. ADR-0238 names this file in its enforced-by field.
//
// The scene: a base of 60 x 60 x 4 at the origin, and a cube of 10 x 10 x 10 above it at (20, 20, 30). The camera looks down on
// both, so the top of the cube and the top of the base show.
[Collection(DearImGui.Collection)]
public sealed class WindowDispatchTests
{
    private const uint Width = 1280;
    private const uint Height = 720;

    private static readonly (double X, double Y, double Z) Up = (0, 0, 1);

    // The port of a test: the size of the window, a camera, and the dialogs that the dispatch opened.
    private sealed class Port(Camera camera) : IWindowPort, IFileDialogs
    {
        public List<DialogPurpose> Opened { get; } = [];

        public VkExtent2D Extent => new(Width, Height);

        public Camera Camera => camera;

        public IFileDialogs Dialogs => this;

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose)
        {
            Opened.Add(purpose);
            return true;
        }

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location)
        {
            Opened.Add(purpose);
            return true;
        }
    }

    // The files of a desktop with one recent project and no open or new document.
    private sealed class Files : IDocumentFiles
    {
        public bool Home { get; set; }

        public bool HasFolder => true;

        public IReadOnlyList<string> Recent(int count) => ["C:/Projects/Shelf.3de"];

        public string? Resolve(string name, out string? refusal)
        {
            refusal = null;
            return null;
        }

        public Task<ErrorDetail?> Open(string path, CancellationToken ct) => Task.FromResult<ErrorDetail?>(null);

        public void Remember(string path)
        {
        }

        public ErrorDetail? RequestNew(StlImport? import) => null;

        public StlImport? TakeImport() => null;
    }

    // The window with no GPU window: the session, its bodies, the panel and the dispatch on them.
    private sealed class Window : IDisposable
    {
        private readonly List<IDisposable> _owned = [];

        public Window(Files? files = null)
        {
            Host = new LocalSessionHost(new ManifoldGeometryBackend());
            Bodies = Own(new SessionBodies(Host));
            Ui = Own(new WindowUi("http://127.0.0.1:5180", Document.Millimetre));
            Camera = new Camera { ZUp = true, YawDegrees = 30, PitchDegrees = 55, FarPlane = 5000f };
            Port = new Port(Camera);
            Actions = new BodyActions(Host.Session);
            Line = new MessageLine();
            // The texts of the steps follow the events of the session, as the host subscribes them (TASK-0561).
            Steps = new StepTexts();
            _owned.Add(Host.Session.Read((document, _) =>
            {
                Steps.Seed([.. document.Log.Select(entry => entry.Command.Name)]);
                return Host.Subscribe(Steps.Take);
            }).GetAwaiter().GetResult());
            var assets = (Design.Core.Assets.AssetStore?)null;
            Dispatch = new WindowDispatch(new WindowParts(Host, Bodies, Port, Ui, Actions, Line, Steps, new TurnActions(Host.Session),
                Own(new SessionSketches(Host)), new SketchActions(Host.Session), Own(new SessionSheets(Host)), new SheetActions(Host.Session),
                new SheetCommandQueue(), Own(new SessionImages(Host, assets)), new ImageActions(Host.Session, assets), Document: files));
        }

        public LocalSessionHost Host { get; }

        public SessionBodies Bodies { get; }

        public WindowUi Ui { get; }

        public Camera Camera { get; }

        public Port Port { get; }

        public BodyActions Actions { get; }

        public MessageLine Line { get; }

        public StepTexts Steps { get; }

        public WindowDispatch Dispatch { get; }

        public Guid Base { get; private set; }

        public Guid Cube { get; private set; }

        private (GraphicsDevice Device, Dictionary<string, GpuMesh> Meshes, Scene Scene)? _gpu;

        private T Own<T>(T item)
        {
            if (item is IDisposable owned)
                _owned.Add(owned);
            return item;
        }

        // The base and the cube, brought into the scene of a device with no window, and the camera framed on them.
        public async Task Build(GraphicsDevice device, Dictionary<string, GpuMesh> meshes)
        {
            var session = Host.Session;
            Base = Output(await Applied(session, new CreateBoxCommand { SizeX = 60, SizeY = 60, SizeZ = 4 }), "bodyId");
            Cube = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }), "bodyId");
            await Applied(session, new PlaceBodyCommand { BodyId = Cube, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 20, Dy = 20, Dz = 30 });
            _gpu = (device, meshes, SessionScene.Create());
            Refresh();
            Assert.Equal(2, Bodies.Live.Count);
        }

        // The scene takes the changes of the log, as at the start of a frame, and the camera frames the bodies again.
        public void Refresh()
        {
            var (device, meshes, scene) = _gpu!.Value;
            Bodies.Apply(scene, meshes, device);
            Dispatch.FrameBodies();
        }

        // The middle one of the points of the window, on a grid of 6 pixels, where the pick hits the body on a face of this normal.
        public SelectIntent TapOn(Guid body, (double X, double Y, double Z) normal)
        {
            var found = new List<SelectIntent>();
            for (var y = 3.0; y < Height; y += 6)
            {
                for (var x = 3.0; x < Width; x += 6)
                {
                    if (Dispatch.Pick(x, y) is { } hit && hit.Id == body
                        && hit.Normal.X * normal.X + hit.Normal.Y * normal.Y + hit.Normal.Z * normal.Z > 0.99)
                        found.Add(new SelectIntent(x, y));
                }
            }

            Assert.NotEmpty(found);
            return found[found.Count / 2];
        }

        public Task<List<Command>> Log() => Host.Session.Read((document, _) => document.Log.Select(entry => entry.Command).ToList());

        public void Dispose()
        {
            foreach (var owned in Enumerable.Reverse(_owned))
                owned.Dispose();
            Host.Dispose();
        }
    }

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    // Runs a test on a device with no window, and disposes the meshes after it.
    private static async Task OnDevice(Func<Window, Task> test, Files? files = null)
    {
        using var window = new Window(files);
        using var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null);
        var meshes = new Dictionary<string, GpuMesh>();
        try
        {
            await window.Build(device, meshes);
            await test(window);
        }
        finally
        {
            foreach (var mesh in meshes.Values)
                mesh.Dispose();
        }
    }

    // ADR-0238 item 3, ADR-0233 item 2: "Fix here" arms the tap, and a tap on the top of the base sends one AddJoint of the kind
    // "fixed", as placed, with the base as the parent. The key Escape ends a second arm and sends nothing.
    [VulkanImageFact]
    public Task Fix_Here_And_A_Tap_Send_A_Fixed_Joint_As_Placed() => OnDevice(async window =>
    {
        window.Actions.Select(window.Cube);
        window.Dispatch.Apply([new FixHereAction(window.Cube)], window.Bodies.Live);
        Assert.Equal(JointArm.FixHereMessage, window.Line.Text);
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));

        var joint = Assert.IsType<AddJointCommand>((await window.Log())[^1]);
        Assert.Equal((JointRecord.Fixed, window.Cube, window.Base, true), (joint.Kind, joint.ChildBodyId, joint.ParentBodyId, joint.AsPlaced));
        Assert.Equal("+z", joint.ParentElement);
        Assert.Null(window.Line.Text);
        Assert.Null(window.Dispatch.JointArm.Child);

        var count = (await window.Log()).Count;
        window.Dispatch.Apply([new FixHereAction(window.Cube)], window.Bodies.Live);
        Assert.True(window.Dispatch.TakeTap(new CancelIntent(ByKey: true), held: false));
        Assert.Null(window.Dispatch.JointArm.Child);
        Assert.False(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));
        Assert.Equal(count, (await window.Log()).Count);
    });

    // ADR-0238 item 3, ADR-0233 item 3: "Face on face" takes a face of the cube, then a face of the base, and sends one AddJoint of
    // the kind "planar" with the two faces. A planar joint keeps the turn of the body, so the two faces must face each other: the
    // cube is high, and the eye is between the top of the base and the bottom of the cube.
    [VulkanImageFact]
    public Task Face_On_Face_And_Two_Taps_Send_A_Planar_Joint() => OnDevice(async window =>
    {
        await Applied(window.Host.Session, new PlaceBodyCommand { BodyId = window.Cube, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 70, Dy = 0, Dz = 60 });
        window.Camera.PitchDegrees = 0;
        window.Refresh();
        window.Actions.Select(window.Cube);
        window.Dispatch.Apply([new FaceOnFaceAction(window.Cube)], window.Bodies.Live);
        Assert.Equal(FaceOnFaceArm.ArmedMessage, window.Line.Text);
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Cube, (0, 0, -1)), held: false));
        Assert.Equal(FaceOnFaceArm.ParentMessage, window.Line.Text);
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));
        Assert.Null(window.Line.Text);

        var joint = Assert.IsType<AddJointCommand>((await window.Log())[^1]);
        Assert.Equal((JointRecord.Planar, window.Cube, window.Base), (joint.Kind, joint.ChildBodyId, joint.ParentBodyId));
        Assert.Equal(("-z", "+z"), (joint.ChildElement, joint.ParentElement));
        Assert.False(joint.AsPlaced);
        Assert.Null(window.Dispatch.FaceArm.Child);
    });

    // Finding V84 of the codebase review of 2026-11-05, answer 11 of 2026-12-20 (TASK-0625): "Sketch on face" from the panel arms
    // the tap, and the dispatch of the tap sends one CreateDatum on the top of the base and one CreateSketch on that datum. The
    // arm then ends, and a second tap starts nothing.
    [VulkanImageFact]
    public Task Sketch_On_Face_And_A_Tap_Send_A_Datum_And_A_Sketch() => OnDevice(async window =>
    {
        window.Ui.FaceArm.Panel(new SketchOnFaceAction(), sketchActive: false);
        Assert.True(window.Ui.FaceArm.Armed);
        var before = (await window.Log()).Count;
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));
        Assert.Null(window.Line.Text);

        var log = await window.Log();
        Assert.Equal(before + 2, log.Count);
        var datum = Assert.IsType<CreateDatumCommand>(log[^2]);
        Assert.Equal((window.Base, "+z"), (datum.FeatureId, datum.Element));
        Assert.IsType<CreateSketchCommand>(log[^1]);
        Assert.False(window.Ui.FaceArm.Armed);
        Assert.False(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));
        Assert.Equal(before + 2, (await window.Log()).Count);
    });

    // ADR-0199 item 2, finding T209 of the codebase review of 2026-11-29, answer 11 of 2026-12-20 (TASK-0625): the pad of the angle
    // of a pivot with the limits of a quarter turn each way. The angle 135 is outside, the engine refuses it with E-JOINT-LIMIT, and the
    // pad stays open with its text and the reason. The angle 45 is inside: the pad closes and the log has one SetJointValue.
    [VulkanImageFact]
    public Task The_Pad_Of_The_Angle_Keeps_Its_Text_When_The_Limit_Refuses_It() => OnDevice(async window =>
    {
        var session = window.Host.Session;
        var pivot = Output(await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = window.Base, ParentFeatureId = window.Base, ParentElement = "+z",
            ChildBodyId = window.Cube, ChildFeatureId = window.Cube, ChildElement = "-z", Cos = 1, Sin = 0,
        }), "jointId");
        await Applied(session, new SetJointLimitsCommand { JointId = pivot, LowerCos = 0, LowerSin = -1, UpperCos = 0, UpperSin = 1 });
        window.Ui.Pieces.JointControls.Show(new JointShown(window.Cube, pivot, JointRecord.Pivot, new JointValue(1, 0, 0)));
        window.Ui.Run(window.Bodies.Live, window.Cube, CommandRun.Named(JointControls.TurnLabel));
        var pad = window.Ui.Pieces.NumberPad.Pad ?? throw new InvalidOperationException("No pad.");
        var count = (await window.Log()).Count;

        var outside = TurnHandle.FromDegrees(135)!;
        pad.Clear();
        pad.Append("135");
        window.Dispatch.Apply([new SetJointValueAction(pivot, outside.Cos, outside.Sin)], window.Bodies.Live);
        Assert.Same(pad, window.Ui.Pieces.NumberPad.Pad);
        Assert.Equal("135", pad.Fields[0].Text);
        Assert.Contains(DiagnosticCodes.JointLimit, pad.Message, StringComparison.Ordinal);
        Assert.Equal(count, (await window.Log()).Count);

        var inside = TurnHandle.FromDegrees(45)!;
        window.Dispatch.Apply([new SetJointValueAction(pivot, inside.Cos, inside.Sin)], window.Bodies.Live);
        Assert.Null(window.Ui.Pieces.NumberPad.Pad);
        Assert.IsType<SetJointValueCommand>((await window.Log())[^1]);
    });

    // ADR-0238 item 3, ADR-0228 item 4: "Joint" on a native body takes the face of another body, and the choice of the kind sends
    // one AddJoint as placed of that kind.
    [VulkanImageFact]
    public Task A_Joint_As_Placed_Takes_Its_Kind_From_The_Choice() => OnDevice(async window =>
    {
        window.Actions.Select(window.Cube);
        window.Dispatch.Apply([new JointArmAction(window.Cube)], window.Bodies.Live);
        Assert.Equal(JointArm.AsPlacedMessage, window.Line.Text);
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));
        Assert.True(window.Dispatch.JointArm.Ready);
        var before = (await window.Log()).Count;
        window.Dispatch.Apply([new JointKindAction(JointRecord.Planar)], window.Bodies.Live);

        var log = await window.Log();
        Assert.Equal(before + 1, log.Count);
        var joint = Assert.IsType<AddJointCommand>(log[^1]);
        Assert.Equal((JointRecord.Planar, window.Cube, window.Base, true, "+z"),
            (joint.Kind, joint.ChildBodyId, joint.ParentBodyId, joint.AsPlaced, joint.ParentElement));
    });

    // ADR-0238 items 1 and 3, ADR-0202 items 2 and 4: the pad "Turn" sends one PlaceBody, and "Snap" with the selected face of the
    // cube and a tap on the top of the base sends one PlaceByConnectors.
    [VulkanImageFact]
    public Task Turn_And_Snap_Reach_The_Log() => OnDevice(async window =>
    {
        window.Dispatch.Apply([new TurnBodyAction(window.Cube, 2, 90)], window.Bodies.Live);
        var turn = Assert.IsType<PlaceBodyCommand>((await window.Log())[^1]);
        Assert.Equal(window.Cube, turn.BodyId);
        Assert.Equal((Math.Sqrt(0.5), 0.0, 0.0, Math.Sqrt(0.5)), (turn.Qw, turn.Qx, turn.Qy, Math.Abs(turn.Qz)));

        // The scene takes the new placement before the snap reads it.
        window.Refresh();
        window.Actions.Select(window.Cube);
        var face = window.TapOn(window.Cube, Up);
        Assert.True(window.Actions.Apply(face, window.Dispatch.Pick, window.Bodies.Live));
        Assert.NotNull(window.Actions.Face);
        window.Dispatch.Apply([new SnapBodyAction(window.Cube)], window.Bodies.Live);
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: false));

        var snap = Assert.IsType<PlaceByConnectorsCommand>((await window.Log())[^1]);
        Assert.Equal((window.Cube, window.Base, "+z", "+z"), (snap.ChildBodyId, snap.ParentBodyId, snap.ChildElement, snap.ParentElement));
    });

    // Finding V247 of the codebase review of 2026-12-06 (TASK-0558): a PlaceBody of an agent that commits after the scene took the
    // last event is not written over: the turn starts from the placement in the session. Until TASK-0558 the turn started from the
    // placement of the scene and sent the cube back to z = 30.
    [VulkanImageFact]
    public Task A_Turn_Starts_From_The_Placement_In_The_Session() => OnDevice(async window =>
    {
        await Applied(window.Host.Session, new PlaceBodyCommand { BodyId = window.Cube, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 20, Dy = 20, Dz = 50 });

        window.Dispatch.Apply([new TurnBodyAction(window.Cube, 2, 90)], window.Bodies.Live);

        var turn = Assert.IsType<PlaceBodyCommand>((await window.Log())[^1]);
        Assert.Equal(50, turn.Dz, 9);
        Assert.Equal((Math.Sqrt(0.5), Math.Sqrt(0.5)), (turn.Qw, Math.Abs(turn.Qz)));
    });

    // ADR-0238 item 3, ADR-0111 item 3: while an accept runs, a tap of an armed tool sends nothing and ends the arm.
    [VulkanImageFact]
    public Task A_Held_Tap_Sends_Nothing() => OnDevice(async window =>
    {
        window.Actions.Select(window.Cube);
        window.Dispatch.Apply([new FixHereAction(window.Cube)], window.Bodies.Live);
        var count = (await window.Log()).Count;
        Assert.True(window.Dispatch.TakeTap(window.TapOn(window.Base, Up), held: true));
        Assert.Equal(AcceptHold.Text, window.Line.Text);
        Assert.Null(window.Dispatch.JointArm.Child);
        Assert.Equal(count, (await window.Log()).Count);
    });

    // ADR-0238 items 1 and 2: an action of the panel reaches its command in the log; "Home" opens the home screen over the document
    // with the way back, "Back to the document" closes it, "Home view" turns the camera to the view of a new document, and "Import
    // STL..." on a host with no project path opens the dialog of an STL file on the port.
    [Fact]
    public async Task The_Actions_Reach_The_Log_And_The_Port()
    {
        var files = new Files();
        using var window = new Window(files);
        window.Dispatch.Apply([new CreateBoxAction(10, 20, 30)], window.Bodies.Live);
        var box = Assert.IsType<CreateBoxCommand>(Assert.Single(await window.Log()));
        Assert.Equal((10.0, 20.0, 30.0), (box.SizeX, box.SizeY, box.SizeZ));

        window.Dispatch.Apply([new HomeAction()], window.Bodies.Live);
        Assert.True(files.Home);
        Assert.True(window.Ui.Pieces.StartSheet.Shown);
        window.Dispatch.Apply([new CloseHomeAction()], window.Bodies.Live);
        Assert.False(files.Home);
        Assert.False(window.Ui.Pieces.StartSheet.Shown);

        window.Camera.ShowFlat(FlatView.Top);
        window.Dispatch.Apply([new HomeViewAction()], window.Bodies.Live);
        Assert.Null(window.Camera.Flat);
        Assert.Equal((SessionScene.StartYawDegrees, SessionScene.StartPitchDegrees), (window.Camera.YawDegrees, window.Camera.PitchDegrees));

        window.Dispatch.Apply([new ImportStlAction()], window.Bodies.Live);
        Assert.Equal(DialogPurpose.ImportStl, Assert.Single(window.Port.Opened));
    }

    // ADR-0245 items 7 and 8 (phase P12, TASK-0558): "Set size" of a face of a cylinder opens the pad of its size in effect, with the
    // diameter; a size of zero is refused and stays on the pad; a new size reaches the log, closes the pad and starts the note of the
    // status line, which the first check after the edit fills.
    [Fact]
    public async Task The_Pad_Of_A_Size_Reaches_The_Log_And_Starts_The_Note()
    {
        using var window = new Window();
        var check = new OverlapCheck();
        var note = new SizeNote(check);
        window.Dispatch.SizeNote = note;
        var cylinder = Output(await Applied(window.Host.Session, new CreateCylinderCommand { Radius = 6, Height = 5 }), "bodyId");

        window.Dispatch.Apply([new EditSizeAction(cylinder)], window.Bodies.Live);
        Assert.Equal([new PadField("Diameter", "12"), new PadField("Height", "5")], window.Ui.Pieces.NumberPad.Pad!.Fields);

        window.Dispatch.Apply([new SetCylinderSizeAction(cylinder, 0, 5)], window.Bodies.Live);
        Assert.NotNull(window.Ui.Pieces.NumberPad.Pad);
        Assert.DoesNotContain(await window.Log(), command => command is SetCylinderSizeCommand);
        // A refused edit starts no note: a check that ends gives no text.
        var session = new object();
        check.Check(session, 1, () => Task.FromResult<IReadOnlyList<OverlapPair>?>([]));
        check.Check(session, 1, () => throw new InvalidOperationException("the same version"));
        Assert.Null(note.Text(_ => "Cylinder"));

        window.Dispatch.Apply([new SetCylinderSizeAction(cylinder, 10, 5)], window.Bodies.Live);
        var set = Assert.IsType<SetCylinderSizeCommand>((await window.Log())[^1]);
        Assert.Equal((cylinder, 10.0, 5.0), (set.CylinderId, set.Radius, set.Height));
        Assert.Null(window.Ui.Pieces.NumberPad.Pad);

        Assert.Null(note.Text(_ => "Cylinder"));
        check.Check(session, 2, () => Task.FromResult<IReadOnlyList<OverlapPair>?>([]));
        check.Check(session, 2, () => throw new InvalidOperationException("the same version"));
        Assert.Equal("Size set · no new overlap", note.Text(_ => "Cylinder"));
    }

    // ADR-0246 items 8 and 9 (phase P25, TASK-0559): a body with no dependant goes at once; a body with a joint opens the card, and
    // "Remove with its joints" removes the joint and the body as one group, which one Undo reverses. A removal with its joint kept
    // gives the joint as an unresolved row, and "Remove" on that row removes it.
    [Fact]
    public async Task A_Removal_Asks_Only_For_A_Body_With_Dependants()
    {
        using var window = new Window();
        var session = window.Host.Session;
        var alone = Output(await Applied(session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 }), "bodyId");
        var back = Output(await Applied(session, new CreateBoxCommand { SizeX = 300, SizeY = 10, SizeZ = 400 }), "bodyId");
        var side = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 200, SizeZ = 400 }), "bodyId");
        var joint = Output(await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = back, ParentFeatureId = back, ParentElement = "-x", ChildBodyId = side, AsPlaced = true }), "jointId");

        window.Dispatch.Apply([new RemoveBodyAction(alone)], window.Bodies.Live);
        Assert.Equal(alone, Assert.IsType<RemoveBodyCommand>((await window.Log())[^1]).BodyId);
        Assert.Null(window.Ui.Pieces.RemoveCard.Shown);

        var count = (await window.Log()).Count;
        window.Dispatch.Apply([new RemoveBodyAction(back)], window.Bodies.Live);
        Assert.Equal(count, (await window.Log()).Count);
        var card = window.Ui.Pieces.RemoveCard.Shown!.Value;
        Assert.Equal((back, true), (card.Body, card.Joints));
        Assert.Equal(["Joint " + Assert.Single(window.Actions.DependantsOf(back)).Name], card.Lines);

        window.Dispatch.Apply([new ConfirmRemoveAction(back, true)], window.Bodies.Live);
        Assert.Null(window.Line.Text);
        var log = await window.Log();
        var removeJoint = Assert.IsType<RemoveJointCommand>(log[^2]);
        var removeBody = Assert.IsType<RemoveBodyCommand>(log[^1]);
        Assert.Equal((joint, back), (removeJoint.JointId, removeBody.BodyId));
        Assert.NotNull(removeBody.GroupId);
        Assert.Equal(removeJoint.GroupId, removeBody.GroupId);
        Assert.Empty(await session.Read((document, _) => document.Joints.ToList()));
        // The run of R45 of 2026-12-17 (TASK-0561): the window counts the group as one step, with the text of the button.
        Assert.EndsWith(" with its joints", window.Steps.Undo, StringComparison.Ordinal);

        // One Undo gives the joint and the body back, and the next step of Undo is the removal before the group.
        window.Dispatch.Apply([new UndoAction()], window.Bodies.Live);
        Assert.Single(await session.Read((document, _) => document.Joints.ToList()));
        Assert.Single(window.Actions.DependantsOf(back));
        Assert.Equal("Remove body", window.Steps.Undo);

        window.Dispatch.Apply([new ConfirmRemoveAction(back, false)], window.Bodies.Live);
        Assert.IsType<RemoveBodyCommand>((await window.Log())[^1]);
        IReadOnlyList<UnresolvedRow> rows = [];
        for (var attempt = 0; attempt < 200 && rows.Count == 0; attempt++)
        {
            rows = window.Actions.Unresolved((await window.Log()).Count);
            if (rows.Count == 0)
                await Task.Delay(10);
        }

        var row = Assert.Single(rows);
        Assert.Equal((Design.Core.Features.Dependants.Joint, joint, true), (row.Entry.Kind, row.Entry.Id, row.Removable));
        window.Dispatch.Apply([new RemoveDependantAction(row.Entry)], window.Bodies.Live);
        Assert.Equal(joint, Assert.IsType<RemoveJointCommand>((await window.Log())[^1]).JointId);
    }
}
