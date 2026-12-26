using Design.Contracts;
using Design.Core.Commands;
using Client.App.Ui;

namespace Client.App;

// Row B2.10 (TASK-0677; screens.md 4.6 rule 7): the examples of the start. The joints place the parts, so each part moves by hand at once.
internal static class StartExamples
{
    // The angles of the arm have exact sines and cosines, so no calculation of an angle enters the log (determinism rule 2).
    private const double Bent = 0.8, Straight = 0.6;

    // The gap of a part that slides or turns.
    private const double Gap = 0.2;

    public static IReadOnlyList<Command> Of(StartExample example, Guid group)
        => [.. (example switch { StartExample.Axis => Axis(), StartExample.Arm => Arm(), _ => Lid() }).Select(command => command with { GroupId = group })];

    // A rail of 300, a stop at each end and a cart that stops 1 mm before each one.
    private static List<Command> Axis()
    {
        var list = new List<Command>();
        var rail = Box(list, "example.rail", 300, 60, 12);
        var left = Box(list, "example.stop-left", 10, 60, 24);
        var right = Box(list, "example.stop-right", 10, 60, 24);
        var cart = Box(list, "example.cart", 60, 60, 24);
        list.Add(Join("fixed", rail, (-145, 0, 6), Up, East, left, (0, 0, -12), Down, East));
        list.Add(Join("fixed", rail, (145, 0, 6), Up, East, right, (0, 0, -12), Down, East));
        list.Add(Join("slider", rail, (0, 0, 6), East, Up, cart, (0, 0, -12 - Gap), West, Up) with { Distance = -60, LowerDistance = -109, UpperDistance = 109 });
        return list;
    }

    // Row B5.3: the box of 100 by 60 by 30 inside, with the lid that the card makes first.
    private static List<Command> Lid()
    {
        var list = new List<Command>();
        var box = Box(list, "example.box", 100, 60, 30);
        var hollow = new HollowBodyCommand { BodyId = box, Thickness = 2.4, OpenFaces = "+z", Keep = HollowBodyCommand.Inside };
        list.Add(hollow);
        var plan = LidPlan.OfBox(box, hollow, 100, 60, 30);
        list.AddRange(plan.Commands(plan.Start, default));
        return list;
    }

    // A foot, a turret that turns, an arm and a forearm that bend.
    private static List<Command> Arm()
    {
        var list = new List<Command>();
        var foot = Cylinder(list, "example.foot", 50, 20);
        var turret = Cylinder(list, "example.turret", 25, 50);
        var arm = Box(list, "example.arm", 120, 12, 24);
        var forearm = Box(list, "example.forearm", 100, 12, 20);
        list.Add(Join("pivot", foot, (0, 0, 10), Up, East, turret, (0, 0, -25 - Gap), Down, East) with { Cos = 1, Sin = 0 });
        list.Add(Join("pivot", turret, (0, 25 + Gap, 13), North, East, arm, (-48, -6, 0), South, East) with
        { Cos = Bent, Sin = -Straight, LowerCos = Bent, LowerSin = -Straight, UpperCos = Bent, UpperSin = Straight });
        list.Add(Join("pivot", arm, (48, 6 + Gap, 0), North, East, forearm, (-40, -6, 0), South, East) with
        { Cos = Straight, Sin = Bent, LowerCos = -Straight, LowerSin = -Bent, UpperCos = -Straight, UpperSin = Bent });
        return list;
    }

    private static readonly (double X, double Y, double Z) Up = (0, 0, 1), Down = (0, 0, -1), East = (1, 0, 0), West = (-1, 0, 0), North = (0, 1, 0), South = (0, -1, 0);

    private static Guid Box(List<Command> list, string name, double x, double y, double z)
        => Named(list, new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }, name);

    private static Guid Cylinder(List<Command> list, string name, double radius, double height)
        => Named(list, new CreateCylinderCommand { Radius = radius, Height = height }, name);

    // The body takes the identifier of the command that makes it.
    private static Guid Named(List<Command> list, Command create, string name)
    {
        list.AddRange([create, new RenameBodyCommand { BodyId = create.CommandId, NewName = WindowTexts.Say(name) }]);
        return create.CommandId;
    }

    // At is a point of the body, normal is the direction of the axis there, and turn is the direction of the angle zero.
    private static AddJointCommand Join(string kind, Guid parent, (double X, double Y, double Z) at, (double X, double Y, double Z) normal, (double X, double Y, double Z) turn,
        Guid child, (double X, double Y, double Z) on, (double X, double Y, double Z) against, (double X, double Y, double Z) childTurn)
        => new()
        {
            Kind = kind,
            ParentBodyId = parent,
            ParentMesh = "frame",
            ParentX1 = at.X,
            ParentY1 = at.Y,
            ParentZ1 = at.Z,
            ParentX2 = normal.X,
            ParentY2 = normal.Y,
            ParentZ2 = normal.Z,
            ParentX3 = at.X + turn.X,
            ParentY3 = at.Y + turn.Y,
            ParentZ3 = at.Z + turn.Z,
            ChildBodyId = child,
            ChildMesh = "frame",
            ChildX1 = on.X,
            ChildY1 = on.Y,
            ChildZ1 = on.Z,
            ChildX2 = against.X,
            ChildY2 = against.Y,
            ChildZ2 = against.Z,
            ChildX3 = on.X + childTurn.X,
            ChildY3 = on.Y + childTurn.Y,
            ChildZ3 = on.Z + childTurn.Z,
        };
}
