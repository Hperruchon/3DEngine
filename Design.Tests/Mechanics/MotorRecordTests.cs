using System.Globalization;
using System.Text.Json;
using Design.Contracts;
using Design.Contracts.Data;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Mechanics.Motors;
using Design.Tests.Geometry;
using Design.Tests.Governance;
using Design.Values;

namespace Design.Tests.Mechanics;

// ADR-0807 items 1 to 4 and 7 (row S3.2, TASK-1626): the motor, the spring and the transmission of a project, and what is known of each one.
// The scene is a base with two pivots, A and B, a slider S and a fixed joint F.
public sealed class MotorRecordTests
{
    private static DocumentSession NewSession() => new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command, string? output = null)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return output is not null && result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private static async Task Refused(DocumentSession session, string code, Command command) => Assert.Equal(code, (await session.Apply(command with { CommandId = Guid.NewGuid() })).Error?.Code);

    private static Task<Guid> Sheet(DocumentSession session, string text) => Applied(session, new AddDataSheetCommand { Sheet = text }, "sheetId");

    private static string Library(string family, string key) => RepositoryFiles.Read("Design.Values", "Library", family, key + ".json").Replace("\r", "", StringComparison.Ordinal);

    internal static string Text(string family, string values = "", string reference = "")
        => $$"""{"format":1,"family":"{{family}}",{{(family == "component" ? "\"kind\":\"servo\"," : "")}}"key":"k-{{Guid.NewGuid():N}}","version":1,"name":"Test",{{reference}}"values":[{{values}}]}""";

    internal static string Value(string key, string value, string unit, string? condition = null, string state = "sheet", bool sides = true)
        => $$"""{"key":"{{key}}",{{(sides ? $"\"low\":\"{value}\"," : "")}}"value":"{{value}}",{{(sides ? $"\"high\":\"{value}\"," : "")}}"unit":"{{unit}}",{{(condition is null ? "" : $"\"condition\":\"{condition}\",")}}"state":"{{state}}","source":"Written for the test."}""";

    // The numbers of the version C046, as its specification of 2025-04-15 prints them.
    private static string C046(string reference = "\"reference\":\"ST-3215-C046\",") => Text("component", string.Join(',',
        Value("freeAmps", "240", "mA", "7.4 V"), Value("freeSpeed", "600", "deg/s", "7.4 V"), Value("ratedTorque", "0.45", "N.m", "7.4 V"),
        Value("stallAmps", "3.3", "A", "7.4 V"), Value("stallTorque", "1.41", "N.m", "7.4 V")), reference);

    private sealed record Scene(DocumentSession Session, Guid A, Guid B, Guid S, Guid F);

    private static async Task<Scene> Build(DocumentSession? given = null)
    {
        var session = given ?? NewSession();
        Task<Guid> Box() => Applied(session, new CreateBoxCommand { SizeX = 10, SizeY = 10, SizeZ = 10 }, "bodyId");
        var ground = await Box();
        async Task<Guid> Joint(string kind, string face)
        {
            var child = await Box();
            var joint = new AddJointCommand { Kind = kind, ParentBodyId = ground, ParentFeatureId = ground, ParentElement = face, ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z" };
            return await Applied(session, kind == JointRecord.Pivot ? joint with { Cos = 1, Sin = 0 } : kind == JointRecord.Slider ? joint with { Distance = 5 } : joint, "jointId");
        }

        return new Scene(session, await Joint(JointRecord.Pivot, "+x"), await Joint(JointRecord.Pivot, "+y"), await Joint(JointRecord.Slider, "+z"), await Joint(JointRecord.Fixed, "-x"));
    }

    private static async Task<MotorEntry> Motor(DocumentSession session, Guid id) => (await session.Query<MotorsInfo>(new GetMotorsQuery())).Result!.Motors.Single(entry => entry.Motor.Id == id);

    private static async Task<SpringEntry> Spring(DocumentSession session) => Assert.Single((await session.Query<SpringsInfo>(new GetSpringsQuery())).Result!.Springs);

    private static async Task<TransmissionEntry> Transmission(DocumentSession session, Guid id)
        => (await session.Query<TransmissionsInfo>(new GetTransmissionsQuery())).Result!.Transmissions.Single(entry => entry.Transmission.Id == id);

    private static Task<List<object>> Records(DocumentSession session) => session.Read((document, _) =>
    {
        IDocumentView view = document;
        return view.Records<MotorRecord>().Cast<object>().Concat(view.Records<SpringRecord>()).Concat(view.Records<TransmissionRecord>()).ToList();
    });

    // What the calculation of a motor takes. The two units with no line in the table are the revolution in radians only.
    private static MotorRow Row(IReadOnlyList<DataValue> values, string condition)
    {
        double Of(string key, string unit)
        {
            var value = values.Single(value => value.Key == key && value.Condition == condition);
            return Units.Read(null, DecimalText.Read(value.Value!), null, ValueState.Sheet, value.Unit!, unit).Value!.Value;
        }

        return new MotorRow(double.Parse(condition[..^2], CultureInfo.InvariantCulture), Of("stallAmps", "A"), Of("freeAmps", "A"), Of("stallTorque", "N.m"), Of("freeSpeed", "deg/s") * Math.PI / 180, Of("ratedTorque", "N.m"));
    }

    // DAT-104: the name STS3215 has several versions with other efforts, so a sheet with no exact model is "not-verified", and the version C046 has its own effort.
    [Fact]
    public async Task A_Servo_With_No_Version_Is_Not_Verified()
    {
        var answers = JsonDocument.Parse(RepositoryFiles.Read("Design.Tests", "Mechanics", "Cases", "DAT-104.json")).RootElement.GetProperty("answers");
        var scene = await Build();
        var session = scene.Session;
        var common = await Applied(session, new AddMotorCommand { JointId = scene.A, SheetId = await Sheet(session, Library("component", "sts3215-7v4")) }, "motorId");
        var exact = await Applied(session, new AddMotorCommand { JointId = scene.B, SheetId = await Sheet(session, C046()) }, "motorId");

        var open = await Motor(session, common);
        Assert.Equal(answers[0].GetProperty("verdict").GetString(), open.Word);
        Assert.Contains(MechanicsWords.NoExactModel, open.Reasons);
        Assert.Equal(["6 V", "7.4 V"], open.Voltages);

        var known = await Motor(session, exact);
        Assert.Equal(("depends", 0), (known.Word, known.Reasons.Count));
        Assert.InRange(new MotorSheet([Row(known.Values, "7.4 V")]).RowOf(7.4)!.BlockedEffort - answers[1].GetProperty("value").GetDouble(), -answers[1].GetProperty("tolerance").GetDouble(), answers[1].GetProperty("tolerance").GetDouble());

        // The same numbers with no exact model lose the word.
        await Applied(session, new SetMotorCommand { MotorId = exact, JointId = scene.B, SheetId = await Sheet(session, C046("")) });
        Assert.Equal(("not-verified", MechanicsWords.NoExactModel), ((await Motor(session, exact)).Word, Assert.Single((await Motor(session, exact)).Reasons)));
    }

    // Item 4: the two sheets of the library give the calculation its row. The second way is the printed number: kg.cm, and the time of 60 degrees.
    [Theory]
    [InlineData("sts3215-7v4", "6 V", 16.5, 2.0, 0.130, 0.238, 4)]
    [InlineData("sts3215-7v4", "7.4 V", 19.5, 2.5, 0.150, 0.192, 5)]
    [InlineData("sts3215-12v", "12 V", 30, 2.7, 0.180, 0.222, 10)]
    public async Task A_Sheet_Of_The_Library_Gives_The_Row_Of_The_Calculation(string key, string condition, double stall, double amps, double free, double time, double rated)
    {
        var session = NewSession();
        await Sheet(session, Library("component", key));
        var row = Row((await session.Query<DataSheetsInfo>(new GetDataSheetsQuery())).Result!.Sheets[0].Values, condition);
        Assert.Equal((amps, free), (row.BlockedCurrent, row.FreeCurrent));
        Assert.Equal(stall * 0.0980665, row.BlockedEffort, 3);
        Assert.Equal(rated * 0.0980665, row.RatedEffort!.Value, 3);
        Assert.Equal(Math.PI / 3 / time, row.FreeSpeed, 2);
    }

    // Item 7: each value that lacks takes the word away. A value that is only supposed, or with no side, is said and does not change the word.
    [Fact]
    public async Task A_Motor_Says_What_Its_Sheet_Lacks()
    {
        var scene = await Build();
        var session = scene.Session;
        var motor = await Applied(session, new AddMotorCommand { JointId = scene.A, SheetId = await Sheet(session, C046()) }, "motorId");
        async Task Says(string text, string word, params string[] reasons)
        {
            await Applied(session, new SetMotorCommand { MotorId = motor, JointId = scene.A, SheetId = await Sheet(session, text) });
            var entry = await Motor(session, motor);
            Assert.Equal(word, entry.Word);
            Assert.Equal(reasons, entry.Reasons);
        }

        await Says(C046().Replace("ratedTorque", "shortTorque", StringComparison.Ordinal), "not-verified", MechanicsWords.NoRatedTorque);
        await Says(C046().Replace("stallAmps", "ratedAmps", StringComparison.Ordinal), "not-verified", MechanicsWords.NoVoltage);
        await Says(C046().Replace("\"high\":\"3.3\",", "", StringComparison.Ordinal), "depends", MechanicsWords.NoSides);
        await Says(C046().Replace("\"value\":\"3.3\",\"high\":\"3.3\",\"unit\":\"A\",\"condition\":\"7.4 V\",\"state\":\"sheet\"", "\"value\":\"3.3\",\"high\":\"3.3\",\"unit\":\"A\",\"condition\":\"7.4 V\",\"state\":\"supposed\"", StringComparison.Ordinal), "depends", MechanicsWords.Supposed);
        await Says(C046().Replace("\"value\":\"3.3\",\"high\":\"3.3\",\"unit\":\"A\",\"condition\":\"7.4 V\",\"state\":\"sheet\"", "\"value\":\"3.3\",\"high\":\"3.3\",\"unit\":\"A\",\"condition\":\"7.4 V\",\"state\":\"unconfirmed\"", StringComparison.Ordinal), "not-verified", MechanicsWords.Unconfirmed);

        // A motor turns, so it needs a lead to move a slider. A waiting joint does not move.
        await Applied(session, new SetMotorCommand { MotorId = motor, JointId = scene.S, SheetId = await Sheet(session, C046()) });
        Assert.Equal([MechanicsWords.NeedsLead], (await Motor(session, motor)).Reasons);
        // A transmission from another joint moves the slider and does not turn this motor.
        var gear = new AddTransmissionCommand { SheetId = await Sheet(session, Text("transmission")), DriverJointId = scene.A, DrivenJointId = scene.S, Lead = "8" };
        var other = await Applied(session, gear, "transmissionId");
        Assert.Equal([MechanicsWords.NeedsLead], (await Motor(session, motor)).Reasons);
        await Applied(session, new RemoveTransmissionCommand { TransmissionId = other });
        await Applied(session, gear with { CommandId = Guid.NewGuid(), DriverJointId = scene.S });
        Assert.Equal("depends", (await Motor(session, motor)).Word);
        await Applied(session, new SetJointStateCommand { JointId = scene.S, State = JointRecord.Waiting });
        Assert.Equal([MechanicsWords.Waiting], (await Motor(session, motor)).Reasons);
    }

    // Item 7: a spring needs the stiffness of its kind of joint, and a transmission its two efficiencies and the play of the driven joint.
    [Fact]
    public async Task A_Spring_And_A_Transmission_Say_What_Their_Sheets_Lack()
    {
        var scene = await Build();
        var session = scene.Session;
        var springSheet = await Sheet(session, Text("spring", Value("turnStiffness", "0.5", "N.m/rad")));
        var spring = await Applied(session, new AddSpringCommand { SheetId = springSheet, JointId = scene.A, FreePlace = "-725.5" }, "springId");
        Assert.Equal(("depends", 0), ((await Spring(session)).Word, (await Spring(session)).Reasons.Count));
        await Applied(session, new SetSpringCommand { SpringId = spring, SheetId = springSheet, JointId = scene.S, FreePlace = "12" });
        Assert.Equal(("not-verified", MechanicsWords.NoStiffness), ((await Spring(session)).Word, Assert.Single((await Spring(session)).Reasons)));

        var gear = await Sheet(session, Text("transmission", string.Join(',', Value("eta", "0.9", "1"), Value("etaBack", "0.4", "1"), Value("turnPlay", "0.5", "deg"))));
        var transmission = await Applied(session, new AddTransmissionCommand { SheetId = gear, DriverJointId = scene.A, DrivenJointId = scene.B, RatioTop = "-20", RatioBottom = "60" }, "transmissionId");
        Assert.Equal("depends", (await Transmission(session, transmission)).Word);
        await Applied(session, new SetTransmissionCommand { TransmissionId = transmission, SheetId = gear, DriverJointId = scene.A, DrivenJointId = scene.S, Lead = "8" });
        Assert.Equal([MechanicsWords.NoPlay], (await Transmission(session, transmission)).Reasons);
        await Applied(session, new SetTransmissionCommand { TransmissionId = transmission, SheetId = await Sheet(session, Library("transmission", "other-transmission")), DriverJointId = scene.A, DrivenJointId = scene.B, RatioTop = "1", RatioBottom = "3" });
        Assert.Equal(("not-verified", 3), ((await Transmission(session, transmission)).Word, (await Transmission(session, transmission)).Reasons.Count));
    }

    // Items 1 to 4: what each command refuses.
    [Fact]
    public async Task A_Record_That_Cannot_Move_A_Joint_Is_Refused()
    {
        var scene = await Build();
        var (session, a, b, s, f) = scene;
        var (component, spring, gear) = (await Sheet(session, Text("component")), await Sheet(session, Text("spring")), await Sheet(session, Text("transmission")));
        var motor = new AddMotorCommand { JointId = a, SheetId = component };
        await Refused(session, "E-MOTOR-JOINT-KIND", motor with { JointId = f });
        await Refused(session, "E-JOINT-NOT-FOUND", motor with { JointId = Guid.NewGuid() });
        await Refused(session, "E-DATA-NOT-FOUND", motor with { SheetId = Guid.NewGuid() });
        await Refused(session, "E-DATA-SHEET-INVALID", motor with { SheetId = spring });
        var motorId = await Applied(session, motor, "motorId");
        await Refused(session, "E-MOTOR-JOINT-TAKEN", motor);
        await Refused(session, "E-MOTOR-INVALID", new SetMotorCommand { MotorId = motorId, JointId = a, SheetId = component });
        await Refused(session, "E-MOTOR-NOT-FOUND", new RemoveMotorCommand { MotorId = Guid.NewGuid() });

        var added = new AddSpringCommand { SheetId = spring, JointId = a, FreePlace = "90" };
        await Refused(session, "E-SPRING-INVALID", added with { JointId = f });
        await Refused(session, "E-SPRING-INVALID", added with { FreePlace = "1e3" });
        await Refused(session, "E-SPRING-NOT-FOUND", new RemoveSpringCommand { SpringId = Guid.NewGuid() });

        var turn = new AddTransmissionCommand { SheetId = gear, DriverJointId = a, DrivenJointId = b, RatioTop = "1", RatioBottom = "3" };
        foreach (var wrong in new[]
        {
            turn with { DrivenJointId = f }, turn with { DriverJointId = s }, turn with { RatioTop = "0" }, turn with { RatioBottom = "-3" }, turn with { RatioBottom = null },
            turn with { Lead = "8" }, turn with { DrivenJointId = s }, turn with { DrivenJointId = s, RatioTop = null, RatioBottom = null, Lead = "0.0" },
        })
            await Refused(session, "E-TRANSMISSION-INVALID", wrong);
        await Applied(session, turn);

        // A joint is moved one time, and two joints do not move each other.
        await Refused(session, "E-TRANSMISSION-INVALID", turn);
        await Refused(session, "E-TRANSMISSION-INVALID", turn with { DriverJointId = b, DrivenJointId = a });
        await Refused(session, "E-TRANSMISSION-NOT-FOUND", new RemoveTransmissionCommand { TransmissionId = Guid.NewGuid() });

        // A sheet that a record uses does not leave.
        foreach (var sheet in new[] { component, gear })
            await Refused(session, "E-DATA-IN-USE", new RemoveDataSheetCommand { SheetId = sheet });
    }

    // Item 4: a removed joint takes its records with it, and one Undo gives them back. A save and an open, which replays the log, keep each text.
    [Fact]
    public async Task The_Records_Follow_Their_Joint_And_Survive_Undo_Save_And_Open()
    {
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = NewSession();
            DocumentFile.Create(session, path);
            var scene = await Build(session);
            var motor = await Applied(session, new AddMotorCommand { JointId = scene.A, SheetId = await Sheet(session, C046()), Reverse = true }, "motorId");
            var spring = await Applied(session, new AddSpringCommand { JointId = scene.A, SheetId = await Sheet(session, Text("spring")), FreePlace = "-725.50" }, "springId");
            var gear = await Sheet(session, Text("transmission"));
            var transmission = await Applied(session, new AddTransmissionCommand { DriverJointId = scene.A, DrivenJointId = scene.B, SheetId = gear, RatioTop = "20.0", RatioBottom = "60" }, "transmissionId");
            var all = await Records(session);
            Assert.Equal(3, all.Count);
            Assert.Equal("-725.50", Assert.IsType<SpringRecord>(all[1]).FreePlace);

            await Applied(session, new RemoveJointCommand { JointId = scene.A });
            Assert.Empty(await Records(session));
            await Applied(session, new UndoCommand());
            Assert.Equal(all, await Records(session));
            await Applied(session, new RedoCommand());
            Assert.Empty(await Records(session));
            await Applied(session, new UndoCommand());

            await Applied(session, new RemoveMotorCommand { MotorId = motor });
            await Applied(session, new RemoveSpringCommand { SpringId = spring });
            await Applied(session, new RemoveTransmissionCommand { TransmissionId = transmission });
            Assert.Empty(await Records(session));
            for (var step = 0; step < 3; step++)
                await Applied(session, new UndoCommand());
            session.Close();

            var opened = NewSession();
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(all, await Records(opened));
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }
}
