using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Design.Contracts.Geometry;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0601 (row B2.3, TASK-1202): the answer card, with the answer "Status" of a board between two sides. A slider places the board, and a
// planar joint fails by 3 mm. Each test runs the frames of the window and the real dispatch, and it presses as a person does.
[Collection(DearImGui.Collection)]
public sealed class AnswerCardTests
{
    private sealed class Port(Camera camera, uint width, uint height) : IWindowPort, IFileDialogs
    {
        public VkExtent2D Extent => new(width, height);

        public Camera Camera => camera;

        public IFileDialogs Dialogs => this;

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => false;

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => false;
    }

    // The bodies of the document with their boxes, and no GPU.
    private sealed class Bodies(IReadOnlyList<LiveBody> live, IReadOnlyDictionary<Guid, Aabb> boxes) : IWindowScene
    {
        public IReadOnlyList<LiveBody> LiveBodies => live;

        public IEnumerable<PickBody> PickBodies => [];

        public BodyPlacement PlacementOf(Guid bodyId) => BodyPlacement.Identity;

        public (double X, double Y, double Z)? Pivot(Guid bodyId) => null;

        public Guid? KeyOf(Guid bodyId) => null;

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId)
            => boxes[bodyId] is var box ? ((box.MinX, box.MinY, box.MinZ), (box.MaxX, box.MaxY, box.MaxZ)) : null;

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds
            => ((boxes.Values.Min(box => box.MinX), boxes.Values.Min(box => box.MinY), boxes.Values.Min(box => box.MinZ)),
                (boxes.Values.Max(box => box.MaxX), boxes.Values.Max(box => box.MaxY), boxes.Values.Max(box => box.MaxZ)));

        public SheetPlacement.Box? SheetBox => null;
    }

    // The document, the settings of the device, and one window. Restart closes the window and opens a new one, as a new start does.
    private sealed class Screen : IDisposable
    {
        private readonly LocalSessionHost _host = new(new ManifoldGeometryBackend());
        private readonly List<IDisposable> _owned = [];
        private readonly string _file = Path.Combine(Path.GetTempPath(), $"3de-card-{Guid.NewGuid():N}", DeviceSettings.FileName);
        private readonly bool _phone;
        private Bodies _bodies = null!;
        private WindowDispatch _dispatch = null!;
        private IReadOnlyList<JointRecord> _joints = [];
        private FreeMotionsInfo? _motions;
        private UiDrawData _data = UiDrawData.Empty;
        private Guid _board;
        private ulong _time;

        private Screen(uint width, uint height, bool phone) => (Width, Height, _phone) = (width, height, phone);

        public uint Width { get; set; }

        public uint Height { get; }

        public WindowUi Ui { get; private set; } = null!;

        public AnswerCard Card => Ui.Pieces.AnswerCard;

        public Camera Camera { get; private set; } = null!;

        public DeviceSettings Device => new(_file);

        public Vector4 Box => Card.Rectangle ?? throw new InvalidOperationException("No card.");

        public Vector4 Part => SessionScreen.ScreenBox(Camera, Width, Height, _bodies.BoxOf(_board)!.Value)!.Value;

        public bool Folded => Box.W - Box.Y <= 48f;

        public bool HidesPart => Box.X < Part.Z && Part.X < Box.Z && Box.Y < Part.W && Part.Y < Box.W;

        public static async Task<Screen> Open(uint width, uint height, bool phone, string language = "en")
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            var screen = new Screen(width, height, phone);
            var session = screen._host.Session;
            async Task<CommandResult> Send(Command command)
            {
                var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
                Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
                return result;
            }

            async Task<Guid> Box(string name, double sx, double sy, double sz, double x)
            {
                var id = Output(await Send(new CreateBoxCommand { SizeX = sx, SizeY = sy, SizeZ = sz }), "bodyId");
                await Send(new PlaceBodyCommand { BodyId = id, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = x, Dy = 0, Dz = 0 });
                await Send(new RenameBodyCommand { BodyId = id, NewName = name });
                return id;
            }

            var french = language == "fr";
            var left = await Box(french ? "Côté gauche" : "Left side", 2, 40, 60, -16);
            var right = await Box(french ? "Côté droit" : "Right side", 2, 40, 60, 16);
            var board = screen._board = await Box(french ? "Planche" : "Board", 30, 20, 2, 0);
            var slider = Output(await Send(new AddJointCommand
            {
                Kind = JointRecord.Slider, ParentBodyId = left, ParentFeatureId = left, ParentElement = "+x",
                ChildBodyId = board, ChildFeatureId = board, ChildElement = "-x", Distance = 0, LowerDistance = 0, UpperDistance = 5,
            }), "jointId");
            await Send(new AddJointCommand
            {
                Kind = JointRecord.Planar, ParentBodyId = right, ParentFeatureId = right, ParentElement = "-x",
                ChildBodyId = board, ChildFeatureId = board, ChildElement = "+x",
            });
            await Send(new SetJointValueCommand { JointId = slider, Distance = 3 });
            (screen._joints, screen._motions) = await session.Read((document, _) => ((IReadOnlyList<JointRecord>)document.Joints.ToList(), GetFreeMotionsQueryHandler.Of(document)));
            var boxes = new Dictionary<Guid, Aabb>();
            foreach (var id in new[] { left, right, board })
                boxes[id] = (Aabb)(await session.Query<object>(new GetBoundingBoxQuery { BodyId = id })).Result!;
            var names = await session.Read((document, _) => document.Bodies.Select(body => new LiveBody(body.Handle.Id, "Box", body.Name, true)).ToList());
            screen._bodies = new Bodies(names, boxes);
            screen.Restart();
            return screen;
        }

        private static Guid Output(CommandResult result, string key)
            => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

        public void Reopen()
        {
            Card.Toggle(_board);
            Frame();
            Card.Toggle(_board);
            for (var i = 0; i < 4; i++)
                Frame();
        }

        // A new window on the same document, with the settings that the device kept.
        public void Restart()
        {
            _owned.ForEach(one => one.Dispose());
            _owned.Clear();
            T Own<T>(T one) where T : IDisposable
            {
                _owned.Add(one);
                return one;
            }

            var session = _host.Session;
            Camera = new Camera { ZUp = true, YawDegrees = -60, PitchDegrees = 25, FarPlane = 20000f };
            Ui = Own(new WindowUi(string.Empty, Document.Millimetre, _phone));
            Card.Restore(Device.AnswerCard);
            _dispatch = new WindowDispatch(new WindowParts(_host, _bodies, new Port(Camera, Width, Height), Ui, new BodyActions(session), new MessageLine(), new StepTexts(),
                new TurnActions(session), Own(new SessionSketches(_host)), new SketchActions(session), Own(new SessionSheets(_host)), new SheetActions(session),
                new SheetCommandQueue(), Own(new SessionImages(_host, null)), new ImageActions(session, null), Device: Device));
            for (var i = 0; i < 3; i++)
                Frame();
            _dispatch.FrameBodies();
            Frame();
            Card.Toggle(_board);
            for (var i = 0; i < 4; i++)
                Frame();
        }

        public void Frame(params InputSample[] samples)
        {
            Ui.Route(samples);
            if (Card.Body is { } body)
                Card.Show(ConstraintCard.Of(body, _joints, _bodies.LiveBodies, _motions, Document.Millimetre, Ui.Pieces.Texts), Part);
            var slider = _joints[0];
            Ui.ShowJoint(new JointShown(_board, slider.Id, slider.Kind, slider.Value));
            var part = Part;
            _data = Ui.Frame(1f / 60f, new Vector2(Width, Height), Vector2.One, _bodies.LiveBodies, _board, new DocumentLine("shelf.3de", null),
                ringCentre: new Vector2(part.X + part.Z, part.Y + part.W) / 2f, ringBody: Vector2.Distance(new(part.X, part.Y), new(part.Z, part.W)) / 2f);
            _dispatch.Apply(Ui.TakeActions(), _bodies.LiveBodies);
        }

        private PointerSample Pointer(Vector2 at, PointerPhase phase)
            => new(_phone ? DeviceKind.Touch : DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, phase, (_time += 50) * 1_000_000);

        public Vector2 Middle(string item)
        {
            var box = Card.ItemRectangles[item];
            return new Vector2(box.X + box.Z, box.Y + box.W) / 2f;
        }

        // A drag of the bar by a way. The last frames let the host frame the part again.
        public void Drag(Vector2 way, bool release = true)
        {
            var from = Middle(AnswerCard.Bar);
            Frame(Pointer(from, PointerPhase.Down));
            for (var i = 1; i <= 4; i++)
                Frame(Pointer(from + (way * i / 4f), PointerPhase.Move));
            if (release)
                Release(from + way);
        }

        public void Release(Vector2 at)
        {
            Frame(Pointer(at, PointerPhase.Up));
            for (var i = 0; i < 4; i++)
                Frame();
        }

        public void Press(string item)
        {
            var at = Middle(item);
            Frame(Pointer(at, PointerPhase.Down));
            Release(at);
        }

        public void Choose(AnswerPlace place)
        {
            Press(AnswerCard.PlaceButton);
            Press(AnswerCard.PlaceItem(place));
        }

        public void Picture(string name)
        {
            byte[] pixels;
            using (var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true))
            {
                using var target = new OffscreenTarget(device, new VkExtent2D(Width, Height));
                using var renderer = new SceneRenderer(device, target.RenderPass, _host);
                using var panel = new UiRenderer(device, target.RenderPass);
                var (atlasWidth, atlasHeight, rgba) = Ui.FontAtlas();
                Ui.SetFontTexture(panel.CreateTexture(atlasWidth, atlasHeight, rgba));
                var scene = SessionScene.Create();
                // The renderer frames the first bodies for the camera that it gets, and the picture is of the camera of the window.
                renderer.Update(scene, new Camera { ZUp = true }, (float)Width / Height);
                Frame();
                pixels = target.Render((commandBuffer, framebuffer, extent) =>
                    renderer.Record(commandBuffer, framebuffer, extent, scene, Camera, overlay => panel.Record(overlay, extent, _data, 0), _board));
            }

            var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
            Directory.CreateDirectory(folder);
            Png.Write(Path.Combine(folder, name + ".png"), (int)Width, (int)Height, pixels);
        }

        public void Dispose()
        {
            _owned.ForEach(one => one.Dispose());
            _host.Dispose();
            if (Path.GetDirectoryName(_file) is { } folder && Directory.Exists(folder))
                Directory.Delete(folder, true);
        }
    }

    public static readonly TheoryData<uint, uint, bool> Sizes = new() { { 1440, 900, false }, { 384, 823, true }, { 823, 384, true }, { 360, 640, true } };

    // The pictures of each place on each size. In each one the card is inside the window and it does not hide its part.
    [VulkanImageFact]
    public async Task Each_Place_Has_Its_Picture()
    {
        await Places(1440, 900, false, true);
        await Places(384, 823, true, true);
        await Places(823, 384, true, true);
        await Places(360, 640, true, true);
    }

    [Theory]
    [MemberData(nameof(Sizes))]
    public Task The_Card_Never_Hides_Its_Part(uint width, uint height, bool phone) => Places(width, height, phone, false);

    private static async Task Places(uint width, uint height, bool phone, bool pictures)
    {
        using var screen = await Screen.Open(width, height, phone, "fr");
        void Look(string state)
        {
            if (pictures)
                screen.Picture($"answer-card-{width}x{height}-{state}");
            var box = screen.Box;
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, $"{state}: the card {box} is outside the window.");
            Assert.False(screen.HidesPart, $"{state}: the card {box} hides the part {screen.Part}.");
        }

        Look("open");
        if (screen.Folded)
        {
            screen.Press(AnswerCard.FoldButton);
            Look("unfolded");
        }

        screen.Press(AnswerCard.PlaceButton);
        Look("menu");
        screen.Press(AnswerCard.PlaceButton);
        foreach (var place in new[] { AnswerPlace.Right, AnswerPlace.Bottom, AnswerPlace.Near })
        {
            screen.Press(AnswerCard.PlaceButton);
            var offered = screen.Card.ItemRectangles.ContainsKey(AnswerCard.PlaceItem(place));
            screen.Press(AnswerCard.PlaceButton);
            if (!offered)
                continue;
            screen.Choose(place);
            Look(place.ToString().ToLowerInvariant());
        }

        screen.Press(AnswerCard.FoldButton);
        Look("folded");
    }

    // screens.md 5.2: a target of the card has 48 for a finger, and 30 for a mouse.
    [Theory]
    [MemberData(nameof(Sizes))]
    public async Task Each_Target_Has_The_Size_Of_The_Device(uint width, uint height, bool phone)
    {
        using var screen = await Screen.Open(width, height, phone);
        screen.Press(AnswerCard.PlaceButton);
        var least = phone ? 48f : 30f;
        Assert.All(screen.Card.ItemRectangles.Where(item => item.Key != AnswerCard.Bar),
            item => Assert.True(item.Value.Z - item.Value.X >= least && item.Value.W - item.Value.Y >= least, $"{item.Key} is {item.Value}."));
    }

    [Fact]
    public async Task A_Drag_Of_The_Bar_Moves_The_Card()
    {
        using var screen = await Screen.Open(1440, 900, false);
        var before = screen.Box;
        var way = new Vector2(-60f, 40f);
        screen.Drag(way);

        Assert.Equal(new Vector2(before.X, before.Y) + way, new Vector2(screen.Box.X, screen.Box.Y));
        Assert.Equal(AnswerPlace.Near, screen.Card.Place);
        Assert.Null(screen.Card.DockTarget);
    }

    [Theory]
    [InlineData(1440, 900, false, true)]
    [InlineData(1440, 900, false, false)]
    [InlineData(384, 823, true, false)]
    [InlineData(823, 384, true, true)]
    public async Task A_Release_At_An_Edge_Docks_The_Card_And_A_Drag_Frees_It(uint width, uint height, bool phone, bool right)
    {
        var place = right ? AnswerPlace.Right : AnswerPlace.Bottom;
        using var screen = await Screen.Open(width, height, phone);
        screen.Choose(AnswerPlace.Near);
        var bar = screen.Middle(AnswerCard.Bar);
        var edge = place == AnswerPlace.Right ? new Vector2(width - 10f, bar.Y) : new Vector2(bar.X, height - 20f);
        screen.Drag(edge - bar, release: false);
        Assert.Equal(place, screen.Card.DockTarget);
        screen.Release(edge);

        Assert.Equal(place, screen.Card.Place);
        Assert.True(place == AnswerPlace.Right ? screen.Box.Z == width : screen.Box is { X: 0 } box && box.Z == width, $"The card {screen.Box} is not at its edge.");
        Assert.False(screen.HidesPart);

        // Less than 24 units keep the dock, and more free the card.
        var away = place == AnswerPlace.Right ? new Vector2(-1f, 0f) : new Vector2(0f, -1f);
        screen.Drag(away * 20f);
        Assert.Equal(place, screen.Card.Place);
        Assert.Equal(place, screen.Device.AnswerCard.Place);
        screen.Drag(away * 200f);
        Assert.Equal(AnswerPlace.Near, screen.Card.Place);
        Assert.Equal(AnswerPlace.Near, screen.Device.AnswerCard.Place);
    }

    [Fact]
    public async Task The_Place_And_The_Fold_Stay_After_A_Restart()
    {
        using var screen = await Screen.Open(1440, 900, false);
        Assert.Equal((AnswerPlace.Near, false), (screen.Card.Place, screen.Folded));
        screen.Choose(AnswerPlace.Right);
        screen.Press(AnswerCard.FoldButton);
        screen.Restart();

        Assert.Equal((AnswerPlace.Right, true), (screen.Card.Place, screen.Folded));
        Assert.Equal(1440f, screen.Box.Z);
        screen.Press(AnswerCard.FoldButton);
        screen.Choose(AnswerPlace.Bottom);
        screen.Restart();
        Assert.Equal((AnswerPlace.Bottom, false), (screen.Card.Place, screen.Folded));
    }

    // screens.md 5.3, items 5 and 6: a turn that puts the part under the card moves the card, and a card that the person moved stays for the
    // next answer only when it does not hide its part. A new size of the window keeps it too.
    [Fact]
    public async Task The_Card_Goes_Away_From_Its_Part_Unless_The_Person_Put_It_There()
    {
        using var screen = await Screen.Open(1440, 900, false);
        var middle = new Vector2(screen.Box.X + screen.Box.Z, screen.Box.Y + screen.Box.W) / 2f;
        var part = new Vector2(screen.Part.X + screen.Part.Z, screen.Part.Y + screen.Part.W) / 2f;
        screen.Camera.Pan(middle.X - part.X, middle.Y - part.Y, screen.Height);
        Assert.True(screen.HidesPart);
        screen.Frame();
        Assert.False(screen.HidesPart);

        part = new Vector2(screen.Part.X + screen.Part.Z, screen.Part.Y + screen.Part.W) / 2f;
        screen.Drag(part - screen.Middle(AnswerCard.Bar));
        Assert.True(screen.HidesPart);
        var held = screen.Box;
        screen.Width -= 10;
        screen.Frame();
        Assert.Equal(held, screen.Box);
        screen.Reopen();
        Assert.False(screen.HidesPart);

        screen.Drag(new Vector2(20f, 300f));
        held = screen.Box;
        screen.Reopen();
        Assert.Equal(held, screen.Box);
    }

    // ADR-0601 item 3: a zoom of the person stays, also when the card docks because no place is left near the part.
    [Fact]
    public async Task A_Zoom_Of_The_Person_Stays_When_The_Card_Docks()
    {
        using var screen = await Screen.Open(1440, 900, false);
        screen.Choose(AnswerPlace.Near);
        Assert.Equal(AnswerPlace.Near, screen.Card.Place);
        screen.Camera.Orbit(0, 60);
        screen.Camera.Zoom(0.2);
        var distance = screen.Camera.Distance;
        for (var i = 0; i < 4; i++)
            screen.Frame();
        Assert.NotEqual(AnswerPlace.Near, screen.Card.Place);
        Assert.Equal(distance, screen.Camera.Distance);
    }

    // screens.md 5.2: at 360 x 640 the card starts folded, also with a kept place, and it is open after a press.
    [Fact]
    public async Task On_A_Small_Phone_Each_Answer_Starts_Folded()
    {
        using var screen = await Screen.Open(360, 640, true);
        Assert.Equal((AnswerPlace.Bottom, true), (screen.Card.Place, screen.Folded));
        screen.Press(AnswerCard.FoldButton);
        Assert.False(screen.Folded);
        screen.Choose(AnswerPlace.Bottom);
        Assert.False(screen.Folded);
        screen.Restart();
        Assert.True(screen.Folded);
    }

    // A file that a person or another version wrote stops nothing, and an unknown field stays.
    [Fact]
    public void A_File_Of_Settings_With_Another_Content_Gives_The_First_Place()
    {
        var folder = Directory.CreateTempSubdirectory("3de-settings-");
        try
        {
            var file = Path.Combine(folder.FullName, DeviceSettings.FileName);
            foreach (var text in new[] { "", "[1]", "{\"answerCard\":3}", "{\"answerCard\":{\"place\":\"Left\"}}", "{\"answerCard\":{\"place\":4}}", "{\"answerCard\":{\"place\":\"7\"}}", "{\"a\":1,\"a\":2}" })
            {
                File.WriteAllText(file, text);
                Assert.Equal((AnswerPlace.Near, false), new DeviceSettings(file).AnswerCard);
            }

            File.WriteAllText(file, "{\"later\":1}");
            new DeviceSettings(file).AnswerCard = (AnswerPlace.Bottom, true);
            Assert.Equal((AnswerPlace.Bottom, true), new DeviceSettings(file).AnswerCard);
            Assert.Contains("\"later\":1", File.ReadAllText(file));

            // A file that another program holds keeps its fields.
            using (new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.None))
                new DeviceSettings(file).AnswerCard = (AnswerPlace.Right, false);
            Assert.Contains("\"later\":1", File.ReadAllText(file));
        }
        finally
        {
            folder.Delete(true);
        }
    }

    // ADR-0240 item 5: "Status" is on the ring and in the command line of a body that a joint holds only. It opens and closes the card, the
    // button of the card closes it, and a change of the selection closes it too.
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(390, 844)]
    public void Status_Opens_And_Closes_The_Card_Of_A_Held_Body(int width, int height)
    {
        LiveBody held = new(Guid.NewGuid(), "Box", "Arm", true), other = new(Guid.NewGuid(), "Box", "Base", true);
        IReadOnlyList<LiveBody> bodies = [other, held];
        using var ui = new WindowUi(string.Empty, Document.Millimetre);
        var card = ui.Pieces.AnswerCard;
        var status = ConstraintCard.Label(ui.Pieces.Texts);
        void Step(Guid selection, params InputSample[] samples)
        {
            ui.Route(samples);
            card.Show(new AnswerCard.Answer("Arm", "One move.", [new("Slider", false)]), new Vector4((width / 2f) - 60f, (height / 2f) - 60f, (width / 2f) + 60f, (height / 2f) + 60f));
            ui.Frame(1f / 60f, new Vector2(width, height), Vector2.One, bodies, selection, new DocumentLine("lamp.3de", null), ringCentre: new Vector2(width, height) / 2f, ringBody: 80f);
        }

        void Press(Vector4 box)
        {
            var at = new Vector2(box.X + box.Z, box.Y + box.W) / 2f;
            Step(held.Id, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Down, 0));
            Step(held.Id, new PointerSample(DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, PointerPhase.Up, 50_000_000));
            Step(held.Id);
            Step(held.Id);
        }

        Step(held.Id);
        Assert.DoesNotContain(status, ui.RingLabels);
        ui.ShowJoint(new JointShown(held.Id, Guid.NewGuid(), JointRecord.Slider, JointValue.None));
        for (var i = 0; i < 3; i++)
            Step(held.Id);
        Assert.Contains(status, ui.RingLabels);
        Vector4 OnRing() => ui.ItemRectangle(WindowUi.RingTextItem(status)) ?? throw new InvalidOperationException("No Status on the ring.");
        Press(OnRing());
        Assert.Equal(held.Id, card.Body);
        Assert.NotNull(ui.ItemRectangle(nameof(AnswerCard)));
        var (tool, box) = (OnRing(), card.Rectangle!.Value);
        Assert.False(box.X < tool.Z && tool.X < box.Z && box.Y < tool.W && tool.Y < box.W, $"The card {box} covers Status {tool}.");
        Press(tool);
        Assert.Null(card.Body);

        ui.Commands(bodies, held.Id).Single(command => command.Name == status).Run();
        Step(held.Id);
        Assert.Equal(held.Id, card.Body);
        Press(card.ItemRectangles[AnswerCard.CloseButton]);
        Assert.Null(card.Body);
        Press(OnRing());
        Step(other.Id);
        Assert.Null(card.Body);
    }
}
