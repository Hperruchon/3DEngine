using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Vulkan;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Values;
using Vortice.Vulkan;

namespace Client.App.Tests;

// ADR-0803 item 10 (row S4.1, TASK-1617): the question "does it hold" as a person asks it: the ring, the force, the place of the force, the face
// that holds the part, the answer. The part is a clip of 3 x 10 that stands on a foot of 12, with round corners of 2.
[Collection(DearImGui.Collection)]
public sealed class BendingToolTests
{
    private sealed class Port(Camera camera, uint width, uint height) : IWindowPort, IFileDialogs
    {
        public VkExtent2D Extent => new(width, height);

        public Camera Camera => camera;

        public IFileDialogs Dialogs => this;

        public bool Open(IReadOnlyList<(string Name, string Pattern)> filters, DialogPurpose purpose) => false;

        public bool Save(string filterName, string pattern, DialogPurpose purpose, string? location) => false;
    }

    // One body with its triangles, and no GPU.
    private sealed class Part(LiveBody body, Tessellation shape) : IWindowScene
    {
        public IReadOnlyList<LiveBody> LiveBodies => [body];

        public IEnumerable<PickBody> PickBodies => [new(body.Id, shape.Positions, shape.Indices, true)];

        public BodyPlacement Place { get; set; } = BodyPlacement.Identity;

        public BodyPlacement PlacementOf(Guid bodyId) => Place;

        public (double X, double Y, double Z)? Pivot(Guid bodyId) => null;

        public Guid? KeyOf(Guid bodyId) => null;

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? BoxOf(Guid bodyId)
        {
            double Of(int axis, Func<IEnumerable<double>, double> pick) => pick(shape.Positions.Where((_, i) => i % 3 == axis));
            return ((Of(0, Enumerable.Min), Of(1, Enumerable.Min), Of(2, Enumerable.Min)), (Of(0, Enumerable.Max), Of(1, Enumerable.Max), Of(2, Enumerable.Max)));
        }

        public ((double X, double Y, double Z) Min, (double X, double Y, double Z) Max)? Bounds => BoxOf(body.Id);

        public SheetPlacement.Box? SheetBox => null;
    }

    private sealed class Screen : IDisposable
    {
        private readonly LocalSessionHost _host = new(new ManifoldGeometryBackend());
        private readonly List<IDisposable> _owned = [];
        private readonly uint _width, _height;
        private readonly bool _phone;
        private WindowDispatch _dispatch = null!;
        private UiDrawData _data = UiDrawData.Empty;
        private ulong _time;
        private (OffscreenTarget Target, SceneRenderer Scene, UiRenderer Panel)? _painter;
        // The renderer puts the bodies in the first scene that it gets, so each picture draws the same scene.
        private readonly Scene _drawn = SessionScene.Create();

        private Screen(uint width, uint height, bool phone) => (_width, _height, _phone) = (width, height, phone);

        public Guid Clip { get; private set; }

        public Guid? Selection { get; set; }

        public Part Scene { get; private set; } = null!;

        public WindowUi Ui { get; private set; } = null!;

        public Camera Camera { get; } = new() { ZUp = true, YawDegrees = -65, PitchDegrees = 20, FarPlane = 20000f };

        public BendingChecks Bending => _dispatch.Bending;

        public AnswerCard.Answer Card => Bending.Card ?? throw new InvalidOperationException("No card.");

        public string Label => BendingTool.Label(Ui.Pieces.Texts);

        // Lean: the side that a finger pushes leans by this at the free end.
        public static async Task<Screen> Open(uint width, uint height, bool phone, double lean = 0)
        {
            var screen = new Screen(width, height, phone);
            var sketch = await screen.Made(new CreateSketchCommand { DatumId = Datums.XZ.Id }, "sketchId");
            Task<Guid> Point(double x, double y) => screen.Made(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
            (double X, double Y)[] corners = [(0, 0), (40, 0), (40, 12), (23, 12), (21, 14), (21, 46), (18 + lean, 46), (18, 14), (16, 12), (0, 12)];
            var points = new Guid[corners.Length];
            for (var i = 0; i < points.Length; i++)
                points[i] = await Point(corners[i].X, corners[i].Y);
            for (var i = 0; i < points.Length; i++)
            {
                var (from, to) = (points[i], points[(i + 1) % points.Length]);
                await (i is 3 or 7
                    ? screen.Made(new AddSketchArcCommand { SketchId = sketch, CenterPointId = await Point(i == 3 ? 23 : 16, 14), StartPointId = to, EndPointId = from }, "arcId")
                    : screen.Made(new AddSketchLineCommand { SketchId = sketch, StartPointId = from, EndPointId = to }, "lineId"));
            }

            screen.Clip = await screen.Made(new ExtrudeCommand { SketchId = sketch, Distance = 10 }, "bodyId");
            await screen.Send(new RenameBodyCommand { BodyId = screen.Clip, NewName = "Clip" });
            var shape = (await screen._host.Session.Query<Tessellation>(new GetTessellationQuery { BodyId = screen.Clip })).Result!;
            screen.Scene = new Part(new LiveBody(screen.Clip, "Extrude", "Clip", true), shape);
            screen.Selection = screen.Clip;
            screen.Start();
            return screen;
        }

        private void Start()
        {
            T Own<T>(T one) where T : IDisposable
            {
                _owned.Add(one);
                return one;
            }

            var session = _host.Session;
            Ui = Own(new WindowUi(string.Empty, Document.Millimetre, _phone));
            _dispatch = new WindowDispatch(new WindowParts(_host, Scene, new Port(Camera, _width, _height), Ui, new BodyActions(session), new MessageLine(), new StepTexts(),
                new TurnActions(session), Own(new SessionSketches(_host)), new SketchActions(session), Own(new SessionSheets(_host)), new SheetActions(session),
                new SheetCommandQueue(), Own(new SessionImages(_host, null)), new ImageActions(session, null)));
            Look(-65, 20);
        }

        public async Task<CommandResult> Send(Command command)
        {
            var result = await _host.Session.Apply(command with { CommandId = Guid.NewGuid() });
            Assert.True(result.Status == CommandStatus.Applied, result.Error?.Message);
            Changes++;
            return result;
        }

        public async Task<Guid> Made(Command command, string key)
            => (await Send(command)).Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

        public int Changes { get; private set; }

        public async Task Print(string? filling)
        {
            var pla = (await _host.Session.Query<LibraryInfo>(new GetLibraryQuery())).Result!.Sheets.Single(sheet => sheet.Key == "pla-basic");
            var known = (await _host.Session.Query<DataSheetsInfo>(new GetDataSheetsQuery())).Result!.Sheets;
            var sheet = known.Count > 0 ? known[0].Sheet.Id : await Made(new AddDataSheetCommand { Sheet = pla.Text }, "sheetId");
            await Send(new SetBodyMaterialCommand { BodyId = Clip, MaterialId = sheet, Filling = filling });
        }

        // The person turns the view.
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
            var selected = Selection is null ? null : Scene.LiveBodies[0];
            var box = SessionScreen.ScreenBox(Camera, _width, _height, Scene.BoxOf(Clip)!.Value)!.Value;
            Bending.Show(Ui.Pieces, _host.Session, Changes, selected, Scene.Place, Camera, _width, _height, box);
            _data = Ui.Frame(1f / 60f, new Vector2(_width, _height), Vector2.One, Scene.LiveBodies, Selection, new DocumentLine("clip.3de", null),
                ringCentre: new Vector2(box.X + box.Z, box.Y + box.W) / 2f, ringBody: Vector2.Distance(new(box.X, box.Y), new(box.Z, box.W)) / 2f);
            _dispatch.Apply(Ui.TakeActions(), Scene.LiveBodies);
        }

        public void Press(Vector4 box)
        {
            var at = new Vector2(box.X + box.Z, box.Y + box.W) / 2f;
            foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
                Frame(new PointerSample(_phone ? DeviceKind.Touch : DeviceKind.Mouse, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, phase, (_time += 50) * 1_000_000));
            Frame();
            Frame();
        }

        // The ring, a new number, and "Apply".
        public void AskFor(string force)
        {
            for (var i = 0; i < Ui.RingTools.Count && !Ui.RingLabels.Contains(Label); i++)
                TurnRing();
            Press(Ui.RingTarget(Label) ?? throw new InvalidOperationException("The ring has no tool."));
            Press(Ui.ItemRectangle(WindowUi.PadItem("Clear")) ?? throw new InvalidOperationException("No pad."));
            foreach (var sign in force)
                Press(Ui.ItemRectangle(WindowUi.PadItem(sign.ToString()))!.Value);
            Press(Ui.ItemRectangle(WindowUi.PadItem("Apply"))!.Value);
        }

        private void TurnRing()
        {
            var (ring, start) = (Ui.RingLayoutOfFrame!, Ui.RingTarget(Ui.RingLabels[1])!.Value);
            var from = new Vector2(start.X + start.Z, start.Y + start.W) / 2f;
            var angle = MathF.Atan2(from.Y - ring.Centre.Y, from.X - ring.Centre.X) - (ring.Segment + 0.04f);
            var to = ring.Centre + (new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Vector2.Distance(from, ring.Centre));
            foreach (var (at, phase) in new[] { (from, PointerPhase.Down), (Vector2.Lerp(from, to, 0.5f), PointerPhase.Move), (to, PointerPhase.Up) })
                Frame(new PointerSample(DeviceKind.Touch, 1, 0, at.X, at.Y, 1, PointerButtons.Left, KeyModifiers.None, phase, (_time += 50) * 1_000_000));
            Frame();
            Frame();
        }

        // A tap on a place of the part. The way of the drawing on XZ goes along -y.
        public bool Tap(double x, double y, double z)
        {
            var at = SketchOverlay.Segment(Camera, _width, _height, (x, y, z), (x, y, z))!.Value.A;
            var taken = _dispatch.TakeTap(new SelectIntent(at.X, at.Y), false);
            Frame();
            return taken;
        }

        public bool Escape()
        {
            var taken = _dispatch.TakeTap(new CancelIntent(ByKey: true), false);
            Frame();
            return taken;
        }

        // The frames until the calculation ends.
        public async Task Wait()
        {
            var running = Ui.Pieces.Texts.Get("strength.running");
            for (var i = 0; i < 400 && Card.Sentence == running; i++)
            {
                await Task.Delay(5);
                Frame();
            }
            Assert.NotEqual(running, Card.Sentence);
            Frame();
        }

        public void Picture(string name)
        {
            for (var i = 0; i < 4; i++)
                Frame();
            // One device for the pictures of a screen: a new one takes most of the time of a picture.
            if (_painter is null)
            {
                var device = new GraphicsDevice("Client.App.Tests", enableValidation: true, window: null, synchronizationValidation: true);
                var target = new OffscreenTarget(device, new VkExtent2D(_width, _height));
                _painter = (target, new SceneRenderer(device, target.RenderPass, _host), new UiRenderer(device, target.RenderPass));
                _owned.InsertRange(0, [_painter.Value.Panel, _painter.Value.Scene, target, device]);
                var (atlasWidth, atlasHeight, rgba) = Ui.FontAtlas();
                Ui.SetFontTexture(_painter.Value.Panel.CreateTexture(atlasWidth, atlasHeight, rgba));
            }

            var (picture, renderer, panel) = _painter.Value;
            // The renderer frames the first bodies for the camera that it gets, and the picture is of the camera of the window.
            renderer.Update(_drawn, new Camera { ZUp = true }, (float)_width / _height);
            Frame();
            var pixels = picture.Render((commandBuffer, framebuffer, extent) =>
                renderer.Record(commandBuffer, framebuffer, extent, _drawn, Camera, overlay => panel.Record(overlay, extent, _data, 0), Selection));
            // The outline of the selected part is orange. A picture with no part shows nothing of the question.
            var outline = Enumerable.Range(0, pixels.Length / 4).Count(i => pixels[4 * i] > 200 && pixels[(4 * i) + 1] is > 100 and < 180 && pixels[(4 * i) + 2] < 80);
            Assert.True(outline > 300, $"{name}: the picture has no part ({outline} pixels).");

            var folder = Environment.GetEnvironmentVariable("IMAGE_TEST_OUTPUT") is { Length: > 0 } output ? output : Path.Combine(AppContext.BaseDirectory, "pictures");
            Directory.CreateDirectory(folder);
            Png.Write(Path.Combine(folder, $"bending-{_width}x{_height}-{name}.png"), (int)_width, (int)_height, pixels);
        }

        public void Dispose()
        {
            _owned.ForEach(one => one.Dispose());
            _host.Dispose();
        }
    }

    private static readonly string Good = Verdicts.Token(Verdict.Good);

    public static readonly TheoryData<uint, uint, bool> Sizes = new() { { 1440, 900, false }, { 384, 823, true } };

    // The four gestures on the two devices: the force, the place of the force, a turn of the view, and the face under the foot.
    [Theory]
    [MemberData(nameof(Sizes))]
    public Task A_Person_Asks_If_The_Clip_Holds(uint width, uint height, bool phone) => Ask(width, height, phone, false);

    [VulkanImageFact]
    public async Task Each_Step_Has_Its_Picture()
    {
        await Ask(1440, 900, false, true);
        await Ask(384, 823, true, true);
    }

    private static async Task Ask(uint width, uint height, bool phone, bool pictures)
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        using var screen = await Screen.Open(width, height, phone);
        var number = 0;
        void Look(string state)
        {
            if (pictures)
                screen.Picture($"{++number}-{state}");
            var box = screen.Ui.Pieces.AnswerCard.Rectangle!.Value;
            Assert.True(box.X >= 0 && box.Y >= 0 && box.Z <= width && box.W <= height, $"{state}: the card {box} is outside the window.");
        }

        await screen.Print("full");
        screen.AskFor("1");
        Assert.Equal((screen.Clip, 1.0), (screen.Ui.Pieces.BendingTool.Body!.Value, screen.Ui.Pieces.BendingTool.ForceN));
        Assert.Contains("là où ça appuie", screen.Card.Sentence);
        Look("push");

        // The tap is beside the middle of the clip, as a finger does.
        Assert.True(screen.Tap(18, -6.5, 42));
        Assert.Contains("sous le pied", screen.Card.Sentence);
        Assert.Equal(1, screen.Ui.Pieces.BendingTool.Drawn);
        Look("held");

        screen.Look(-65, -35);
        Assert.True(screen.Tap(30, -5, 0));
        await screen.Wait();
        Assert.StartsWith("Bon. À 1 N", screen.Card.Sentence);
        Assert.Equal(2, screen.Ui.Pieces.BendingTool.Drawn);
        Assert.Contains("28 mm de long, 10 × 3 mm", screen.Card.Rows[1].Text);
        Assert.Equal(3, screen.Card.Rows.Count);
        screen.Look(-65, 20);
        Look("good");

        // Another force keeps the two places. The card says up to which force the clip holds.
        screen.AskFor("4");
        await screen.Wait();
        Assert.StartsWith("Ça dépend de la matière. À 4 N", screen.Card.Sentence);
        Assert.Contains(screen.Card.Rows, row => row.Text.StartsWith("Sûr jusqu’à 2,3 N", StringComparison.Ordinal));
        Look("depends");
        Assert.Equal(2, screen.Bending.Computed);

        // A change of the document asks again, and no old word stays.
        await screen.Print(null);
        screen.Frame();
        await screen.Wait();
        Assert.StartsWith("Ça dépend du remplissage", screen.Card.Sentence);
        Look("filling");
        await screen.Send(new SetBodyMaterialCommand { BodyId = screen.Clip });
        screen.Frame();
        await screen.Wait();
        Assert.Equal("Pas vérifié. Il manque la matière de Clip.", screen.Card.Sentence);
        Look("no-material");

        // A normal tap goes to the window again, and the button of the card ends the question.
        Assert.False(screen.Tap(18, -5, 42));
        if (screen.Ui.Pieces.AnswerCard.ItemRectangles.TryGetValue(AnswerCard.CloseButton, out var close))
            screen.Press(close);
        screen.Frame();
        Assert.Null(screen.Ui.Pieces.BendingTool.Body);
        Assert.Equal((null, 0), (screen.Ui.Pieces.AnswerCard.Body, screen.Ui.Pieces.BendingTool.Drawn));
    }

    [Fact]
    public async Task The_Question_Ends_With_Escape_With_Another_Selection_And_With_A_Move()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        using var screen = await Screen.Open(1440, 900, false);
        void Asked()
        {
            screen.Bending.Ask(screen.Clip, 2, screen.Scene.Place);
            screen.Frame();
            screen.Frame();
            Assert.Equal((screen.Clip, screen.Clip), (screen.Ui.Pieces.BendingTool.Body, screen.Ui.Pieces.AnswerCard.Body));
        }
        void Ended()
        {
            screen.Frame();
            Assert.Equal((null, null, null), (screen.Ui.Pieces.BendingTool.Body, screen.Ui.Pieces.AnswerCard.Body, screen.Bending.Card));
        }

        Asked();
        Assert.True(screen.Escape());
        Ended();
        Assert.False(screen.Escape());

        Asked();
        screen.Selection = null;
        Ended();

        screen.Selection = screen.Clip;
        Asked();
        Assert.True(screen.Tap(18, -5, 42));
        screen.Scene.Place = screen.Scene.Place with { Dx = 1 };
        Ended();

        // A tap beside the part gives no place, and a force of zero asks nothing.
        Asked();
        Assert.Equal(WindowTexts.Say("strength.other-part"), screen.Bending.Tap(null, _ => null));
        Assert.Contains("là où ça appuie", screen.Card.Sentence);
        screen.Bending.End();
        Ended();
        screen.AskFor("0");
        Ended();
    }

    // A face that cannot hold the part gives its reason, and the next tap gives another face. A side that leans takes a push straight across the bar.
    [Fact]
    public async Task A_Wrong_Face_Is_Touched_Again()
    {
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        using var screen = await Screen.Open(1440, 900, false, lean: 0.8);
        await screen.Print("full");
        screen.Bending.Ask(screen.Clip, 0.5, screen.Scene.Place);
        screen.Frame();
        Assert.True(screen.Tap(18.7, -5, 42));
        Assert.True(screen.Tap(8, -5, 12));
        await screen.Wait();
        Assert.StartsWith("Pas vérifié. Cette face ne tient pas toute la partie mince.", screen.Card.Sentence);

        screen.Look(-65, -35);
        Assert.True(screen.Tap(30, -5, 0));
        await screen.Wait();
        Assert.StartsWith("Ça dépend des coins à son pied. Arrondis-les tous à la même hauteur, avec un rayon de 1,63 à 2,87 mm.", screen.Card.Sentence);
        Assert.Equal(2, screen.Bending.Computed);
        Assert.False(screen.Tap(30, -5, 0));
    }

    // Each reason of the query has its own sentence in the two languages, and no number of a card is better than the answer.
    [Fact]
    public void Each_Reason_Has_Its_Sentence_And_Each_Number_Goes_To_The_Safe_Side()
    {
        var other = new[] { BendingWords.TooComplex, Design.Mechanics.Bars.HeldBar.TooLarge };
        Assert.All(BendingWords.Reasons.Except(other), reason => Assert.NotEqual("strength.why-other", BendingCard.Why(reason)));
        Assert.All(other, reason => Assert.Equal("strength.why-other", BendingCard.Why(reason)));

        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("fr");
        var texts = WindowTexts.Of(CultureInfo.CurrentUICulture);
        AnswerCard.Answer Of(BendingInfo info) => BendingCard.Of(new LiveBody(info.BodyId, "Box", "Clip", true), true, true, 3, new(string.Empty, 0, info, [], null, 0), texts);
        var known = new BendingInfo(Guid.NewGuid(), Good, null, [], null, 0.1212, 0.1287, 0.001, 0.0037811, 0.0046599, 3, 1.625, 2.875, null, []);
        var card = Of(known);
        Assert.Equal("Bon. À 3 N, elle plie sans s’abîmer\u00A0: 0,379\u00A0% pour 0,465\u00A0% au plus.", card.Sentence);
        Assert.Equal("Plie de 0,12 à 0,13 mm, pour une charge courte.", card.Rows[0].Text);
        Assert.All(card.Rows, row => Assert.False(row.Fails));

        foreach (var (force, text) in new[] { (1.8999, "1,8"), (0.02399, "0,023"), (2.0, "2"), (0.5, "0,5") })
            Assert.Contains($"Sûr jusqu’à {text} N, pour une charge courte.", Of(known with { Verdict = Verdicts.Token(Verdict.Refused), GoodForce = force }).Rows.Select(row => row.Text));
        var corner = known with { Verdict = Verdicts.Token(Verdict.Depends), Decides = Design.Mechanics.Bars.HeldBar.Corner };
        Assert.Equal("Ça dépend des coins à son pied. Arrondis-les tous à la même hauteur, avec un rayon de 1,63 à 2,87 mm.", Of(corner).Sentence);
        Assert.Equal("Ça dépend des coins à son pied, et elle est trop fine pour un bon arrondi.", Of(corner with { CornerFrom = null, CornerTo = null }).Sentence);
        var refused = Of(known with { Verdict = Verdicts.Token(Verdict.Refused) });
        Assert.Equal("Refusé. À 3 N, elle casse.", refused.Sentence);
        Assert.True(refused.Rows[0].Fails);
        Assert.Equal("Pas vérifié. Cette partie est courbe.", Of(known with { Verdict = Verdicts.Token(Verdict.NotVerified), Reasons = [BendingWords.Curved, "other"] }).Sentence);
        Assert.Equal("Pas vérifié. Le calcul s’est arrêté. Rien n’a changé dans ton dessin.",
            BendingCard.Of(new LiveBody(known.BodyId, "Box", "Clip", true), true, true, 3, new(string.Empty, 0, null, [], new ErrorDetail(Design.Core.DiagnosticCodes.RunFailed, string.Empty), 0), texts).Sentence);
    }
}
