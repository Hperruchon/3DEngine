using Design.Contracts;
using Design.Contracts.Fits;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core.Persistence;

namespace Design.Core.Commands;

// ADR-0298 item 2 (row B1.1, TASK-0659): the command that changes the function of a gap. A command that changes nothing is refused, as
// for the status of a requirement.
public sealed class SetFitCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "SetFit";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>(FitResults.Fields()) { ["fitId"] = new("guid", Required: true) };

    public IReadOnlyDictionary<string, FieldSchema> Outputs => FitResults.Outputs;

    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var set = (SetFitCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["fitId"] = set.FitId,
            ["function"] = set.Function,
            ["faces"] = set.Faces,
            ["minimum"] = set.Minimum,
            ["maximum"] = set.Maximum,
            ["source"] = set.Source,
        };
    }

    public Command Create(CommandInput input) => new SetFitCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        FitId = (Guid)input.Parameters["fitId"]!,
        Function = (string)input.Parameters["function"]!,
        Faces = (string)input.Parameters["faces"]!,
        Minimum = input.Parameters.GetValueOrDefault("minimum") as double?,
        Maximum = input.Parameters.GetValueOrDefault("maximum") as double?,
        Source = input.Parameters.GetValueOrDefault("source") as string,
    };

    public Task<CommandHandlerResult> Handle(Command command, Document document, IGeometryBackend backend, CancellationToken ct)
        => Task.FromResult(Result((SetFitCommand)command, document));

    private static CommandHandlerResult Result(SetFitCommand set, Document document)
    {
        if (document.FindRecord(typeof(FitRecord), set.FitId) is not FitRecord before)
            return FitResults.NotFound(set.FitId);
        var (fit, fault) = FitResults.Read(document, set.FitId, set.Function, set.Faces, set.Minimum, set.Maximum, set.Source);
        if (fit is null)
            return FitResults.Failure(DiagnosticCodes.FitInvalid, fault!);
        return fit == before
            ? FitResults.Failure(DiagnosticCodes.FitInvalid, $"The function '{fit.Id}' already has these values, so the command changes nothing (ADR-0298 item 2).")
            : FitResults.Success(RecordChange.Changed(fit));
    }
}
