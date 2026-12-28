using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Core.Commands;
using Design.Core.Persistence;
using Design.Values;

namespace Design.Core.Data;

// ADR-0808 item 2 (row S3.3, TASK-1627): the reader of the list of orders of a motion. The list is one JSON text with codes and decimal texts, and with no word of a
// language. The reader refuses each member that it does not know, so no part of an order is lost in silence, and the refusal names the order.
//
//   {"do":"start","axis":"joint:<id>","at":"40","unit":"mm"}                       the place at the start, before each other order
//   {"do":"moveTo","axis":"joint:<id>","to":"140","unit":"mm","in":"0.5"}          to a place, in s, or with "speed" and "speedUnit", or with none
//   {"do":"moveBy","axis":"joint:<id>","by":"10","unit":"mm","in":"0.2"}           from the last place that was wanted
//   {"do":"turnAt","axis":"joint:<id>","speed":"60","speedUnit":"1/min"}           ends when the speed is there, and the pivot continues until "stop"
//   {"do":"stop","axis":"joint:<id>"}                                              brakes and holds, or gives nothing more with "then":"release"
//   {"do":"wait","for":"1"}                                                        in s
//   {"do":"wait","component":"component:<id>","atMost":"2"}                        until the sensor touches, and the list stops after "atMost" s (ADR-0854)
//   {"do":"switch","component":"component:<id>","state":"on"}                      a part of the circuit goes on or "off", and the list continues at once
//   {"do":"together","lines":[[order, order], [order]]}                            the lines start together, and the orders of a line follow each other
//   {"do":"repeat","times":"3","orders":[order, order]}
internal static partial class OrderText
{
    private const int MaxBytes = 64 * 1024;

    // The orders with each repeat written out. A calculation writes them out, so a short text cannot ask for a list with no end.
    private const long MaxOrders = 10_000;

    private const string Joint = "joint:";
    private const string Component = "component:";

    // The members of each order after "do".
    private static readonly Dictionary<string, string[]> Known = new(StringComparer.Ordinal)
    {
        ["start"] = ["axis", "at", "unit"],
        ["moveTo"] = ["axis", "to", "unit", "in", "speed", "speedUnit"],
        ["moveBy"] = ["axis", "by", "unit", "in", "speed", "speedUnit"],
        ["turnAt"] = ["axis", "speed", "speedUnit", "in"],
        ["stop"] = ["axis", "in", "then"],
        ["wait"] = ["for", "component", "atMost"],
        ["switch"] = ["component", "state"],
        ["together"] = ["lines"],
        ["repeat"] = ["times", "orders"],
    };

    // A part of the text that is wrong.
    private sealed class FaultException(string message) : Exception(message);

    // The one text of the list, or the reason of the refusal. kindOf gives the kind of a joint of the project, or null when the project has no such joint.
    // hasComponent says if the project has the component.
    public static (string? Orders, string? Fault) Read(string text, Func<Guid, string?> kindOf, Func<Guid, bool> hasComponent)
    {
        if (Encoding.UTF8.GetByteCount(text) > MaxBytes)
            return (null, $"The list of orders has at most {MaxBytes} bytes.");
        if (!EntryCodec.IsWellFormed(text))
            return (null, "The list of orders is not well-formed UTF-16.");
        try
        {
            using var parsed = JsonDocument.Parse(text, new JsonDocumentOptions { AllowDuplicateProperties = false });
            List(parsed.RootElement, string.Empty, kindOf, hasComponent, true);
            var one = new StringBuilder();
            DataSheetText.Canonical(parsed.RootElement, null, one);
            return (one.ToString(), null);
        }
        catch (FaultException fault)
        {
            return (null, fault.Message);
        }
        // JsonElement gives the second exception for a text with one half of a surrogate pair.
        catch (Exception error) when (error is JsonException or InvalidOperationException)
        {
            return (null, $"The list of orders is not JSON, or an order has one member two times. {error.Message}");
        }
    }

    // The joints that a list names, each one time, from the text that Read gives. No order holds a free text, so nothing else has this form.
    public static IReadOnlyList<Guid> Joints(string orders)
        => [.. AxisForm().Matches(orders).Select(match => Guid.Parse(match.Groups[1].Value)).Distinct()];

    // The components that a list names, each one time.
    public static IReadOnlyList<Guid> Components(string orders)
        => [.. ComponentForm().Matches(orders).Select(match => Guid.Parse(match.Groups[1].Value)).Distinct()];

    // The ones that an order waits for. Only such an order has a longest time, and no order that holds another has a component.
    public static IReadOnlyList<Guid> WaitedComponents(string orders)
        => [.. WaitForm().Matches(orders).Select(match => Guid.Parse(match.Groups[1].Value)).Distinct()];

    [GeneratedRegex("\\{(?=[^{}]*\"atMost\":)[^{}]*\"component\":\"component:([0-9a-f-]{36})\"")]
    private static partial Regex WaitForm();

    [GeneratedRegex("\"component\":\"component:([0-9a-f-]{36})\"")]
    private static partial Regex ComponentForm();

    [GeneratedRegex("\"axis\":\"joint:([0-9a-f-]{36})\"")]
    private static partial Regex AxisForm();

    // Gives the count of the orders with each repeat written out. A place at the start stands before each other order of the whole list.
    private static long List(JsonElement list, string at, Func<Guid, string?> kindOf, Func<Guid, bool> hasComponent, bool isWhole)
    {
        if (list.ValueKind != JsonValueKind.Array)
            throw new FaultException($"{(isWhole ? "The orders" : at)}: it is not a JSON list.");
        var (count, number, started) = (0L, 0, new HashSet<string>(StringComparer.Ordinal));
        var canStart = isWhole;
        foreach (var order in list.EnumerateArray())
        {
            number++;
            var place = at.Length == 0 ? $"Order {number.ToString(CultureInfo.InvariantCulture)}" : $"{at}, order {number.ToString(CultureInfo.InvariantCulture)}";
            var word = order.ValueKind == JsonValueKind.Object ? Text(order, "do", place) : null;
            if (word is null || !Known.TryGetValue(word, out var members))
                throw new FaultException($"{place}: the word '{word}' of 'do' is not in the list: {string.Join(", ", Known.Keys)}.");
            if (order.EnumerateObject().Select(member => member.Name).FirstOrDefault(name => name != "do" && !members.Contains(name)) is { } other)
                throw new FaultException($"{place}: '{word}' has no member '{other}'. Its members are {string.Join(", ", members)}.");
            if (word != "start")
                canStart = false;
            else if (!canStart || !started.Add(Needed(order, "axis", place)))
                throw new FaultException($"{place}: a place at the start stands before each other order, one time for each joint.");
            count += One(order, word, place, kindOf, hasComponent);
            if (count > MaxOrders)
                throw new FaultException($"{place}: with each repeat written out, the list has more than {MaxOrders} orders.");
        }

        return count;
    }

    private static long One(JsonElement order, string word, string place, Func<Guid, string?> kindOf, Func<Guid, bool> hasComponent)
    {
        switch (word)
        {
            case "wait" when order.TryGetProperty("component", out _):
                if (order.TryGetProperty("for", out _))
                    throw new FaultException($"{place}: a wait has a time or a sensor, never both.");
                Part(order, place, hasComponent);
                // A sensor that never touches must not stop the machine for ever, so its wait has a limit.
                AboveZero(order, "atMost", place);
                return 1;
            case "wait":
                if (order.TryGetProperty("atMost", out _))
                    throw new FaultException($"{place}: 'atMost' is the limit of a wait for a 'component'.");
                AboveZero(order, "for", place);
                return 1;
            case "switch":
                Part(order, place, hasComponent);
                if (Needed(order, "state", place) is not ("on" or "off"))
                    throw new FaultException($"{place}: 'state' is \"on\" or \"off\".");
                return 1;
            case "repeat":
                var typed = Needed(order, "times", place);
                if (!int.TryParse(typed, NumberStyles.None, CultureInfo.InvariantCulture, out var times) || times is < 1 or > (int)MaxOrders)
                    throw new FaultException($"{place}: 'times' is '{typed}', and it is a whole number from 1 to {MaxOrders}.");
                return times * Filled(order.TryGetProperty("orders", out var orders) ? orders : default, place);
            case "together":
                if (!order.TryGetProperty("lines", out var lines) || lines.ValueKind != JsonValueKind.Array || lines.GetArrayLength() == 0)
                    throw new FaultException($"{place}: 'lines' is not a list with one line or more.");
                return lines.EnumerateArray().Select((line, index) => Filled(line, $"{place}, line {(index + 1).ToString(CultureInfo.InvariantCulture)}")).Sum();
        }

        var pivot = Pivot(order, word, place, kindOf);
        if (word is "start" or "moveTo" or "moveBy")
        {
            Number(order, word == "start" ? "at" : word == "moveTo" ? "to" : "by", place);
            Unit(order, "unit", place, pivot ? ["deg"] : ["mm"]);
        }

        if (order.TryGetProperty("in", out _))
            AboveZero(order, "in", place);
        if (word == "turnAt")
        {
            if (Number(order, "speed", place).Shortest == "0")
                throw new FaultException($"{place}: the speed is 0. Use 'stop'.");
            Unit(order, "speedUnit", place, ["deg/s", "1/min"]);
        }
        else if (order.TryGetProperty("speed", out _) || order.TryGetProperty("speedUnit", out _))
        {
            if (order.TryGetProperty("in", out _))
                throw new FaultException($"{place}: an order has a duration or a speed, never both.");
            AboveZero(order, "speed", place);
            Unit(order, "speedUnit", place, pivot ? ["deg/s", "1/min"] : ["mm/s"]);
        }

        if (order.TryGetProperty("then", out _) && Text(order, "then", place) != "release")
            throw new FaultException($"{place}: 'then' is \"release\", or it is absent and the motor holds its place.");
        return 1;

        long Filled(JsonElement list, string at)
            => List(list, at, kindOf, hasComponent, false) is > 0 and var count ? count : throw new FaultException($"{at}: the list has no order.");
    }

    // The order names a component of the project by its identifier, so a new name of the component changes no order.
    private static void Part(JsonElement order, string place, Func<Guid, bool> hasComponent)
    {
        var name = Needed(order, "component", place);
        if (!name.StartsWith(Component, StringComparison.Ordinal) || !Guid.TryParseExact(name[Component.Length..], "D", out var id) || Component + id != name)
            throw new FaultException($"{place}: the component '{name}' does not have the form {Component}<id>, with the id in small letters.");
        if (!hasComponent(id))
            throw new FaultException($"{place}: the project has no component '{id}'.");
    }

    // The order names a pivot or a slider of the project. True for a pivot.
    private static bool Pivot(JsonElement order, string word, string place, Func<Guid, string?> kindOf)
    {
        var axis = Needed(order, "axis", place);
        // One form for each identifier, so two texts of one list are equal.
        if (!axis.StartsWith(Joint, StringComparison.Ordinal) || !Guid.TryParseExact(axis[Joint.Length..], "D", out var id) || Joint + id != axis)
            throw new FaultException($"{place}: the axis '{axis}' does not have the form {Joint}<id>, with the id in small letters.");
        var kind = kindOf(id) ?? throw new FaultException($"{place}: the project has no joint '{id}'.");
        var turns = JointKinds.Of(kind, @fixed: (bool?)null, pivot: true, slider: false, planar: null, ball: null, turningSlide: null);
        if (turns is null || (turns is false && word == "turnAt"))
            throw new FaultException($"{place}: the joint '{id}' is '{kind}', and '{word}' needs {(word == "turnAt" ? "a pivot" : "a pivot or a slider")}.");
        return turns.Value;
    }

    private static string? Text(JsonElement order, string name, string place)
        => !order.TryGetProperty(name, out var value) ? null
            : value.ValueKind == JsonValueKind.String ? value.GetString()
            : throw new FaultException($"{place}: the member '{name}' is not a text. A number is a text too, such as \"0.25\".");

    private static string Needed(JsonElement order, string name, string place)
        => Text(order, name, place) is { Length: > 0 } text ? text : throw new FaultException($"{place}: the member '{name}' is absent or empty.");

    private static DecimalText Number(JsonElement order, string name, string place)
        => Needed(order, name, place) is var text && DecimalText.Read(text) is { } number ? number
            : throw new FaultException($"{place}: '{name}' is '{text}', and it is not a decimal number, such as 90 or -12.5.");

    private static void AboveZero(JsonElement order, string name, string place)
    {
        if (!Number(order, name, place).IsAbove(DecimalText.Read("0")!))
            throw new FaultException($"{place}: '{name}' must be above 0.");
    }

    private static void Unit(JsonElement order, string name, string place, string[] units)
    {
        if (Needed(order, name, place) is var unit && !units.Contains(unit))
            throw new FaultException($"{place}: '{name}' is '{unit}', and this joint takes {string.Join(" or ", units)}.");
    }
}
