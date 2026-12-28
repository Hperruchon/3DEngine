using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0807 item 7 (row S3.2, TASK-1626): the query reads the records only, so it gives no error.
public sealed class GetTransmissionsQueryHandler : IQueryHandler
{
    public string QueryName => "GetTransmissions";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["transmissions"] = new("array") };

    public Query Create(QueryInput input) => new GetTransmissionsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var transmissions = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<TransmissionRecord>().ToDictionary(transmission => transmission.Id))
            .DistinctBy(transmission => transmission.Id)
            .Select(transmission => Entry(document, transmission))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new TransmissionsInfo(transmissions)));
    }

    internal static TransmissionEntry Entry(Document document, TransmissionRecord transmission)
    {
        var driven = JointResults.Find(document, transmission.DrivenJointId)!;
        var values = DataValues.InEffect(DataSheetResults.Find(document, transmission.SheetId)!);
        List<DataValue> used = [];
        List<string> missing = [];
        Need("eta", MechanicsWords.NoEfficiency);
        Need("etaBack", MechanicsWords.NoBackEfficiency);
        Need(JointKinds.Of(driven.Kind, @fixed: "play", pivot: "turnPlay", slider: "play", planar: "play", ball: "play", turningSlide: "play"), MechanicsWords.NoPlay);
        if (driven.State == JointRecord.Waiting || JointResults.Find(document, transmission.DriverJointId)!.State == JointRecord.Waiting)
            missing.Add(MechanicsWords.Waiting);
        var (word, reasons) = MechanicsValues.Word(missing, used);
        return new TransmissionEntry(transmission, values, word, reasons);

        void Need(string key, string reason)
        {
            if (MechanicsValues.Known(values, key) is { } value)
                used.Add(value);
            else
                missing.Add(reason);
        }
    }
}
