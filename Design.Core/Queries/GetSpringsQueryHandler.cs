using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core.Commands;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0807 item 7 (row S3.2, TASK-1626): the query reads the records only, so it gives no error.
public sealed class GetSpringsQueryHandler : IQueryHandler
{
    public string QueryName => "GetSprings";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["springs"] = new("array") };

    public Query Create(QueryInput input) => new GetSpringsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var springs = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<SpringRecord>().ToDictionary(spring => spring.Id))
            .DistinctBy(spring => spring.Id)
            .Select(spring => Entry(document, spring))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new SpringsInfo(springs)));
    }

    internal static SpringEntry Entry(Document document, SpringRecord spring)
    {
        var joint = JointResults.Find(document, spring.JointId)!;
        var values = DataValues.InEffect(DataSheetResults.Find(document, spring.SheetId)!);
        var stiffness = MechanicsValues.Known(values, JointKinds.Of(joint.Kind, @fixed: "stiffness", pivot: "turnStiffness", slider: "stiffness", planar: "stiffness", ball: "stiffness", turningSlide: "stiffness"));
        List<string> missing = [];
        if (stiffness is null)
            missing.Add(MechanicsWords.NoStiffness);
        if (joint.State == JointRecord.Waiting)
            missing.Add(MechanicsWords.Waiting);
        var (word, reasons) = MechanicsValues.Word(missing, stiffness is null ? [] : [stiffness]);
        return new SpringEntry(spring, values, word, reasons);
    }
}
