using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Mechanics;

// ADR-0855 items 1 and 2 (row S6.2, TASK-1701): the settings of a sensor. They are texts of the component, as its address is.
//
// watchJoint  "joint:<id> from 90 mm": the sensor touches at this place of the joint and above. "to" in place of "from": at this place and below. A pivot uses deg.
// watchBody   "body:<id>": the sensor touches this body.
// activeWhen  "closed" or "open": the state of the contact while the sensor touches.
// touchAt     "0.8": the sensor touches at this second of the motion and stays touched. "0.2 to 0.3": only between the two.
internal static partial class SensorSettings
{
    public const string WatchJoint = "watchJoint";
    public const string WatchBody = "watchBody";
    public const string ActiveWhen = "activeWhen";
    public const string TouchAt = "touchAt";

    public static readonly IReadOnlyList<string> Keys = [WatchJoint, WatchBody, ActiveWhen, TouchAt];

    // The joint, the side and the place in the unit of the joint.
    public sealed record JointRange(Guid Joint, bool IsAbove, string Number, string Unit);

    // The reason that the value is not right, or null.
    public static string? Fault(Document document, string key, string value) => key switch
    {
        WatchJoint => JointFault(document, value),
        WatchBody when BodyForm().Match(value) is not { Success: true } => $"The body '{value}' is not of the form 'body:<id>'",
        WatchBody when Guid.Parse(value.AsSpan("body:".Length)) is var body && MotionResults.BodyOf(document, body) is null => $"No live body has the id '{body}'",
        ActiveWhen when value is not ("closed" or "open") => $"The contact while the sensor touches is 'closed' or 'open', not '{value}'",
        TouchAt when Touch(value) is null => $"The instant '{value}' is not a number of seconds from 0, such as '0.8', or two that rise, such as '0.2 to 0.3'",
        _ => null,
    };

    private static string? JointFault(Document document, string value)
    {
        if (Range(value) is not { } range)
            return $"The place '{value}' is not of the form 'joint:<id> from 90 mm', or 'to' in place of 'from'";
        if (document.FindRecord(typeof(JointRecord), range.Joint) is not JointRecord joint)
            return $"The project has no joint with the id '{range.Joint}'";
        if (UnitOf(joint.Kind) is not { } unit)
            return $"A sensor watches a pivot or a slider, and the joint '{joint.Id}' is of the kind '{joint.Kind}'";
        return unit == range.Unit ? null : $"The place of the joint '{joint.Id}' has the unit '{unit}', not '{range.Unit}'";
    }

    public static JointRange? Range(string value)
        => RangeForm().Match(value) is { Success: true } match && DecimalText.Read(match.Groups[3].Value) is not null
            ? new(Guid.Parse(match.Groups[1].Value), match.Groups[2].Value == "from", match.Groups[3].Value, match.Groups[4].Value)
            : null;

    // The first and the last second. The last one has no end when the sensor stays touched.
    public static (double From, double Until)? Touch(string value)
    {
        var parts = value.Split(" to ");
        var numbers = parts.Select(DecimalText.Read).OfType<DecimalText>().ToList();
        if (parts.Length > 2 || numbers.Count != parts.Length || numbers.Any(number => number.Text.StartsWith('-')) || (numbers.Count == 2 && !numbers[1].IsAbove(numbers[0])))
            return null;
        return (Value(numbers[0].Text), numbers.Count == 2 ? Value(numbers[1].Text) : double.PositiveInfinity);
    }

    public static double Value(string number) => MachineDrives.Number(number, "1", "1");

    private static string? UnitOf(string kind) => JointKinds.Of(kind, @fixed: null, pivot: "deg", slider: "mm", planar: null, ball: null, turningSlide: null);

    [GeneratedRegex("^joint:([0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}) (from|to) (-?[0-9.]+) (mm|deg)\\z")]
    private static partial Regex RangeForm();

    [GeneratedRegex("^body:[0-9a-f]{8}(?:-[0-9a-f]{4}){3}-[0-9a-f]{12}\\z")]
    private static partial Regex BodyForm();
}
