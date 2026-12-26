using System.Collections;
using System.Reflection;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Contracts.Schema;
using Design.Core;
using Design.Core.Analysis;
using Design.Core.Commands;
using Design.Core.Data;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Kernel;
using Design.Mechanics;
using Design.Mechanics.Motors;
using Design.Mechanics.Motion;
using Design.Values;

namespace Design.Tests.Mechanics;

// ADR-0605 item 2 (row S3.5, TASK-1631): a kept result of a motion is out of date when a number that the calculation reads has changed, and only then.
public sealed class MotionInputsTests
{
    // What the key leaves out, with its reason. A new member of a record is not here, so it must be in the key.
    private static readonly Dictionary<string, string> LeftOut = new()
    {
        ["AirShape.Length"] = "the corners give it",
        ["AirShape.Middle"] = "the corners give it",
        ["MotionRecord.Name"] = "a name changes no number",
        ["Known.Source"] = "the text that says who gave a mass changes no number",
        ["StrengthCheckRecord.Name"] = "a name changes no number",
        ["StrengthCheckRecord.HeldFaces"] = "the question about a catch has none",
        ["StrengthCheckRecord.Forces"] = "the question about a catch has none",
        ["StrengthCheckRecord.MotionId"] = "the question about a catch has none",
        ["FitRecord.Source"] = "the text that says where the limits of a gap come from changes no number",
        ["DataSheetRecord.Family"] = "the text of the sheet says it",
        ["DataSheetRecord.Key"] = "the text of the sheet says it",
        ["DataSheetRecord.Version"] = "the text of the sheet says it",
        ["DataSheetRecord.Name"] = "the text of the sheet says it",
        ["DataSheetRecord.Hash"] = "it comes from the text of the sheet",
        ["DataValue.Source"] = "the text that says who gave a value changes no number",
        ["DataValue.Date"] = "a date changes no number",
        ["Inputs.Error"] = "the machine reads if there is a shape, and not why there is none",
        ["Inputs.Part"] = "the key of the geometry names the shape. Only a shape that is not there is another machine",
    };

    [Fact]
    public void Each_Value_That_The_Reader_Gives_Is_In_The_Key()
    {
        var reading = Full();
        var first = Key(reading);
        Assert.Equal(first, Key(Full()));
        var changes = Changes(reading, typeof(MachineReading), "").ToList();
        Assert.All(changes, change => Assert.True(first != Key((MachineReading)change.Value!), $"{change.Path} is not in the key of a motion."));

        // The walk itself: it reaches the lead of a screw, a stop, the number in a mass, an order and a limit of a motor.
        Assert.Superset(new HashSet<string> { ".Transmissions[0].Ratio", ".Joints[0].High", ".Bodies[0].Mass.Matter.Typed.Range.High", ".Motion.Orders", ".Floor.Height", ".Floor.NormalY", ".Floor.Surface", ".Contacts[0].Shape.Radius", ".Contacts[0].Start.Low", ".Motors[0].Points[0].Limits[0].value.Low" }, changes.Select(change => change.Path).ToHashSet());
        Assert.NotEqual(first, MotionInputs.Of("Test", 2, reading).Key());
        Assert.NotEqual(first, MotionInputs.Of("Other", 1, reading).Key());
    }

    [Fact]
    public void What_The_Key_Leaves_Out_Keeps_It()
    {
        var reading = Full();
        var mass = reading.Bodies[0].Mass!;
        var other = reading with
        {
            Motion = reading.Motion with { Name = "Run" },
            Bodies = [reading.Bodies[0] with { Mass = mass with { Error = new("E-TEST", "Another text."), Matter = mass.Matter with { Typed = mass.Matter.Typed! with { Source = "Another person." } } } }],
        };
        Assert.Equal(Key(reading), Key(other));

        // The stops of a joint with none are not numbers.
        var free = reading with { Joints = [reading.Joints[0] with { Low = double.NegativeInfinity, High = double.PositiveInfinity }] };
        Assert.NotEqual(Key(reading), Key(free));
    }

    private static string Key(MachineReading reading) => MotionInputs.Of("Test", 1, reading).Key();

    // A reading with a value in each member and one item in each list.
    private static MachineReading Full()
    {
        static LowHigh Range(double low) => new(low, low + 1, low + 2, ValueState.Sheet);
        static Guid Id(int number) => new(number, 0, 0, new byte[8]);
        var frame = new JointFrame(new(1, 2, 3), new(1, 0, 0, 0));
        var known = new GetInertiaQueryHandler.Known(Range(1), true, "sheet", "Somebody");
        var limits = new Dictionary<string, LowHigh> { ["gearLimit"] = Range(10) };
        return new(
            new(Id(1), "Walk", "[]", [Id(2)], 0, 0, -1, 0.1, 0.2, "0.3"),
            [Id(2)],
            [new(Id(3), false, true, new(Id(4), new(Id(3), null!, null, null, 1), new("E-TEST", "A text."), new(known, false, true, known, "full", 12), new(1, 0, 0, 0, 4, 5, 6)), new(0.01, [new(1, 2, 3)]))],
            [new(Id(5), new("joint", JointKind.Pivot, 0, 1, frame, frame), 0.1, -1, 1)],
            new(0, 0, -9.81),
            [new(Id(6), 0, false, false, [new(7.4, Range(1), Range(2), Range(3), Range(4), Range(5), Range(6), Range(7), Range(8), Range(9), limits, new SpeedLine((0, 2), (5, 1)))])],
            [new(Id(7), 0, 0.5, Range(1), Range(2), Range(3))],
            [new(Id(8), 0, 0, 0.001, Range(1), Range(2), Range(3))],
            new(12, 0, 0.1, 1, "steel"),
            [new(Id(10), new(Id(10), ContactShapeRecord.Wheel, new(1, 2, 3), new(0, 1, 0), 20, 8, "pla", Id(11)), true, "pla", "pla+steel", Range(1), Range(2), Range(3))],
            [new("a joint is loose", Verdict.Depends, [Id(9)], ["a reason"])])
        {
            Sensors = [new(Id(12), true, Id(5), 0, 1, false, 0.5, 2)],
        };
    }

    // Each copy of a value with one thing changed, from the fields of its type. So a member that a later row adds is in the walk with no change here.
    internal static IEnumerable<(string Path, object? Value)> Changes(object value, Type type, string path)
    {
        type = Nullable.GetUnderlyingType(type) ?? type;
        if (type.IsEnum)
            return [(path, Enum.GetValues(type).Cast<object>().First(other => !other.Equals(value)))];
        switch (value)
        {
            case double number: return [(path, number + 0.25)];
            case int number: return [(path, number + 1)];
            case bool flag: return [(path, !flag)];
            case string text: return [(path, text + "x")];
            case Guid: return [(path, Guid.NewGuid())];
            case SpeedLine line: return [(path + ".Effort", line.Times(2, 1)), (path + ".Speed", line.Times(1, 2))];
            case IReadOnlyDictionary<string, LowHigh> pairs:
                return Changes(pairs.ToArray(), typeof(IReadOnlyList<KeyValuePair<string, LowHigh>>), path)
                    .Select(change => (change.Path, (object?)((KeyValuePair<string, LowHigh>[])change.Value!).ToDictionary(pair => pair.Key, pair => pair.Value)));
        }

        if (value is IEnumerable list)
        {
            var item = type.GetGenericArguments().Single();
            var items = list.Cast<object>().ToArray();
            Assert.True(items.Length > 0, $"{path} has no item in the reading of the test.");
            return items.SelectMany((one, index) => Changes(one, item, $"{path}[{index}]").Select(change => (change.Path, (object?)List(item, [.. items[..index], change.Value!, .. items[(index + 1)..]]))))
                .Append((path + " with no item", (object?)List(item, [])));
        }

        return Members(value, type, path);
    }

    private static IEnumerable<(string Path, object? Value)> Members(object value, Type type, string path)
    {
        var fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        Assert.True(fields.Length > 0, $"The test cannot change {path}, of the type {type}.");
        foreach (var field in fields)
        {
            var name = field.Name.TrimStart('<').Split('>')[0];
            var isPart = LeftOut.ContainsKey($"{type.Name}.{name}");
            if (isPart && field.FieldType != typeof(CheckInterferenceQueryHandler.Part))
                continue;
            var now = field.GetValue(value);
            Assert.True(now is not null, $"{path}.{name} has no value in the reading of the test.");
            if (Nullable.GetUnderlyingType(field.FieldType) is not null || new NullabilityInfoContext().Create(field).ReadState == NullabilityState.Nullable)
                yield return ($"{path}.{name} absent", With(value, field, null));
            foreach (var change in isPart ? [] : Changes(now, field.FieldType, $"{path}.{name}"))
                yield return (change.Path, With(value, field, change.Value));
        }
    }

    private static object With(object value, FieldInfo field, object? next)
    {
        var copy = typeof(object).GetMethod(nameof(MemberwiseClone), BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(value, null)!;
        field.SetValue(copy, next);
        return copy;
    }

    private static object List(Type item, object[] items)
    {
        var list = Array.CreateInstance(item, items.Length);
        items.CopyTo(list, 0);
        return list;
    }

    // The calculation of the tests: it says "good" for each machine that it gets.
    private sealed record MotionQuery(Guid Motion) : Query
    {
        public override string Name => "TestMotion";
        public override int SchemaVersion => 1;
    }

    private sealed class MotionCalculation : IQueryHandler, ICalculationHandler
    {
        public int Method { get; set; } = 1;

        public string QueryName => "TestMotion";
        public int SchemaVersion => 1;
        public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } = new Dictionary<string, FieldSchema>();
        public IReadOnlyDictionary<string, FieldSchema> Result { get; } = new Dictionary<string, FieldSchema>();

        public Query Create(QueryInput input) => throw new NotSupportedException();

        public Task<QueryHandlerResult> Handle(Query query, Document document, IGeometryBackend backend, CancellationToken ct) => throw new NotSupportedException();

        public CalculationStart Begin(Query query, Document document, IGeometryBackend backend, CancellationToken ct)
        {
            var reading = MachineReader.Begin(document, backend, ((IDocumentView)document).Records<MotionRecord>().Single(motion => motion.Id == ((MotionQuery)query).Motion), ct);
            return new(MotionInputs.Plan(QueryName, Method, reading, (machine, _, _) => new([new("machine", machine.Best, null, [new("parts", machine.Parts.Count, "1")])])), null);
        }
    }

    // The proof of the row: each change is made in a project, and an undo gives the same key again.
    [Fact]
    public async Task A_Changed_Input_Makes_The_Kept_Result_Out_Of_Date_And_A_Name_Does_Not()
    {
        static string Value(string key, string value, string unit, string? condition = null) => MotorRecordTests.Value(key, value, unit, condition);
        var calculation = new MotionCalculation();
        var project = new MachineReaderTests.Project(calculation);
        var ground = await project.Box((0, 0, 0), (40, 40, 40));
        var arm = await project.Box((10, 40, 10), (20, 60, 20));
        var car = await project.Box((0, 0, 100), (20, 20, 20));
        await project.Box((5000, 0, 0), (20, 20, 20));
        var far = (await project.Places()).Keys.Last();
        var pivot = await project.Join(JointRecord.Pivot, ground, "+y", arm);
        var slider = await project.Join(JointRecord.Slider, ground, "+z", car);
        await project.Do(new SetJointLimitsCommand { JointId = slider, LowerDistance = -20, UpperDistance = 60 });
        string[] numbers = [Value("freeAmps", "240", "mA", "7.4 V"), Value("freeSpeed", "600", "deg/s", "7.4 V"), Value("stallAmps", "3.3", "A", "7.4 V")];
        Task<Guid> Motor(string torque) => project.Sheet("component", [.. numbers, Value("stallTorque", torque, "N.mm", "7.4 V")]);
        var motor = await project.Do(new AddMotorCommand { SheetId = await Motor("1410"), JointId = pivot }, "motorId");
        var springs = await project.Sheet("spring", Value("turnStiffness", "0.5", "N.m/rad"));
        var spring = await project.Do(new AddSpringCommand { SheetId = springs, JointId = pivot, FreePlace = "10" }, "springId");
        var gear = await project.Sheet("transmission", Value("eta", "0.9", "1"));
        var screw = await project.Do(new AddTransmissionCommand { SheetId = gear, DriverJointId = pivot, DrivenJointId = slider, Lead = "8" }, "transmissionId");
        var orders = $$"""[{"do":"moveTo","axis":"joint:{{pivot}}","to":"30","unit":"deg","in":"1"}]""";
        var motion = await project.Motion([ground], orders);
        SetMotionCommand Motion(string name, string to) => new() { MotionId = motion, MotionName = name, Orders = orders.Replace("\"30\"", $"\"{to}\""), HeldBodyIds = ground.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1 };
        var (lighter, steel, stronger) = (Motion("Walk", "31"), await project.Sheet("material", Value("density", "7850", "kg/m3")), await Motor("1500"));

        var question = new MotionQuery(motion);
        var (run, refusal) = await project.Session.Runs.Start(project.Session, question);
        Assert.Null(refusal);
        while ((run = await project.Session.Runs.Get(run!.Id))!.State is RunState.Waiting or RunState.Running)
            await Task.Delay(1);
        Assert.Equal((RunState.Done, $"motion-{motion:N}"), (run.State, MotionInputs.Plan("Test", 1, Full() with { Motion = Full().Motion with { Id = motion } }, null!).KeepAs));
        async Task<bool> IsStale() => (await project.Session.Runs.Kept(project.Session, question))!.Stale;
        Assert.False(await IsStale());

        await project.Do(new RenameBodyCommand { BodyId = arm, NewName = "Beam" });
        await project.Do(Motion("Run", "30"));
        Assert.False(await IsStale());

        (string What, Command Change)[] changes =
        [
            ("the lead of the screw", new SetTransmissionCommand { TransmissionId = screw, SheetId = gear, DriverJointId = pivot, DrivenJointId = slider, Lead = "10" }),
            ("a mass", new SetBodyMassCommand { BodyId = arm, Mass = "11", MassLow = "11", MassHigh = "11", State = "measured", Source = "Written for the test." }),
            ("a material", new SetBodyMaterialCommand { BodyId = arm, MaterialId = steel, Filling = "full" }),
            ("the size of a body", new SetBoxSizeCommand { BoxId = arm, SizeX = 20, SizeY = 61, SizeZ = 20 }),
            ("the value of a joint", new SetJointValueCommand { JointId = slider, Distance = 5 }),
            ("the stops of a joint", new SetJointLimitsCommand { JointId = slider, LowerDistance = -20, UpperDistance = 61 }),
            ("a loose joint", new SetJointStateCommand { JointId = slider, State = JointRecord.Loose }),
            ("the sheet of a motor", new SetMotorCommand { MotorId = motor, SheetId = stronger, JointId = pivot }),
            ("a spring", new SetSpringCommand { SpringId = spring, SheetId = springs, JointId = pivot, FreePlace = "11" }),
            ("an order", lighter),
            ("a body that comes near", new PlaceBodyCommand { BodyId = far, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 60, Dy = 0, Dz = 0 }),
        ];
        foreach (var (what, change) in changes)
        {
            await project.Do(change);
            Assert.True(await IsStale(), $"A change of {what} keeps the result.");
            await project.Do(new UndoCommand());
            Assert.False(await IsStale(), $"An undo of {what} does not give the result back.");
        }

        calculation.Method = 2;
        Assert.True(await IsStale());
    }

    [Theory]
    [InlineData(Verdict.Good, false, Verdict.Good)]
    [InlineData(Verdict.Good, true, Verdict.NotVerified)]
    [InlineData(Verdict.Refused, true, Verdict.NotVerified)]
    public void A_Result_That_Is_Out_Of_Date_Is_Never_Good(Verdict old, bool stale, Verdict shown)
        => Assert.Equal(shown, new KeptResult(new("Test", 1, null, "", default, new([new("line", old, null, [])])), stale).Verdict);
}
