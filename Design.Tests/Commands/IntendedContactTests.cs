using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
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

// ADR-0254 (row P13b, TASK-0570): the kind of a requirement and the intended contacts that no joint declares. ADR-0254 names this
// file in enforced-by. Two boxes of 10 overlap by 5 on x, and a third box is away from them.
public sealed class IntendedContactTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "3de-contact-" + Guid.NewGuid().ToString("N"));

    public IntendedContactTests() => Directory.CreateDirectory(_folder);

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static (DocumentSession Session, InMemoryEventSink Events) NewSession(IGeometryBackend backend)
    {
        var kit = DesignHosting.CreateDefault(backend);
        return (new DocumentSession(kit), kit.Events);
    }

    private static async Task<CommandResult> Applied(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result;
    }

    private static async Task<string> Refused(DocumentSession session, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal(CommandStatus.Rejected, result.Status);
        return result.Error!.Code;
    }

    private static Guid Output(CommandResult result, string key = "bodyId")
        => result.Outputs.TryGet<Guid>(key, out var id) ? id : throw new InvalidOperationException($"No output {key}.");

    private static async Task<Guid> Box(DocumentSession session, double dx)
    {
        var box = Output(await Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }));
        return dx == 0 ? box : Output(await Applied(session, new TranslateCommand { BodyId = box, Dx = dx, Dy = 0, Dz = 0 }));
    }

    private static async Task<PairCheck> Pair(DocumentSession session, Guid a, Guid b)
    {
        var result = await session.Query<InterferenceInfo>(new CheckInterferenceQuery { BodyIds = $"{a},{b}" });
        Assert.True(result.Error is null, $"{result.Error?.Code} {result.Error?.Message}");
        return Assert.Single(result.Result!.Pairs);
    }

    private static async Task<IReadOnlyList<ContactEntry>> Contacts(DocumentSession session)
        => (await session.Query<IntendedContactsInfo>(new GetIntendedContactsQuery())).Result!.Contacts;

    // Item 1 (Q1 A): an assumption is a requirement of the kind "assumption". A command with no kind makes a requirement, and its
    // entry in the log holds no kind, so the entry of an older file does not change. A kind that is not in the list is refused.
    [Fact]
    public async Task An_Assumption_Is_A_Requirement_Of_Its_Kind()
    {
        var (session, events) = NewSession(new InProcessMeshBackend());
        var assumption = Output(await Applied(session, new AddRequirementCommand { Text = "The table is level.", Status = RequirementRecord.Estimated, Kind = RequirementRecord.Assumption }), "requirementId");
        var plain = new AddRequirementCommand { Text = "The lamp does not tip.", Status = RequirementRecord.ToVerify };
        var requirement = Output(await Applied(session, plain), "requirementId");

        var records = await session.Read((document, _) => document.Requirements.ToDictionary(record => record.Id, record => record.Kind));
        Assert.Equal((RequirementRecord.Assumption, RequirementRecord.Requirement), (records[assumption], records[requirement]));
        var created = events.Snapshot().Where(record => record.Kind == "requirement.created")
            .Select(record => (string)((IReadOnlyDictionary<string, object?>)record.Payload!)["kind"]!);
        Assert.Equal([RequirementRecord.Assumption, RequirementRecord.Requirement], created);
        Assert.False(new AddRequirementCommandHandler().Encode(plain).ContainsKey("kind"));
        Assert.Equal(DiagnosticCodes.RequirementInvalid, await Refused(session, plain with { Kind = "wish" }));
    }

    // Items 2 to 4 (Q2 A): the overlap of two boxes is a fault until a contact declares it. The contact makes the pair intended,
    // GetIntendedContacts gives it, contact.created carries it, an Undo removes it and a Redo gives it back, and a file that is
    // opened again holds it.
    [NativeManifoldFact]
    public async Task A_Contact_Makes_An_Overlap_Intended_And_Undo_And_A_File_Keep_The_Rule()
    {
        var path = Path.Combine(_folder, "contact" + DocumentFile.Extension);
        using var backend = new ManifoldGeometryBackend();
        var (session, events) = NewSession(backend);
        DocumentFile.Create(session, path);
        var (a, b) = (await Box(session, 0), await Box(session, 5));
        Assert.Equal((PairClass.Overlapping, false, true), ((await Pair(session, a, b)).Class, (await Pair(session, a, b)).Intended, (await Pair(session, a, b)).Fault));

        var contact = Output(await Applied(session, new AddIntendedContactCommand { BodyIdA = b, BodyIdB = a, Note = "The pin sits in the hole." }), "contactId");

        var pair = await Pair(session, a, b);
        Assert.Equal((true, false), (pair.Intended, pair.Fault));
        // The box b came from a Translate, so its identity is the box that the Translate consumed.
        var identity = await session.Read((document, _) => document.Bodies.First(body => body.Handle.Id == b).Origin!.Id);
        var entry = Assert.Single(await Contacts(session));
        Assert.Equal((contact, identity, a, "The pin sits in the hole.", (Guid?)b, (Guid?)a), (entry.Id, entry.BodyA, entry.BodyB, entry.Note, entry.BodyIdA, entry.BodyIdB));
        var created = (IReadOnlyDictionary<string, object?>)events.Snapshot().Single(record => record.Kind == "contact.created").Payload!;
        Assert.Equal((contact, identity, a), ((Guid)created["contactId"]!, (Guid)created["bodyA"]!, (Guid)created["bodyB"]!));

        await Applied(session, new UndoCommand());
        Assert.Empty(await Contacts(session));
        Assert.True((await Pair(session, a, b)).Fault);
        await Applied(session, new RedoCommand());
        Assert.False((await Pair(session, a, b)).Fault);

        session.Close();
        using var second = new ManifoldGeometryBackend();
        var (opened, _) = NewSession(second);
        await DocumentFile.Open(opened, path);
        Assert.Equal(contact, Assert.Single(await Contacts(opened)).Id);
        Assert.False((await Pair(opened, a, b)).Fault);
        opened.Close();
    }

    // Item 2: a contact names the first body of the chain of consumers of each body, so it stays when a later command consumes a
    // body. RemoveIntendedContact removes it, and the overlap is a fault again.
    [NativeManifoldFact]
    public async Task A_Contact_Stays_When_A_Body_Is_Consumed_And_Remove_Ends_It()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, events) = NewSession(backend);
        var (a, b) = (await Box(session, 0), await Box(session, 5));
        var contact = Output(await Applied(session, new AddIntendedContactCommand { BodyIdA = a, BodyIdB = b }), "contactId");
        var moved = Output(await Applied(session, new TranslateCommand { BodyId = a, Dx = 1, Dy = 0, Dz = 0 }));

        var entry = Assert.Single(await Contacts(session));
        Assert.Equal((a, (Guid?)moved), (entry.BodyA, entry.BodyIdA));
        Assert.False((await Pair(session, moved, b)).Fault);

        await Applied(session, new RemoveIntendedContactCommand { ContactId = contact });
        Assert.Empty(await Contacts(session));
        Assert.True((await Pair(session, moved, b)).Fault);
        Assert.Single(events.Snapshot(), record => record.Kind == "contact.removed");
    }

    // Item 2: each wrong contact is refused, and the Document does not change.
    [NativeManifoldFact]
    public async Task Each_Wrong_Contact_Is_Refused()
    {
        using var backend = new ManifoldGeometryBackend();
        var (session, _) = NewSession(backend);
        var (a, b, c) = (await Box(session, 0), await Box(session, 5), await Box(session, 40));
        await Applied(session, new AddIntendedContactCommand { BodyIdA = a, BodyIdB = b });
        await Applied(session, new AddJointCommand { Kind = JointRecord.Fixed, ParentBodyId = a, ParentFeatureId = a, ParentElement = "+x", ChildBodyId = c, AsPlaced = true });

        Assert.Equal(DiagnosticCodes.ContactInvalid, await Refused(session, new AddIntendedContactCommand { BodyIdA = a, BodyIdB = a }));
        Assert.Equal(DiagnosticCodes.ContactInvalid, await Refused(session, new AddIntendedContactCommand { BodyIdA = a, BodyIdB = Guid.NewGuid() }));
        Assert.Equal(DiagnosticCodes.ContactInvalid, await Refused(session, new AddIntendedContactCommand { BodyIdA = b, BodyIdB = a }));
        Assert.Equal(DiagnosticCodes.ContactInvalid, await Refused(session, new AddIntendedContactCommand { BodyIdA = c, BodyIdB = a }));
        Assert.Equal(DiagnosticCodes.ContactInvalid, await Refused(session, new AddIntendedContactCommand { BodyIdA = b, BodyIdB = c, Note = new string('n', 201) }));
        Assert.Equal(DiagnosticCodes.ContactNotFound, await Refused(session, new RemoveIntendedContactCommand { ContactId = Guid.NewGuid() }));

        // A contact takes the identifier of its command, so the identifier of a command of the log is refused. Refused Redo
        // commands fill the cache of the results first, as for a group.
        for (var i = 0; i < 1024; i++)
            await session.Apply(new RedoCommand());
        var again = await session.Apply(new AddIntendedContactCommand { CommandId = a, BodyIdA = b, BodyIdB = c });
        Assert.Equal(DiagnosticCodes.ContactIdInUse, again.Error!.Code);
        Assert.Single(await Contacts(session));
    }
}
