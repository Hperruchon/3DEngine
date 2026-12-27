using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Sizes;
using Design.Core.Persistence;
using Design.Core.Sizes;

namespace Design.Core.Commands;

// ADR-0878 (row B17.4, TASK-1739): a new size with a name, a kind ("length" or "number") and a formula. Its id is the id of the command.
public sealed class AddNamedSizeCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddNamedSize";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>
    {
        ["name"] = new("string", Required: true),
        ["kind"] = new("string", Required: true),
        ["formula"] = new("string", Required: true),
    };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } = new Dictionary<string, FieldSchema> { ["namedSizeId"] = new("guid") };

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var c = (AddNamedSizeCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["name"] = c.SizeName,
            ["kind"] = c.Kind,
            ["formula"] = c.Formula,
        };
    }

    public Command Create(CommandInput input) => new AddNamedSizeCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        SizeName = (string)input.Parameters["name"]!,
        Kind = (string)input.Parameters["kind"]!,
        Formula = (string)input.Parameters["formula"]!,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Apply((AddNamedSizeCommand)command, document));

    private static CommandHandlerResult Apply(AddNamedSizeCommand command, Document document)
    {
        var table = SizeTable.Of(document);
        var size = new NamedSizeRecord(command.CommandId, command.SizeName, command.Formula, command.Kind);
        if (SizeTable.KindOf(size.Kind) is null)
            return CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeUnit, $"The kind '{size.Kind}' is unknown. Use 'length' or 'number'."));
        if (!SizeTable.Replays)
        {
            if (table.Sizes.Count >= SizeTable.MaximumSizes)
                return CommandHandlerResult.Failure(new ErrorDetail(DiagnosticCodes.NamedSizeLimit, $"A Document has at most {SizeTable.MaximumSizes} named sizes."));
            if (table.NameFault(size.Name, size.Id) is { } refused)
                return CommandHandlerResult.Failure(refused);
        }

        var read = table.With(size).Read(size);
        if (read.Fault is { } fault && !SizeTable.Replays)
            return CommandHandlerResult.Failure(SizeTable.Error(fault));
        return CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["namedSizeId"] = size.Id }),
            changes: [RecordChange.Created(size with { Formula = read.Stored ?? size.Formula })]);
    }
}
