using Design.Core;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Core.Hosting;
using Design.Core.Queries;
using Design.Geometry.Manifold;

namespace Client.App.Tests;

// Row B5.3 (TASK-0685): the numbers of the card of a lid. The judge is the engine: it makes the lid of each choice, and the box of its
// triangles gives the length and the width that the card says.
public sealed class LidPlanTests
{
    // The sizes of the seed 1 are any sizes, and the ones of the seeds 2 and 3 are the ends of the ranges that the card says.
    [Theory]
    [InlineData("slide", 1)]
    [InlineData("slide", 2)]
    [InlineData("slide", 3)]
    [InlineData("hinge", 1)]
    [InlineData("hinge", 2)]
    [InlineData("hinge", 3)]
    public void The_Lid_Has_The_Sizes_Of_The_Card_On_Any_Box(string kind, int seed)
    {
        var random = new Random(seed);
        var session = NewSession();
        var body = RandomBox(session, random);
        var plan = LidPlan.Read(session, body)!;
        var choice = new LidChoice(kind, Thickness: Pick(random, 1, 4), Groove: Pick(random, 1, 3), Opening: Pick(random, 60, 170));
        LidField[] order = [LidField.Thickness, LidField.Lip, LidField.Groove, LidField.Opening, LidField.Length, LidField.Width];
        foreach (var field in order.Where(LidPlan.FieldsOf(kind).Contains))
        {
            var (low, high) = plan.Range(choice, field);
            Assert.NotNull(plan.Fault(plan.With(choice, field, low - 0.01), field));
            Assert.NotNull(plan.Fault(plan.With(choice, field, high + 0.01), field));
            choice = seed == 1 ? choice : plan.With(choice, field, seed == 2 ? low : high);
        }

        Assert.Null(plan.Fault(choice));
        Send(session, plan.Commands(choice, Guid.NewGuid()));
        var made = LidPlan.Read(session, body)!;
        AssertSame(choice, made.Loaded!);
        AssertMeasured(session, made);

        // « Ouvrir »: the edge of the lid far from the hinge is above the rim, and a lid that slides is past the end of its box.
        Send(session, made.Turn(true, Guid.NewGuid()));
        made = LidPlan.Read(session, body)!;
        Assert.True(made.Opened);
        var across = 3 - made.Open - made.Along;
        var moved = Placements.Compose(Placements.Inverse(Placements.Compose(made.Placement, made.Steps)), Placements.Compose(made.LidPlacement, made.Steps));
        var edge = new double[3];
        edge[made.Open] = made.OpenSign * made.Rim;
        edge[across] = kind == "hinge" ? -made.Outside[across] / 2 : 0;
        var at = Placements.Apply(moved, edge[0], edge[1], edge[2]);
        var now = new[] { at.X, at.Y, at.Z };
        if (choice.Opening == 180)
            Assert.True(now[across] > made.Outside[across] / 2, string.Join(' ', now));
        else if (kind == "hinge")
            Assert.True((now[made.Open] * made.OpenSign) - made.Rim > 5, string.Join(' ', now));
        else
            Assert.Equal(made.Value(choice, LidField.Length), now[made.Along], 5);
    }

    // The numbers of box 1 of the annex 9.
    [Fact]
    public void Box_One_Has_Its_Lid()
    {
        var session = NewSession();
        var plan = LidPlan.Read(session, Box(session, 100, 60, 30))!;
        var choice = plan.Start;
        Assert.Equal((104.8, 62.87, 63.2, 3.2), (plan.Value(choice, LidField.Length), Math.Round(plan.Value(choice, LidField.Width), 6), plan.Slot(choice), plan.WallOf(choice)));
        TestLanguage.In("fr", () =>
        {
            Assert.Equal("Largeur du couvercle : de 60,01 à 63,19 mm, pour une rainure de 63,2 mm.", plan.Fault(plan.With(choice, LidField.Width, 70), LidField.Width));
            Assert.Equal("L’épaisseur va de 0,4 à 20 mm.", plan.Fault(plan.With(choice, LidField.Thickness, 0), LidField.Thickness));
        });

        // The card says the new thickness of the four walls and how much the box goes up.
        var before = Outer(session, plan);
        Send(session, plan.Commands(choice, Guid.NewGuid()));
        var after = Outer(session, LidPlan.Read(session, plan.Body)!);
        var thicker = 2 * (plan.WallOf(choice) - plan.Wall);
        Assert.Equal((Math.Round(before[0] + thicker, 3), Math.Round(before[1] + thicker, 3)), (Math.Round(after[0], 3), Math.Round(after[1], 3)));
        Assert.Equal(before[2] + LidPlan.Rise(choice), after[2], 3);
    }

    // Row B8.4: a lid with a slanted lip stays on the floor of its groove, also after a new thickness and a new size of the box.
    [Fact]
    public void A_Slanted_Lid_Stays_On_Its_Floor()
    {
        var session = NewSession();
        var body = Box(session, 100, 60, 30);
        LidPlan Now() => LidPlan.Read(session, body)!;
        Send(session, Now().Commands(Now().Start, Guid.NewGuid()));
        OnFloor(() => Send(session, Now().Commands(Now().Slanted!, Guid.NewGuid())));
        OnFloor(() => Send(session, Now().Commands(Now().Loaded! with { Thickness = 3 }, Guid.NewGuid())));
        OnFloor(() => Assert.Null(new BodyActions(session).SetBoxSize(Now().Box, 120, 70, 45)));
        Send(session, Now().Commands(Now().Loaded! with { Lip = Now().Start.Lip, LipRise = null }, Guid.NewGuid()));
        Assert.Null(Now().Loaded!.LipRise);

        void OnFloor(Action change)
        {
            change();
            Assert.NotNull(Now().Loaded!.LipRise);
            Assert.Equal(Now().Placement, Now().LidPlacement);
            AssertGood(session);
        }
    }

    // The size of the box on each axis, from its triangles.
    private static double[] Outer(DocumentSession session, LidPlan plan)
    {
        var at = session.Query<Tessellation>(new GetTessellationQuery { BodyId = plan.Body }).GetAwaiter().GetResult().Result!.Positions.Chunk(3).ToList();
        return [.. Enumerable.Range(0, 3).Select(axis => (double)at.Max(point => point[axis]) - at.Min(point => point[axis]))];
    }

    // A lid with a catch: a lid with the least length, width, thickness and groove is possible, as a new lid and as a change.
    [Theory]
    [InlineData(100, 60)]
    [InlineData(90, 30)]
    [InlineData(60, 46)]
    public void A_Held_Lid_Has_Shorter_Ranges(double length, double width)
    {
        var session = NewSession();
        var body = Box(session, length, width, 30);
        var plan = LidPlan.Read(session, body)!;
        if (width == 60)
            Send(session, plan.Commands(plan.Start, Guid.NewGuid()));
        plan = LidPlan.Read(session, body)!;
        var held = plan.Start with { Held = true };
        Assert.Equal((2, 1.1), (plan.Range(held, LidField.Thickness).Low, plan.Range(held, LidField.Groove).Low));
        foreach (var field in new[] { LidField.Thickness, LidField.Groove, LidField.Width, LidField.Length })
            held = plan.With(held, field, plan.Range(held, field).Low);
        Assert.Null(plan.Fault(held));
        Send(session, plan.Commands(held, Guid.NewGuid()));
        AssertSame(held, LidPlan.Read(session, body)!.Loaded!);

        // The engine agrees that a shorter lid has no room.
        var shorter = plan.With(held, LidField.Length, plan.Value(held, LidField.Length) - 0.01);
        Assert.Equal("E-LID-NO-ROOM", Refusal(session, LidPlan.Read(session, body)!.Commands(shorter, Guid.NewGuid())));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void A_Change_Of_Kind_Keeps_The_Name_The_Material_And_The_Holes(int seed)
    {
        var session = NewSession();
        var body = RandomBox(session, new Random(seed));
        Send(session, LidPlan.Read(session, body)!.Commands(new LidChoice("slide"), Guid.NewGuid()));
        var slide = LidPlan.Read(session, body)!;
        Send(session, [new RenameBodyCommand { BodyId = slide.Lid!.Value, NewName = "Le dessus" }, new SetBodyMaterialCommand { BodyId = slide.Lid.Value, Filling = "0.2" }]);
        Send(session, slide.Turn(true, Guid.NewGuid()));
        Assert.True(LidPlan.Read(session, body)!.Opened);
        Send(session, LidPlan.Read(session, body)!.Commands(new LidChoice("hinge"), Guid.NewGuid()));
        var hinge = LidPlan.Read(session, body)!;
        Assert.Equal(("hinge", slide.Lid, false, false), (hinge.Loaded!.Kind, hinge.Lid, hinge.Opened, hinge.Stale));
        Assert.Equal("Le dessus", Read(session, document => document.Bodies.Single(record => record.Handle.Id == hinge.Lid).Name));
        Assert.Equal("0.2", FillingOf(session, hinge.Lid!.Value));
        if (seed == 1)
        {
            AssertGood(session);
            return;
        }

        Send(session, hinge.Turn(true, Guid.NewGuid()));
        Send(session, LidPlan.Read(session, hinge.Pin!.Value)!.Commands(new LidChoice("slide"), Guid.NewGuid()));
        AssertGood(session);
        Assert.Equal((2, 1), Read(session, document => (document.Bodies.Count, document.Joints.Count)));
    }

    // A size that the person typed for the lid stays a difference with the box, and a lid on a hinge stays on its hinge.
    [Theory]
    [InlineData("slide")]
    [InlineData("hinge")]
    public void The_Lid_Follows_A_Box_That_Grows(string kind)
    {
        var session = NewSession();
        var body = Box(session, 100, 60, 30);
        var plan = LidPlan.Read(session, body)!;
        Send(session, plan.Commands(plan.With(new LidChoice(kind), LidField.Length, 106), Guid.NewGuid()));
        plan = LidPlan.Read(session, body)!;
        var extra = plan.Loaded!.LengthExtra;
        Send(session, plan.Turn(true, Guid.NewGuid()));
        var actions = new BodyActions(session);
        Assert.Null(actions.SetBoxSize(plan.Box, 140, 80, 45));
        plan = LidPlan.Read(session, body)!;
        Assert.Equal((146, false), (Math.Round(plan.Value(plan.Loaded!, LidField.Length), 6), plan.Stale));
        Assert.Equal(extra, plan.Loaded!.LengthExtra, 9);
        Send(session, plan.Turn(false, Guid.NewGuid()));
        AssertMeasured(session, LidPlan.Read(session, body)!);
        if (kind == "slide")
            AssertGood(session);
    }

    [Fact]
    public void A_Part_That_Takes_No_Lid_Says_Why()
    {
        var session = NewSession();
        var solid = new CreateBoxCommand { SizeX = 100, SizeY = 60, SizeZ = 30 };
        var round = new CreateCylinderCommand { Radius = 5, Height = 10 };
        Send(session, [solid, round]);
        Assert.Null(LidPlan.Read(session, round.CommandId));
        Assert.Equal(WindowTexts.Say("lid.hollow-first"), LidPlan.Read(session, solid.CommandId)!.Refusal);
        var small = LidPlan.Read(session, Box(session, 20, 11, 8))!;
        Assert.Equal((WindowTexts.Say("lid.narrow"), WindowTexts.Say("lid.no-hinge")), (small.Fault(new LidChoice("slide")), small.Fault(new LidChoice("hinge"))));
    }

    private static DocumentSession NewSession() => new(DesignHosting.CreateDefault(new ManifoldGeometryBackend()));

    private static T Read<T>(DocumentSession session, Func<IDocumentView, T> read) => session.Read((document, _) => read(document)).GetAwaiter().GetResult();

    private static double Pick(Random random, double low, double high) => Math.Round(low + (random.NextDouble() * (high - low)), 2);

    private static string? FillingOf(DocumentSession session, Guid body)
        => session.Query<MakingInfo>(new GetMakingQuery()).GetAwaiter().GetResult().Result!.Bodies.Single(made => made.BodyId == body).Filling;

    private static Guid Box(DocumentSession session, double x, double y, double z)
    {
        var box = new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z };
        var hollow = new HollowBodyCommand { BodyId = box.CommandId, Thickness = 2.4, OpenFaces = "+z", Keep = HollowBodyCommand.Inside };
        Send(session, [box, hollow]);
        return hollow.CommandId;
    }

    // Any size, any open face, walls outside or inside, a turn, and a place in the world.
    private static Guid RandomBox(DocumentSession session, Random random)
    {
        var box = new CreateBoxCommand { SizeX = Pick(random, 40, 120), SizeY = Pick(random, 40, 120), SizeZ = Pick(random, 40, 120) };
        var quarter = random.Next(2);
        var turn = new RotateCommand { BodyId = box.CommandId, Qw = 1, Qx = quarter, Qy = quarter, Qz = 1 };
        var hollow = new HollowBodyCommand { BodyId = turn.CommandId, Thickness = Pick(random, 1, 3), OpenFaces = (random.Next(2) == 0 ? "+" : "-") + "xyz"[random.Next(3)], Keep = random.Next(2) == 0 ? "inside" : "outside" };
        Send(session, [box, turn, hollow, new PlaceBodyCommand { BodyId = hollow.CommandId, Qw = 1, Qx = 0, Qy = 1, Qz = 0, Dx = 20, Dy = -30, Dz = 7 }]);
        return hollow.CommandId;
    }

    private static string? Refusal(DocumentSession session, IReadOnlyList<Command> commands)
        => session.ApplyGroup([.. commands], null).GetAwaiter().GetResult().Results.Last().Error?.Code;

    private static void Send(DocumentSession session, IReadOnlyList<Command> commands)
    {
        var group = Guid.NewGuid();
        var outcome = session.ApplyGroup([.. commands.Select(command => command with { GroupId = group })], null).GetAwaiter().GetResult();
        Assert.True(outcome.FailedIndex is null, outcome.FailedIndex is { } at ? $"{commands[at]}: {outcome.Results.Last().Error?.Code} {outcome.Results.Last().Error?.Message}" : null);
    }

    private static void AssertSame(LidChoice sent, LidChoice read)
    {
        Assert.Equal((sent.Kind, sent.Held), (read.Kind, read.Held));
        double[] Of(LidChoice choice) => [choice.Thickness, choice.Groove, choice.Opening, choice.LengthExtra, choice.WidthExtra];
        var fields = sent.Kind == "slide" ? new[] { 0, 1, 3, 4 } : [0, 2, 3, 4];
        Assert.All(fields, i => Assert.Equal(Of(sent)[i], Of(read)[i], 5));
    }

    // The gaps of a hinge are the ones of its case (the engine does not verify the press and the round knuckles), and a lid that slides is free on its whole way.
    private static void AssertGood(DocumentSession session)
    {
        var lines = session.Query<FitsCheckInfo>(new CheckFitsQuery()).GetAwaiter().GetResult().Result!.Lines;
        Assert.True(lines.Count >= 3);
        Assert.All(lines, line => Assert.True(line.Verdict is "good" or "not-verified" && (line.TooTightBy ?? line.TooWideBy) is null, $"{line}"));
        if (lines[0].Function == "press")
        {
            Assert.Equal([-0.011, 0.113, 0.205, 0], lines.Take(4).Select(line => Math.Round(line.TotalGap ?? double.NaN, 6)));
            return;
        }

        Assert.All(lines, line => Assert.Equal("good", line.Verdict));
        var joint = Read(session, document => document.Joints.Last().Id);
        var travel = session.Query<TravelInfo>(new CheckTravelQuery { JointId = joint }).GetAwaiter().GetResult().Result!;
        Assert.True(travel.Free, $"{travel}");
    }

    // The lid in the frame of its box: the length along the box, and for a slide the width of the plate. The front edge of a lid with a
    // hinge is the size after half of the box.
    private static void AssertMeasured(DocumentSession session, LidPlan plan)
    {
        var shape = session.Query<Tessellation>(new GetTessellationQuery { BodyId = plan.Lid!.Value }).GetAwaiter().GetResult().Result!;
        var frame = Design.Core.Placements.Inverse(Design.Core.Placements.Compose(plan.LidPlacement, plan.Steps));
        var points = shape.Positions.Chunk(3).Select(at => Design.Core.Placements.Apply(frame, at[0], at[1], at[2])).Select(at => new[] { at.X, at.Y, at.Z }).ToList();
        double Side(int axis) => points.Max(at => at[axis]) - points.Min(at => at[axis]);
        var (across, choice) = (3 - plan.Open - plan.Along, plan.Loaded!);
        Assert.Equal(plan.Value(choice, LidField.Length), Side(plan.Along), 3);
        var width = choice.Kind == "slide" ? Side(across) : (plan.Outside[across] / 2) - points.Min(at => at[across]);
        Assert.Equal(plan.Value(choice, LidField.Width), width, 3);
    }
}
