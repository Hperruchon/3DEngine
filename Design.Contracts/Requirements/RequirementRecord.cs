namespace Design.Contracts.Requirements;

// ADR-0226 items 1 to 4 (phase P13a, TASK-0538): one requirement of the Document. A record never changes: a new status gives a
// new record with the same identifier, as a joint does. Id is the identifier of the command AddRequirement. Text says what the
// design must do. Value is a number in Unit, or null for a requirement with no number, and then Unit is "". References names
// the bodies, the faces and the joints that the requirement is about, in the order of the command. Status is one of Statuses.
// Verification is the date, the result and the note of a physical test, and only the status "verified" has one. ADR-0254 item 1
// (row P13b, TASK-0570, Q1 A of 2026-12-18): Kind is "requirement" or "assumption", and a record of an older file is a requirement. ADR-0307 item 1
// (row B2.4, TASK-0671): Measure is one of Measures, or null for a requirement that no check reads by itself. Source says in plain words where the
// value comes from, or null. A record of an older file has neither.
public sealed record RequirementRecord(
    Guid Id,
    string Text,
    double? Value,
    string Unit,
    IReadOnlyList<RequirementReference> References,
    string Status,
    RequirementVerification? Verification,
    string Kind = RequirementRecord.Requirement,
    string? Measure = null,
    string? Source = null) : IDesignRecord
{
    // ADR-0254 item 1: a requirement says what the design must do; an assumption says what the design takes as true.
    public const string Requirement = "requirement";
    public const string Assumption = "assumption";

    public static readonly IReadOnlyList<string> Kinds = [Requirement, Assumption];

    // ADR-0307 item 1: the least thickness of each wall of the parts. A gap takes its limit from its function (ADR-0298), so it has no measure here.
    public const string Wall = "wall";

    public static readonly IReadOnlyList<string> Measures = [Wall];

    // ADR-0226 item 3 (the answer of 2026-12-09, A): the units of a value. "" is a number with no unit.
    public static readonly IReadOnlyList<string> Units = ["", "mm", "mm2", "mm3", "deg", "g", "N"];

    // ADR-0226 item 4: where the value comes from. "measured" is a measure of the model or of a part,
    // "estimated" is a value with no measure, "to-verify" waits for a physical test, and "verified" has the result of one.
    public const string Measured = "measured";
    public const string Estimated = "estimated";
    public const string ToVerify = "to-verify";
    public const string Verified = "verified";

    public static readonly IReadOnlyList<string> Statuses = [Measured, Estimated, ToVerify, Verified];
}

// ADR-0226 item 2 (the answer of 2026-12-09, A): one reference of a requirement. Kind is "body", "joint" or "face". For a body
// and a joint, Id is its identifier, and Element and ItemId are null. For a face, Id is the feature, and Element and ItemId name
// the face as GetConnectors names it. A reference stays when its body, joint or face goes away: it is then unresolved.
public sealed record RequirementReference(string Kind, Guid Id, string? Element, Guid? ItemId)
{
    public const string Body = "body";
    public const string Joint = "joint";
    public const string Face = "face";
}

// ADR-0226 item 4 (the answer of 2026-12-09, A): the physical test of a requirement. Date is the day of the test as
// "yyyy-mm-dd", which the client gives, because a handler reads no clock. Result is "pass" or "fail". Note is null or a text of
// at most 200 characters.
public sealed record RequirementVerification(string Date, string Result, string? Note)
{
    public const string Pass = "pass";
    public const string Fail = "fail";

    public static readonly IReadOnlyList<string> Results = [Pass, Fail];
}
