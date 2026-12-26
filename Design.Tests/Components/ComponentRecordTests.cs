using Design.Contracts;
using Design.Contracts.Components;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Contracts.Mechanics;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Geometry;
using Design.Core.Hosting;
using Design.Core.Mechanics;
using Design.Core.Persistence;
using Design.Core.Queries;
using Design.Geometry.Manifold;
using Design.Tests.Mechanics;
using Design.Values;

namespace Design.Tests.Components;

// ADR-0812 (row S5.5, TASK-1634): the electric part of a project, its data sheet, its body and its motor.
public sealed class ComponentRecordTests
{
    private static DocumentSession NewSession(IGeometryBackend? backend = null) => new(DesignHosting.CreateDefault(backend ?? new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command, string output = "bodyId")
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private static async Task Refused(DocumentSession session, string code, string reason, Command command)
    {
        var result = await session.Apply(command with { CommandId = Guid.NewGuid() });
        Assert.Equal((CommandStatus.Rejected, code), (result.Status, result.Error?.Code));
        Assert.Contains(reason, result.Error!.Message, StringComparison.Ordinal);
    }

    private static Task<Guid> Sheet(DocumentSession session, string text) => Applied(session, new AddDataSheetCommand { Sheet = text }, "sheetId");

    private static string Text(string kind, string parts = "", string values = "")
        => $$"""{"format":1,"family":"component","kind":"{{kind}}","key":"k-{{Guid.NewGuid():N}}","version":1,"name":"Test","values":[{{values}}]{{(parts.Length > 0 ? "," + parts : "")}}}""";

    private static Task<Guid> Part(DocumentSession session, Guid sheet, Guid? body = null, string name = "Part")
        => Applied(session, new AddComponentCommand { ComponentName = name, SheetId = sheet, BodyId = body }, "componentId");

    private static Task<Guid> Box(DocumentSession session, double size = 20) => Applied(session, new CreateBoxCommand { SizeX = size, SizeY = size, SizeZ = size });

    private static async Task<IReadOnlyList<ComponentEntry>> Entries(DocumentSession session) => (await session.Query<ComponentsInfo>(new GetComponentsQuery())).Result!.Components;

    private static async Task<ComponentEntry> Entry(DocumentSession session, Guid id) => (await Entries(session)).Single(entry => entry.Component.Id == id);

    private static async Task<MotorEntry> Motor(DocumentSession session) => Assert.Single((await session.Query<MotorsInfo>(new GetMotorsQuery())).Result!.Motors);

    // Two boxes and the pivot between them.
    private static async Task<Guid> Pivot(DocumentSession session)
    {
        var (parent, child) = (await Box(session), await Box(session));
        return await Applied(session, new AddJointCommand
        {
            Kind = JointRecord.Pivot, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+x", ChildBodyId = child, ChildFeatureId = child, ChildElement = "-z", Cos = 1, Sin = 0,
        }, "jointId");
    }

    // The entries as text, so that a list compares by its content.
    private static async Task<string> Content(DocumentSession session) => System.Text.Json.JsonSerializer.Serialize(await Entries(session));

    private static async Task SameWhenOpened(DocumentSession session, string path, Func<IGeometryBackend> backend)
    {
        var expected = await Content(session);
        session.Close();
        var opened = NewSession(backend());
        Assert.Empty(await DocumentFile.Open(opened, path));
        Assert.Equal(expected, await Content(opened));
        opened.Close();
    }

    // Items 1, 2 and 4: each command is one step of Undo, and a save and an open, which replays the log, gives the same components.
    [Fact]
    public async Task A_Component_Survives_Undo_Redo_Save_And_Open()
    {
        var path = Path.Combine(Path.GetTempPath(), $"S5.5-{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = NewSession();
            DocumentFile.Create(session, path);
            var (battery, card, body) = (await Sheet(session, Text("battery")), await Sheet(session, Text("card")), await Box(session));
            var id = await Part(session, battery);
            var states = new List<string> { await Content(session) };
            foreach (var step in new Command[]
            {
                new RenameComponentCommand { ComponentId = id, ComponentName = "Carte" },
                new SetComponentSheetCommand { ComponentId = id, SheetId = card },
                new SetComponentBodyCommand { ComponentId = id, BodyId = body },
                new SetComponentSettingCommand { ComponentId = id, Key = "rowVolts", Value = "5.0" },
                new SetComponentSettingCommand { ComponentId = id, Key = "address", Value = "104" },
                new SetComponentSettingCommand { ComponentId = id, Key = "address", Value = "105" },
                new SetComponentSettingCommand { ComponentId = id, Key = "rowVolts" },
                new SetComponentBodyCommand { ComponentId = id },
                new RemoveComponentCommand { ComponentId = id },
            })
            {
                await Applied(session, step);
                states.Add(await Content(session));
                Assert.NotEqual(states[^2], states[^1]);
            }

            await Applied(session, new UndoCommand());
            await Applied(session, new UndoCommand());
            var entry = await Entry(session, id);
            Assert.Equal(("Carte", card, body, "card"), (entry.Component.Name, entry.Component.SheetId, entry.Component.BodyId, entry.Kind));
            Assert.Equal([new ComponentSetting("address", "105")], entry.Component.Settings);
            for (var at = states.Count - 4; at >= 0; at--)
            {
                await Applied(session, new UndoCommand());
                Assert.Equal(states[at], await Content(session));
            }

            for (var at = 1; at < states.Count - 2; at++)
                await Applied(session, new RedoCommand());
            Assert.Equal(states[^3], await Content(session));
            await SameWhenOpened(session, path, () => new InProcessMeshBackend());
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Items 1 to 4: what each command refuses.
    [Fact]
    public async Task A_Wrong_Component_Is_Refused()
    {
        var session = NewSession();
        var (sheet, spring) = (await Sheet(session, Text("card")), await Sheet(session, MotorRecordTests.Text("spring")));
        var add = new AddComponentCommand { ComponentName = "Card", SheetId = sheet };
        await Refused(session, "E-COMPONENT-INVALID", "needs a name", add with { ComponentName = " " });
        await Refused(session, "E-COMPONENT-INVALID", "No live body", add with { BodyId = Guid.NewGuid() });
        await Refused(session, "E-DATA-NOT-FOUND", "", add with { SheetId = Guid.NewGuid() });
        await Refused(session, "E-DATA-SHEET-INVALID", "", add with { SheetId = spring });
        var id = await Part(session, sheet);
        var set = new SetComponentSettingCommand { ComponentId = id, Key = "address", Value = "1" };
        await Refused(session, "E-COMPONENT-INVALID", "'voltage' is not in the list: address, rowVolts, jumper", set with { Key = "voltage" });
        foreach (var wrong in new[] { "1024", "-1", "0x68", "07", "1.0" })
            await Refused(session, "E-COMPONENT-INVALID", "0 to 1023", set with { Value = wrong });
        foreach (var wrong in new[] { "0", "-5", "5 V", "5,0" })
            await Refused(session, "E-COMPONENT-INVALID", "above 0", set with { Key = "rowVolts", Value = wrong });
        await Refused(session, "E-COMPONENT-INVALID", "changes nothing", set with { Value = null });
        await Refused(session, "E-COMPONENT-INVALID", "changes nothing", new RenameComponentCommand { ComponentId = id, ComponentName = "Part" });
        await Refused(session, "E-COMPONENT-INVALID", "changes nothing", new SetComponentSheetCommand { ComponentId = id, SheetId = sheet });
        await Refused(session, "E-COMPONENT-INVALID", "changes nothing", new SetComponentBodyCommand { ComponentId = id });
        var none = Guid.NewGuid();
        foreach (var command in new Command[]
        {
            set with { ComponentId = none }, new RenameComponentCommand { ComponentId = none, ComponentName = "A" }, new SetComponentSheetCommand { ComponentId = none, SheetId = sheet },
            new SetComponentBodyCommand { ComponentId = none }, new RemoveComponentCommand { ComponentId = none },
        })
            await Refused(session, "E-COMPONENT-NOT-FOUND", none.ToString(), command);

        // The identifier is the one of the command, and the log holds each command, so a removed component does not come back with other content.
        await Applied(session, new RemoveComponentCommand { ComponentId = id });
        await Applied(session, new AddComponentCommand { ComponentName = "Again", SheetId = sheet }, "componentId");
        await Refused(session, "E-DATA-IN-USE", "component", new RemoveDataSheetCommand { SheetId = sheet });
    }

    // Item 4: what each step of a body does to its component. A copy is a body with no component of its own, also when it is made independent. The project opens
    // again after each step.
    [Theory]
    [InlineData("remove", true)]
    [InlineData("copy", false)]
    [InlineData("mirror", false)]
    [InlineData("joined", false)]
    [InlineData("independent", false)]
    [InlineData("turn", false)]
    [InlineData("cut", false)]
    [InlineData("union-first", false)]
    [InlineData("union-second", true)]
    [InlineData("undo", false)]
    public async Task A_Component_Stays_When_Its_Body_Changes_Or_Leaves(string step, bool missing)
    {
        var path = Path.Combine(Path.GetTempPath(), $"S5.5-{Guid.NewGuid()}{DocumentFile.Extension}");
        using var backend = new ManifoldGeometryBackend();
        using var second = new ManifoldGeometryBackend();
        try
        {
            var session = NewSession(backend);
            DocumentFile.Create(session, path);
            var (sheet, body, other) = (await Sheet(session, Text("card")), await Box(session), await Box(session, 5));
            var id = await Part(session, sheet, body);
            Assert.Equal((body, false), ((await Entry(session, id)).LiveBodyId, (await Entry(session, id)).BodyMissing));
            AddInstanceCommand Copy() => new() { SourceId = body, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 };
            var now = step switch
            {
                "copy" => await Same(Copy()),
                "mirror" => await Same(new MirrorBodyCommand { BodyId = body, Mode = "new", Plane = "yz" }),
                "joined" => await Applied(session, new MirrorBodyCommand { BodyId = await Applied(session, new TranslateCommand { BodyId = body, Dx = 10, Dy = 0, Dz = 0 }), Mode = "joined", Plane = "yz" }),
                "independent" => await Same(Copy(), copy => new MakeIndependentCommand { BodyId = copy }),
                "turn" => await Applied(session, new RotateCommand { BodyId = body, Qw = 1, Qx = 1, Qy = 0, Qz = 0 }),
                "cut" => await Applied(session, new SubtractCommand { MinuendBodyId = body, SubtrahendBodyId = other }),
                "union-first" => await Applied(session, new UnionCommand { FirstBodyId = body, SecondBodyId = other }),
                "union-second" => await Applied(session, new UnionCommand { FirstBodyId = other, SecondBodyId = body }),
                _ => await Same(new RemoveBodyCommand { BodyId = body }),
            };
            if (step == "undo")
                await Applied(session, new UndoCommand());
            var entry = Assert.Single(await Entries(session));
            Assert.Equal((body, missing ? null : (Guid?)now, missing), (entry.Component.BodyId, entry.LiveBodyId, entry.BodyMissing));
            await SameWhenOpened(session, path, () => second);

            async Task<Guid> Same(Command command, Func<Guid, Command>? then = null)
            {
                var made = await Applied(session, command);
                if (then is not null)
                    await Applied(session, then(made));
                return body;
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Item 3: the motor and its component have one sheet, and the component moves one joint.
    [Fact]
    public async Task A_Motor_And_Its_Component_Have_One_Sheet()
    {
        var path = Path.Combine(Path.GetTempPath(), $"S5.5-{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = NewSession();
            DocumentFile.Create(session, path);
            var (joint, second) = (await Pivot(session), await Pivot(session));
            var (servo, other, battery) = (await Sheet(session, Text("servo")), await Sheet(session, Text("motor")), await Sheet(session, Text("battery")));
            var part = await Part(session, servo);
            var add = new AddMotorCommand { JointId = joint, SheetId = servo, ComponentId = part };
            await Refused(session, "E-DATA-SHEET-INVALID", "'battery'", new AddMotorCommand { JointId = joint, SheetId = battery });
            await Refused(session, "E-MOTOR-INVALID", "has the data sheet", add with { SheetId = other });
            await Refused(session, "E-COMPONENT-NOT-FOUND", "", add with { ComponentId = Guid.NewGuid() });
            var motor = await Applied(session, add, "motorId");
            await Refused(session, "E-MOTOR-INVALID", "one component moves one joint", add with { JointId = second });
            Assert.Equal(motor, (await Entry(session, part)).MotorId);

            // The other sheet goes to the two records in one step, and one Undo takes it back from the two.
            await Refused(session, "E-DATA-SHEET-INVALID", "'battery'", new SetComponentSheetCommand { ComponentId = part, SheetId = battery });
            await Applied(session, new SetComponentSheetCommand { ComponentId = part, SheetId = other });
            Assert.Equal((other, other), ((await Entry(session, part)).Component.SheetId, (await Motor(session)).Motor.SheetId));
            await Applied(session, new UndoCommand());
            Assert.Equal((servo, servo), ((await Entry(session, part)).Component.SheetId, (await Motor(session)).Motor.SheetId));
            await Refused(session, "E-MOTOR-INVALID", "has the data sheet", new SetMotorCommand { MotorId = motor, JointId = joint, SheetId = other, ComponentId = part });

            // A command that does not name the component keeps it, so the two still have one sheet.
            await Refused(session, "E-MOTOR-INVALID", "has the data sheet", new SetMotorCommand { MotorId = motor, JointId = joint, SheetId = other });
            await Applied(session, new SetMotorCommand { MotorId = motor, JointId = joint, SheetId = servo, Reverse = true });
            Assert.Equal((part, true), ((await Motor(session)).Motor.ComponentId, (await Motor(session)).Motor.Reverse));

            // The motor stays when its component leaves, and it says so.
            await Applied(session, new RemoveComponentCommand { ComponentId = part });
            var left = await Motor(session);
            Assert.Equal((part, "not-verified"), (left.Motor.ComponentId, left.Word));
            Assert.Contains(MechanicsWords.ComponentRemoved, left.Reasons);
            session.Close();
            var opened = NewSession();
            Assert.Empty(await DocumentFile.Open(opened, path));
            Assert.Equal(left.Motor, (await Motor(opened)).Motor);

            await Applied(opened, new SetMotorCommand { MotorId = motor, JointId = joint, SheetId = servo });
            Assert.Null((await Motor(opened)).Motor.ComponentId);
            Assert.DoesNotContain(MechanicsWords.ComponentRemoved, (await Motor(opened)).Reasons);
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Item 3: the reader of a machine and the key of a kept result see the component that left.
    [Fact]
    public async Task A_Removed_Component_Changes_The_Key_Of_A_Motion()
    {
        var project = new MachineReaderTests.Project();
        var session = project.Session;
        var (joint, servo) = (await Pivot(session), await Sheet(session, Text("servo")));
        var bodies = await session.Read((document, _) => document.Bodies.Select(body => body.Handle.Id).ToList());
        var part = await Part(session, servo);
        await Applied(session, new AddMotorCommand { JointId = joint, SheetId = servo, ComponentId = part }, "motorId");
        var motion = await project.Motion([bodies[0]]);
        async Task<MachineReading> Reading() => await session.Read((document, _) =>
            MachineReader.Begin(SectionView.Live(document), new InProcessMeshBackend(), ((IDocumentView)document).Records<MotionRecord>().Single(item => item.Id == motion), CancellationToken.None));
        static bool Says(MachineReading reading) => reading.Findings.Any(finding => finding.Best == Verdict.NotVerified && finding.Reasons.Contains(MechanicsWords.ComponentRemoved));
        var before = await Reading();
        await Applied(session, new RemoveComponentCommand { ComponentId = part });
        var after = await Reading();
        Assert.Equal((false, true), (Says(before), Says(after)));
        Assert.NotEqual(MotionInputs.Of("Test", 1, before).Key(), MotionInputs.Of("Test", 1, after).Key());
    }
}
