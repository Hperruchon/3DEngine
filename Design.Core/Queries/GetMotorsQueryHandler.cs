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
        var content = DataSheetText.Read(sheet.Text).Sheet!;
        var isStepper = content.Kind == DataKeys.Stepper;
        var curves = MechanicsValues.Curves(content);
        var voltages = isStepper ? [.. curves.Select(curve => curve.Condition!)] : MechanicsValues.Voltages(values);
        var used = MechanicsValues.OfMotor(values, voltages).Where(value => !isStepper || value.Key == "ratedTorque").ToList();
        List<string> missing = [];

        // DAT-104: two versions of a servo have one name and other efforts, so the name proves nothing.
        if (content.Reference is null)
            missing.Add(MechanicsWords.NoExactModel);
        if (voltages.Count == 0)
            missing.Add(isStepper ? MechanicsWords.NoCurve : MechanicsWords.NoVoltage);
        else if (!isStepper && !voltages.All(volts => used.Any(value => value.Key == "ratedTorque" && value.Condition == volts)))
            missing.Add(MechanicsWords.NoRatedTorque);
        // A motor turns, so on a slider it needs a transmission on this same joint. One from another joint does not turn this motor.
        if (JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: true, planar: false, ball: false, turningSlide: false) && !((IDocumentView)document).Records<TransmissionRecord>().Any(other => other.DriverJointId == joint.Id && other.DrivenJointId == joint.Id))
            missing.Add(MechanicsWords.NeedsLead);
        if (joint.State == JointRecord.Waiting)
            missing.Add(MechanicsWords.Waiting);
        if (motor.ComponentId is { } component && ComponentResults.Find(document, component) is null)
            missing.Add(MechanicsWords.ComponentRemoved);
        // A curve is one line with no low side and no high side of its own: the check of a motion gives it its margin (ADR-0412 item 3).
        var (word, reasons) = MechanicsValues.Word(missing, [.. used, .. curves.Select(curve => new DataValue(curve.Key, null, "0", "0", null, "1", curve.Condition, curve.State, curve.Source, null))]);
        return new MotorEntry(motor, values, voltages, word, reasons);
    }
}
