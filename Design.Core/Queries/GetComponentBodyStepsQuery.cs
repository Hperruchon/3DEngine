using Design.Contracts;

namespace Design.Core.Queries;

// ADR-0409 item 2 (row S5.11, TASK-0825): the commands that give an electric part its body. With no BodyId the body comes from the shape of the sheet. With one,
// this living body takes the place, such as a real shape that a person imported.
public sealed record GetComponentBodyStepsQuery : Query
{
    public override string Name => "GetComponentBodySteps";
    public override int SchemaVersion => 1;

    public required Guid ComponentId { get; init; }
    public Guid? BodyId { get; init; }
}

// One command, in the form of the envelope of a proposal.
public sealed record CommandStep(string Name, int SchemaVersion, Guid CommandId, IReadOnlyDictionary<string, object?> Parameters);

// The commands in their order, for one undo group. The query applies none of them. BodyId is the body that the part has after them. OldBodyId is the living body that
// the part has now, or null: it stays in the project, because it can be a drawing of the person.
public sealed record ComponentBodyStepsInfo(Guid BodyId, Guid? OldBodyId, IReadOnlyList<CommandStep> Steps);
