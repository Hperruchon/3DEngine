using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Requirements;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;

namespace Design.Tests.Commands;

// ADR-0226 (phase P13a, TASK-0538): the requirements of the Document. ADR-0226 names this file in enforced-by. The scene is two
// boxes of 40 x 30 x 10 and 20 x 10 x 6 and a fixed joint between them.
public sealed class RequirementTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-requirement-" + Guid.NewGuid().ToString("N"));

    public RequirementTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession(IGeometryBackend? backend = null)
    {
        var kit = DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend());
        return (new DocumentSession(kit), kit.Events);
    }

    // Each command gets a new identifier, because a copy with "with" keeps the identifier (ADR-0006 §7).
    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static Task<string> Refused(DocumentSession session, Command command)
        => RefusedAsGiven(session, command with { CommandId = Guid.NewGuid() });

    private static async Task<string> RefusedAsGiven(DocumentSession session, Command command)
    {
        var result = await session.Apply(command);
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static Guid Output(CommandResult result, string key)
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<(Guid Parent, Guid Child, Guid Joint)> Scene(DocumentSession session)
    {
        var parent = Output(await Applied(session, new CreateBoxCommand { SizeX = 40, SizeY = 30, SizeZ = 10 }), "bodyId");
        var child = Output(await Applied(session, new CreateBoxCommand { SizeX = 20, SizeY = 10, SizeZ = 6 }), "bodyId");
        var joint = Output(await Applied(session, new AddJointCommand
        {
            Kind = "fixed", ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x",
            ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z",
        }), "jointId");
        return (parent, child, joint);
    }

    private static async Task<Guid> Added(DocumentSession session, AddRequirementCommand command)
        => Output(await Applied(session, command), "requirementId");

    private static async Task<IReadOnlyList<RequirementRecord>> Requirements(DocumentSession session)
    {
        var result = await session.Query<RequirementsInfo>(new GetRequirementsQuery());
        Assert.True(result.Error is null, result.Error?.Message);
        return result.Result!.Requirements;
    }

    // A record holds a list, so two records compare by this text.
    private static string Text(RequirementRecord requirement)
        => $"{requirement.Id}|{requirement.Text}|{requirement.Value:R}|{requirement.Unit}|{requirement.Status}|{requirement.Verification}|"
            + string.Join(",", requirement.References);

    private static AddRequirementCommand Clearance(string references) => new()
    {
        Text = "The gap between the arm and the base stays open.",
        Value = 0.4,
        Unit = "mm",
        References = references,
        Status = RequirementRecord.Estimated,
    };

    // Items 4 and 6: SetRequirementStatus changes the status and the test, requirement.changed carries the new record, the same
    // status and test again change nothing, and a new test of a verified requirement is a change.
    [Fact]
    public async Task SetRequirementStatus_Changes_The_Status_And_The_Test()
    {
        var (session, events) = NewSession();
        var id = await Added(session, Clearance(""));
        Assert.Equal(DiagnosticCodes.RequirementNotFound, await Refused(session, new SetRequirementStatusCommand { RequirementId = Guid.NewGuid(), Status = "measured" }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Estimated }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Verified }));

        var verify = new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Verified, Date = "2026-12-09", Result = "fail", Note = "The arm rubs at 80 degrees." };
        await Applied(session, verify);
        var changed = (IReadOnlyDictionary<string, object?>)events.Snapshot().Last(record => record.Kind == "requirement.changed").Payload!;
        Assert.Equal(new RequirementVerification("2026-12-09", "fail", "The arm rubs at 80 degrees."), changed["verification"]);
        Assert.Equal(RequirementRecord.Verified, (await Requirements(session)).Single().Status);

        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, verify));
        await Applied(session, verify with { Date = "2026-12-10", Result = "pass", Note = null });
        Assert.Equal(new RequirementVerification("2026-12-10", "pass", null), (await Requirements(session)).Single().Verification);

        await Applied(session, new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Measured });
        var measured = (await Requirements(session)).Single();
        Assert.Equal(RequirementRecord.Measured, measured.Status);
        Assert.Null(measured.Verification);
    }

    // Items 5 and 6: RemoveRequirement removes the record with requirement.removed; Undo and Redo move the add, the change and the
    // removal as for a joint.
    [Fact]
    public async Task Remove_Undo_And_Redo_Move_The_Requirement()
    {
        var (session, events) = NewSession();
        var id = await Added(session, Clearance(""));
        await Applied(session, new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Measured });
        await Applied(session, new RemoveRequirementCommand { RequirementId = id });
        Assert.Empty(await Requirements(session));
        Assert.Equal(id, ((IReadOnlyDictionary<string, object?>)events.Snapshot().Last().Payload!)["requirementId"]);
        Assert.Equal(DiagnosticCodes.RequirementNotFound, await Refused(session, new RemoveRequirementCommand { RequirementId = id }));

        await Applied(session, new UndoCommand());
        Assert.Equal(RequirementRecord.Measured, (await Requirements(session)).Single().Status);
        await Applied(session, new UndoCommand());
        Assert.Equal(RequirementRecord.Estimated, (await Requirements(session)).Single().Status);
        await Applied(session, new UndoCommand());
        Assert.Empty(await Requirements(session));
        await Applied(session, new RedoCommand());
        await Applied(session, new RedoCommand());
        Assert.Equal(RequirementRecord.Measured, (await Requirements(session)).Single().Status);
    }

    // Item 2: a reference stays when its body and its joint go away. It is then unresolved, and the requirement does not change.
    // Subtract needs the boolean operations of Manifold.
    [Fact]
    public async Task A_Reference_Stays_When_Its_Body_And_Its_Joint_Go_Away()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _) = NewSession(backend);
        var (parent, _, joint) = await Scene(session);
        var tool = Output(await Applied(session, new CreateBoxCommand { SizeX = 8, SizeY = 8, SizeZ = 8 }), "bodyId");
        var id = await Added(session, Clearance($"body:{tool},joint:{joint}"));
        var before = Text((await Requirements(session)).Single());

        await Applied(session, new RemoveJointCommand { JointId = joint });
        await Applied(session, new SubtractCommand { MinuendBodyId = parent, SubtrahendBodyId = tool });
        Assert.True(await session.Read<bool>((document, _) => document.Bodies.All(body => body.Handle.Id != tool) && document.Joints.Count == 0));
        Assert.Equal(before, Text((await Requirements(session)).Single()));
        Assert.Equal(id, (await Requirements(session)).Single().Id);
    }

    // Item 1: the log holds the commands, so an open of the file gives the same requirements, bit for bit.
    [Fact]
    public async Task An_Open_Gives_The_Same_Requirements()
    {
        var path = Path.Combine(_folder, "requirements" + DocumentFile.Extension);
        var (live, _) = NewSession();
        DocumentFile.Create(live, path);
        var (parent, child, joint) = await Scene(live);
        var id = await Added(live, Clearance($"face:{parent}:+x,joint:{joint}") with { Value = 1.0 / 3 });
        await Added(live, new AddRequirementCommand { Text = "Mass of the arm é 𝄞", Value = 125.5, Unit = "g", References = $"body:{child}", Status = RequirementRecord.Measured });
        await Applied(live, new SetRequirementStatusCommand { RequirementId = id, Status = RequirementRecord.Verified, Date = "2026-12-09", Result = "pass" });
        var requirements = (await Requirements(live)).Select(Text).ToList();
        live.Close();

        var (opened, _) = NewSession();
        await DocumentFile.Open(opened, path);
        Assert.Equal(requirements, (await Requirements(opened)).Select(Text));
        opened.Close();
    }
}
