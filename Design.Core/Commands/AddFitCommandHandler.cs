using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0298 item 2 (row B1.1, TASK-0659): the command that gives a function to the gap between two faces.
public sealed class AddFitCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "AddFit";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = FitResults.Fields();

    public IReadOnlyDictionary<string, FieldSchema> Outputs => FitResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var add = (AddFitCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["function"] = add.Function,
            ["faces"] = add.Faces,
            ["minimum"] = add.Minimum,
            ["maximum"] = add.Maximum,
            ["source"] = add.Source,
        };
    }

    public Command Create(CommandInput input) => new AddFitCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        Function = (string)input.Parameters["function"]!,
        Faces = (string)input.Parameters["faces"]!,
        Minimum = input.Parameters.GetValueOrDefault("minimum") as double?,
        Maximum = input.Parameters.GetValueOrDefault("maximum") as double?,
        Source = input.Parameters.GetValueOrDefault("source") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var add = (AddFitCommand)command;

        // A function takes the identifier of its command, as a screw does.
        if (Features.FeatureList.Of(document).Holds(add.CommandId))
            return Task.FromResult(FitResults.Failure(DiagnosticCodes.FitIdInUse, $"The log holds a command with the id '{add.CommandId}', and a function takes the id of its command."));

        var (fit, fault) = FitResults.Read(document, add.CommandId, add.Function, add.Faces, add.Minimum, add.Maximum, add.Source);
        return Task.FromResult(fit is null ? FitResults.Failure(DiagnosticCodes.FitInvalid, fault!) : FitResults.Success(RecordChange.Created(fit)));
    }
}
