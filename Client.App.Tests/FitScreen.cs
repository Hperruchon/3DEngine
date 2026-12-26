using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Requirements;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Vortice.Vulkan;

namespace Client.App.Tests;

// Row B1.6 (TASK-0669): the window with a box, its lid in a slot of 63.2, and a button on the lid. No GPU, but for a picture.
internal sealed class FitScreen : IDisposable
{
    private sealed class Port(Camera camera, uint width, uint height) : IWindowPort, IFileDialogs
    {
        public VkExtent2D Extent => new(width, height);

        public Camera Camera => camera;

        public IFileDialogs Dialogs => this;

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => false;

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => false;
    }

    // The bodies with their triangles.
    private sealed class Parts(IReadOnlyList<(LiveBody Body, Tessellation Shape)> all) : IWindowScene
    {
        private readonly List<(LiveBody Body, Tessellation Shape)> parts = [.. all];

        public IReadOnlyList<LiveBody> LiveBodies => [.. parts.Select(part => part.Body)];

        public void Add(LiveBody body, Tessellation shape) => parts.Add((body, shape));

        public void Remove(Guid body) => parts.RemoveAll(part => part.Body.Id == body);

        public void Show(Guid body, bool visible)
        {
            var at = parts.FindIndex(part => part.Body.Id == body);
            parts[at] = (parts[at].Body with { Visible = visible }, parts[at].Shape);
        }

        public IEnumerable<PickBody> PickBodies => parts.Select(part => new PickBody(part.Body.Id, part.Shape.Positions, part.Shape.Indices, true));

        // A test moves the parts here, as an agent does.
        public BodyPlacement Placed { get; set; } = BodyPlacement.Identity;

        public BodyPlacement PlacementOf(Guid bodyId) => Placed;

        public (double X, double Y, double Z)? Pivot(Guid bodyId) => null;

        public Guid? KeyOf(Guid bodyId) => null;

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId) => Box(parts.Where(part => part.Body.Id == bodyId));

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds => Box(parts);

        public SheetPlacement.Box? SheetBox => null;

        private static ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max) Box(IEnumerable<(LiveBody Body, Tessellation Shape)> of)
        {
            var all = of.SelectMany(part => part.Shape.Positions.Chunk(3)).ToList();
            return ((all.Min(at => at[0]), all.Min(at => at[1]), all.Min(at => at[2])), (all.Max(at => at[0]), all.Max(at => at[1]), all.Max(at => at[2])));
        }
    }

    private readonly LocalSessionHost _host = new(new ManifoldGeometryBackend());
    private readonly List<IDisposable> _owned = [];
    private readonly uint _width, _height;
    private readonly bool _phone;
    private BodyActions _actions = null!;
    private WindowDispatch _dispatch = null!;
    private Parts _parts = null!;
    private UiDrawData _data = UiDrawData.Empty;
    private ulong _time;
    private readonly ShapeChanges _changes = new();
    private readonly Scene _drawn = SessionScene.Create();

    private FitScreen(uint width, uint height, bool phone) => (_width, _height, _phone) = (width, height, phone);

    // The source of the limit of the walls.
    public const string Source = "réglage PLA du 25 décembre";

    public Guid Box { get; private set; }

    public Guid Lid { get; private set; }

    public Guid Button { get; private set; }

    public Guid? Selection => _actions.Selection;

    public AppWindow Ui { get; private set; } = null!;

    public Camera Camera { get; } = new() { ZUp = true, FarPlane = 20000f };

    public FitChecks Fits => _dispatch.Fits;

    public MessageLine Line { get; } = new();

    public StepTexts Steps { get; } = new();

    public string Label => FunctionTool.Label(Ui.Pieces.Texts);

    // The left side of the box has the thickness of side. A limit of the walls is there, unless wall is null.
    // The lid is in the middle of the slot when shift is 0. With functions, it slides in the slot and it rests on the floor of the slot. It is the same box
    // as LidCase of Design.Tests, which the scenarios keep: a gate refuses one file for the two test projects.
    public static async Task<FitScreen> Open(uint width, uint height, bool phone, double lid = 62.87, double shift = 0, bool button = true, bool functions = false, double side = 5, double? wall = 1.2)
    {
        var screen = new FitScreen(width, height, phone);
        screen.Steps.Seed(Array.Empty<string>());
        screen._owned.Add(screen._host.Subscribe(record =>
        {
            screen._changes.Take(record);
            screen.Steps.Take(record);
        }));
        var (left, right) = (31.6 - (lid / 2) + shift, 31.6 + (lid / 2) + shift);
        (screen.Box, var box) = await screen.Bar("Boîte", 40, (-side, 0), (68.2, 0), (68.2, 20), (63.2, 20), (63.2, 10), (0, 10), (0, 20), (-side, 20));
        (screen.Lid, var top) = await screen.Bar("Couvercle", 50, (left, 10), (right, 10), (right, 14), (left, 14));
        if (button)
            (screen.Button, _) = await screen.Bar("Bouton", 10, (25, 14), (35, 14), (35, 22), (25, 22));
        if (functions)
        {
            await screen.Send(new AddFitCommand { Function = FitRecord.SlideWide, Faces = $"{top[3]},{box[5]},{top[1]},{box[3]}" });
            await screen.Send(new AddFitCommand { Function = FitRecord.Rest, Faces = $"{top[0]},{box[4]}" });
        }

        if (wall is { } least)
            await screen.Send(new AddRequirementCommand { Text = "Paroi minimum", Value = least, Unit = "mm", Status = RequirementRecord.Measured, Measure = RequirementRecord.Wall, Source = Source });

        var parts = new List<(LiveBody, Tessellation)>();
        foreach (var (id, name) in new[] { (screen.Box, "Boîte"), (screen.Lid, "Couvercle"), (screen.Button, "Bouton") }.Where(part => part.Item1 != Guid.Empty))
            parts.Add((new LiveBody(id, "Extrude", name, true), (await screen._host.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = id })).Result!));
        screen._parts = new Parts(parts);
        screen.Start();
        return screen;
    }

    // The body, and its face on each side of the outline, in the order of the corners.
    private async Task<(Guid Body, List<string> Faces)> Bar(string name, double length, params (double X, double Z)[] corners)
    {
        var sketch = await Made(new CreateSketchCommand { DatumId = Datums.XZ.Id }, "sketchId");
        var points = new List<Guid>();
        foreach (var (x, z) in corners)
            points.Add(await Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = z }, "pointId"));
        var lines = new List<Guid>();
        for (var i = 0; i < points.Count; i++)
            lines.Add((await Send(new AddSketchLineCommand { SketchId = sketch, StartPointId = points[i], EndPointId = points[(i + 1) % points.Count] })).CommandId);
        var solid = await Send(new ExtrudeCommand { SketchId = sketch, Distance = length });
        var body = Output(solid, "bodyId");
        await Send(new RenameBodyCommand { BodyId = body, NewName = name });
        return (body, [.. lines.Select(line => $"face:{solid.CommandId}:side:{line}")]);
    }

    private void Start()
    {
        T Own<T>(T one) where T : IDisposable
        {
            _owned.Add(one);
            return one;
        }

        var session = _host.Session;
        _actions = new BodyActions(session);
        Ui = Own(new AppWindow(Document.Millimetre, _phone));
        _dispatch = new WindowDispatch(new WindowParts(_host, _parts, new Port(Camera, _width, _height), Ui, _actions, Line, Steps,
            new TurnActions(session), Own(new SessionSketches(_host)), new SketchActions(session), Own(new SessionSheets(_host)), new SheetActions(session),
            new SheetCommandQueue(), Own(new SessionImages(_host, null)), new ImageActions(session, null)));
        // The list of the checks is in its own space (row B2.7).
        Ui.Pieces.SpaceBar.Go(Space.Check);
        Look(-50, 35);
    }

    public async Task<T> Query<T>(Query query)
        where T : class
        => (await _host.Session.Query<T>(query)).Result!;

    // A plain box in the scene, with its middle here.
    public async Task<Guid> Block(string name, double x, double y, double z, double dx, double dy, double dz)
    {
        var body = await Made(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }, "bodyId");
        await Send(new RenameBodyCommand { BodyId = body, NewName = name });
        await Send(new PlaceBodyCommand { BodyId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = dx, Dy = dy, Dz = dz });
        _parts.Add(new LiveBody(body, PartSizes.Box, name, true), await Query<Tessellation>(new GetTessellationQuery { BodyId = body }));
        return body;
    }

    public bool HoleInHand => _dispatch.HoleArm.Body is not null;

    // The text in the command field, as a person writes it.
    public void Write(string text, bool enter = false)
    {
        Press(CommandField.Item);
        for (var i = 0; i < 4; i++)
            Frame();
        Frame(new TextSample(text, 0));
        Frame();
        if (!enter)
            return;
        Frame(new KeySample(InputKey.Enter, true, KeyModifiers.None, 0));
        Frame(new KeySample(InputKey.Enter, false, KeyModifiers.None, 0));
        for (var i = 0; i < 3; i++)
            Frame();
    }

    // The command, and the scene without the part.
    public async Task Remove(Guid body)
    {
        await Send(new RemoveBodyCommand { BodyId = body });
        _parts.Remove(body);
    }

    public async Task<CommandResult> Send(Command command)
    {
        var result = await _host.Session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
        return result;
    }

    public async Task<Guid> Made(Command command, string key)
        => Output(await Send(command), key);

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    public IReadOnlyList<Design.Contracts.Fits.FitRecord> Records()
        => [.. _host.Session.Query<FitsInfo>(new GetFitsQuery()).GetAwaiter().GetResult().Result!.Fits.Select(entry => entry.Fit)];

    public IReadOnlyList<Command> Log() => _host.Session.Read((document, _) => (IReadOnlyList<Command>)[.. document.Log.Select(entry => entry.Command)]).GetAwaiter().GetResult();

    // The person selects a part, with a face or with none.
    public void Select(Guid? body)
    {
        _actions.Select(body);
        Frame();
    }

    // The part as the scene has it after its command: shown or hidden.
    public void Show(Guid body, bool visible)
    {
        _parts.Show(body, visible);
        Frame();
    }

    // Two taps on a part, or beside each part.
    public void Isolate(Guid? body)
    {
        _actions.Isolate(body);
        Frame();
    }

    public IReadOnlyList<LiveBody> Bodies => _parts.LiveBodies;

    public void Move(BodyPlacement to) => _parts.Placed = to;

    public void Look(double yaw, double pitch)
    {
        (Camera.YawDegrees, Camera.PitchDegrees) = (yaw, pitch);
        for (var i = 0; i < 3; i++)
            Frame();
        _dispatch.FrameBodies();
        for (var i = 0; i < 3; i++)
            Frame();
    }

    public void Frame(params InputSample[] samples)
    {
        Ui.Route(samples);
        Vector4? Part(Guid body) => _parts.BoxOf(body) is { } solid ? SessionScreen.ScreenBox(Camera, _width, _height, solid) : null;
        Fits.Show(Ui.Pieces, _host.Session, _changes.Count, _parts.LiveBodies, Selection, Camera, _width, _height, Part);
        _dispatch.ShowJoin(Ui.Pieces.FunctionTool);
        _dispatch.ShowRepeat(Ui.Pieces, Camera, _width, _height);
        _dispatch.ShowRound(Ui.Pieces, Camera, _width, _height);
        _dispatch.ShowTongue(Ui.Pieces, Camera, _width, _height);
        _dispatch.ShowHollow(Ui.Pieces, Camera, _width, _height);
        Ui.Commands.Focus = _actions.Focus;
        _data = Ui.Frame(1f / 60f, new Vector2(_width, _height), Vector2.One, _parts.LiveBodies, Selection, new DocumentLine("boite.3de", null));
        _dispatch.Apply(Ui.TakeActions(), _parts.LiveBodies);
        _dispatch.Orders.Refresh();
    }

    // The colours that the last frame drew inside a control.
    public IReadOnlySet<uint> Colours(string item)
    {
        var box = Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"The window has no control {item}.");
        return _data.Vertices.Where(at => at.Position.X >= box.X && at.Position.X <= box.Z && at.Position.Y >= box.Y && at.Position.Y <= box.W).Select(at => at.Colour).ToHashSet();
    }

    public void Do(WindowAction action)
    {
        _dispatch.Apply([action], _parts.LiveBodies);
        Frame();
    }

    private void Press(Vector2 at)
    {
        foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
            Frame(new PointerSample(_phone ? DeviceKind.Touch : DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, phase, (_time += 50) * 1_000_000));
        // A new window takes its size and its place in its first frames.
        for (var i = 0; i < 4; i++)
            Frame();
    }

    public void Press(string item)
    {
        var box = Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
        // A mouse needs less room than a finger on the bars: 30 pixels (`screens.md`, C42).
        var least = !_phone && BarHand.Holds(item) ? 30f : Ui.LeastControlHeight - 1;
        Assert.True(box.Y >= 0 && box.W <= _height && box.X >= 0 && box.Z <= _width && box.W - box.Y >= least, $"{item} at {box} is not a place for a finger.");
        Press(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
    }

    // A control of the card of an answer.
    public void PressCard(string item)
    {
        var box = Ui.Pieces.AnswerCard.ItemRectangles[item];
        Press(new Vector2(box.X + box.Z, box.Y + box.W) / 2f);
    }

    // The tool "Fonction" of the selected part.
    public void Ask()
    {
        Ui.Run(_parts.LiveBodies, Selection, Label);
        // A new window takes its size and its place in its first frames.
        for (var i = 0; i < 4; i++)
            Frame();
    }

    // The choice with this first word.
    public void Choose(string start)
    {
        var index = Ui.Pieces.FunctionTool.Choices.ToList().FindIndex(label => label.StartsWith(start, StringComparison.Ordinal));
        Assert.True(index >= 0, $"No choice {start}.");
        Press(FunctionTool.Item(index));
    }

    // A tap on a place of a part. A picture of the window shows if the place is hidden: then the tap takes the part in front.
    public bool Tap(double x, double y, double z)
    {
        var at = SketchOverlay.Segment(Camera, _width, _height, (x, y, z), (x, y, z))!.Value.A;
        var taken = _dispatch.TakeTap(new SelectIntent(at.X, at.Y), false);
        // A new window takes its size in its first frames.
        for (var i = 0; i < 3; i++)
            Frame();
        return taken;
    }

    public bool Escape()
    {
        var taken = _dispatch.TakeTap(new CancelIntent(ByKey: true), false);
        Frame();
        return taken;
    }

    // The frames until the two checks of the present document end.
    public async Task Wait()
    {
        Frame();
        for (var i = 0; i < 4000 && Ui.Pieces.CheckList.Shown is [var first, ..] && (first.StartsWith('…') || !Fits.Walls.Ended); i++)
        {
            await Task.Delay(5);
            Frame();
        }

        Frame();
        Frame();
    }

    public void Picture(GraphicsDevice device, string name)
    {
        for (var i = 0; i < 4; i++)
            Frame();
        using var target = new OffscreenTarget(device, new VkExtent2D(_width, _height));
        using var renderer = new SceneRenderer(device, target.RenderPass, _host);
        using var panel = new UiRenderer(device, target.RenderPass);
        var (atlasWidth, atlasHeight, rgba) = Ui.FontAtlas();
        Ui.SetFontTexture(panel.CreateTexture(atlasWidth, atlasHeight, rgba));
        renderer.Update(_drawn, new Camera { ZUp = true }, (float)_width / _height);
        Frame();
        var pixels = target.Render((commandBuffer, framebuffer, extent) =>
            renderer.Record(commandBuffer, framebuffer, extent, _drawn, Camera, overlay => panel.Record(overlay, extent, _data, 0), Selection));
        var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
        Directory.CreateDirectory(folder);
        Png.Write(Path.Combine(folder, $"function-{_width}x{_height}-{name}.png"), (int)_width, (int)_height, pixels);
    }

    public void Dispose()
    {
        _owned.ForEach(one => one.Dispose());
        _host.Dispose();
    }
}
