using System.Reflection;
using System.Text.RegularExpressions;

using Design.Contracts;
using Design.Contracts.Handlers;
using Design.Contracts.Schema;
using Design.Core;
using Design.Core.Assets;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Geometry.Manifold;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Tests.Persistence;
using Xunit;

namespace Design.Tests.Hosting;

// ADR-0885: the checks that each command and each query takes from its declaration. A new handler takes them with no line here.
public class AllCommandsTests
{
    private static readonly IReadOnlyList<ICommandHandler> Commands = HandlerCatalog.CommandHandlers();
    private static readonly IReadOnlyList<IQueryHandler> Queries = HandlerCatalog.QueryHandlers();

    private static readonly CommandRegistry Registry = Registered();

    // The declarations by the text that a case shows.
    private static readonly IReadOnlyDictionary<string, IReadOnlyDictionary<string, FieldSchema>> Declared =
        Commands.Select(handler => (Name: $"{handler.CommandName}@{handler.SchemaVersion}", handler.Parameters))
            .Concat(Queries.Select(handler => (Name: $"{handler.QueryName}@{handler.SchemaVersion}", handler.Parameters)))
            .ToDictionary(one => one.Name, one => one.Parameters, StringComparer.Ordinal);

    // The parameters that the record names with other words.
    private static readonly IReadOnlyDictionary<string, string> OtherNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["lightX"] = "LightDirectionX", ["lightY"] = "LightDirectionY", ["lightZ"] = "LightDirectionZ", ["savedViewId"] = "ViewId",
    };

    public static TheoryData<string> Handlers()
        => new(typeof(HandlerCatalog).Assembly.GetTypes()
            .Where(type => type is { IsAbstract: false, IsInterface: false } && (typeof(ICommandHandler).IsAssignableFrom(type) || typeof(IQueryHandler).IsAssignableFrom(type)))
            .Select(type => type.FullName!).Order(StringComparer.Ordinal));

    [Theory]
    [MemberData(nameof(Handlers))]
    public void The_Catalog_Has_Each_Handler_One_Time(string handler)
        => Assert.Single(Commands.Cast<object>().Concat(Queries), one => one.GetType().FullName == handler);

    public static TheoryData<string, string> Parameters()
    {
        var data = new TheoryData<string, string>();
        foreach (var (name, parameters) in Declared)
            foreach (var parameter in parameters.Keys)
                data.Add(name, parameter);
        return data;
    }

    public static TheoryData<string, string, string, string> Refusals()
    {
        var data = new TheoryData<string, string, string, string>();
        foreach (var (name, parameters) in Declared)
        {
            data.Add(name, "notDeclared", "text", "unknown");
            foreach (var (parameter, field) in parameters)
            {
                if (field.Required)
                    data.Add(name, parameter, "absent", "required");
                if (field.Type != "string")
                    data.Add(name, parameter, "text", field.Type);
                if (field.Type == "number")
                    data.Add(name, parameter, "NaN", "finite");
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(Refusals))]
    public void A_Wrong_Value_Is_Refused_With_The_Name_Of_Its_Parameter(string name, string parameter, string value, string rule)
    {
        var raw = Samples(name);
        if (value == "absent")
            raw.Remove(parameter);
        else
            raw[parameter] = value;

        var bound = ParameterBinder.Bind(Declared[name], raw);

        Assert.True(!bound.IsSuccess, $"{name}.{parameter} = {value} ({rule}) is accepted.");
        Assert.Equal(parameter, Assert.Single(bound.Failures).Field);
        Assert.Contains(parameter, bound.FirstMessage, StringComparison.Ordinal);
    }

    // Create and Encode copy each parameter by hand. Each value is different, so a forgotten or an exchanged one changes.
    [Theory]
    [MemberData(nameof(Parameters))]
    public void A_Parameter_Keeps_Its_Value_Through_The_Log(string name, string parameter)
    {
        var raw = Samples(name, parameter);
        var bound = ParameterBinder.Bind(Declared[name], raw);
        Assert.True(bound.IsSuccess, bound.FirstMessage);
        var expected = bound.Values![parameter];

        if (Commands.FirstOrDefault(one => $"{one.CommandName}@{one.SchemaVersion}" == name) is not { } handler)
        {
            var query = Queries.Single(one => $"{one.QueryName}@{one.SchemaVersion}" == name).Create(new QueryInput(bound.Values, Guid.Empty));
            AssertMember(query, parameter, expected);
            return;
        }

        var encoder = Assert.IsAssignableFrom<ICommandEncoder>(handler);
        var command = handler.Create(new CommandInput(bound.Values, Guid.NewGuid(), 7));
        AssertMember(command, parameter, expected);
        Assert.Equal(expected, encoder.Encode(command).GetValueOrDefault(parameter));

        var line = EntryCodec.Entry(8, new("test", "1"), command, encoder.Encode(command), null, out var refusal);
        Assert.True(line is not null, refusal);
        var read = EntryCodec.ReadEntry(line!, Registry).Command;
        Assert.Equal(expected, encoder.Encode(read).GetValueOrDefault(parameter));
        Assert.Equal((command.CommandId, command.ExpectedDocumentVersion), (read.CommandId, read.ExpectedDocumentVersion));
    }

    public static IEnumerable<object[]> Optionals()
        => Declared.SelectMany(one => one.Value.Where(field => !field.Value.Required).Select(field => new object[] { one.Key, field.Key }));

    [Theory]
    [MemberData(nameof(Optionals))]
    public void An_Absent_Optional_Parameter_Is_Accepted(string name, string parameter)
    {
        var raw = Samples(name);
        raw.Remove(parameter);
        var bound = ParameterBinder.Bind(Declared[name], raw);
        Assert.True(bound.IsSuccess, bound.FirstMessage);

        if (Commands.FirstOrDefault(one => $"{one.CommandName}@{one.SchemaVersion}" == name) is { } handler)
            ((ICommandEncoder)handler).Encode(handler.Create(new CommandInput(bound.Values!, Guid.NewGuid(), null)));
        else
            Queries.Single(one => $"{one.QueryName}@{one.SchemaVersion}" == name).Create(new QueryInput(bound.Values!, Guid.Empty));
    }

    // The bounds from the geometry, and not from the declarations: a size of a solid is above zero, so a length with a word of a
    // size in its name has that bound with no line here. A line here gives another bound, or says who checks the value.
    private static readonly IReadOnlyDictionary<string, (double? Above, double? AtLeast)> OtherBounds = Others(
    [
        ("ChamferEdges SetChamfer", "size", 0.001, "A cut has a least size of one micrometre."),
        ("KeepMatter", "thickness", 0, "Zero takes the kept matter away."),
        ("RoundEdges SetRound", "radius", 0.001, "A cut has a least size of one micrometre."),
        ("AddTongue SetTongue", "height thickness", null, "The tongue has its own least wall and its own code."),
        ("RepeatShape SetRepeat", "height width", null, "The repeat has its own code, and it gives the least size with it."),
        ("HollowBody SetHollow", "thickness", null, "The hollow has its own code."),
        ("CutForLid SetLid", "armLength armWidth bumpHeight grooveDepth grooveHeight hookLength knuckleDiameter knuckleWidth lidHeight lidLengthExtra lidThickness lidWidthExtra "
            + "lipThickness notchDepth notchLength pinDiameter pinLength rimDepth rimThickness slitWidth", null, "The kind of lid says which sizes it has, and the extra sizes can be below zero."),
        ("AddHardware SetHardware SetFastening AddScrew", "length", null, "The table of the screws gives the longest one, with its own code."),
        ("AddSketchCircle", "radius", null, "The least radius is not the same for an entry of an old log."),
        ("SetContactShape", "radius width", null, "The kind of contact says which sizes it has."),
        ("AddSavedView SetSavedView", "height", null, "The view has its own least and largest height, with its own code."),
        ("SetFloor", "height", null, "It is a position, and it can be below zero."),
        ("CheckPlugAccess", "holeDiameter", null, "The bus checks the bounds of commands only."),
        ("CheckToolAccess", "diameter length", null, "The bus checks the bounds of commands only."),
        ("CheckWireMotion", "freeLength", null, "The bus checks the bounds of commands only."),
        ("GetMeasuredErrors", "size", null, "The bus checks the bounds of commands only."),
        ("GetUnfreedZones", "depth thickness", null, "The bus checks the bounds of commands only."),
    ]);

    private static Dictionary<string, (double?, double?)> Others((string Names, string Parameters, double? AtLeast, string Reason)[] rows)
        => rows.SelectMany(row => row.Names.Split(' ').SelectMany(name => row.Parameters.Split(' ').Select(parameter => ($"{name}@1.{parameter}", ((double?)null, row.AtLeast))))).ToDictionary();

    private static bool IsSize(string parameter, FieldSchema field)
        => field is { Type: "number", Unit: UnitKinds.Length } && SizeWord.IsMatch(parameter);

    private static readonly Regex SizeWord = new("size|radius|height|diameter|depth|thickness|width|length", RegexOptions.IgnoreCase);

    public static TheoryData<string, string> Bounded()
    {
        var data = new TheoryData<string, string>();
        foreach (var (name, parameters) in Declared)
            foreach (var (parameter, field) in parameters)
                if (IsSize(parameter, field) || field.Above is not null || field.AtLeast is not null)
                    data.Add(name, parameter);
        return data;
    }

    [Theory]
    [MemberData(nameof(Bounded))]
    public void A_Size_Declares_The_Bound_That_The_Geometry_Gives(string name, string parameter)
    {
        var field = Declared[name][parameter];
        var listed = OtherBounds.TryGetValue($"{name}.{parameter}", out var other);
        Assert.True(listed || IsSize(parameter, field), $"{name}.{parameter} declares a bound that no independent source gives. Add its line to OtherBounds.");
        var expected = listed ? (other.Above, other.AtLeast) : (0, null);
        Assert.True(expected == (field.Above, field.AtLeast), $"{name}.{parameter} declares above {field.Above?.ToString() ?? "none"}, at least {field.AtLeast?.ToString() ?? "none"}; the geometry gives {expected}.");
    }

    [Fact]
    public void Each_Other_Bound_Names_A_Parameter()
        => Assert.Empty(OtherBounds.Keys.Except(Bounded().Select(row => $"{row[0]}.{row[1]}")));

    public static TheoryData<string, string, double, bool> Bounds()
    {
        var data = new TheoryData<string, string, double, bool>();
        foreach (var (name, parameters) in Declared)
            foreach (var (parameter, field) in parameters)
                if ((field.Above ?? field.AtLeast) is { } bound)
                {
                    data.Add(name, parameter, Math.BitDecrement(bound), false);
                    data.Add(name, parameter, bound, field.Above is null);
                    data.Add(name, parameter, Math.BitIncrement(bound), true);
                    data.Add(name, parameter, double.NaN, false);
                    data.Add(name, parameter, double.PositiveInfinity, false);
                }
        return data;
    }

    // The handler can refuse a permitted value for another reason, for example a body that the document does not have.
    [Theory]
    [MemberData(nameof(Bounds))]
    public async Task The_Bus_Refuses_A_Value_Out_Of_The_Declared_Bound(string name, string parameter, double value, bool permitted)
    {
        var handler = Commands.Single(one => $"{one.CommandName}@{one.SchemaVersion}" == name);
        var values = Samples(name);
        values[parameter] = value;
        var session = new DocumentSession(DesignHosting.CreateDefault(new InProcessMeshBackend()));

        var error = (await session.Apply(handler.Create(new CommandInput(values, Guid.NewGuid(), null)))).Error;

        var refused = error?.Code == DiagnosticCodes.GeomInvalidParam && error.Message.Contains($"for '{parameter}'", StringComparison.Ordinal);
        Assert.True(refused != permitted, $"{name}.{parameter} = {value} must be {(permitted ? "permitted" : "refused")}, and the answer is {error?.Code} {error?.Message}");
    }

    // The steps of a kept project are valid, so each command in it proves its undo and its redo.
    [NativeManifoldTheory]
    [MemberData(nameof(Projects))]
    public async Task Undo_Of_Each_Step_Then_Redo_Gives_The_Same_Design(string project)
    {
        var assets = new AssetBytes();
        foreach (var file in Directory.GetFiles(RepositoryFiles.Path("testdata", "stl")))
            assets.Add(await File.ReadAllBytesAsync(file));
        var path = RepositoryFiles.Path("testdata", "projects", project);
        using var backend = new ManifoldGeometryBackend();
        var session = new DocumentSession(DesignHosting.CreateDefault(backend, DocumentFile.ReadLengthUnit(path), DocumentFile.ReadKind(path), assets));
        await DocumentFile.Read(session, path);
        var before = await OldProjectContent.Read(session);

        var steps = 0;
        while ((await session.Apply(new UndoCommand())).Status == CommandStatus.Applied)
            steps++;
        Assert.True(steps > 0, $"{project} has no step to undo.");
        Assert.Equal(0, await session.Read((document, _) => document.Bodies.Count() + document.Joints.Count() + document.Sketches.Count() + document.References.Count()));
        for (var step = 1; step <= steps; step++)
        {
            var redo = await session.Apply(new RedoCommand());
            Assert.True(redo.Status == CommandStatus.Applied, $"{project}, redo {step} of {steps}: {redo.Error?.Message}");
        }

        var after = await OldProjectContent.Read(session);
        before.Remove("Version");
        after.Remove("Version");
        session.Close();
        Assert.Empty(OldProjectContent.Differences(before, after));
    }

    public static TheoryData<string> Projects() => OldProjectTests.Names();

    // The record names its member as the parameter, or with a longer name: Eye.X of the camera is eyeX, and SheetName is name.
    // This finds an exchange that Create and Encode both make.
    private static void AssertMember(object record, string parameter, object? expected)
    {
        var members = Members(record, string.Empty).ToList();
        var named = members.Where(one => one.Name.Equals(parameter, StringComparison.OrdinalIgnoreCase)).ToList();
        if (named.Count == 0)
            named = members.Where(one => one.Name.EndsWith(OtherNames.GetValueOrDefault(parameter, parameter), StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.True(named.Count > 0, $"{record.GetType().Name} has no member with the name of the parameter {parameter}; OtherNames gives another name.");
        Assert.Contains(expected, named.Select(one => one.Value));
    }

    private static IEnumerable<(string Name, object? Value)> Members(object record, string prefix)
        => record.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(member => prefix.Length > 0 || typeof(Command).GetProperty(member.Name) is null && typeof(Query).GetProperty(member.Name) is null && member.GetIndexParameters().Length == 0)
            .Select(member => (Name: prefix + member.Name, Value: member.GetValue(record)))
            .SelectMany(one => one.Value?.GetType().Namespace?.StartsWith("Design.", StringComparison.Ordinal) == true ? Members(one.Value, one.Name).Append(one) : [one]);

    // One different valid value for each parameter. A boolean is true only when it is the one that the case examines.
    private static Dictionary<string, object?> Samples(string name, string? examined = null)
        => Declared[name].Select((field, index) => (field.Key, Value: (object?)(field.Value.Type switch
        {
            "number" => 1.25 + index,
            "integer" => 2L + index,
            "boolean" => field.Key == examined,
            "guid" => new Guid(index + 1, 0, 0, new byte[8]),
            "datetime" => new DateTime(2026, 1, 1 + index, 0, 0, 0, DateTimeKind.Utc),
            "string" => $"{field.Key} {index}",
            _ => throw new InvalidOperationException($"{name}.{field.Key} has the type {field.Value.Type}, which has no sample."),
        }))).ToDictionary(one => one.Key, one => one.Value, StringComparer.Ordinal);

    private static CommandRegistry Registered()
    {
        var registry = new CommandRegistry();
        foreach (var handler in Commands)
            registry.Register(handler);
        return registry;
    }
}
