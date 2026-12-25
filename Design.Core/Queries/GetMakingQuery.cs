using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Making;
using Design.Core.Data;

namespace Design.Core.Queries;

// ADR-0604 item 6 (row B2.1, TASK-1205): how each live body is made. It gives no verdict.
public sealed record GetMakingQuery : Query
{
    public override string Name => "GetMaking";
    public override int SchemaVersion => 1;
}

// One live body. A field that is not known is null. FromBodyId is the body that gives the two fields: the body itself, or the source of an
// instance that has no making of its own. It is null when no body gives them.
//
// Some values of a sheet have the condition "full", and some have "part", which is a filling of 25 % or more. Condition is the one of the two
// that is for this body, or null when the sheet has no such value. It is "part" for a filling that is not known. A calculation uses the values
// with this condition or with none, and a value with another condition is only a guess here. Missing says why a value is absent, with one
// word of MakingMissing. No other value takes its place. Mass is the mass as a person typed it, in g. GetInertia says if it is still the one of the
// body (ADR-0805, row S3.1). ProcessId is a data sheet, and Down is the direction that is down when the body is made, in the frame of its shape. The
// union of two bodies with different values has none, so a null says "not chosen" (ADR-0610, row B7.1).
public sealed record BodyMaking(Guid BodyId, Guid? MaterialId, string? Filling, Guid? FromBodyId, string? Condition, string? Missing, DataValue? Mass = null,
    Guid? ProcessId = null, BodyDirection? Down = null);

public static class MakingMissing
{
    public const string NoMaterial = "no material";
    public const string EmptySheet = "no value in the sheet";
    public const string OtherFilling = "no value for this filling";
    public const string LowFilling = "no value for a filling below 25 %";
}

// One data sheet that a body has as its material, with its values in effect.
public sealed record MaterialValues(Guid SheetId, string Key, int Version, string Name, IReadOnlyList<DataValue> Values);

// One data sheet that a body has as its process, with its values in effect and its errors of a made size. A person changes a value of the project
// with SetDataValue. An error changes only with a new version of the sheet.
public sealed record ProcessValues(Guid SheetId, string Key, int Version, string Name, IReadOnlyList<DataValue> Values, IReadOnlyList<SizeError> Errors);

// Each live body, and each sheet that one of them uses, in the order of the log.
public sealed record MakingInfo(IReadOnlyList<BodyMaking> Bodies, IReadOnlyList<MaterialValues> Materials, IReadOnlyList<ProcessValues> Processes);
