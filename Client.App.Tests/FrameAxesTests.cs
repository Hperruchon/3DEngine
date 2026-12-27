using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Desktop;
using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Client.App.Tests;

// Row B2.17 (TASK-0684): the axes X, Y, Z of the corner, the place of the touched thing and the origin that the person chooses, on the
// box of the mock-up: its top at 36, and the top of its lid 2 mm lower.
[Collection(DearImGui.Collection)]
public sealed class FrameAxesTests : IDisposable
{
    private static readonly Vector2 Wide = new(1440, 900), Phone = new(384, 823);

    private readonly string _folder = Directory.CreateTempSubdirectory("3de-axes-").FullName;
    private readonly LocalSessionHost _host;
    private readonly Guid _box, _lid;

    public FrameAxesTests()
    {
        _host = new LocalSessionHost(new ManifoldGeometryBackend(), unsaved: Path.Combine(_folder, "kept"));
        _box = Create(60, 40, 36);
        _lid = Create(56, 36, 2);
        Place(_box, 1, 0, 0, 18);
        Place(_lid, 1, 0, 0, 33);
    }

    public void Dispose()
    {
        _host.Dispose();
        Directory.Delete(_folder, recursive: true);
    }

    [Fact]
    public void The_Top_Of_The_Box_Is_At_36_And_The_Lid_Is_2_Under_An_Origin_On_This_Top()
    {
        using var window = new Window(this, Wide);
        window.Touch(_box, 0, 0, 1);
        Assert.Equal((0, 0, 36), window.Axes.Reading);
        Assert.Equal(("X 0   Y 0   Z 36 mm", WindowTexts.Say("axes.from-project")), window.Axes.Said);

        window.Choose(FrameAxes.FaceItem);
        Assert.Equal((0, 0, 0), window.Axes.Reading);
        window.Touch(_lid, 0, 0, 1);
        Assert.Equal((0, 0, -2), window.Axes.Reading);
        Assert.Equal(("X 0   Y 0   Z -2 mm", WindowTexts.Say("axes.from", "Box")), window.Axes.Said);

        window.Choose(FrameAxes.ProjectItem);
        Assert.Equal((0, 0, 34), window.Axes.Reading);
        window.Nothing();
        Assert.Equal((null, WindowTexts.Say("axes.project")), window.Axes.Said);
    }

    // The menu sends nothing to the project, and its file keeps each byte.
    [Fact]
    public void An_Origin_That_Moves_Changes_No_Byte_Of_The_Project()
    {
        var before = Saved("before.3de");
        using var window = new Window(this, Phone);
        window.Touch(_box, 1, 0, 0);
        Assert.Empty(window.Choose(FrameAxes.FaceItem));
        Assert.Empty(window.Choose(FrameAxes.ShowItem));
        Assert.Equal((0, 0, 0), window.Axes.Reading);

        Assert.Equal(before, Saved("after.3de"));
    }

    private byte[] Saved(string name)
    {
        var path = Path.Combine(_folder, name);
        Assert.Null(_host.Session.SaveAs(path, []).GetAwaiter().GetResult());
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var copy = new MemoryStream();
        stream.CopyTo(copy);
        return copy.ToArray();
    }

    private Guid Create(double x, double y, double z)
    {
        var made = _host.Session.Apply(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }).GetAwaiter().GetResult();
        Assert.True(made.Outputs.TryGet<Guid>("bodyId", out var body), made.Error?.Message);
        return body;
    }

    private void Place(Guid body, double w, double dx, double dy, double dz, double x = 0, double z = 0)
        => Assert.Null(_host.Session.Apply(new PlaceBodyCommand { BodyId = body, Qw = w, Qx = x, Qy = 0, Qz = z, Dx = dx, Dy = dy, Dz = dz }).GetAwaiter().GetResult().Error);

    private T Ask<T>(Query query) where T : class => _host.Session.Query<T>(query).GetAwaiter().GetResult().Result ?? throw new InvalidOperationException(query.Name);

    private sealed class Window(FrameAxesTests of, Vector2 display) : IDisposable
    {
        private Guid? _held;
        private DatumReference? _face;

        public AppWindow Ui { get; } = new(Document.Millimetre, phone: display.X < 500);

        public FrameAxes Axes => Ui.Pieces.FrameAxes;

        public Camera Camera { get; } = new() { ZUp = true, YawDegrees = 30, PitchDegrees = 25, Distance = 160, Target = (0, 0, 18) };

        public bool Sizes { get; init; }

        public Vector4? Part { get; init; }

        public int Corner { get; set; }

        public void Touch(Guid body, double x, double y, double z)
        {
            var face = of.Ask<FacesInfo>(new GetFacesQuery { BodyId = body }).Faces.Single(entry => entry.Normal is { } n && (n.X * x) + (n.Y * y) + (n.Z * z) > 0.999);
            (_held, _face) = (body, face.Reference);
            Step();
        }

        public void Hold(Guid body)
        {
            (_held, _face) = (body, null);
            Step();
        }

        public void Nothing()
        {
            (_held, _face) = (null, null);
            Step();
        }

        public Window Step(params InputSample[] samples)
        {
            Ui.Route(samples);
            var bodies = of.Ask<BodiesInfo>(new GetBodiesQuery()).Bodies;
            BodyPlacement At(Guid id) => bodies.First(body => body.BodyId == id).Placement ?? BodyPlacement.Identity;
            FacesInfo? Faces(Guid id) => bodies.Any(body => body.BodyId == id) ? of.Ask<FacesInfo>(new GetFacesQuery { BodyId = id }) : null;
            IReadOnlyList<LiveBody> live = [.. bodies.Select(body => new LiveBody(body.BodyId, "Box", body.BodyId == of._box ? "Box" : "Lid", true))];
            DatumPoint? middle = null;
            if (_held is { } held && Faces(held) is { } all)
            {
                var ends = all.Edges.SelectMany(edge => edge.Segments).SelectMany(line => new[] { line.Start, line.End }).ToList();
                middle = new(Mid(ends, p => p.X), Mid(ends, p => p.Y), Mid(ends, p => p.Z));
            }

            Axes.Follow(new(Camera, display, "mm", live, 60, Faces, At, _held, _held is { } body ? Faces(body)?.Faces.FirstOrDefault(entry => entry.Reference == _face) : null, null, middle, Part));
            var box = ((-30.0, -20.0, 0.0), (30.0, 20.0, 36.0));
            // A label on each corner of the free part, one after the other, over the low place and the high place of the axes.
            var near = Corner switch { 0 or 3 => new Vector2(70, display.Y - 200), 1 => new Vector2(70, 130), _ => new Vector2(display.X - 80, display.Y / 2) };
            IReadOnlyList<EdgeValues.Value>? values = !Sizes ? null
                : [new("d", "60 mm", near, 60, of._box, null, null, "Width"), new("e", "36 mm", near + new Vector2(0, 60), 36, of._box, null, null, "Height"),
                    .. Corner != 3 ? [] : new[] { 110, 165, 220 }.Select(y => new EdgeValues.Value($"f{y}", "20 mm", new(70, y), 20, of._box, null, null, "Width"))];
            Ui.Frame(1f / 60f, display, Vector2.One, live, _held, null,
                dimensions: Sizes ? DimensionOverlay.Of(box, box, Camera, display.X, display.Y, "mm", false, null) : null, values: values);
            return this;
        }

        public IReadOnlyList<WindowAction> Press(string item)
        {
            var place = Ui.ItemRectangle(item) ?? throw new InvalidOperationException($"No item {item}.");
            Ui.TakeActions();
            foreach (var phase in new[] { PointerPhase.Down, PointerPhase.Up })
                Step(new PointerSample(DeviceKind.Mouse, 1, 0, (place.X + place.Z) / 2, (place.Y + place.W) / 2, 1, PointerButtons.Left, KeyModifiers.None, phase, 0));
            Step().Step();
            return Ui.TakeActions();
        }

        public IReadOnlyList<WindowAction> Choose(string item) => [.. Press(FrameAxes.NumbersItem), .. Press(item)];

        public void Dispose() => Ui.Dispose();

        private static double Mid(List<DatumPoint> ends, Func<DatumPoint, double> of) => (ends.Min(of) + ends.Max(of)) / 2;
    }
}
