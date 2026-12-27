using System.Text.Json;
using Design.Api.Http;
using Design.Api.Http.Endpoints;
using Design.Contracts;
using Design.Core.Commands;
using Design.Geometry.Manifold;
using Design.Tests.Geometry; // NativeManifoldFact
using Microsoft.AspNetCore.Mvc.Testing;

namespace Design.Tests.Http;

// The payload fields of /schema/events (ADR-0008 §9, ADR-0005 validation rule 5,
// TASK-0055). Until TASK-0055 each entry gave its kind only, and an agent could not
// learn what an event carries without the ADRs.
public class EventPayloadSchemaTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task The_Schema_Gives_The_Payload_Fields_Of_Each_Body_Event()
    {
        var http = factory.CreateClient();

        var entries = JsonDocument.Parse(await http.GetStringAsync("/schema/events")).RootElement.EnumerateArray()
            .ToDictionary(entry => entry.GetProperty("kind").GetString()!, entry => entry.GetProperty("payload"));

        Assert.Equal("guid", entries["body.consumed"].GetProperty("bodyId").GetProperty("type").GetString());
        Assert.Equal("guid", entries["body.removed"].GetProperty("bodyId").GetProperty("type").GetString());
        Assert.Equal("guid", entries["body.created"].GetProperty("bodyId").GetProperty("type").GetString());
        Assert.Equal("string", entries["body.created"].GetProperty("kind").GetProperty("type").GetString());
        Assert.Empty(entries["heartbeat"].EnumerateObject());
    }

    // Each event that the bus emits in a scenario of each outcome has the fields of its
    // entry, with their types, and no other field. A new field of a payload with no
    // entry fails here (ADR-0008 §9).
    [NativeManifoldFact]
    public async Task Each_Payload_That_The_Bus_Emits_Agrees_With_Its_Entry()
    {
        using var host = new DesignHost(new ManifoldGeometryBackend());
        var records = new List<EventRecord>();
        using var subscription = host.Subscribe(records.Add);

        var first = await host.Session.Apply(new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 });
        var second = await host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        Assert.True(first.Outputs.TryGet<Guid>("bodyId", out var minuend));
        Assert.True(second.Outputs.TryGet<Guid>("bodyId", out var subtrahend));
        // A name, so that body.created of the cut carries a string, and a cleared name, so
        // that body.changed carries a null (ADR-0028, TASK-0085).
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new RenameBodyCommand { BodyId = minuend, NewName = "A" })).Status);
        var cut = await host.Session.Apply(new SubtractCommand { MinuendBodyId = minuend, SubtrahendBodyId = subtrahend });
        Assert.Equal(CommandStatus.Applied, cut.Status);
        Assert.True(cut.Outputs.TryGet<Guid>("bodyId", out var result));
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new SetBodyVisibilityCommand { BodyId = result, Visible = false })).Status);
        Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new RenameBodyCommand { BodyId = result, NewName = "" })).Status);
        await host.Session.Apply(new CreateBoxCommand { SizeX = 0, SizeY = 1, SizeZ = 1 });

        // Three undos reverse the rename, the hide and the cut, so body.removed comes too
        // (ADR-0031 item 6, TASK-0093), and a redo cuts again.
        foreach (var move in new Command[] { new UndoCommand(), new UndoCommand(), new UndoCommand(), new RedoCommand() })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(move)).Status);

        // A sketch with a name and one with none, a point, then two undos and a redo, so that
        // each sketch event comes (ADR-0033 item 9, TASK-0100).
        var named = await host.Session.Apply(new CreateSketchCommand { DatumId = Design.Contracts.Sketch.Datums.XY.Id, SketchName = "S" });
        Assert.True(named.Outputs.TryGet<Guid>("sketchId", out var sketch));
        foreach (var step in new Command[]
        {
            new AddSketchPointCommand { SketchId = sketch, X = 1, Y = 2 },
            new CreateSketchCommand { DatumId = Design.Contracts.Sketch.Datums.YZ.Id },
            new UndoCommand(), new UndoCommand(), new RedoCommand(),
        })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        // A datum with no name on the end of an extrude, a new distance that moves it, a datum with a
        // name on a box, then an undo and a redo, so that each datum event comes (ADR-0051 item 9, TASK-0166).
        var square = await host.Session.Apply(new CreateSketchCommand { DatumId = Design.Contracts.Sketch.Datums.XY.Id });
        Assert.True(square.Outputs.TryGet<Guid>("sketchId", out var profile));
        var corners = new List<Guid>();
        foreach (var (x, y) in new[] { (0.0, 0.0), (2.0, 0.0), (2.0, 2.0), (0.0, 2.0) })
        {
            var point = await host.Session.Apply(new AddSketchPointCommand { SketchId = profile, X = x, Y = y });
            Assert.True(point.Outputs.TryGet<Guid>("pointId", out var corner));
            corners.Add(corner);
        }
        for (var i = 0; i < corners.Count; i++)
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(new AddSketchLineCommand { SketchId = profile, StartPointId = corners[i], EndPointId = corners[(i + 1) % corners.Count] })).Status);
        var extrude = await host.Session.Apply(new ExtrudeCommand { SketchId = profile, Distance = 1 });
        Assert.True(extrude.Outputs.TryGet<Guid>("bodyId", out var solid));
        var block = await host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        Assert.True(block.Outputs.TryGet<Guid>("bodyId", out var cube));
        foreach (var step in new Command[]
        {
            new CreateDatumCommand { FeatureId = solid, Element = "end" },
            new SetExtrudeDistanceCommand { ExtrudeId = solid, Distance = 2 },
            new CreateDatumCommand { FeatureId = cube, Element = "+z", DatumName = "D" },
            new UndoCommand(), new RedoCommand(),
        })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        // A requirement with a value and one with none, a test with no note, a removal, then an undo and a redo, so that each
        // requirement event comes with each optional field once as null (ADR-0226 item 5, TASK-0538).
        var need = await host.Session.Apply(new AddRequirementCommand { Text = "R", Value = 1, Unit = "mm", References = $"body:{cube},face:{cube}:+z", Status = "to-verify" });
        Assert.True(need.Outputs.TryGet<Guid>("requirementId", out var requirement));
        foreach (var step in new Command[]
        {
            new AddRequirementCommand { Text = "S", Status = "estimated" },
            new SetRequirementStatusCommand { RequirementId = requirement, Status = "verified", Date = "2026-12-09", Result = "pass" },
            new RemoveRequirementCommand { RequirementId = requirement },
            new UndoCommand(), new RedoCommand(),
        })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        // A group of two boxes with no joints, its removal, then an undo and a redo, so that each group event comes (ADR-0235
        // item 5, TASK-0547). A rigid group gives joint events too, and GroupTests reads them.
        var other = await host.Session.Apply(new CreateBoxCommand { SizeX = 1, SizeY = 1, SizeZ = 1 });
        Assert.True(other.Outputs.TryGet<Guid>("bodyId", out var pair));
        var grouped = await host.Session.Apply(new AddGroupCommand { GroupName = "G", MemberIds = $"{cube},{pair}", Rigid = false });
        Assert.True(grouped.Outputs.TryGet<Guid>("groupId", out var group));
        foreach (var step in new Command[] { new RemoveGroupCommand { BodyGroupId = group }, new UndoCommand(), new RedoCommand() })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        // A function with typed limits and one with none, a change, a removal, then an undo and a redo, so that each event of a fit
        // comes with each optional field once as null (ADR-0298 item 1, TASK-0659).
        var fitted = await host.Session.Apply(new AddFitCommand { Function = "slide-wide", Faces = $"face:{cube}:+x,face:{pair}:-x,face:{cube}:-x,face:{pair}:+x", Minimum = 0.1, Maximum = 0.2, Source = "S" });
        Assert.True(fitted.Outputs.TryGet<Guid>("fitId", out var fit));
        foreach (var step in new Command[]
        {
            new SetFitCommand { FitId = fit, Function = "rest", Faces = $"face:{cube}:+z,face:{pair}:-z" },
            new RemoveFitCommand { FitId = fit },
            new UndoCommand(), new RedoCommand(),
        })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        // A data sheet, a value of a person and the making of a body, with each optional field once as null (ADR-0604 items 2 and 6, TASK-1205).
        var copied = await host.Session.Apply(new AddDataSheetCommand { Sheet = """{"format":1,"family":"material","key":"m","version":1,"name":"M","values":[]}""" });
        Assert.True(copied.Outputs.TryGet<Guid>("sheetId", out var dataSheet));
        foreach (var step in new Command[]
        {
            new SetDataValueCommand { SheetId = dataSheet, Key = "density", Value = "1240", Unit = "kg/m3", State = "typed", Source = "S" },
            new SetBodyMaterialCommand { BodyId = cube, MaterialId = dataSheet },
            new SetBodyMaterialCommand { BodyId = cube, Filling = "15" },
            new SetBodyMassCommand { BodyId = cube, Mass = "50", State = "measured", Source = "S" },
            new SetBodyMassCommand { BodyId = cube },
            new SetBodyProcessCommand { BodyId = cube, DownX = 0, DownY = 0, DownZ = -1 },
            new SetBodyProcessCommand { BodyId = cube },
            new SetBodyMaterialCommand { BodyId = cube },
            new RemoveDataSheetCommand { SheetId = dataSheet },
            new UndoCommand(), new RedoCommand(),
        })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        // Finding T217 of the codebase review of 2026-12-18 (b) (TASK-0601): a slider as placed, its limits, a value, a move of
        // its parent that the child follows, its removal, then an undo and a redo, so that each joint event comes with "limits"
        // once absent and once present (ADR-0193 item 6, ADR-0231 item 1, ADR-0232 item 1).
        var rail = await host.Session.Apply(new CreateBoxCommand { SizeX = 20, SizeY = 20, SizeZ = 2 });
        Assert.True(rail.Outputs.TryGet<Guid>("bodyId", out var parent));
        var carriage = await host.Session.Apply(new CreateBoxCommand { SizeX = 2, SizeY = 2, SizeZ = 2 });
        Assert.True(carriage.Outputs.TryGet<Guid>("bodyId", out var child));
        var slider = await host.Session.Apply(new AddJointCommand
        {
            Kind = Design.Contracts.Joints.JointRecord.Slider, ParentBodyId = parent, ParentFeatureId = parent, ParentElement = "+z", ChildBodyId = child, AsPlaced = true,
        });
        Assert.Equal(CommandStatus.Applied, slider.Status);
        Assert.True(slider.Outputs.TryGet<Guid>("jointId", out var joint));

        // A motor, a spring and a transmission on this slider, a change of each, and their removal with the joint below (ADR-0807, TASK-1626).
        async Task<Guid> Added(Command command, string output)
        {
            var result = await host.Session.Apply(command);
            Assert.True(result.Outputs.TryGet<Guid>(output, out var id), result.Diagnostics.FirstOrDefault()?.Message);
            return id;
        }

        Task<Guid> Copied(string family) => Added(new AddDataSheetCommand { Sheet = $$"""{"format":1,"family":"{{family}}","kind":"servo","key":"m","version":1,"name":"M","values":[]}""" }, "sheetId");
        var (motorSheet, springSheet, transmissionSheet) = (await Copied("component"), await Copied("spring"), await Copied("transmission"));
        var motor = await Added(new AddMotorCommand { JointId = joint, SheetId = motorSheet }, "motorId");
        // An electric part that is the motor (ADR-0812, TASK-1634).
        var component = await Added(new AddComponentCommand { ComponentName = "M", SheetId = motorSheet }, "componentId");
        var spring = await Added(new AddSpringCommand { JointId = joint, SheetId = springSheet, FreePlace = "3" }, "springId");
        var transmission = await Added(new AddTransmissionCommand { DriverJointId = joint, DrivenJointId = joint, SheetId = transmissionSheet, Lead = "8" }, "transmissionId");
        // Two parts whose pins touch, the wire that replaces this contact, and the looks at a plug (ADR-0813, TASK-1635).
        var pins = await Added(new AddDataSheetCommand { Sheet = Design.Tests.Wiring.WiringProject.Text("sensor", "p plus, m minus", "", "a p m") }, "sheetId");
        var (left, right) = (await Added(new AddComponentCommand { ComponentName = "L", SheetId = pins }, "componentId"), await Added(new AddComponentCommand { ComponentName = "R", SheetId = pins }, "componentId"));
        var wire = await Added(new ConnectPinsCommand { ComponentA = left, PinA = "p", ComponentB = right, PinB = "p", Carrier = "plug" }, "connectionId");
        // A motion, its change and its removal (ADR-0808, TASK-1627).
        var motion = await Added(new AddMotionCommand { MotionName = "M", Orders = "[]", HeldBodyIds = parent.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1 }, "motionId");
        // A question about the strength, its change and its removal (ADR-0814, TASK-1639).
        var strength = await Added(new AddStrengthCheckCommand { CheckName = "C", Kind = "catch", BodyId = child, OtherBodyId = parent, ContentsMass = "20" }, "strengthCheckId");
        var trial = await Added(new AddMotionTrialCommand { TrialName = "First", MotionId = motion, ResultKey = "key" }, "trialId");
        var size = await Added(new AddNamedSizeCommand { SizeName = "wall", Kind = "length", Formula = "3" }, "namedSizeId");
        // A saved view, its change and its removal (ADR-0317, TASK-0695).
        var view = await Added(new AddSavedViewCommand { View = new(Guid.Empty, "V", new(300, -400, 200), new(0, 0, 0), new(0, 0, 1), 50, null, new(1, -1, 2), 0.8, 0.5) { FollowsBodyId = parent } }, "savedViewId");
        foreach (var step in new Command[]
        {
            new SetSavedViewCommand { View = new(Guid.Parse(view.ToString()), "W", new(0, 0, 200), new(0, 0, 0), new(0, 1, 0), null, 80, new(1, -1, 2), 0.8, 0.5) { FollowsBodyId = parent } }, new RemoveSavedViewCommand { SavedViewId = view },
            new SetStrengthCheckCommand { StrengthCheckId = strength, CheckName = "C", Kind = "catch", BodyId = child, OtherBodyId = parent }, new RemoveStrengthCheckCommand { StrengthCheckId = strength },
            new SetMotionCommand { MotionId = motion, MotionName = "M", Orders = "[]", HeldBodyIds = parent.ToString(), WeightX = 1, WeightY = 0, WeightZ = 0, AcceptedDelay = 1, AllowedGap = 1, AllowedTurn = "1" },
            new RemoveMotionTrialCommand { TrialId = trial },
            // A named size and a formula, their changes and their removal (ADR-0878, TASK-1739).
            new SetNamedSizeCommand { NamedSizeId = size, SizeName = "wall", Formula = "4" },
            new SetSizeFormulaCommand { TargetId = child, Field = "sizeX", Formula = "2" },
            new SetSizeFormulaCommand { TargetId = child, Field = "sizeX", Formula = "" },
            new RemoveNamedSizeCommand { NamedSizeId = size },
            new RemoveMotionCommand { MotionId = motion },
            new SetConnectionCommand { ConnectionId = wire, Carrier = "wire", LengthMillimetres = "100", ConnectionName = "W", Color = "red" },
            new SetWirePathCommand { ConnectionIds = $"{wire}", Points = $"{parent}:0:0:0:false|{parent}:9:0:0:true" }, new SetWirePathCommand { ConnectionIds = $"{wire}", Points = $"{parent}:0:0:0:false|{parent}:9:0:0:true", BendRadius = "3", Slack = "5" },
            new DisconnectPinsCommand { ConnectionId = wire },
            new ConfirmPinOrderCommand { OwnerId = left, ConnectorId = "a", Method = "marking", Date = "2026-12-26" },
            new ConfirmPinOrderCommand { OwnerId = left, ConnectorId = "a", Method = "meter", Date = "2026-12-27", Note = "N" }, new RemoveComponentCommand { ComponentId = left },
            new SetElectricConditionsCommand { AmbientCelsius = "30", WantedMinutes = "10" }, new SetElectricConditionsCommand { AmbientCelsius = "25" },
            new SetMotionConditionsCommand { Gravity = 9.81, FrictionLow = 1, FrictionHigh = 1 }, new SetMotionConditionsCommand { Gravity = 1.62, FrictionLow = 0.5, FrictionHigh = 2, AcceptedDelay = 0.2 },
            new SetFloorCommand { Height = 0, NormalX = 0, NormalY = 0, NormalZ = 1, Surface = "steel" }, new RemoveFloorCommand(),
            new SetContactShapeCommand { BodyId = parent, Kind = "wheel", CentreX = 0, CentreY = 0, CentreZ = 0, AxisX = 1, AxisY = 0, AxisZ = 0, Radius = 1, Width = 1, Surface = "pla" }, new RemoveContactShapeCommand { BodyId = parent },
            new SetBodyLookCommand { BodyId = parent, Colour = "#4f7fe8", Texture = "dots" }, new SetBodyLookCommand { BodyId = parent },
            new SetComponentBodyCommand { ComponentId = component, BodyId = parent }, new SetComponentSettingCommand { ComponentId = component, Key = "address", Value = "1" },
            new SetMotorCommand { MotorId = motor, JointId = joint, SheetId = motorSheet, ComponentId = component }, new RemoveComponentCommand { ComponentId = component },
            new SetJointLimitsCommand { JointId = joint, LowerDistance = -2, UpperDistance = 4 },
            new SetJointValueCommand { JointId = joint, Distance = 3 },
            new SetMotorCommand { MotorId = motor, JointId = joint, SheetId = motorSheet, Reverse = true },
            new SetSpringCommand { SpringId = spring, JointId = joint, SheetId = springSheet, FreePlace = "4" },
            new SetTransmissionCommand { TransmissionId = transmission, DriverJointId = joint, DrivenJointId = joint, SheetId = transmissionSheet, Lead = "-8" },
            new PlaceBodyCommand { BodyId = parent, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 5, Dy = 0, Dz = 0 },
            new RemoveJointCommand { JointId = joint },
            new UndoCommand(), new RedoCommand(),
        })
            Assert.Equal(CommandStatus.Applied, (await host.Session.Apply(step)).Status);

        Assert.Equal(
            ["body.changed", "body.consumed", "body.created", "body.removed", "command.applied", "command.rejected", "component.changed", "component.created", "component.removed", "connection.changed", "connection.created", "connection.removed", "contact-shape.changed", "contact-shape.removed", "data-sheet.changed", "data-sheet.created", "data-sheet.removed", "datum.changed",
                "datum.created", "datum.removed", "electric-conditions.changed", "electric-conditions.created", "fit.changed", "fit.created", "fit.removed", "floor.changed", "floor.removed", "group.created", "group.removed", "joint.changed", "joint.created", "joint.removed", "look.changed", "look.removed", "making.changed",
                "making.removed", "motion-conditions.changed", "motion-trial.created", "motion-trial.removed", "motion.changed", "motion.created", "motion.removed", "motor.changed", "motor.created", "motor.removed", "named-size.changed", "named-size.created", "named-size.removed", "pin-order.changed", "pin-order.created", "pin-order.removed", "requirement.changed", "requirement.created", "requirement.removed", "saved-view.changed", "saved-view.created", "saved-view.removed", "size-link.changed", "size-link.removed", "sketch.changed", "sketch.created",
                "sketch.removed", "spring.changed", "spring.created", "spring.removed", "strength-check.changed", "strength-check.created", "strength-check.removed", "transmission.changed", "transmission.created", "transmission.removed", "wire-path.changed", "wire-path.created", "wire-path.removed"],
            records.Select(record => record.Kind).Distinct().Order(StringComparer.Ordinal));
        var problems = records.SelectMany(PayloadProblems).ToList();
        Assert.True(problems.Count == 0, string.Join("\n  ", problems));
    }

    // The check of the test above finds a field that the schema does not list.
    [Fact]
    public void A_Payload_Field_That_The_Schema_Does_Not_List_Is_A_Problem()
    {
        var record = new EventRecord(1, DateTime.UtcNow, Guid.NewGuid(), Guid.NewGuid(), "body.consumed",
            new Dictionary<string, object?> { ["bodyId"] = Guid.NewGuid(), ["extra"] = 1 });

        var problem = Assert.Single(PayloadProblems(record));
        Assert.Contains("extra", problem, StringComparison.Ordinal);
    }

    private static IEnumerable<string> PayloadProblems(EventRecord record)
    {
        var entry = SchemaEventsEndpoint.Kinds.SingleOrDefault(kind => kind.Kind == record.Kind);
        if (entry is null)
        {
            yield return $"{record.Kind} has no entry in /schema/events";
            yield break;
        }

        var payload = record.Payload as IReadOnlyDictionary<string, object?> ?? new Dictionary<string, object?>();
        foreach (var (name, value) in payload)
        {
            if (!entry.Payload.TryGetValue(name, out var field))
                yield return $"{record.Kind} carries the field '{name}', which its entry does not list";
            else if (TypeOf(value) != field.Type && !(value is null && !field.Required))
                yield return $"{record.Kind} carries '{name}' as {TypeOf(value)}, and its entry gives {field.Type}";
        }

        foreach (var name in entry.Payload.Keys.Where(name => !payload.ContainsKey(name)))
            yield return $"{record.Kind} lacks the field '{name}' of its entry";
    }

    // A null passes only a field whose entry is not required (ADR-0028 item 7).
    [Fact]
    public void A_Null_In_A_Required_Field_Is_A_Problem()
    {
        var record = new EventRecord(1, DateTime.UtcNow, Guid.NewGuid(), Guid.NewGuid(), "body.changed",
            new Dictionary<string, object?> { ["bodyId"] = Guid.NewGuid(), ["name"] = null, ["visible"] = null, ["geometry"] = Guid.NewGuid(), ["fault"] = null, ["placement"] = null, ["role"] = "print" });

        var problem = Assert.Single(PayloadProblems(record));
        Assert.Contains("'visible' as null", problem, StringComparison.Ordinal);
    }

    private static string TypeOf(object? value) => value switch
    {
        Guid => "guid",
        string => "string",
        int or long => "integer",
        double or float => "number",
        bool => "boolean",
        null => "null",
        // ADR-0226 item 5 (TASK-0538): a requirement event carries a list and a record, the first such fields of this test.
        System.Collections.IDictionary or IReadOnlyDictionary<string, object?> => "object",
        System.Collections.IEnumerable => "array",
        { } when value.GetType().IsClass => "object",
        _ => value.GetType().Name,
    };
}
