using System.Globalization;
using System.Text.Json;
using Design.Contracts;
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
using Design.Values;
using static Design.Tests.Mechanics.MotionInTimeTests;
using static Design.Tests.Mechanics.MotorTests;

namespace Design.Tests.Mechanics;

// ADR-0808 (row S3.3, TASK-1627): the motions of a project and their orders.
// The scene is a base with two pivots, A and B, a slider S and a fixed joint F.
public sealed class MotionRecordTests
{
    private static DocumentSession NewSession() => new(DesignHosting.CreateDefault(new InProcessMeshBackend()));

    private static async Task<Guid> Applied(DocumentSession session, Command command, string? output = null)
    {
        var result = await session.Apply(command);
        Assert.True(result.Status == CommandStatus.Applied, $"{command.Name}: {result.Error?.Code} {result.Error?.Message}");
        return output is not null && result.Outputs.TryGet<Guid>(output, out var id) ? id : Guid.Empty;
    }

    private sealed record Scene(DocumentSession Session, Guid Ground, Guid A, Guid B, Guid S, Guid F)
    {
        public string Fill(string orders) => orders.Replace("'", "\"", StringComparison.Ordinal)
            .Replace("@A", "joint:" + A, StringComparison.Ordinal).Replace("@B", "joint:" + B, StringComparison.Ordinal)
            .Replace("@S", "joint:" + S, StringComparison.Ordinal).Replace("@F", "joint:" + F, StringComparison.Ordinal);

        // The orders have ' for ", and @A for the joint A.
        public AddMotionCommand Motion(string orders) => new() { MotionName = "Walk", Orders = Fill(orders), HeldBodyIds = Ground.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1 };
    }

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

        return new Scene(session, ground, await Joint(JointRecord.Pivot, "+x"), await Joint(JointRecord.Pivot, "+y"), await Joint(JointRecord.Slider, "+z"), await Joint(JointRecord.Fixed, "-x"));
    }

    private static async Task<IReadOnlyList<MotionEntry>> Motions(DocumentSession session) => (await session.Query<MotionsInfo>(new GetMotionsQuery())).Result!.Motions;

    // The proof of the row: 13 decimal texts come back exact, and 370 degrees stays 370. A double gives another text for most of them.
    [Fact]
    public async Task The_Decimals_Of_The_Orders_Come_Back_Exact_After_A_Save()
    {
        string[] typed = ["370", "-370.0", "0.10", "40", "000.250", "0.1000000000000000055", "-5", "123456789.123456789", "60", "0.3", "1.50", "12", "0.05"];
        var orders = $$"""
            [ {'do':'start','unit':'mm','at':'{{typed[3]}}','axis':'@S'},
              {'do':'moveTo','axis':'@A','to':'{{typed[0]}}','unit':'deg','in':'{{typed[2]}}'},
              {'do':'moveBy','axis':'@A','by':'{{typed[1]}}','unit':'deg','speed':'{{typed[4]}}','speedUnit':'deg/s'},
              {'do':'together','lines':[[{'do':'moveBy','axis':'@S','by':'{{typed[6]}}','unit':'mm','in':'{{typed[5]}}'},{'do':'wait','for':'{{typed[9]}}'}],
                                        [{'do':'turnAt','axis':'@B','speed':'{{typed[8]}}','speedUnit':'1/min','in':'{{typed[10]}}'}]]},
              {'do':'repeat','times':'{{typed[11]}}','orders':[{'do':'moveTo','axis':'@S','to':'{{typed[7]}}','unit':'mm'}]},
              {'do':'stop','axis':'@B','in':'{{typed[12]}}','then':'release'} ]
            """;
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"{Guid.NewGuid()}{DocumentFile.Extension}");
        try
        {
            var session = NewSession();
            DocumentFile.Create(session, path);
            var scene = await Build(session);
            var id = await Applied(session, scene.Motion(orders) with { AcceptedDelay = 0.25, AllowedGap = 0.1, AllowedTurn = "0.50" }, "motionId");
            session.Close();

            var opened = NewSession();
            Assert.Empty(await DocumentFile.Open(opened, path));
            var entry = Assert.Single(await Motions(opened));
            Assert.Empty(entry.Missing);
            Assert.Equal((id, "Walk", 0.25, 0.1, "0.50"), (entry.Motion.Id, entry.Motion.Name, entry.Motion.AcceptedDelay!.Value, entry.Motion.AllowedGap!.Value, entry.Motion.AllowedTurn));
            Assert.Equal([scene.Ground], entry.Motion.HeldBodyIds);
            var stored = JsonDocument.Parse(entry.Motion.Orders).RootElement;
            string At(params object[] way) => way.Aggregate(stored, (at, step) => step is int index ? at[index] : at.GetProperty((string)step)).GetString()!;
            Assert.Equal(typed, new[]
            {
                At(1, "to"), At(2, "by"), At(1, "in"), At(0, "at"), At(2, "speed"), At(3, "lines", 0, 0, "in"), At(3, "lines", 0, 0, "by"), At(4, "orders", 0, "to"),
                At(3, "lines", 1, 0, "speed"), At(3, "lines", 0, 1, "for"), At(3, "lines", 1, 0, "in"), At(4, "times"), At(5, "in"),
            });
            // One text for one list: the stored text goes in again and changes nothing.
            Assert.Equal(DiagnosticCodes.MotionInvalid, (await opened.Apply(new SetMotionCommand
            {
                MotionId = id, MotionName = "Walk", Orders = entry.Motion.Orders, HeldBodyIds = scene.Ground.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1,
                AcceptedDelay = 0.25, AllowedGap = 0.1, AllowedTurn = "0.50",
            })).Error?.Code);
            opened.Close();
        }
        finally
        {
            File.Delete(path);
        }
    }

    // Case MOT-47 from the stored orders: a wheel continues to turn until "stop", and 370 degrees is not 10 degrees.
    [Fact]
    public async Task A_Wheel_Turns_Until_Stop_And_A_Turn_Keeps_Its_Full_Turns()
    {
        var scene = await Build();
        await Applied(scene.Session, scene.Motion("[{'do':'turnAt','axis':'@A','speed':'60','speedUnit':'1/min','in':'1'},{'do':'wait','for':'1'},{'do':'stop','axis':'@A','in':'1'}]"));
        await Applied(scene.Session, scene.Motion("[{'do':'moveBy','axis':'@A','by':'370','unit':'deg','in':'1'}]"));
        await Applied(scene.Session, scene.Motion("[{'do':'moveBy','axis':'@A','by':'10','unit':'deg','in':'1'}]"));
        var stored = (await Motions(scene.Session)).Select(entry => JsonDocument.Parse(entry.Motion.Orders).RootElement).ToList();
        double Number(JsonElement order, string name, string from, string to)
            => Units.Read(null, DecimalText.Read(order.GetProperty(name).GetString()!), null, ValueState.Sheet, from, to).Value!.Value;

        var wheel = stored[0];
        var speed = Number(wheel[0], "speed", "1/min", "deg/s") * Math.PI / 180;
        var order = JointOrder.Hold(0).Turn(speed, Number(wheel[0], "in", "s", "s")).Turn(speed, Number(wheel[1], "for", "s", "s")).Turn(0, Number(wheel[2], "in", "s", "s"));
        var motion = With(Wheel(1e-3), Motor(new(1), Constant(100), 0, order));
        var (state, speeds) = (Start([0]), new List<double>());
        for (var step = 0; step < 300; step++)
        {
            var parts = motion.Next(state, 0.01, out var fault);
            Assert.Null(fault);
            state = parts![^1].End;
            speeds.Add(state.Speeds[0]);
        }

        double Top(JsonElement list)
        {
            var move = JointOrder.Hold(0).GoTo(Number(list[0], "by", "deg", "deg"), Number(list[0], "in", "s", "s"));
            return Enumerable.Range(0, 100).Max(at => move.Wanted(at / 100.0, at / 100.0)!.Value.Speed);
        }

        MotionCase.Judge("MOT-47.json", new()
        {
            ["speed at the end of the order"] = speeds[99],
            ["speed during the next line"] = speeds[150],
            ["speed after « arrête »"] = speeds[299],
            ["370 degrees in 1 s: top speed"] = Top(stored[1]),
            ["10 degrees in 1 s: top speed"] = Top(stored[2]),
        });
    }

    // Item 2: each order that a calculation could read in two ways is refused, and the refusal names its place in the list.
    [Theory]
    [InlineData("{}", "The orders")]
    [InlineData("[{'do':'wait','for':'1'},{'do':'vaA'}]", "Order 2: the word")]
    [InlineData("[{'do':'wait','for':1}]", "is not a text")]
    [InlineData("[{'do':'wait','for':'0'}]", "above 0")]
    [InlineData("[{'do':'wait','for':'1','For':'2'}]", "no member 'For'")]
    [InlineData("[{'do':'wait','for':'1','for':'2'}]", "two times")]
    [InlineData("[{'do':'wait','for':'1,5'}]", "not a decimal number")]
    [InlineData("[{'do':'moveTo','axis':'@A','to':'30','unit':'mm'}]", "takes deg")]
    [InlineData("[{'do':'moveTo','axis':'@S','to':'30','unit':'deg'}]", "takes mm")]
    [InlineData("[{'do':'moveTo','axis':'@S','to':'30'}]", "'unit' is absent")]
    [InlineData("[{'do':'moveTo','axis':'@F','to':'30','unit':'deg'}]", "needs a pivot or a slider")]
    [InlineData("[{'do':'moveTo','axis':'joint:00000000-0000-0000-0000-000000000000','to':'30','unit':'deg'}]", "no joint")]
    [InlineData("[{'do':'moveTo','axis':'A','to':'30','unit':'deg'}]", "does not have the form")]
    [InlineData("[{'do':'moveTo','axis':'@A','to':'30','unit':'deg','in':'1','speed':'30','speedUnit':'deg/s'}]", "never both")]
    [InlineData("[{'do':'moveTo','axis':'@A','to':'30','unit':'deg','speed':'-30','speedUnit':'deg/s'}]", "above 0")]
    [InlineData("[{'do':'moveTo','axis':'@A','to':'30','unit':'deg','speed':'30'}]", "'speedUnit' is absent")]
    [InlineData("[{'do':'moveTo','axis':'@A','to':'30','unit':'deg','speedUnit':'deg/s'}]", "'speed' is absent")]
    [InlineData("[{'do':'turnAt','axis':'@S','speed':'30','speedUnit':'mm/s'}]", "needs a pivot.")]
    [InlineData("[{'do':'turnAt','axis':'@A','speed':'0.0','speedUnit':'1/min'}]", "Use 'stop'")]
    [InlineData("[{'do':'stop','axis':'@A','then':'hold'}]", "release")]
    [InlineData("[{'do':'wait','for':'1'},{'do':'start','axis':'@S','at':'4','unit':'mm'}]", "before each other order")]
    [InlineData("[{'do':'start','axis':'@S','at':'4','unit':'mm'},{'do':'start','axis':'@S','at':'5','unit':'mm'}]", "one time for each joint")]
    [InlineData("[{'do':'together','lines':[]}]", "one line or more")]
    [InlineData("[{'do':'together','lines':[[{'do':'wait','for':'1'}],[]]}]", "Order 1, line 2: the list has no order")]
    [InlineData("[{'do':'repeat','times':'1.5','orders':[{'do':'wait','for':'1'}]}]", "whole number")]
    [InlineData("[{'do':'repeat','times':'2'}]", "not a JSON list")]
    [InlineData("[{'do':'repeat','times':'5000','orders':[{'do':'wait','for':'1'},{'do':'wait','for':'1'},{'do':'wait','for':'1'}]}]", "more than 10000 orders")]
    public async Task An_Order_That_Is_Not_Clear_Is_Refused(string orders, string reason)
    {
        var scene = await Build();
        var error = (await scene.Session.Apply(scene.Motion(orders))).Error;
        Assert.Equal(DiagnosticCodes.MotionOrderInvalid, error?.Code);
        Assert.Contains(reason, error!.Message, StringComparison.Ordinal);
        Assert.Empty(await Motions(scene.Session));
    }

    // Items 1 and 3: the name, the held bodies, the weight and the three limits.
    [Fact]
    public async Task A_Motion_With_A_Wrong_Field_Is_Refused()
    {
        var scene = await Build();
        var good = scene.Motion("[]");
        async Task Refused(string code, Command command) => Assert.Equal(code, (await scene.Session.Apply(command with { CommandId = Guid.NewGuid() })).Error?.Code);
        await Refused(DiagnosticCodes.MotionNoHolder, good with { HeldBodyIds = " " });
        await Refused(DiagnosticCodes.MakingBodyNotFound, good with { HeldBodyIds = scene.Ground + "," });
        await Refused(DiagnosticCodes.MakingBodyNotFound, good with { HeldBodyIds = scene.A.ToString() });
        foreach (var wrong in new[]
        {
            good with { MotionName = "" }, good with { HeldBodyIds = $"{scene.Ground}, {scene.Ground}" }, good with { WeightZ = 0 }, good with { WeightZ = 2e-162 }, good with { WeightZ = double.NaN },
            good with { AcceptedDelay = -0.1 }, good with { AllowedGap = -1 }, good with { AllowedTurn = "-0.5" }, good with { AllowedTurn = "0,5" },
        })
            await Refused(DiagnosticCodes.MotionInvalid, wrong);
        await Refused(DiagnosticCodes.MotionNotFound, new RemoveMotionCommand { MotionId = scene.A });
        await Refused(DiagnosticCodes.MotionNotFound, new SetMotionCommand { MotionId = scene.A, MotionName = "x", Orders = "[]", HeldBodyIds = scene.Ground.ToString(), WeightX = 0, WeightY = 0, WeightZ = -1 });
        Assert.Empty(await Motions(scene.Session));
    }

    // Item 4: a joint that lost its driven body places nothing, so the query names it.
    [Fact]
    public async Task A_Motion_Names_A_Joint_That_Lost_A_Body()
    {
        var scene = await Build();
        var session = scene.Session;
        await Applied(session, scene.Motion("[{'do':'moveBy','axis':'@A','by':'370','unit':'deg'},{'do':'stop','axis':'@B'},{'do':'stop','axis':'@S'}]"));
        Assert.Empty(Assert.Single(await Motions(session)).Missing);
        var driven = await session.Read((document, _) => document.Joints.Single(joint => joint.Id == scene.A).ChildBodyId);
        await Applied(session, new RemoveBodyCommand { BodyId = driven });
        Assert.Equal([$"joint:{scene.A}"], Assert.Single(await Motions(session)).Missing);
    }

    // Item 3: a motion stays whole when its joint or its held body goes, and the query names what is missing. A cut or a move of the held body changes nothing.
    [Fact]
    public async Task A_Motion_Names_What_Is_Missing()
    {
        var scene = await Build();
        var session = scene.Session;
        var other = await Applied(session, new CreateBoxCommand { SizeX = 5, SizeY = 5, SizeZ = 5 }, "bodyId");
        var id = await Applied(session, scene.Motion("[{'do':'together','lines':[[{'do':'stop','axis':'@A'}],[{'do':'stop','axis':'@S'},{'do':'stop','axis':'@A'}]]}]") with { HeldBodyIds = $"{other},{scene.Ground}" }, "motionId");
        var before = Assert.Single(await Motions(session)).Motion;
        await Applied(session, new RemoveJointCommand { JointId = scene.A });
        await Applied(session, new PlaceBodyCommand { BodyId = other, Qw = 1, Qx = 0, Qy = 0, Qz = 0, Dx = 50, Dy = 0, Dz = 0 });
        Assert.Equal([$"joint:{scene.A}"], Assert.Single(await Motions(session)).Missing);
        var live = await session.Read((document, _) => document.Bodies.Single(body => body.Handle.Id == other || body.Origin?.Id == other).Handle.Id);
        await Applied(session, new RemoveBodyCommand { BodyId = live });
        var entry = Assert.Single(await Motions(session));
        Assert.Equal([$"joint:{scene.A}", $"body:{other}"], entry.Missing);
        Assert.Equal(before.Orders, entry.Motion.Orders);
        Assert.Equal([other, scene.Ground], entry.Motion.HeldBodyIds);

        await Applied(session, new SetMotionCommand { MotionId = id, MotionName = "Marche", Orders = "[]", HeldBodyIds = scene.Ground.ToString(), WeightX = 0, WeightY = 3, WeightZ = 0, AllowedTurn = "0.5" });
        entry = Assert.Single(await Motions(session));
        Assert.Empty(entry.Missing);
        Assert.Equal(("Marche", "[]", 3.0, "0.5", null), (entry.Motion.Name, entry.Motion.Orders, entry.Motion.WeightY, entry.Motion.AllowedTurn, entry.Motion.AcceptedDelay));
        await Applied(session, new RemoveMotionCommand { MotionId = id });
        Assert.Empty(await Motions(session));
        await Applied(session, new UndoCommand());
        await Applied(session, new UndoCommand());
        Assert.Equal(before.Orders, Assert.Single(await Motions(session)).Motion.Orders);
    }
}
