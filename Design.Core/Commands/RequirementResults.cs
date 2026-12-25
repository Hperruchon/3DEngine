using System.Globalization;
using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Requirements;

namespace Design.Core.Commands;

// ADR-0226 items 2 to 4 and 8 (phase P13a, TASK-0538): the shared checks and results of the commands of a requirement.
internal static class RequirementResults
{
    // Item 1: the longest text of a requirement. Item 4: the longest note of a physical test.
    public const int MaxText = 500;
    public const int MaxNote = 200;

    // ADR-0307 item 1: the longest source of a value.
    public const int MaxSource = 200;

    public static CommandHandlerResult Failure(string code, string message)
        => CommandHandlerResult.Failure(new ErrorDetail(code, message));

    public static Task<CommandHandlerResult> Refused(string code, string message) => Task.FromResult(Failure(code, message));

    public static RequirementRecord? Find(Document document, Guid id)
        => document.Requirements.FirstOrDefault(requirement => requirement.Id == id);

    public static Task<CommandHandlerResult> NotFound(Guid id)
        => Refused(DiagnosticCodes.RequirementNotFound, $"No requirement with id '{id}' exists in the document.");

    public static Task<CommandHandlerResult> Invalid(string message) => Refused(DiagnosticCodes.RequirementInvalid, message);

    // Item 1: a text that is not empty and has at most MaxText characters.
    public static string? TextFault(string text)
        => string.IsNullOrWhiteSpace(text) ? "The text of a requirement is empty (ADR-0226 item 1)."
            : text.Length > MaxText ? $"The text of a requirement has {text.Length} characters; the limit is {MaxText} (ADR-0226 item 1)."
            : null;

    // Item 3: a finite value in a unit of the list, or no value and no unit.
    public static string? ValueFault(double? value, string unit)
    {
        if (!RequirementRecord.Units.Contains(unit))
            return $"The unit '{unit}' is not a unit of a requirement: mm, mm2, mm3, deg, g, N or an empty text (ADR-0226 item 3).";
        if (value is { } number && !double.IsFinite(number))
            return "The value of a requirement is not a finite number (ADR-0226 item 3).";
        if (value is null && unit.Length > 0)
            return $"A requirement with no value has no unit, and this one has the unit '{unit}' (ADR-0226 item 3).";
        return null;
    }

    // ADR-0307 item 1: a measure of the list with a length above zero in mm, for bodies only; and a source for a value only.
    public static string? MeasureFault(string? measure, string? source, double? value, string unit, IReadOnlyList<RequirementReference> references)
    {
        if (source is not null && (value is null || string.IsNullOrWhiteSpace(source) || source.Length > MaxSource))
            return $"A source has 1 to {MaxSource} characters and needs a value (ADR-0307 item 1).";
        if (measure is null)
            return null;
        if (!RequirementRecord.Measures.Contains(measure))
            return $"The measure '{measure}' is not 'wall' (ADR-0307 item 1). A gap takes its limit from its function.";
        if (unit != "mm" || value is not > 0)
            return $"The measure '{measure}' needs a value above zero in mm (ADR-0307 item 1).";
        return references.Any(reference => reference.Kind != RequirementReference.Body)
            ? $"The measure '{measure}' is for bodies only: name bodies, or nothing for each printed part (ADR-0307 item 1)."
            : null;
    }

    // Item 4: a status of the list, and a verification for the status "verified" only. The date is a day of the calendar as
    // "yyyy-mm-dd", the result is "pass" or "fail", and the note has at most MaxNote characters.
    public static (RequirementVerification? Verification, string? Fault) Status(string status, string? date, string? result, string? note)
    {
        if (!RequirementRecord.Statuses.Contains(status))
            return (null, $"The status '{status}' is not a status of a requirement: measured, estimated, to-verify or verified (ADR-0226 item 4).");
        if (status != RequirementRecord.Verified)
        {
            return date is null && result is null && note is null
                ? (null, null)
                : (null, $"The status '{status}' has no date, no result and no note; only 'verified' has them (ADR-0226 item 4).");
        }

        if (date is null || !DateOnly.TryParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            return (null, $"The date '{date}' of a physical test is not a day as yyyy-mm-dd (ADR-0226 item 4).");
        if (result is null || !RequirementVerification.Results.Contains(result))
            return (null, $"The result '{result}' of a physical test is not 'pass' or 'fail' (ADR-0226 item 4).");
        if (note is { Length: > MaxNote })
            return (null, $"The note of a physical test has {note.Length} characters; the limit is {MaxNote} (ADR-0226 item 4).");
        return (new RequirementVerification(date, result, note), null);
    }

    // Item 2 (the answer of 2026-12-09, A): the text list of the references. Items go between commas, and spaces around an item
    // are ignored. Each item is "body:<id>", "joint:<id>", "face:<featureId>:<element>" or "face:<featureId>:<element>:<itemId>".
    // An empty text gives no reference. At the command, a body and a joint are live, and the feature of a face is a feature
    // that the log holds. A reference stays when its target goes away later.
    public static (IReadOnlyList<RequirementReference> References, string? Fault) References(Document document, string? text)
    {
        var references = new List<RequirementReference>();
        if (string.IsNullOrWhiteSpace(text))
            return (references, null);

        var features = Features.FeatureList.Of(document);
        foreach (var raw in text.Split(','))
        {
            var item = raw.Trim();
            var parts = item.Split(':');
            if (parts.Length < 2 || !Guid.TryParse(parts[1], out var id))
                return ([], $"The reference '{item}' is not 'body:<id>', 'joint:<id>' or 'face:<featureId>:<element>' (ADR-0226 item 2).");

            RequirementReference reference;
            switch (parts[0])
            {
                case RequirementReference.Body when parts.Length == 2:
                    if (!document.Bodies.Any(body => body.Handle.Id == id))
                        return ([], $"The reference '{item}' names no live body (ADR-0226 item 2).");
                    reference = new RequirementReference(RequirementReference.Body, id, null, null);
                    break;
                case RequirementReference.Joint when parts.Length == 2:
                    if (!document.Joints.Any(joint => joint.Id == id))
                        return ([], $"The reference '{item}' names no joint of the Document (ADR-0226 item 2).");
                    reference = new RequirementReference(RequirementReference.Joint, id, null, null);
                    break;
                case RequirementReference.Face when parts.Length is 3 or 4 && parts[2].Length > 0:
                    Guid? itemId = null;
                    if (parts.Length == 4)
                    {
                        if (!Guid.TryParse(parts[3], out var parsed))
                            return ([], $"The item of the reference '{item}' is not an identifier (ADR-0226 item 2).");
                        itemId = parsed;
                    }

                    if (!features.Holds(id) || !Features.FeatureList.IsFeature(document.Log.First(entry => entry.Command.CommandId == id).Command))
                        return ([], $"The reference '{item}' names no feature that the log holds (ADR-0226 item 2).");
                    reference = new RequirementReference(RequirementReference.Face, id, parts[2], itemId);
                    break;
                default:
                    return ([], $"The reference '{item}' is not 'body:<id>', 'joint:<id>' or 'face:<featureId>:<element>' (ADR-0226 item 2).");
            }

            if (references.Contains(reference))
                return ([], $"The reference '{item}' is in the list two times (ADR-0226 item 2).");
            references.Add(reference);
        }

        return (references, null);
    }
}
