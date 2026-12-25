using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Requirements;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0254 item 2 (row P13b, TASK-0570, Q2 A of 2026-12-18): the command that adds an intended contact. The order of the checks: the
// identifier, the two bodies, the note, then a pair that a contact or a joint already declares. The handler reads no geometry.
public sealed class AddIntendedContactCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddIntendedContact";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyIdA"] = new("guid", Required: true),
            ["bodyIdB"] = new("guid", Required: true),
            ["note"] = new("string"),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["contactId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddIntendedContactCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyIdA"] = add.BodyIdA,
            ["bodyIdB"] = add.BodyIdB,
            ["note"] = add.Note,
        };
    }

    public Command Create(CommandInput input) => new AddIntendedContactCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyIdA = (Guid)input.Parameters["bodyIdA"]!,
        BodyIdB = (Guid)input.Parameters["bodyIdB"]!,
        Note = input.Parameters.GetValueOrDefault("note") as string ?? "",
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddIntendedContactCommand)command;

        // Item 2: a contact takes the identifier of its command, as a group does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return ContactResults.Refused(DiagnosticCodes.ContactIdInUse, $"The log holds a command with the id '{add.CommandId}', and an intended contact takes the id of its command.");

        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == add.BodyIdA) is not { } a)
            return ContactResults.Invalid($"The body '{add.BodyIdA}' is not a live body (ADR-0254 item 2).");
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == add.BodyIdB) is not { } b)
            return ContactResults.Invalid($"The body '{add.BodyIdB}' is not a live body (ADR-0254 item 2).");
        if (a.Handle.Id == b.Handle.Id)
            return ContactResults.Invalid("An intended contact names two bodies, and the two identifiers are the same (ADR-0254 item 2).");
        if (add.Note.Length > IntendedContactRecord.MaxNote)
            return ContactResults.Invalid($"The note has {add.Note.Length} characters, above the limit of {IntendedContactRecord.MaxNote} (ADR-0254 item 2).");

        // Item 2: one record for a pair. A joint already declares its pair, but a joint that waits declares nothing (ADR-0807 item 5).
        var (identityA, identityB) = (GroupResults.Identity(a), GroupResults.Identity(b));
        if (ContactResults.Of(document, identityA, identityB) is { } held)
            return ContactResults.Invalid($"The intended contact '{held.Id}' already holds the two bodies (ADR-0254 item 2).");
        if (document.Joints.FirstOrDefault(joint => joint.State != JointRecord.Waiting && ContactResults.Same(joint.ParentBodyId, joint.ChildBodyId, a.Handle.Id, b.Handle.Id)) is { } joint)
            return ContactResults.Invalid($"The joint '{joint.Id}' already declares the contact of the two bodies (ADR-0254 item 2).");

        var contact = new IntendedContactRecord(add.CommandId, identityA, identityB, add.Note);
        var outputs = new Outputs(new Dictionary<string, object?> { ["contactId"] = contact.Id });
        return Task.FromResult(CommandHandlerResult.Success(outputs, createdContacts: [contact]));
    }
}
