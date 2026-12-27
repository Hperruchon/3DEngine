using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// The cone is a closed mesh that the engine makes (ADR-0089, phase K5c, TASK-0288). ADR-0089 names this file in
// enforced-by. The refusals, the record of the inputs, the mesh from the circle of ADR-0040, the two face names, a datum
// on the base and a refusal on the side, and a cut of a plate by a cone.
public sealed class CreateConeCommandTests
{
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Guid Output(CommandResult result, string name)
        => result.Outputs.TryGet<Guid>(name, out var id) ? id : throw new InvalidOperationException($"No output {name}.");

    private static DocumentSession NewSession(IGeometryBackend backend) => new(DesignHosting.CreateDefault(backend));

    private static async Task<Guid> Cone(DocumentSession session, double radius, double height)
        => Output(await Applied(session, new CreateConeCommand { Radius = radius, Height = height }), "bodyId");

    private static async Task<IReadOnlyList<FaceEntry>> Faces(DocumentSession session, Guid body)
    {
        var result = await session.Query<FacesInfo>(new GetFacesQuery { BodyId = body });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return result.Result!.Faces;
    }

    private static FaceEntry Named(IReadOnlyList<FaceEntry> faces, Guid feature, string element)
        => Assert.Single(faces, face => face.Reference == new DatumReference(feature, element, null));

    // Finding E186 of the codebase review of 2026-11-08 (TASK-0295): the volume of the Manifold solid of a cone is the volume
    // of the pyramid on the 64-gon, (1/3) x 32 r^2 sin(pi/32) x h, and positive. Until TASK-0295 a mesh with each triangle
    // reversed gave the same volume with the sign minus, and no test of the cone saw it.
    [NativeManifoldTheory]
    [InlineData(5.0, 10.0)]
    [InlineData(0.5, 3.0)]
    [InlineData(40.0, 2.0)]
    public async Task The_Volume_Of_A_Cone_Is_Its_Pyramid_And_Positive(double radius, double height)
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var body = await Cone(session, radius, height);

        var pyramid = 32 * radius * radius * Math.Sin(Math.PI / 32) * height / 3;
        var volume = backend.Volume(new BodyHandle(body));
        Assert.True(Math.Abs(volume - pyramid) < 1e-9 * pyramid, $"{volume} against {pyramid}");
    }

    // E186: a closed mesh with each triangle clockwise from outside is refused, and the backend holds nothing under the
    // handle. Until TASK-0295 Manifold took it with the volume -261.379 for the cone of radius 5 and height 10.
    [NativeManifoldFact]
    public void A_Mesh_With_Inward_Triangles_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var (positions, triangles) = CreateConeCommandHandler.Mesh(5, 10);
        var reversed = (int[])triangles.Clone();
        for (var t = 0; t < reversed.Length; t += 3)
            (reversed[t + 1], reversed[t + 2]) = (reversed[t + 2], reversed[t + 1]);
        var handle = new BodyHandle(Guid.NewGuid());

        var refusal = Assert.Throws<ManifoldNativeException>(() => backend.CreateSolid(handle, positions, reversed));

        Assert.Contains("counter-clockwise", refusal.Message, StringComparison.Ordinal);
        backend.CreateSolid(handle, positions, triangles);
        Assert.True(backend.Volume(handle) > 0);
    }

    // Items 1 and 3 with ADR-0057: a cone through a plate cuts a hole with the name side into +z and -z of the plate.
    [NativeManifoldFact]
    public async Task A_Cone_Cuts_A_Hole_Of_One_Name()
    {
        using var backend = new ManifoldGeometryBackend();
        var session = NewSession(backend);
        var plate = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 4 }), "bodyId");
        var tool = await Cone(session, 6, 10);
        var cut = Output(await Applied(session, new SubtractCommand { MinuendBodyId = plate, SubtrahendBodyId = tool }), "bodyId");

        var faces = await Faces(session, cut);

        Assert.Equal((1, 1), (Named(faces, plate, "+z").Holes, Named(faces, plate, "-z").Holes));
        Assert.Equal((1, (DatumAxis?)null), (Named(faces, tool, "side").Parts, Named(faces, tool, "side").Normal));
        Assert.DoesNotContain(faces, face => face.Reference.FeatureId == tool && face.Reference.Element != "side");
        Assert.True(Named(faces, plate, "+z").Area > Named(faces, plate, "-z").Area, "The hole at the top of the plate is not the smaller one.");
    }
}
