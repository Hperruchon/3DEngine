using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Contracts.Wiring;
using Design.Core.Commands;
using Design.Core.Wiring;

namespace Design.Core.Queries;

// ADR-0813 item 8 (row S5.6, TASK-1635): the query reads the records only, so it gives no error.
public sealed class GetElectricNetsQueryHandler : IQueryHandler
{
    public string QueryName => "GetElectricNets";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>
    {
        ["nets"] = new("array"),
        ["connections"] = new("array"),
        ["pinOrders"] = new("array"),
        ["ambientCelsius"] = new("string"),
        ["ambientIsDefault"] = new("boolean"),
        ["wantedMinutes"] = new("string"),
    };

    public Query Create(QueryInput input) => new GetElectricNetsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var nets = ElectricNets.Of(document);
        var conditions = WiringResults.Conditions(document);
        var orders = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<PinOrderRecord>().ToDictionary(order => order.Id)).DistinctBy(order => order.Id);
        return Task.FromResult(QueryHandlerResult.Success(new ElectricNetsInfo(
            [.. nets.Groups().Where(net => net.Count > 1).Select(net => new ElectricNet([.. net.Select(nets.PinOf)]))],
            nets.Records, [.. orders], conditions?.AmbientCelsius ?? ElectricNets.UsualAir, conditions is null, conditions?.WantedMinutes)));
    }
}
