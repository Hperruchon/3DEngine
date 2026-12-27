using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Vulkan;
using Design.Contracts;
using Design.Core;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Export;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Vortice.Vulkan;

namespace Client.App.Tests;

// Row B2.10 (TASK-0677): the window from its start, with the real document in the scene, a finger or a mouse that goes through the
// intent layer as in the program, and the files of the exports in a folder. No GPU, but for a picture.
internal sealed class StartScreen : IDisposable
{
    private sealed class Port(StartScreen screen) : IWindowPort, IFileDialogs
    {
        public VkExtent2D Extent => new(screen.Width, screen.Height);

        public Camera Camera => screen.Camera;

        public IFileDialogs Dialogs => this;

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose)
        {
            screen.Dialogs.Add(purpose);
            return true;
        }

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => Open([], purpose);

        public bool Folder(DialogPurpose purpose, string? location) => Open([], purpose);
    }

    private sealed class Files : IDocumentFiles
    {
        public bool Home { get; set; } = true;

        public bool HasFolder => true;

        public IReadOnlyList<string> Recent(int count) => ["C:/Projets/Étagère.3de", "C:/Projets/Support de lampe.3de"];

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

    // The bodies of the document after its last change.
    private sealed class Bodies(LocalSessionHost host) : IWindowScene
    {
        private readonly Dictionary<Guid, Tessellation> _shapes = [];
        private List<(LiveBody Body, BodyPlacement Placement)> _all = [];
        private long _version = -1;

        public void Follow()
        {
            var version = -1L;
            var read = host.Session.Read((document, _) =>
            {
                version = document.Version;
                var numbers = LogOrder.PartNumbers(document);
                return document.Bodies.Select(body => (new LiveBody(body.Handle.Id, body.Kind, body.Name, body.Visible, body.Fault, body.Origin, numbers.GetValueOrDefault(body.Origin?.Id ?? body.Handle.Id)), body.Placement ?? BodyPlacement.Identity)).ToList();
            }).GetAwaiter().GetResult();
            if (version == _version)
                return;
            (_version, _all) = (version, read);
            foreach (var (body, _) in read)
                _shapes[body.Id] = host.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = body.Id }).GetAwaiter().GetResult().Result!;
        }

        public IReadOnlyList<LiveBody> LiveBodies => [.. _all.Select(part => part.Body)];

        public IEnumerable<PickBody> PickBodies => _all.Where(part => part.Body.Visible).Select(part => new PickBody(part.Body.Id, _shapes[part.Body.Id].Positions, _shapes[part.Body.Id].Indices, true));

        public BodyPlacement PlacementOf(Guid bodyId) => _all.Single(part => part.Body.Id == bodyId).Placement;

        public (double X, double Y, double Z)? Pivot(Guid bodyId) => null;

        public Guid? KeyOf(Guid bodyId) => null;

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId) => Box(_all.Where(part => part.Body.Id == bodyId).Select(part => part.Body.Id));

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds => Box(_all.Select(part => part.Body.Id));

        public SheetPlacement.Box? SheetBox => null;

        private ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Box(IEnumerable<Guid> bodies)
        {
            var all = bodies.SelectMany(body => _shapes[body].Positions.Chunk(3)).ToList();
            return all.Count == 0 ? null : ((all.Min(at => at[0]), all.Min(at => at[1]), all.Min(at => at[2])), (all.Max(at => at[0]), all.Max(at => at[1]), all.Max(at => at[2])));
        }
    }

    private readonly ManifoldGeometryBackend _geometry = new();
    private readonly LocalSessionHost _host;
    private readonly List<IDisposable> _owned = [];
    private readonly bool _phone;
    private readonly Bodies _bodies;
    private bool _lid;
    private readonly WindowDispatch _dispatch;
    internal RoundArm Rounds => _dispatch.RoundArm;

    internal TongueArm Tongue => _dispatch.TongueArm;
    private readonly SessionSketches _sketches;
    private readonly ShapeDrag _shape = new();
    private readonly IntentMachine _intents = new();
    private readonly Files _files = new();
    private readonly ProjectFiles _projects;
    private readonly MakingDialogs _making;
    private readonly string _made = Path.Combine(Path.GetTempPath(), $"3de-made-{Guid.NewGuid():N}.json");
    private UiDrawData _data = UiDrawData.Empty;
    private ulong _time;

    // The joints and the screws of a project that the screen opened.
    private readonly SessionJoints? _joints;
    private readonly ConstraintScene? _constraints;
    private readonly ScrewsInfo? _screws;

    public StartScreen(bool phone, string? open = null, Design.Core.Assets.IAssetSource? assets = null, string language = "fr")
    {
        _host = new LocalSessionHost(_geometry, assets, forks: () => new ManifoldGeometryBackend(), open: open);
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
        _phone = phone;
        (Width, Height) = phone ? (384u, 823u) : (1440u, 900u);
        T Own<T>(T one)
            where T : IDisposable
        {
            _owned.Add(one);
            return one;
        }

        var session = _host.Session;
        Steps.Seed(session.Read<IReadOnlyList<(string, Guid?, Guid)>>((document, _) => [.. document.Log.Select(entry => (entry.Command.Name, entry.Command.GroupId, entry.Command.CommandId))]).GetAwaiter().GetResult());
        _owned.Add(_host.Subscribe(Steps.Take));
        _bodies = new Bodies(_host);
        Ui = Own(new AppWindow(Document.Millimetre, phone));
        _sketches = Own(new SessionSketches(_host));
        Sketch = new SketchActions(session);
        Actions = new BodyActions(session);
        var port = new Port(this);
        _projects = new ProjectFiles(_host, _files, port);
        _making = new MakingDialogs(_host, port, _projects, new MadeList(_made), phone);
        _dispatch = new WindowDispatch(new WindowParts(_host, _bodies, port, Ui, Actions, Line, Steps, new TurnActions(session), _sketches, Sketch,
            Own(new SessionSheets(_host)), new SheetActions(session), new SheetCommandQueue(), Own(new SessionImages(_host, null)), new ImageActions(session, null),
            Projects: _projects, Document: _files, Desk: _host, Making: _making,
            Picture: view => Pictured(view)));
        Ui.Pieces.SizeLabels.OnPart = (x, y) => Under(x, y) is not null;
        if (open is null)
        {
            SessionScreen.ShowStartHome(Ui, _files);
        }
        else
        {
            _joints = Own(new SessionJoints(_host));
            _joints.Apply();
            _constraints = ConstraintMarks.Read(session, [.. _joints.Live]).GetAwaiter().GetResult();
            _screws = ScrewMarks.Read(session).GetAwaiter().GetResult();
        }

        Frames(4);
    }

    public uint Width { get; private set; }

    public uint Height { get; private set; }

    public Camera Camera { get; } = new() { ZUp = true, FarPlane = 20000f };

    public AppWindow Ui { get; }

    public StartSheet Start => Ui.Pieces.StartSheet;

    public SketchActions Sketch { get; }

    public BodyActions Actions { get; }

    public MessageLine Line { get; } = new();

    public StepTexts Steps { get; } = new();

    public List<DialogPurpose> Dialogs { get; } = [];

    // The picture of a view. This screen has no graphics device.
    public Func<Design.Contracts.View.SavedViewRecord, byte[]> Pictured { get; set; } = _ => [];

    public Design.Core.DocumentSession Session => _host.Session;

    // Draws until the card of the lid shows the document of now.
    public void SettleLid()
    {
        Frames(2);
        while (Actions.Selection is { } body && !_dispatch.LidArm.Read(Session, Steps.LogCount, body).Ended)
        {
            Thread.Sleep(1);
            Frame();
        }

        Frames(3);
    }

    // Row B6.4: draws until the card of the repeat, of the hollow or of the round has the answer of its choice.
    public WindowDispatch.Tilt? Tilted { get; private set; }

    internal CatchChecks Catch => _dispatch.Catch;

    public void SettleCatch()
    {
        Frames(2);
        while (Catch is { Box: not null, Now: null, Stopped: false })
        {
            Thread.Sleep(1);
            Frame();
        }

        Frames(2);
    }

    // Row S8.11 (TASK-1691): draws until the calculation of the whole part has its answer.
    internal BendingChecks Bending => _dispatch.Bending;

    internal MotionChecks Motion => _dispatch.MotionChecks;

    // Frames until the list of the orders is read (it is read away from the frame).
    public void SettleOrders()
    {
        while (_dispatch.SessionMotion.Reading)
        {
            Thread.Sleep(1);
            Frame();
        }
    }

    // Frames until the calculation of the motion rests.
    public void SettleMotion()
    {
        Frames(2);
        while (!_dispatch.MotionChecks.Settled)
        {
            Thread.Sleep(5);
            Frame();
        }

        Frames(3);
    }

    public void SettleStrength()
    {
        Frames(2);
        while (Bending.Whole is { Check: not null, Settled: false })
        {
            Thread.Sleep(5);
            Frame();
        }

        Frames(3);
    }

    public void SettleRepeat()
    {
        Frames(2);
        while (_dispatch.RepeatArm is { Place: not null, Settled: false } || _dispatch.HollowArm is { Active: true, Settled: false } || _dispatch.RoundArm is { Body: not null, Settled: false } || _dispatch.TongueArm is { Body: not null, Settled: false })
        {
            Thread.Sleep(1);
            Frame();
        }

        Frames(3);
    }

    // The code of each command that the design refuses while the caller listens.
    public IDisposable Refusals(Action<string> take) => _host.Subscribe(record =>
    {
        if (record.Kind == "command.rejected")
            take($"{((IReadOnlyDictionary<string, object?>)record.Payload!)["errorCode"]}");
    });

    public IReadOnlyList<LiveBody> Live => _bodies.LiveBodies;

    public IReadOnlyList<SketchInfo> Sketches => [.. _sketches.Live];

    public IReadOnlyList<Command> Log() => _host.Session.Read((document, _) => (IReadOnlyList<Command>)[.. document.Log.Select(entry => entry.Command)]).GetAwaiter().GetResult();

    public T Query<T>(Query query)
        where T : class
        => _host.Session.Query<T>(query).GetAwaiter().GetResult().Result!;

    public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Box(Guid body) => _bodies.BoxOf(body)!.Value;

    // The volume that the triangles of a body enclose.
    public double Volume(Guid body)
    {
        var shape = Query<Tessellation>(new GetTessellationQuery { BodyId = body });
        (double X, double Y, double Z) At(uint index) => (shape.Positions[3 * index], shape.Positions[(3 * index) + 1], shape.Positions[(3 * index) + 2]);
        return shape.Indices.Chunk(3).Sum(face =>
        {
            var (a, b, c) = (At(face[0]), At(face[1]), At(face[2]));
            return ((a.X * ((b.Y * c.Z) - (b.Z * c.Y))) + (a.Y * ((b.Z * c.X) - (b.X * c.Z))) + (a.Z * ((b.X * c.Y) - (b.Y * c.X)))) / 6;
        });
    }

    public void Send(Command command) => Sent(command);

    // A command of an agent, with one of its outputs.
    public Guid Sent(Command command, string output = "")
    {
        var result = _host.Session.Apply(command).GetAwaiter().GetResult();
        Assert.True(result.Status == CommandStatus.Applied, $"{result.Error?.Code} {result.Error?.Message}");
        Frames(4);
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    public Design.Contracts.BodyPlacement Placement(Guid body) => _bodies.PlacementOf(body);

    public IReadOnlyList<StlExport.PrintPart> Print() => _host.Session.Read((document, _) => StlExport.Print(document, _geometry)).GetAwaiter().GetResult();

    // What the dialog of a save gives back, as the window takes it.
    public FileOutcome Chosen(string path, DialogPurpose purpose) => purpose == DialogPurpose.ExportMake ? _making.Take(path, null) : _projects.Take(path, null, purpose);

    public FileOutcome NextFiles() => _making.Next();

    // The page « Fabriquer » and the card of one of its parts, as they drew last.
    public MakingPage.State Page => Ui.Pieces.MakingPage.Shown!;

    public AnswerCard.Answer? Card => _dispatch.Making.Card;

    // One frame, in the order of SessionScreen.
    public void Frame(params InputSample[] samples)
    {
        _bodies.Follow();
        _sketches.Apply();
        Sketch.Follow(_sketches.Live);
        _dispatch.ShowSheet();
        _intents.Mode = Sketch.Active is null ? IntentMode.Scene : IntentMode.Sketch;
        var target = _dispatch.ShapeTarget();
        _intents.HitTest = target is null ? _dispatch.WireHit : (_, _) => GizmoHandle.Draw;
        foreach (var intent in _intents.Step(Ui.Route(samples), _time * 1_000_000))
        {
            if (_dispatch.TakeWire(intent, false))
                continue;
            if (_shape.Apply(intent, target, Camera, Width, Height, _dispatch.StickPlaces, _dispatch.DrawShape, out var text))
                Line.Text = text ?? Line.Text;
            else if (!_dispatch.TakeTap(intent, false) && intent is SelectIntent select)
                Actions.Apply(select, _dispatch.Pick, _bodies.LiveBodies);
        }

        _bodies.Follow();
        _sketches.Apply();
        Sketch.Follow(_sketches.Live);
        Actions.Forget(_bodies.LiveBodies);
        var active = _sketches.Live.FirstOrDefault(sketch => sketch.SketchId == Sketch.Active);
        var strokes = SketchOverlay.Of(_sketches.Live, Camera, Width, Height, active is null ? null : new SketchOverlay.Focus(active.SketchId, [.. Sketch.Tool.Selection], Sketch.Tool.First));
        if (_shape.Preview(Camera, Width, Height) is { } drawn)
            strokes = strokes with { Lines = [.. strokes.Lines, .. drawn.Lines], Labels = [.. strokes.Labels, .. drawn.Labels] };
        Preview = _shape.Preview(Camera, Width, Height)?.Labels.Single().Text;
        Start.Drawing = Preview is not null;
        // Row B5.3: the card of a lid reads the gaps of its parts.
        _lid |= _dispatch.JoinArm.Body is not null || _dispatch.LidArm.Box is not null || _dispatch.RepeatArm.Active || _dispatch.HollowArm.Active || _dispatch.RoundArm.Body is not null || _dispatch.TongueArm.Body is not null;
        if (_lid)
            _dispatch.Fits.Show(Ui.Pieces, _host.Session, Steps.LogCount ?? 0, _bodies.LiveBodies, Actions.Selection, Camera, Width, Height, _ => null);
        _dispatch.ShowJoin(Ui.Pieces.FunctionTool);
        _dispatch.ShowLid(Ui.Pieces.FunctionTool, Steps.LogCount ?? 0);
        _dispatch.ShowRepeat(Ui.Pieces, Camera, Width, Height);
        _dispatch.ShowRound(Ui.Pieces, Camera, Width, Height);
        _dispatch.ShowTongue(Ui.Pieces, Camera, Width, Height);
        _dispatch.ShowHollow(Ui.Pieces, Camera, Width, Height);
        _dispatch.ShowCameraLight(Steps.LogCount ?? 0);
        _dispatch.ShowColours(Steps.LogCount ?? 0);
        // Row B5.7: the card of the catch and the angle of the box.
        Tilted = _dispatch.ShowCatch(Ui.Pieces, Steps.LogCount ?? 0, Camera, Width, Height, body => _bodies.BoxOf(body) is null ? null : Around(body));
        // Rows S4.1 and S8.11: the question « Ça tient ? ».
        if (_bodies.LiveBodies.FirstOrDefault(one => one.Id == Actions.Selection) is { } asked)
            _dispatch.Bending.Show(Ui.Pieces, _host.Session, Steps.LogCount, asked, Placement(asked.Id), Camera, Width, Height, Around(asked.Id));
        // Row B7.7: the words of « Fabriquer ».
        _dispatch.Making.Show(Ui.Pieces, _host.Session, Steps.LogCount ?? 0, _bodies.LiveBodies, Actions.Selection, _making, _ => null);
        // Row S5.8: the tool « Câbler ».
        _dispatch.ShowWiring(Steps.LogCount ?? 0, body => _bodies.BoxOf(body) is null ? null : Around(body));
        if (Wiring is { } change && Ui.Pieces.WiringTool.Shown is { } wiring)
            Ui.Pieces.WiringTool.Show(change(wiring), body => _bodies.BoxOf(body) is null ? null : Around(body));
        // Row S3.7: the motor, the springs and the transmission.
        _dispatch.ShowDrives(Steps.LogCount ?? 0);
        // Row S7.13: the floor and « Équilibre ».
        _dispatch.ShowFloor(Steps.LogCount ?? 0, Width, Height);
        _dispatch.ShowMaterials(Steps.LogCount ?? 0);
        _dispatch.ShowNamedSizes(Steps.LogCount ?? 0);
        // Row S3.8: the motion and its play bar.
        Posed = _dispatch.ShowMotion(Steps.LogCount ?? 0, pulls: false, Width, Height);
        Ui.ShowStatus(new SessionStatus(Steps.LogCount, true));
        // Row B2.18 (TASK-0681): the steps of the project, and the marks of its joints and of its screws.
        if (Ui.Pieces.HistoryList.Open)
            Ui.Pieces.HistoryList.Show(HistorySteps.OfProject(HistorySteps.Project(_host.Session, Steps.Done).GetAwaiter().GetResult(), Query<Design.Core.Queries.FeaturesInfo>(new Design.Core.Queries.GetFeaturesQuery()), _bodies.LiveBodies, _sketches.Live), waits: false);
        if (_joints is not null)
        {
            Ui.Pieces.PartsList.ShowTree(ConstraintTree.Of(_joints.Live, _bodies.LiveBodies, _joints.Groups));
            Ui.Pieces.AssemblyMarks.ShowConstraints(ConstraintMarks.Layout(Camera, Width, Height, _joints.Live, _bodies.LiveBodies, _bodies.PlacementOf, _constraints, Actions.Selection, Posed));
            Ui.Pieces.AssemblyMarks.ShowScrews(ScrewMarks.Layout(Camera, Width, Height, _screws));
        }

        // Row B2.13 (TASK-0680): the proposal of the assistant, its preview, and the end of an accept.
        var panel = Ui.Pieces.ProposalPanel;
        if (_dispatch.ProposalAccept is { IsCompleted: true } done)
        {
            var outcome = done.GetAwaiter().GetResult();
            panel.Say(outcome is { State: "accepted", Count: > 0 } ? outcome.AppliedText(_dispatch.AcceptedBody, _dispatch.AcceptedBodyRemoved) : outcome.Text, outcome.State == "accepted" ? Steps.LogCount : null);
            _dispatch.ProposalAccept = null;
        }

        var cards = _host.Waiting();
        var preview = cards is [{ } waiting, ..] ? _host.Preview(waiting.Id) : null;
        (_dispatch.Cards, _dispatch.ShownPreview, panel.Listeners) = (cards, preview, 1);
        Ui.Pieces.ProposalView.Show(preview);
        panel.Part = Actions.Selection is { } picked && _bodies.LiveBodies.Any(body => body.Id == picked) ? Around(picked) : null;
        _data = Ui.Frame(1f / 60f, new Vector2(Width, Height), Vector2.One, _bodies.LiveBodies, Actions.Selection, new DocumentLine("Sans nom", Line.Text, Files: true), strokes,
            new SketchPanel(_sketches.Live, active, Sketch.Tool.Kind, Sketch.Tool.Last is not null, Sketch.Tool.Selection, Sketch.Message),
            proposals: cards, values: SessionScreen.EdgeValuesOf(Actions, _bodies.LiveBodies, _bodies.KeyOf, _sketches.Live, Camera, Width, Height, Document.Millimetre),
            sketchValues: SessionScreen.SketchValuesOf(Sketch, _sketches.Live, Camera, Width, Height, Document.Millimetre));
        _dispatch.Apply(Ui.TakeActions(), _bodies.LiveBodies);
        _time += 16;
    }

    // The orders of an assistant, which wait for the answer of the person, with their preview.
    public Guid Offer(string summary, params Command[] commands)
    {
        var names = new HashSet<string>(typeof(Command).GetProperties().Select(member => member.Name), StringComparer.Ordinal);
        var texts = commands.Select(command => (new Design.Core.Proposing.ProposedCommand(command.Name, 1,
            command.GetType().GetProperties().Where(member => !names.Contains(member.Name)).ToDictionary(member => System.Text.Json.JsonNamingPolicy.CamelCase.ConvertName(member.Name),
                member => System.Text.Json.JsonSerializer.SerializeToElement(member.GetValue(command))), command.CommandId, null), command)).ToList();
        var id = _host.Session.Read((document, _) => _host.Proposals.Add(summary, texts, document)!.Id).GetAwaiter().GetResult();
        Look(id);
        return id;
    }

    // Waits for the preview of the version of now.
    public void Look(Guid proposal)
    {
        _host.Proposals.Preview(proposal).Wait(TimeSpan.FromSeconds(20));
        Frames(4);
    }

    // The end of the accept that a press started.
    public void Answered()
    {
        _dispatch.ProposalAccept?.Wait(TimeSpan.FromSeconds(20));
        Frames(4);
    }

    public string? ReasonOf(Guid proposal) => _host.Proposals.Find(proposal) is { } found ? $"{found.State} {found.Answer?.Reason} {found.Answer?.Text}".Trim().Replace("  ", " ") : null;

    internal Vector4 Around(Guid body)
    {
        var (min, max) = _bodies.BoxOf(body)!.Value;
        var ends = new[] { min.X, max.X }.SelectMany(x => new[] { min.Y, max.Y }.SelectMany(y => new[] { Place(x, y, min.Z), Place(x, y, max.Z) })).ToList();
        return new Vector4(ends.Min(at => at.X), ends.Min(at => at.Y), ends.Max(at => at.X), ends.Max(at => at.Y));
    }

    // A state that the calculation gives for a short time only, for its picture.
    public Func<WiringTool.State, WiringTool.State>? Wiring { get; set; }

    // The size of the shape under the finger.
    public string? Preview { get; private set; }

    public void Frames(int count)
    {
        for (var i = 0; i < count; i++)
            Frame();
    }

    private Guid? Under(double x, double y)
        => Picker.Nearest(Picker.RayThrough(Camera, x, y, Width, Height), _bodies.PickBodies)?.Id;

    public void Do(params WindowAction[] actions)
    {
        _dispatch.Apply(actions, _bodies.LiveBodies);
        Frames(4);
    }

    // The place of a point of the ground on the display.
    public Vector2 Place(double x, double y, double z = 0) => SketchOverlay.Segment(Camera, Width, Height, (x, y, z), (x, y, z))!.Value.A;

    public void Finger(PointerPhase phase, Vector2 at, uint finger = 0)
        => Frame(new PointerSample(_phone ? DeviceKind.Touch : DeviceKind.Mouse, 1, _phone ? 3UL + finger : 0UL, at.X, at.Y, 1,
            _phone ? PointerButtons.None : PointerButtons.Left, KeyModifiers.None, phase, _time * 1_000_000));

    // One finger, or the left button, from a point of the ground to another one.
    public void Drag(double x1, double y1, double x2, double y2)
    {
        var (from, to) = (Place(x1, y1), Place(x2, y2));
        Finger(PointerPhase.Down, from);
        Finger(PointerPhase.Move, (from + to) / 2f);
        Finger(PointerPhase.Move, to);
        Finger(PointerPhase.Up, to);
        Frames(4);
    }

    // The end of a pull of a joint by hand, as the window sends it.
    public bool Pull(Guid joint, Design.Contracts.Joints.JointValue value) => _dispatch.Pull(joint, value, out _);

    // The drawing of the parts that a motion plays.
    public IReadOnlyDictionary<Guid, (SessionMotion.Quaterniond Turn, Vector3 Shift)>? Posed { get; private set; }

    public void Tap(Vector2 at)
    {
        Finger(PointerPhase.Down, at);
        Finger(PointerPhase.Up, at);
        Frames(4);
    }

    public void Press(string item)
    {
        var box = Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
        var least = !_phone && (BarHand.Holds(item) || item == StartSheet.BackItem) ? 30f : !_phone && (item.StartsWith("Pr", StringComparison.Ordinal) || item.StartsWith("Ma", StringComparison.Ordinal) || item.StartsWith("Drive ", StringComparison.Ordinal) || item.StartsWith("Balance ", StringComparison.Ordinal) || item.StartsWith("Order ", StringComparison.Ordinal) || item.StartsWith("Size", StringComparison.Ordinal) || item.StartsWith("Wiring", StringComparison.Ordinal)) ? Theme.Pointer - 1 : _phone ? 47.5f : Ui.LeastControlHeight - 1;
        Assert.True(box.Y >= 0 && box.W <= Height && box.X >= 0 && box.Z <= Width && box.W - box.Y >= least, $"{item} at {box} is not a place for a finger.");
        Tap(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
    }

    public void Key(InputKey key, KeyModifiers with = KeyModifiers.None)
    {
        Frame(new KeySample(key, true, with, _time * 1_000_000));
        Frame(new KeySample(key, false, with, _time * 1_000_000));
        Frames(3);
    }

    public void Size(uint width, uint height)
    {
        (Width, Height) = (width, height);
        Frames(3);
    }

    public void Turn()
    {
        (Width, Height) = (Height, Width);
        Frame();
    }

    public void Picture(GraphicsDevice device, string name)
    {
        using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
        using var renderer = new SceneRenderer(device, target.RenderPass, _host);
        // A scene of its own: a body that moved since the picture before has no second drawing.
        var drawn = SessionScene.Create();
        using var panel = new UiRenderer(device, target.RenderPass);
        var (atlasWidth, atlasHeight, rgba) = Ui.FontAtlas();
        Ui.SetFontTexture(panel.CreateTexture(atlasWidth, atlasHeight, rgba));
        renderer.Light = Ui.Pieces.CameraAndLight.Light;
        (renderer.PartColours, renderer.SelectedSolid) = Ui.Pieces.Colours;
        renderer.Bent = Bending.Whole.Drawing;
        renderer.Update(drawn, new Camera { ZUp = true }, (float)Width / Height);
        if (Camera.NoPerspective && renderer.Bounds is { } box)
            Camera.FarPlane = Camera.FarPlaneFor(box.Min, box.Max);
        Frame();
        renderer.PreviewTilt(Tilted, Query<JointsInfo>(new GetJointsQuery()).Joints);
        renderer.PreviewMotion(Posed);
        var pixels = target.Render((commandBuffer, framebuffer, extent) =>
            renderer.Record(commandBuffer, framebuffer, extent, drawn, Camera, overlay => panel.Record(overlay, extent, _data, 0), Actions.Selection));
        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        Png.Write(Path.Combine(folder, $"start-{Width}x{Height}-{name}.png"), (int)Width, (int)Height, pixels);
    }

    public void Dispose()
    {
        File.Delete(_made);
        _owned.ForEach(one => one.Dispose());
        _host.Dispose();
    }
}
