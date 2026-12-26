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
public sealed class GetMotorsQueryHandler : IQueryHandler
{
    public string QueryName => "GetMotors";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();

    public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema> { ["motors"] = new("array") };

    public Query Create(QueryInput input) => new GetMotorsQuery { QueryId = input.QueryId };

    public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
    {
        var motors = GetSheetsQueryHandler.InLogOrder(document, ((IDocumentView)document).Records<MotorRecord>().ToDictionary(motor => motor.Id))
            .DistinctBy(motor => motor.Id)
            .Select(motor => Entry(document, motor))
            .ToList();
        return Task.FromResult(QueryHandlerResult.Success(new MotorsInfo(motors)));
    }

    internal static MotorEntry Entry(Document document, MotorRecord motor)
    {
        var sheet = DataSheetResults.Find(document, motor.SheetId)!;
        var joint = JointResults.Find(document, motor.JointId)!;
        var values = DataValues.InEffect(sheet);
        var voltages = MechanicsValues.Voltages(values);
        var used = MechanicsValues.OfMotor(values, voltages);
        List<string> missing = [];

        // DAT-104: two versions of a servo have one name and other efforts, so the name proves nothing.
        if (DataSheetText.Read(sheet.Text).Sheet!.Reference is null)
            missing.Add(MechanicsWords.NoExactModel);
        if (voltages.Count == 0)
            missing.Add(MechanicsWords.NoVoltage);
        else if (!voltages.All(volts => used.Any(value => value.Key == "ratedTorque" && value.Condition == volts)))
            missing.Add(MechanicsWords.NoRatedTorque);
        // A motor turns, so on a slider it needs a transmission on this same joint. One from another joint does not turn this motor.
        if (joint.Kind == JointRecord.Slider && !((IDocumentView)document).Records<TransmissionRecord>().Any(other => other.DriverJointId == joint.Id && other.DrivenJointId == joint.Id))
            missing.Add(MechanicsWords.NeedsLead);
        if (joint.State == JointRecord.Waiting)
            missing.Add(MechanicsWords.Waiting);
        if (motor.ComponentId is { } component && ComponentResults.Find(document, component) is null)
            missing.Add(MechanicsWords.ComponentRemoved);
        var (word, reasons) = MechanicsValues.Word(missing, used);
        return new MotorEntry(motor, values, voltages, word, reasons);
    }
}
