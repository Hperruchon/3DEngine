using System.Globalization;
using System.Text.Json;
using Design.Contracts.Data;
using Design.Mechanics;
using Design.Mechanics.Motors;
using Design.Values;

namespace Design.Core.Data;

// ADR-0812 item 5 (row S5.5, TASK-1634): the reader of the connectors, the pins, the links and the tables of the sheet of a component. It refuses each thing that it
// does not know, as DataSheetText does. ADR-0409 item 1 (row S5.11, TASK-0825) adds the shape. ADR-0828 item 1 (row S5.12, TASK-1661) adds the place of a plug.
internal static class ComponentParts
{
    public const int LastAddress = 1023;

    private const int MostPins = 120;
    private const string PinList = "pins";
    private const string ConnectorList = "connectors";
    private const string LinkList = "links";
    private const string TableList = "tables";

    private const string ShapeList = "shape";
    private const int MostForms = 40;

    public static readonly string[] Members = [ConnectorList, PinList, LinkList, TableList, ShapeList];

    private static readonly Dictionary<string, DataKeys.Rule> PinNumbers = new(StringComparer.Ordinal)
    {
        ["voltsMin"] = new("V", DataKeys.Range.Each),
        ["voltsMax"] = new("V", DataKeys.Range.Each),
        ["ampsMax"] = new("A"),
        ["ampsMaxAll"] = new("A"),
        ["lowInMax"] = new("V", DataKeys.Range.ZeroOrMore),
        ["highInMin"] = new("V", DataKeys.Range.ZeroOrMore),
        ["lowOutMax"] = new("V", DataKeys.Range.ZeroOrMore),
        ["highOutMin"] = new("V", DataKeys.Range.ZeroOrMore),
        ["pullUpOhm"] = new("ohm"),
    };

    private static readonly Dictionary<string, DataKeys.Rule> ConnectorNumbers = new(StringComparer.Ordinal)
    {
        ["contactOhmMax"] = new("ohm", DataKeys.Range.ZeroOrMore), ["contactAmpMax"] = new("A"),
        ["plugX"] = new("mm", DataKeys.Range.Each), ["plugY"] = new("mm", DataKeys.Range.Each), ["plugZ"] = new("mm", DataKeys.Range.Each), ["plugLength"] = new("mm"), ["plugWidth"] = new("mm"), ["plugHeight"] = new("mm"),
    };

    private static readonly Dictionary<string, DataKeys.Rule> LinkNumbers = new(StringComparer.Ordinal) { ["ohm"] = new("ohm", DataKeys.Range.ZeroOrMore), ["ampMax"] = new("A") };

    private static readonly Dictionary<string, DataKeys.Rule> FormNumbers = new(StringComparer.Ordinal)
    {
        ["x"] = new("mm", DataKeys.Range.Each),
        ["y"] = new("mm", DataKeys.Range.Each),
        ["z"] = new("mm", DataKeys.Range.Each),
        ["sizeX"] = new("mm"),
        ["sizeY"] = new("mm"),
        ["sizeZ"] = new("mm"),
        ["diameter"] = new("mm"),
        ["height"] = new("mm"),
    };

    // Each number of the lists. Two texts of one number give one canonical text of the sheet.
    public static readonly string[] NumberMembers = [.. PinNumbers.Keys, .. ConnectorNumbers.Keys, .. LinkNumbers.Keys, .. FormNumbers.Keys, "rows"];

    private static readonly string[] ConnectorMembers = ["id", "name", "family", "pinIds", "viewSide", .. ConnectorNumbers.Keys, "plugOut", "plugUp", "removable", "state", "source"];

    private static readonly string[] PinMembers = ["id", "number", "name", "role", "connectorId", .. PinNumbers.Keys, "addressDefault", "addressChoices", "state", "source"];

    private static readonly string[] LinkMembers = ["fromPin", "toPin", .. LinkNumbers.Keys, "state", "source"];

    private static readonly string[] Axes = ["x", "y", "z"];

    private static readonly string[] TableMembers = ["key", "condition", "columns", "rows", "state", "source"];

    private static readonly string[] ColumnMembers = ["key", "unit"];

    private static readonly string[] Roles =
    [
        "plus", "minus", "plusOut", "digitalIn", "digitalOut", "digitalBoth", "analogIn", "pwmOut", "sda", "scl", "uartTx", "uartRx", "servoBus", "motorOut", "none",
    ];

    private static readonly string[] ViewSides = ["mating", "wire"];

    private static readonly string[] Ways = ["+x", "-x", "+y", "-y", "+z", "-z"];

    // The time that a fuse needs at each part of its current. A maker gives the longest time, and sometimes the shortest one too.
    private const string FuseRows = "rows";
    private const string Shortest = "shortestSeconds";
    private const string Longest = "longestSeconds";
    private const string Percent = "percent";

    private static readonly Dictionary<string, DataKeys.Rule> FuseColumns = new(StringComparer.Ordinal)
    {
        [Percent] = new("%"),
        [Shortest] = new("s", DataKeys.Range.ZeroOrMore),
        [Longest] = new("s"),
    };

    // ADR-0412 item 1 (row S6.9, TASK-0829): the largest torque of a stepper at each speed, at its output, for one voltage.
    private const string Curve = "curve";
    private const string Speed = "speed";
    private const string Torque = "torque";

    private static readonly Dictionary<string, DataKeys.Rule> CurveColumns = new(StringComparer.Ordinal)
    {
        [Speed] = new("deg/s", DataKeys.Range.ZeroOrMore),
        [Torque] = new("N.m", DataKeys.Range.ZeroOrMore),
    };

    // An address of a bus is a whole number with no zero before it.
    public static bool IsAddress(string text)
        => int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var number) && number <= LastAddress && number.ToString(CultureInfo.InvariantCulture) == text;

    // The pins that a cable connects have one place: its links, or the text of a sheet that has no links.
    public static string? PinMapFault(string key, SheetParts parts)
        => key == DataKeys.PinMap && parts.Links.Count > 0 ? $"the list '{LinkList}' of the sheet already says which pins it connects, so '{key}' would be a second place" : null;

    public static SheetParts Read(JsonElement root, string? kind, Func<string, IReadOnlyList<int>> lines)
    {
        var connectors = Items(root, ConnectorList, lines, Connector);
        var pins = Items(root, PinList, lines, Pin);
        if (pins.Count > MostPins)
            throw Fault($"The sheet has {pins.Count} pins, and {MostPins} is the limit");
        Once(connectors.Select(connector => connector.Id), "connector");
        Once(pins.Select(pin => pin.Id), "pin");
        var known = pins.Select(pin => pin.Id).ToHashSet();

        var plugOf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var connector in connectors)
        {
            foreach (var pin in connector.PinIds)
            {
                Known(pin, $"The connector '{connector.Id}'");
                if (!plugOf.TryAdd(pin, connector.Id))
                    throw Fault($"The pin '{pin}' is two times in the lists of the connectors");
            }
        }

        // The two lists say the same thing: a pin that names another plug than the one that has it would have two places.
        if (pins.FirstOrDefault(pin => pin.ConnectorId is not null && plugOf.GetValueOrDefault(pin.Id) != pin.ConnectorId) is { } wrong)
            throw Fault($"The pin '{wrong.Id}' names the connector '{wrong.ConnectorId}', and this connector does not have it in 'pinIds'");

        var links = Items(root, LinkList, lines, Link);
        foreach (var link in links)
        {
            Known(link.FromPin, "A link");
            Known(link.ToPin, "A link");
            if (link.FromPin == link.ToPin)
                throw Fault($"A link goes from the pin '{link.FromPin}' to the same pin");
        }

        Once(links.Select(link => string.CompareOrdinal(link.FromPin, link.ToPin) < 0 ? $"{link.FromPin}' to '{link.ToPin}" : $"{link.ToPin}' to '{link.FromPin}"), "link");
        var tables = Items(root, TableList, lines, (item, place) => Table(item, place, kind));
        // "24 V" and "24.0 V" are one voltage.
        Once(tables.Select(table => MechanicsValues.VoltsOf(table.Condition) is { } volts ? FormattableString.Invariant($"{table.Key}' for '{volts} V") : table.Key), "table");
        var shape = Items(root, ShapeList, lines, Form);
        if (shape.Count > MostForms)
            throw Fault($"The shape has {shape.Count} forms, and {MostForms} is the limit");
        if (shape.Count > 0 && shape.All(form => form.Form == SheetForm.Hole))
            throw Fault("The shape has holes, and no box and no cylinder that they go through");
        return new(connectors, [.. pins.Select(pin => pin with { ConnectorId = plugOf.GetValueOrDefault(pin.Id) })], links, tables, shape);

        void Known(string pin, string owner)
        {
            if (!known.Contains(pin))
                throw Fault($"{owner} names the pin '{pin}', and the sheet does not have it");
        }
    }

    private static SheetConnector Connector(JsonElement item, string place)
    {
        DataSheetText.Members(item, ConnectorMembers, place);
        string? Of(string name) => DataSheetText.Text(item, name, place);
        Numbers(item, place, ConnectorNumbers);
        if (Of("viewSide") is { } side && !ViewSides.Contains(side))
            throw Fault($"{place}: the side '{side}' is not in the list: {string.Join(", ", ViewSides)}");
        foreach (var way in new[] { "plugOut", "plugUp" })
        {
            if (Of(way) is { } word && !Ways.Contains(word))
                throw Fault($"{place}: '{way}': the direction '{word}' is not in the list: {string.Join(", ", Ways)}");
        }

        if (Of("plugOut") is { } along && Of("plugUp") is { } up && along[1] == up[1])
            throw Fault($"{place}: the directions 'plugOut' and 'plugUp' are along one axis");
        bool? removable = !item.TryGetProperty("removable", out var flag) ? null
            : flag.ValueKind is JsonValueKind.True or JsonValueKind.False ? flag.GetBoolean()
            : throw Fault($"{place}: the member 'removable' is not true or false");
        return new(Identity(item, "id", place), Of("name"), Of("family"), Texts(item, "pinIds", place), Of("viewSide"), Of("contactOhmMax"), Of("contactAmpMax"), removable, Of("state"), Of("source"))
        {
            Plug = new[] { "plugX", "plugY", "plugZ", "plugOut", "plugUp", "plugLength", "plugWidth", "plugHeight" }.All(name => Of(name) is null) ? null
                : new(Of("plugX"), Of("plugY"), Of("plugZ"), Of("plugOut"), Of("plugUp"), Of("plugLength"), Of("plugWidth"), Of("plugHeight")),
        };
    }

    private static SheetPin Pin(JsonElement item, string place)
    {
        DataSheetText.Members(item, PinMembers, place);
        string? Of(string name) => DataSheetText.Text(item, name, place);
        Numbers(item, place, PinNumbers);
        foreach (var (low, high) in new[] { ("voltsMin", "voltsMax"), ("lowInMax", "highInMin"), ("lowOutMax", "highOutMin") })
        {
            if (Of(low) is { } least && Of(high) is { } most && DecimalText.Read(least)!.IsAbove(DecimalText.Read(most)!))
                throw Fault($"{place}: '{low}' is above '{high}'");
        }

        if (Of("role") is not { } role || !Roles.Contains(role))
            throw Fault($"{place}: the role '{Of("role")}' is not in the list: {string.Join(", ", Roles)}");
        var choices = Texts(item, "addressChoices", place);
        var address = Of("addressDefault");
        if (choices.Append(address ?? "0").FirstOrDefault(text => !IsAddress(text)) is { } other)
            throw Fault($"{place}: the address '{other}' is not a whole number from 0 to {LastAddress}");
        Once(choices, "address");
        if (address is not null && choices.Count > 0 && !choices.Contains(address))
            throw Fault($"{place}: the address '{address}' is not in 'addressChoices'");
        return new(Identity(item, "id", place), Of("number"), Of("name"), role, Of("connectorId"), Of("voltsMin"), Of("voltsMax"), Of("ampsMax"), Of("ampsMaxAll"), Of("lowInMax"), Of("highInMin"),
            Of("lowOutMax"), Of("highOutMin"), Of("pullUpOhm"), address, choices, Of("state"), Of("source"));
    }

    private static SheetLink Link(JsonElement item, string place)
    {
        DataSheetText.Members(item, LinkMembers, place);
        string? Of(string name) => DataSheetText.Text(item, name, place);
        Numbers(item, place, LinkNumbers);
        return new(Identity(item, "fromPin", place), Identity(item, "toPin", place), Of("ohm"), Of("ampMax"), Of("state"), Of("source"));
    }

    // A form has each of its numbers: a shape with a missing size is not a shape, and nothing guesses the size.
    private static SheetForm Form(JsonElement item, string place)
    {
        string? Of(string name) => DataSheetText.Text(item, name, place);
        var form = item.ValueKind == JsonValueKind.Object ? Of("form") : null;
        string[] needed = form switch
        {
            SheetForm.Box => ["x", "y", "z", "sizeX", "sizeY", "sizeZ"],
            SheetForm.Cylinder => ["x", "y", "z", "axis", "diameter", "height"],
            SheetForm.Hole => [.. Axes.Where(axis => axis != Of("axis")), "axis", "diameter"],
            _ => throw Fault($"{place}: the form '{form}' is not in the list: {SheetForm.Box}, {SheetForm.Cylinder}, {SheetForm.Hole}"),
        };
        if (form != SheetForm.Box && !Axes.Contains(Of("axis")))
            throw Fault($"{place}: the axis '{Of("axis")}' is not in the list: {string.Join(", ", Axes)}");
        DataSheetText.Members(item, ["form", .. needed, "state", "source"], place);
        if (needed.FirstOrDefault(name => string.IsNullOrEmpty(Of(name))) is { } absent)
            throw Fault($"{place}: a {form} needs the member '{absent}'");
        Numbers(item, place, FormNumbers);
        return new(form, Of("x"), Of("y"), Of("z"), Of("sizeX"), Of("sizeY"), Of("sizeZ"), Of("axis"), Of("diameter"), Of("height"), Of("state")!, Of("source")!);
    }

    // The numbers of a motor are values with their voltage as the condition, so a motor has no table: a number has one place. A stepper has its curve.
    private static SheetTable Table(JsonElement item, string place, string? kind)
    {
        DataSheetText.Members(item, TableMembers, place);
        var key = DataSheetText.Text(item, "key", place);
        if (kind == DataKeys.Stepper && key == Curve)
            return CurveTable(item, place);
        if (kind != "fuse" || key != FuseRows)
            throw Fault($"{place}: a component of the kind '{kind}' has no table '{key}'. A fuse has the table '{FuseRows}', and a stepper has the table '{Curve}'");
        if (DataSheetText.Text(item, "condition", place) is not null)
            throw Fault($"{place}: the table of a fuse has no condition");
        var (state, source) = (DataSheetText.Text(item, "state", place) ?? string.Empty, DataSheetText.Text(item, "source", place) ?? string.Empty);
        var columns = new List<SheetColumn>();
        foreach (var column in DataSheetText.List(item, "columns") ?? [])
        {
            DataSheetText.Members(column, ColumnMembers, $"{place}, a column");
            var (name, unit) = (DataSheetText.Text(column, "key", place), DataSheetText.Text(column, "unit", place));
            if (name is null || !FuseColumns.TryGetValue(name, out var rule))
                throw Fault($"{place}: the column '{name}' is not in the list: {string.Join(", ", FuseColumns.Keys)}");
            if (unit != rule.Unit)
                throw Fault($"{place}: the column '{name}' has the unit '{unit}', and it needs '{rule.Unit}'");
            columns.Add(new(name, unit!));
        }

        Once(columns.Select(column => column.Key), "column");
        if (columns.Count(column => column.Key != Shortest) != 2)
            throw Fault($"{place}: the table needs the columns '{Percent}' and '{Longest}'");

        var rows = new List<IReadOnlyList<string>>();
        foreach (var row in DataSheetText.List(item, "rows") ?? [])
        {
            var cells = Cells(row, $"{place}, the row {rows.Count + 1}");
            if (cells.Count != columns.Count)
                throw Fault($"{place}: the row {rows.Count + 1} has {cells.Count} cells for {columns.Count} columns");
            var numbers = new Dictionary<string, DecimalText>(StringComparer.Ordinal);
            for (var at = 0; at < columns.Count; at++)
            {
                if (cells[at].Length == 0 && columns[at].Key != Shortest)
                    throw Fault($"{place}: the row {rows.Count + 1} has no number in the column '{columns[at].Key}'");
                Check(FuseColumns[columns[at].Key], columns[at].Key, cells[at], state, source, $"{place}, the row {rows.Count + 1}");
                if (cells[at].Length > 0)
                    numbers[columns[at].Key] = DecimalText.Read(cells[at])!;
            }

            if (numbers.TryGetValue(Shortest, out var least) && least.IsAbove(numbers[Longest]))
                throw Fault($"{place}: the row {rows.Count + 1} has a shortest time above its longest one");
            var percents = columns.FindIndex(column => column.Key == Percent);
            if (rows.Count > 0 && !numbers[Percent].IsAbove(DecimalText.Read(rows[^1][percents])!))
                throw Fault($"{place}: the percents of the rows must rise");
            rows.Add(cells);
        }

        // A table with no row says nothing. A fuse with no known time has no table, and a check then does not say "good".
        return rows.Count > 0 ? new(key, columns, rows, state, source) : throw Fault($"{place}: the table has no row");
    }

    private static SheetTable CurveTable(JsonElement item, string place)
    {
        string Of(string name) => DataSheetText.Text(item, name, place) ?? string.Empty;
        var volts = Of("condition");
        if (MechanicsValues.VoltsOf(volts) is null)
            throw Fault($"{place}: the curve needs the voltage that it is for in 'condition', such as \"24 V\"");
        var columns = new List<SheetColumn>();
        foreach (var column in DataSheetText.List(item, "columns") ?? [])
        {
            DataSheetText.Members(column, ColumnMembers, $"{place}, a column");
            columns.Add(new(DataSheetText.Text(column, "key", place) ?? string.Empty, DataSheetText.Text(column, "unit", place) ?? string.Empty));
        }

        if (!columns.Select(column => column.Key).Order(StringComparer.Ordinal).SequenceEqual(CurveColumns.Keys))
            throw Fault($"{place}: the curve needs the columns '{Speed}' and '{Torque}', one time each");
        var table = new SheetTable(Curve, columns, [.. (DataSheetText.List(item, "rows") ?? []).Select((row, at) => Cells(row, $"{place}, the row {at + 1}"))], Of("state"), Of("source"), volts);
        foreach (var (row, at) in table.Rows.Select((row, at) => (row, at)))
        {
            if (row.Count != columns.Count || row.Contains(string.Empty))
                throw Fault($"{place}: the row {at + 1} needs a speed and a torque");
            foreach (var (column, cell) in columns.Zip(row))
            {
                if (DataValues.Fault(CurveColumns[column.Key], new DataValue(column.Key, cell, null, null, null, column.Unit, null, table.State, table.Source, null)) is { } fault)
                    throw Fault($"{place}, the row {at + 1}: '{column.Key}': {fault}");
            }
        }

        try
        {
            LineOf(table);
        }
        catch (ArgumentException)
        {
            throw Fault($"{place}: a curve has two rows or more and starts at the speed 0. Its speeds rise and its torques never rise. Where the maker shows a torque that rises, write the lowest torque up to that speed");
        }

        return table;
    }

    // The curve in rad/s and N.m.
    public static SpeedLine LineOf(SheetTable curve)
    {
        double[] Column(string key, string unit)
        {
            var at = curve.Columns.ToList().FindIndex(column => column.Key == key);
            return [.. curve.Rows.Select(row => DataValues.Numbers(new DataValue(key, row[at], null, null, null, curve.Columns[at].Unit, null, curve.State, curve.Source, null), unit).Value!.Value)];
        }

        return new([.. Column(Speed, "deg/s").Select(speed => speed * SineCosine.Degree).Zip(Column(Torque, "N.m"))]);
    }

    private static List<T> Items<T>(JsonElement root, string list, Func<string, IReadOnlyList<int>> lines, Func<JsonElement, string, T> read)
    {
        var items = new List<T>();
        var at = lines(list);
        foreach (var item in DataSheetText.List(root, list) ?? [])
            items.Add(read(item, $"Line {at[items.Count].ToString(CultureInfo.InvariantCulture)}, the line {items.Count + 1} of '{list}'"));
        return items;
    }

    // Each number of the line has the state and the source of the line, and the same check as a value of the sheet.
    private static void Numbers(JsonElement item, string place, Dictionary<string, DataKeys.Rule> rules)
    {
        var (state, source) = (DataSheetText.Text(item, "state", place), DataSheetText.Text(item, "source", place));
        foreach (var (name, rule) in rules)
            Check(rule, name, DataSheetText.Text(item, name, place) ?? string.Empty, state ?? string.Empty, source ?? string.Empty, place);
        // A line with no number can say why: the state "unknown" and the reason, and not one of the two alone.
        if ((state is not null || source is not null) && DataValues.Fault(new DataKeys.Rule(null), new DataValue("state", null, null, null, state == "unknown" ? null : "-", "1", null, state ?? string.Empty, source ?? string.Empty, null)) is { } fault)
            throw Fault($"{place}: {fault}");
    }

    private static void Check(DataKeys.Rule rule, string name, string number, string state, string source, string place)
    {
        if (number.Length > 0 && DataValues.Fault(rule, new DataValue(name, number, null, null, null, rule.Unit!, null, state, source, null)) is { } fault)
            throw Fault($"{place}: '{name}': {fault}");
    }

    private static string Identity(JsonElement item, string member, string place)
        => DataSheetText.Text(item, member, place) is { } id && id.Trim() == id ? id : throw Fault($"{place}: the member '{member}' is absent, or it starts or ends with a space");

    private static List<string> Texts(JsonElement item, string member, string place)
        => item.TryGetProperty(member, out var list) ? Cells(list, $"{place}, the member '{member}'") : [];

    private static List<string> Cells(JsonElement list, string place)
        => list.ValueKind == JsonValueKind.Array && list.EnumerateArray().All(cell => cell.ValueKind == JsonValueKind.String)
            ? [.. list.EnumerateArray().Select(cell => cell.GetString()!)]
            : throw Fault($"{place} is not a list of texts. A number is a text too, such as \"0.25\"");

    private static void Once(IEnumerable<string> names, string what)
    {
        if (names.GroupBy(name => name, StringComparer.Ordinal).FirstOrDefault(group => group.Count() > 1) is { } two)
            throw Fault($"The sheet has the {what} '{two.Key}' two times");
    }

    private static DataSheetText.FaultException Fault(string message) => new(message + ".");
}
