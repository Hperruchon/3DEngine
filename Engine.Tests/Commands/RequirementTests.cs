using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Requirements;
using Engine.Core;
using Engine.Core.Commands;
using Engine.Core.Geometry;
using Engine.Core.Hosting;
using Engine.Core.Persistence;
using Engine.Core.Queries;
using Engine.Geometry.Manifold;
using Engine.Tests.Geometry;

namespace Engine.Tests.Commands;

// ADR-0226 (phase P13a, TASK-0538): the requirements of the Document. ADR-0226 names this file in enforced-by. The scene is two
// boxes of 40 x 30 x 10 and 20 x 10 x 6 and a fixed joint between them.
public sealed class RequirementTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-requirement-" + Guid.NewGuid().ToString("N"));

    public RequirementTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession(IGeometryBackend? backend = null)
    {
        var kit = EngineHosting.CreateDefault(backend ?? new InProcessMeshBackend());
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

    // Items 1 to 3 and 7: the record holds the text, the value, the unit, each reference in the order of the command, and the
    // status. GetRequirements gives the records in the order of the log, and requirement.created carries the whole record.
    [Fact]
    public async Task AddRequirement_Records_Each_Field_And_The_Query_And_The_Event_Give_It()
    {
        var (session, events) = NewSession();
        var (parent, child, joint) = await Scene(session);
        var item = Guid.NewGuid();
        var first = await Added(session, Clearance($"body:{parent}, joint:{joint},face:{child}:-z, face:{child}:+x:{item}"));
        var second = await Added(session, new AddRequirementCommand { Text = "The lamp does not tip.", Status = RequirementRecord.ToVerify });

        var requirements = await Requirements(session);
        Assert.Equal([first, second], requirements.Select(requirement => requirement.Id));
        var clearance = requirements[0];
        Assert.Equal(0.4, clearance.Value);
        Assert.Equal("mm", clearance.Unit);
        Assert.Equal(RequirementRecord.Estimated, clearance.Status);
        Assert.Null(clearance.Verification);
        Assert.Equal(
            [
                new RequirementReference(RequirementReference.Body, parent, null, null),
                new RequirementReference(RequirementReference.Joint, joint, null, null),
                new RequirementReference(RequirementReference.Face, child, "-z", null),
                new RequirementReference(RequirementReference.Face, child, "+x", item),
            ],
            clearance.References);
        Assert.Null(requirements[1].Value);
        Assert.Equal("", requirements[1].Unit);
        Assert.Empty(requirements[1].References);

        var created = (IReadOnlyDictionary<string, object?>)events.Snapshot().First(record => record.Kind == "requirement.created").Payload!;
        Assert.Equal(first, created["requirementId"]);
        Assert.Equal(clearance.Text, created["text"]);
        Assert.Equal(0.4, created["value"]);
        Assert.Equal("mm", created["unit"]);
        Assert.Equal(clearance.References, created["references"]);
        Assert.Equal(RequirementRecord.Estimated, created["status"]);
        Assert.Null(created["verification"]);
    }

    // Items 1, 3 and 4: a text, a value, a unit and a status that are not valid are refused with E-REQUIREMENT-INVALID.
    [Fact]
    public async Task A_Field_That_Is_Not_Valid_Is_Refused()
    {
        var (session, _) = NewSession();
        var good = Clearance("");
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Text = " " }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Text = new string('a', 501) }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Unit = "cm" }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Value = null }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Value = double.NaN }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Status = "done" }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, good with { Date = "2026-12-09" }));
        var verified = good with { Status = RequirementRecord.Verified, Date = "2026-12-09", Result = "pass" };
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, verified with { Date = null }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, verified with { Date = "2026-02-30" }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, verified with { Date = "9.12.2026" }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, verified with { Result = "ok" }));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, verified with { Note = new string('n', 201) }));
        Assert.Empty(await Requirements(session));

        await Added(session, verified with { Note = new string('n', 200) });
        await Added(session, good with { Value = -0.0, Unit = "" });
        Assert.Equal(2, (await Requirements(session)).Count);
    }

    // Items 1, 2 and 8: a reference that is not in the form, a body or a joint that does not exist, a face of a command that is
    // not a feature, a reference twice, and the identifier of a command of the log are refused.
    [Fact]
    public async Task A_Reference_That_Is_Not_Valid_Is_Refused()
    {
        var (session, _) = NewSession();
        var (parent, _, joint) = await Scene(session);
        await Applied(session, new RenameBodyCommand { BodyId = parent, NewName = "base" });
        var renameCommand = await session.Read<Guid>((document, _) => document.Log[^1].Command.CommandId);
        foreach (var references in new[]
        {
            "body", $"body:{parent}:+x", $"plate:{parent}", $"body:{Guid.NewGuid()}", $"joint:{parent}", $"joint:{joint}:x",
            $"face:{parent}", $"face:{parent}:", $"face:{parent}:+x:item", $"face:{Guid.NewGuid()}:+x", $"face:{renameCommand}:+x",
            $"body:{parent},body:{parent}", $"body:{parent},",
        })
        {
            Assert.Equal(DiagnosticCodes.RequirementReferenceInvalid, await Refused(session, Clearance(references)));
        }

        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand()); // as for a joint: refused Redo commands fill the cache of the results
        Assert.Equal(DiagnosticCodes.RequirementIdInUse, await RefusedAsGiven(session, Clearance("") with { CommandId = parent }));
        Assert.Empty(await Requirements(session));
    }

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
