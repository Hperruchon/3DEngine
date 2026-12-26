using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Core.Persistence;

namespace Design.Core.Queries;

// The commands that a query answers for one proposal. The identifiers come from the one of the query, so two answers never share one, and the steps can name
// each other. Moved from GetComponentBodyStepsQueryHandler by the row B7.9 (TASK-1660), for its second user.
internal sealed class StepList(Guid query)
{
    private readonly List<CommandStep> _all = [];

    public IReadOnlyList<CommandStep> All => _all;

    public Guid Add<T>(T handler, Func<Guid, Command> make)
        where T : ICommandHandler, ICommandEncoder
    {
        var command = make(GeometryKeys.Derive(query, new Guid(_all.Count, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0)));
        _all.Add(new(handler.CommandName, handler.SchemaVersion, command.CommandId, handler.Encode(command)));
        return command.CommandId;
    }
}
