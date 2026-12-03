using Engine.Api.Http;
using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Core;
using Engine.Core.Assets;
using Engine.Core.Commands;
using Engine.Core.Hosting;
using Engine.Core.Import;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using ThreeDEngine.Desktop;
using ThreeDEngine.Vulkan;

namespace ThreeDEngine.ImageTests;

// Phase R35 (TASK-0505, register entries R-0059 and R-0061): the lines that the phone writes to its log. The line of the size of
// the window, the median and the 95th percentile of the frame times, the octahedron of the large mesh, the stages of the
// measure run, and the lines of SessionBodies for a mesh whose edges come from the thread pool. No test runs on a phone: the
// owner reads the lines on the phone with step 12 of the test sheet of the phone.
// R-0062 (TASK-0382): one test creates a Vulkan device, so the class runs in the collection of the devices.
[Collection(DearImGui.Collection)]
public sealed class PhoneMeasureTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3dengine-phone-measure-" + Guid.NewGuid().ToString("N"));

    public PhoneMeasureTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void The_Window_Line_Gives_The_Size_The_Pixels_And_The_Scale_Of_The_Display()
    {
        Assert.Equal(
            "3DEngine: the window is 384 by 824 in the units of SDL_GetWindowSize and 1080 by 2316 pixels; the scale of the display is 2.75 and the density of the pixels is 1.",
            PhoneMeasure.WindowLine(384, 824, 1080, 2316, 2.75f, 1f));
    }

    // The nearest rank: the median of 1 to 20 is the 10th value, and the 95th percentile is the 19th value.
    [Fact]
    public void The_Rank_Is_The_Nearest_Rank()
    {
        var values = Enumerable.Range(1, 20).Select(i => (double)i).ToList();

        Assert.Equal(10, PhoneMeasure.Rank(values, 0.5));
        Assert.Equal(19, PhoneMeasure.Rank(values, 0.95));
        Assert.Equal(7, PhoneMeasure.Rank([7.0], 0.95));
        Assert.Throws<ArgumentException>(() => PhoneMeasure.Rank([], 0.5));
    }

    // The values are not in order, so a line that does not sort them gives other numbers.
    [Fact]
    public void The_Frames_Line_Gives_The_Median_And_The_95th_Percentile_Of_Each_Time()
    {
        var render = Enumerable.Range(1, 20).Select(i => (double)(21 - i)).ToList();
        var interval = Enumerable.Range(1, 20).Select(i => 16.0 + ((i * 7) % 20 / 10.0)).ToList();

        Assert.Equal(
            "3DEngine: measure 20 frames with lines: render median 10.0 ms, 95th percentile 19.0 ms; frame interval median 16.9 ms, 95th percentile 17.8 ms.",
            PhoneMeasure.FramesLine("with lines", render, interval));
    }

    // The octahedron is below the limit of the engine, each normal points out, and the engine imports it as one closed mesh.
    [Fact]
    public async Task The_Octahedron_Is_A_Closed_Mesh_Below_The_Limit_Whose_Normals_Point_Out()
    {
        var stl = PhoneMeasure.Octahedron(PhoneMeasure.Divisions, PhoneMeasure.Step);
        var (triangles, fault) = StlReader.Read(stl);

        Assert.Null(fault);
        var count = triangles!.Length / 9;
        Assert.Equal(297_992, count);
        Assert.True(count <= StlReader.MaximumTriangles);
        for (var t = 0; t < count; t++)
        {
            var p = triangles.AsSpan(9 * t, 9);
            var (ux, uy, uz) = (p[3] - p[0], p[4] - p[1], p[5] - p[2]);
            var (vx, vy, vz) = (p[6] - p[0], p[7] - p[1], p[8] - p[2]);
            var (nx, ny, nz) = ((uy * vz) - (uz * vy), (uz * vx) - (ux * vz), (ux * vy) - (uy * vx));
            var outward = (nx * (p[0] + p[3] + p[6])) + (ny * (p[1] + p[4] + p[7])) + (nz * (p[2] + p[5] + p[8]));
            Assert.True(outward > 0, $"The normal of triangle {t} points in.");
        }

        var store = new AssetStore(Path.Combine(_folder, "assets"));
        var (import, error) = await StlOpening.Prepare(PhoneMeasure.LargeMeshName, stl, store);
        Assert.Null(error);
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(EngineHosting.CreateDefault(backend, assets: store));
        var (body, refused) = await StlOpening.Import(session, import!);
        Assert.Null(refused);
        var tessellation = await session.Query<Tessellation>(new GetTessellationQuery { BodyId = body!.Value });
        Assert.Equal(297_992, tessellation.Result!.TriangleCount);
        session.Close();
    }

    // The run starts at the first frame, selects the box, writes one line of 300 frames, imports the octahedron, waits for its
    // edge lines, writes one line of 300 frames again, and ends. The frames of the wait are not in the line.
    [Fact]
    public void The_Measure_Run_Goes_Through_Its_Stages_In_Order()
    {
        var (box, octahedron) = (Guid.NewGuid(), Guid.NewGuid());
        var lines = new List<string>();
        Guid? selected = null;
        Guid? asked = null;
        var (imports, linesUp) = (0, false);
        var run = new PhoneMeasure(
            () => Task.FromResult<Guid?>(box),
            body => selected = body,
            () => { imports++; return Task.FromResult(octahedron); },
            body => { asked = body; return linesUp; },
            lines.Add);

        run.AfterFrame(99, 99);
        Assert.Equal(MeasureStage.DrawSmall, run.Stage);
        run.AfterFrame(99, 99);
        Assert.Equal((MeasureStage.FramesSmall, box), (run.Stage, selected));
        for (var i = 0; i < PhoneMeasure.Frames; i++)
            run.AfterFrame(4, 8);
        Assert.Equal((MeasureStage.ImportLarge, 1), (run.Stage, imports));
        run.AfterFrame(99, 99);
        Assert.Equal(MeasureStage.WaitLines, run.Stage);
        for (var i = 0; i < 10; i++)
            run.AfterFrame(99, 99);
        Assert.Equal((MeasureStage.WaitLines, octahedron), (run.Stage, asked));
        linesUp = true;
        run.AfterFrame(99, 99);
        Assert.Equal(MeasureStage.FramesLarge, run.Stage);
        for (var i = 0; i < PhoneMeasure.Frames; i++)
            run.AfterFrame(6, 16);
        Assert.Equal(MeasureStage.Done, run.Stage);
        run.AfterFrame(99, 99);

        Assert.Equal(
            [
                "3DEngine: measure starts: a box of 10 by 10 by 2 and a cylinder of radius 2 and height 8, the box selected.",
                "3DEngine: measure 300 frames with edge lines, a box and a cylinder, the box selected: render median 4.0 ms, 95th percentile 4.0 ms; frame interval median 8.0 ms, 95th percentile 8.0 ms.",
                "3DEngine: measure imports an octahedron of 297992 triangles.",
                "3DEngine: measure 300 frames with edge lines, the box, the cylinder and the octahedron: render median 6.0 ms, 95th percentile 6.0 ms; frame interval median 16.0 ms, 95th percentile 16.0 ms.",
                "3DEngine: measure ends.",
            ],
            lines);
    }

    // A refused box, a failed import and a large mesh with no edge lines each end the run with a line that names the fault.
    [Fact]
    public void A_Fault_Of_A_Stage_Ends_The_Run_With_Its_Line()
    {
        var lines = new List<string>();
        var refused = new PhoneMeasure(() => Task.FromResult<Guid?>(null), _ => throw new InvalidOperationException("No select."), () => Task.FromResult(Guid.NewGuid()), _ => true, lines.Add);
        refused.AfterFrame(1, 1);
        refused.AfterFrame(1, 1);
        Assert.Equal(MeasureStage.Done, refused.Stage);
        Assert.Equal("3DEngine: measure ends: the box and the cylinder were not drawn: the engine refused a command.", lines[^1]);

        lines.Clear();
        var failed = new PhoneMeasure(() => Task.FromResult<Guid?>(Guid.NewGuid()), _ => { }, () => Task.FromException<Guid>(new InvalidOperationException("E-STL-TOO-LARGE: too many")), _ => true, lines.Add);
        for (var i = 0; i < PhoneMeasure.Frames + 3; i++)
            failed.AfterFrame(1, 1);
        Assert.Equal(MeasureStage.Done, failed.Stage);
        Assert.Equal("3DEngine: measure ends: the import of the octahedron failed: InvalidOperationException: E-STL-TOO-LARGE: too many.", lines[^1]);

        lines.Clear();
        var noLines = new PhoneMeasure(() => Task.FromResult<Guid?>(Guid.NewGuid()), _ => { }, () => Task.FromResult(Guid.NewGuid()), _ => false, lines.Add);
        for (var i = 0; i < PhoneMeasure.Frames + 3 + PhoneMeasure.MostFramesForLines - 1; i++)
            noLines.AfterFrame(1, 1);
        Assert.Equal(MeasureStage.WaitLines, noLines.Stage);
        noLines.AfterFrame(1, 1);
        Assert.Equal(MeasureStage.Done, noLines.Stage);
        Assert.Equal("3DEngine: measure ends: the octahedron has no edge lines after 3000 frames.", lines[^1]);
    }

    // ADR-0121 and R35: a box with a count of the upload of 11 finds its edges on the thread pool. SessionBodies writes the time
    // of its upload with no lines, and then the time of the search, its 12 edges and the time of the upload with its lines.
    [VulkanImageFact]
    public async Task A_Mesh_On_The_Thread_Pool_Writes_The_Time_Of_Its_Upload_And_Of_Its_Search()
    {
        var messagesBefore = GraphicsDevice.ValidationMessageCount;
        using var host = new EngineHost(new ManifoldGeometryBackend());
        var result = await host.Session.Apply(new CreateBoxCommand { SizeX = 40, SizeY = 24, SizeZ = 10 });
        Assert.True(result.Outputs.TryGet<Guid>("bodyId", out var box));
        var notes = new List<string>();

        using (var device = new GraphicsDevice("3DEngine.ImageTests", enableValidation: true, window: null, synchronizationValidation: true))
        {
            var meshes = new Dictionary<string, GpuMesh>();
            try
            {
                using var bodies = new SessionBodies(new HostedSession(host)) { MostTrianglesAtUpload = 11, Note = notes.Add };
                var scene = SessionScene.Create();
                bodies.Apply(scene, meshes, device);
                Assert.Single(notes);
                Assert.Matches($"^3DEngine: the mesh of body {box} with 12 triangles went up in [0-9]+ ms with no edge lines; the search of its edges runs on the thread pool\\.$", notes[0]);

                await bodies.Searches;
                bodies.Apply(scene, meshes, device);
                Assert.Equal(2, notes.Count);
                Assert.Matches($"^3DEngine: the search of the edges of body {box} took [0-9]+ ms and found 12 edges; the mesh with its lines went up again in [0-9]+ ms\\.$", notes[1]);
            }
            finally
            {
                foreach (var mesh in meshes.Values)
                    mesh.Dispose();
            }
        }

        Assert.True(GraphicsDevice.ValidationMessageCount == messagesBefore,
            $"The validation layer gave {GraphicsDevice.ValidationMessageCount - messagesBefore} messages:\n"
            + string.Join("\n", GraphicsDevice.ValidationMessages.Skip(messagesBefore)));
    }
}
