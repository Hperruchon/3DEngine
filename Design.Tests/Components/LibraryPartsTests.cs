using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Design.Contracts;
using Design.Core.Commands;
using Design.Tests.Governance;
using Design.Tests.Wiring;

namespace Design.Tests.Components;

// Row S5.7 (TASK-0824): the electric parts of the library. Two agents read the document of each maker alone, and the file SecondReading/numbers.json
// holds the numbers of the second one.
public sealed partial class LibraryPartsTests
{
    [GeneratedRegex(@"^-?\d+(\.\d+)?$")]
    private static partial Regex Decimal();

    private static string Text(string key) => RepositoryFiles.Read("Design.Values", "Library", "component", key + ".json");

    // Each number, unit and role of a sheet with its place, such as "stallAmps @ 6 V low", "pin vin voltsMax", "link a-b ampMax" and "row 135".
    private static SortedDictionary<string, string> Numbers(string sheet)
    {
        var root = JsonDocument.Parse(sheet).RootElement;
        SortedDictionary<string, string> found = new(StringComparer.Ordinal);
        IEnumerable<JsonElement> List(string name) => root.TryGetProperty(name, out var list) ? list.EnumerateArray() : [];
        void Add(string place, JsonElement item, params string[] not)
        {
            foreach (var member in item.EnumerateObject().Where(member => !not.Contains(member.Name) && member.Value.ValueKind == JsonValueKind.String && (member.Name is "unit" or "role" || Decimal().IsMatch(member.Value.GetString()!))))
                found.Add($"{place} {member.Name}", member.Value.GetString()!);
        }

        foreach (var value in List("values"))
            Add(value.GetProperty("key").GetString() + (value.TryGetProperty("condition", out var condition) ? " @ " + condition.GetString() : ""), value);
        foreach (var pin in List("pins"))
            Add("pin " + pin.GetProperty("id").GetString(), pin, "id", "number");
        foreach (var plug in List("connectors"))
            found.Add("connector " + plug.GetProperty("id").GetString(), string.Join(' ', plug.GetProperty("pinIds").EnumerateArray().Select(pin => pin.GetString())));
        foreach (var link in List("links"))
            Add($"link {link.GetProperty("fromPin").GetString()}-{link.GetProperty("toPin").GetString()}", link);
        // The place of a form is a choice of the sheet, and no maker prints it.
        foreach (var (at, form) in List("shape").Index())
            Add($"shape {at + 1}", form, "x", "y", "z");
        foreach (var row in List("tables").SelectMany(table => table.GetProperty("rows").EnumerateArray()).Select(row => row.EnumerateArray().Select(cell => cell.GetString()).ToList()))
            found.Add("row " + row[0], string.Join(' ', row.Skip(1)));
        return found;
    }

    [Fact]
    public void The_Two_Readings_Of_Each_Part_Have_The_Same_Numbers()
    {
        var second = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Components", "SecondReading", "numbers.json")).RootElement;
        // The two servos of S3.2 had their second reading for the plug and the size only.
        Assert.Equal(
            Directory.EnumerateFiles(RepositoryFiles.Path("Design.Values", "Library", "component")).Select(file => Path.GetFileNameWithoutExtension(file)).Order(StringComparer.Ordinal),
            second.EnumerateObject().Select(part => part.Name).Order(StringComparer.Ordinal));
        foreach (var part in second.EnumerateObject())
        {
            var numbers = Numbers(Text(part.Name)).Where(one => part.Name is not ("sts3215-7v4" or "sts3215-12v") || one.Key.StartsWith("pin ", StringComparison.Ordinal) || one.Key.StartsWith("connector ", StringComparison.Ordinal) || one.Key.StartsWith("shape ", StringComparison.Ordinal));
            Assert.Equal(part.Value.EnumerateObject().Select(one => $"{part.Name}: {one.Name} = {one.Value.GetString()}").Order(StringComparer.Ordinal), numbers.Select(one => $"{part.Name}: {one.Key} = {one.Value}").Order(StringComparer.Ordinal));
        }
    }

    // Parts of the library in one project. The text of a wire is "part pin part pin", and each wire is 300 mm of the silicone wire of the library.
    // A "+" at the end of a name is a second part of the same model.
    private static async Task<(WiringProject Project, Dictionary<string, Guid> Parts)> Machine(string parts, params string[] wires)
    {
        WiringProject project = new();
        Dictionary<string, Guid> made = [];
        Dictionary<string, Guid> sheets = [];
        foreach (var key in parts.Split(' '))
        {
            if (!sheets.ContainsKey(key.TrimEnd('+')))
                sheets[key.TrimEnd('+')] = await project.Sheet(Text(key.TrimEnd('+')));
            made[key] = await project.Applied(new AddComponentCommand { ComponentName = key, SheetId = sheets[key.TrimEnd('+')] }, "componentId");
        }

        var wire = await project.Sheet(Text("wire-silicone-awg20"));
        foreach (var ends in wires.Select(text => text.Split(' ')))
            await project.Wire(made[ends[0]], ends[1], made[ends[2]], ends[3], wire, "300");
        return (project, made);
    }

    // The blocked XL330 is 0.9 x 3.7 V / 1.11 A = 3 ohm at its coldest. The wires are 0.6 m of 0.03202 ohm/m, a little more when they are warm.
    [Fact]
    public async Task A_Servo_On_An_Adapter_Of_The_Library_Gets_Its_Numbers()
    {
        var (project, parts) = await Machine("supply-5v-gst25e05 xl330-m288", "supply-5v-gst25e05 plus xl330-m288 vdd", "supply-5v-gst25e05 minus xl330-m288 gnd");
        var report = await project.Check();
        Assert.Equal(["good", "good"], report.Lines.Where(line => line.Kind == "pin-order").Select(line => line.Verdict));
        var voltage = Assert.Single(report.Lines, line => line.Kind == "voltage");
        Assert.Equal(("not-verified", parts["xl330-m288"]), (voltage.Verdict, voltage.Subject));
        Assert.All(voltage.Inputs, input => Assert.Equal("contactOhmMax", input.Key));
        Assert.InRange(voltage.Value!.Value, 4.75 * 3 / (3 + 0.6 * 0.03202 * 1.1), 4.75 * 3 / (3 + 0.6 * 0.03202));
        Assert.Contains(report.Lines, line => line.Kind == "current" && line.Subject == parts["supply-5v-gst25e05"] && line.Verdict == "good" && Math.Abs(line.Value!.Value - 5.25 / 3) < 1e-9);
        Assert.Contains(report.Lines, line => line.Kind == "protection" && line.Verdict == "depends");
    }

    // 12.36 V on a servo of 6 V, and a battery whose plug has no printed order of the pins.
    [Fact]
    public async Task A_Wrong_Adapter_Is_Refused_And_An_Unknown_Plug_Is_Not_Good()
    {
        var (project, parts) = await Machine("supply-12v-gst25e12 xl330-m288", "supply-12v-gst25e12 plus xl330-m288 vdd", "supply-12v-gst25e12 minus xl330-m288 gnd");
        Assert.Equal("refused", (await project.Line("voltage", parts["xl330-m288"])).Verdict);

        (project, parts) = await Machine("nimh-5aa-pololu-2223 sts3215-7v4", "nimh-5aa-pololu-2223 plus sts3215-7v4 vcc", "nimh-5aa-pololu-2223 minus sts3215-7v4 gnd");
        Assert.Equal("not-verified", (await project.Line("pin-order", parts["nimh-5aa-pololu-2223"])).Verdict);
        Assert.Equal("not-verified", (await project.Line("pin-order", parts["sts3215-7v4"])).Verdict);
    }

    // Two blocked servos take 3.94 A of 4 A with the numbers of this sheet, but another version of the STS3215 takes more, and the sheet names none.
    [Fact]
    public async Task A_Servo_With_No_Exact_Model_Gives_No_Good_Current()
    {
        const string Supply = "supply-5v-gst25e05", Servo = "sts3215-7v4";
        var (project, parts) = await Machine(Supply + " " + Servo, $"{Supply} plus {Servo} vcc", $"{Supply} minus {Servo} gnd");
        Assert.Contains((await project.Check()).Lines, line => line.Kind == "current" && line.Subject == parts[Supply] && line.Verdict == "not-verified" && line.Inputs.Any(input => input.Key == "reference"));
    }

    // The 5 A of the adapter are for its two plugs together.
    [Fact]
    public async Task Two_Servos_On_One_Adapter_Share_Its_Current()
    {
        var (project, parts) = await Machine("supply-12v-gst25e12 bus-servo-adapter-a sts3215-12v sts3215-12v+", "supply-12v-gst25e12 plus bus-servo-adapter-a dcPlus", "supply-12v-gst25e12 minus bus-servo-adapter-a dcMinus",
            "bus-servo-adapter-a servo1Volts sts3215-12v vcc", "bus-servo-adapter-a servo1Gnd sts3215-12v gnd", "bus-servo-adapter-a servo2Volts sts3215-12v+ vcc", "bus-servo-adapter-a servo2Gnd sts3215-12v+ gnd");
        var line = Assert.Single((await project.Check()).Lines, line => line.Kind == "current" && line.Subject == parts["bus-servo-adapter-a"] && line.High == 5 && line.Value > 5);
        Assert.NotEqual("good", line.Verdict);
    }

    // The maker of each of these numbers prints a typical one only, and the check does not say "good" with a supposed number.
    [Theory]
    [InlineData("atof-3a", "ohmCold")]
    [InlineData("regulator-5v-d24v50f5", "efficiencyLow")]
    [InlineData("regulator-5v-d24v50f5", "ampsOutMax")]
    [InlineData("nimh-5aa-pololu-2223", "capacityAh")]
    [InlineData("tb6612fng-pololu-713", "ohmPath")]
    [InlineData("pico-h", "amps")]
    public void A_Typical_Number_Is_Only_Supposed(string key, string value)
        => Assert.Equal("supposed", JsonDocument.Parse(Text(key)).RootElement.GetProperty("values").EnumerateArray().Single(one => one.GetProperty("key").GetString() == value).GetProperty("state").GetString());

    // At its rated current a fuse is warm, and it then has more resistance than the cold number of its sheet.
    [Theory]
    [InlineData("atof-2a", 53.5, 141, 2)]
    [InlineData("atof-3a", 31.1, 137, 3)]
    [InlineData("atof-5a", 17.85, 128, 5)]
    public void The_Resistance_Of_A_Fuse_Holds_The_Cold_One_And_The_Warm_One(string key, double cold, double millivolts, double amps)
    {
        var numbers = Numbers(Text(key));
        Assert.Equal(0.9 * cold / 1000, double.Parse(numbers["ohmCold low"], CultureInfo.InvariantCulture), 1e-5);
        Assert.Equal(1.1 * millivolts / amps / 1000, double.Parse(numbers["ohmCold high"], CultureInfo.InvariantCulture), 1e-5);
    }

    // Two readers of a weak order do not make it a sure one.
    [Theory]
    [InlineData("unknown")]
    [InlineData("unconfirmed")]
    [InlineData("supposed")]
    public async Task A_Weak_Order_Of_A_Plug_Is_Not_Good(string state)
    {
        const string Plug = "\"removable\":true}";
        Assert.Contains(Plug, Text("xl330-m288"), StringComparison.Ordinal);
        WiringProject project = new();
        async Task<Guid> Part(string text) => await project.Applied(new AddComponentCommand { ComponentName = "Part", SheetId = await project.Sheet(text) }, "componentId");
        var (supply, servo) = (await Part(Text("supply-5v-gst25e05")), await Part(Text("xl330-m288").Replace(Plug, $"\"removable\":true,\"state\":\"{state}\",\"source\":\"Test.\"}}", StringComparison.Ordinal)));
        await project.Wire(supply, "plus", servo, "vdd");
        Assert.Equal(("good", "not-verified"), ((await project.Line("pin-order", supply)).Verdict, (await project.Line("pin-order", servo)).Verdict));
    }
}
