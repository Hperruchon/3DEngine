using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Handlers;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Core.Geometry;
using Design.Kernel;
using static System.FormattableString;

namespace Design.Core.ShapeSteps;

// ADR-0607 (row B4.1, TASK-1210): the two solids of a hollow, in the frame of the body. The result is Outer less Cutter for each value of keep. The
// cutter goes past each open face by the thickness, so no face of the two solids is on the plane of an opening. Round holds the two circles of a cylinder.
internal sealed record HollowShape(KernelSolid Outer, KernelSolid Cutter, HollowShape.Circles? Round)
{
    // The curves of the two sides on their real length: from the inner to the outer face of an end wall for the space, and the whole height for the outside.
    internal sealed record Circles(FaceTag OuterTag, SideCurve Outer, FaceTag InnerTag, SideCurve Inner);

    // Item 5: a wall and a space under this length, in millimetres, are not made. A length under one part of 1e9 of the body, or of its
    // distance from the origin, is not made either: the numbers of the mesh cannot hold it.
    private const double Smallest = 0.001;
    private const double SmallestPart = 1e-9;

    private static readonly Guid OuterKey = new("6f0f5d0a-8f5b-4d0e-9a53-0c6b1f7e2b41");
    private static readonly Guid CutterKey = new("b2c9e7d4-3a61-4f27-8e15-7d40a9c35f82");

    // The shape, or the code and the reason of a refusal. Placed is the first command of the body with its size in effect and its moves, or null.
    public static (HollowShape? Shape, string? Code, string? Message) Of(HollowBodyCommand hollow, KernelProjection.Placement? placed)
    {
        // Item 4: the form comes before the values.
        if (placed is null || Form(placed.Creator) is not var (sizes, radius))
            return (null, DiagnosticCodes.HollowForm, $"Only a whole box or a whole cylinder can become hollow, with moves after it and no other step. The body '{hollow.BodyId}' is not one.");
        var names = hollow.OpenFaces.Split('|', StringSplitOptions.TrimEntries);
        if (radius is not null && names.Contains("side"))
            return (null, DiagnosticCodes.HollowForm, "The side of a cylinder cannot be open: only its ends '+z' and '-z' can.");
        if (ValueFault(hollow, names, sizes, radius, placed.Offset.ToDoubles()) is { } wrong)
            return (null, DiagnosticCodes.HollowInvalid, wrong);

        var inside = hollow.Keep == HollowBodyCommand.Inside;
        var (none, wall) = (Rational.Zero, Rational.FromDouble(hollow.Thickness));
        // How far the two solids go past the face of the body.
        (Rational Outer, Rational Cutter) Past(string face)
            => names.Contains(face) ? (none, wall) : inside ? (wall, none) : (none, -wall);

        var (bodyId, ownId) = (placed.Creator.CommandId, hollow.CommandId);
        var (outerId, cutterId) = inside ? (ownId, bodyId) : (bodyId, ownId);
        var top = Past("+z");
        var bottom = Past("-z");
        var half = sizes[2] / 2;
        if (radius is not { } r)
        {
            (Rational Outer, Rational Cutter)[] high = [Past("+x"), Past("+y"), top], low = [Past("-x"), Past("-y"), bottom];
            KernelSolid Block(Guid feature, Func<(Rational Outer, Rational Cutter), Rational> past)
            {
                Rational Size(int axis) => sizes[axis] + past(low[axis]) + past(high[axis]);
                Rational Middle(int axis) => (past(high[axis]) - past(low[axis])) / 2;
                return Moved(KernelSolid.Box(feature, Size(0), Size(1), Size(2)).Translate(new Vector3R(Middle(0), Middle(1), Middle(2))), placed);
            }

            return (new HollowShape(Block(outerId, past => past.Outer), Block(cutterId, past => past.Cutter), null), null, null);
        }

        var (outerRadius, innerRadius) = inside ? (r + hollow.Thickness, r) : (r, r - hollow.Thickness);
        KernelSolid Bar(Guid feature, double size, Rational from, Rational to)
            => Moved(KernelSolid.Cylinder(feature, CylinderStep.Circle(size), to - from).Translate(new Vector3R(none, none, (from + to) / 2)), placed);
        SideCurve Curve(double size, Rational from, Rational to)
            => new(SideCurveKind.Cylinder, placed.Point(new(none, none, from)), placed.Direction(new(none, none, to - from)), Rational.FromDouble(size));

        var (outerFrom, outerTo) = (-half - bottom.Outer, half + top.Outer);
        var (cutFrom, cutTo) = (-half - bottom.Cutter, half + top.Cutter);
        var round = new Circles(
            new FaceTag(outerId, "side"), Curve(outerRadius, outerFrom, outerTo),
            new FaceTag(cutterId, "side"), Curve(innerRadius, cutFrom > outerFrom ? cutFrom : outerFrom, cutTo < outerTo ? cutTo : outerTo));
        return (new HollowShape(Bar(outerId, outerRadius, outerFrom, outerTo), Bar(cutterId, innerRadius, cutFrom, cutTo), round), null, null);
    }

    // Item 6: the same subtract in the backend, from two solids of the numbers of the kernel. The keys of the two solids come from the key of the result.
    public void Run(ISolidMeshOps mesh, IBooleanOps boolean, Guid result)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(boolean);
        BodyHandle Made(Guid key, KernelSolid solid)
        {
            var handle = new BodyHandle(GeometryKeys.Derive(result, key));
            var (positions, triangles) = Mesh(solid);
            mesh.CreateSolid(handle, positions, triangles);
            return handle;
        }

        boolean.Subtract(new BodyHandle(result), Made(OuterKey, Outer), Made(CutterKey, Cutter));
    }

    // Each face of a box and of a cylinder is convex, and two faces share whole edges, so a fan of each face gives a closed mesh.
    private static (double[] Positions, int[] Triangles) Mesh(KernelSolid solid)
    {
        var numbers = new Dictionary<Vector3R, int>();
        int Number(Vector3R corner) => numbers.TryGetValue(corner, out var known) ? known : numbers[corner] = numbers.Count;
        List<int> triangles = [];
        foreach (var polygon in solid.Polygons)
        {
            var corners = polygon.Vertices.Select(Number).ToList();
            for (var i = 1; i + 1 < corners.Count; i++)
                triangles.AddRange([corners[0], corners[i], corners[i + 1]]);
        }

        return ([.. numbers.OrderBy(pair => pair.Value).Select(pair => pair.Key.ToDoubles()).SelectMany(point => new[] { point.X, point.Y, point.Z })], [.. triangles]);
    }

    // The three sizes of the body and the radius of a cylinder, or null for another command.
    private static (Rational[] Sizes, double? Radius)? Form(Command creator) => creator switch
    {
        CreateBoxCommand box => ([Rational.FromDouble(box.SizeX), Rational.FromDouble(box.SizeY), Rational.FromDouble(box.SizeZ)], null),
        CreateCylinderCommand cylinder => ([Rational.FromDouble(2 * cylinder.Radius), Rational.FromDouble(2 * cylinder.Radius), Rational.FromDouble(cylinder.Height)], cylinder.Radius),
        _ => null,
    };

    // Item 5: the reason that the values give no hollow body, or null.
    private static string? ValueFault(HollowBodyCommand hollow, string[] names, Rational[] sizes, double? radius, (double X, double Y, double Z) at)
    {
        if (!(double.IsFinite(hollow.Thickness) && hollow.Thickness > 0))
            return "The thickness must be a finite number of millimetres greater than zero.";
        if (hollow.Keep is not (HollowBodyCommand.Inside or HollowBodyCommand.Outside))
            return $"The value '{hollow.Keep}' of keep is not known; the values are 'inside' and 'outside'.";
        string[] faces = radius is null ? ["+x", "-x", "+y", "-y", "+z", "-z"] : ["+z", "-z"];
        if (names is [""])
            return "One face at least must be open: a closed space is not made.";
        if (names.FirstOrDefault(name => !faces.Contains(name)) is { } unknown)
            return $"The body has no face '{unknown}' that can be open; the names are {string.Join(", ", faces)}, with '|' between two names.";
        if (names.Distinct().Count() != names.Length)
            return "The list of the open faces names one face two times.";
        var closed = faces.Except(names).ToList();
        if (closed.Count == 0 && radius is null)
            return "Each face is open, so no wall stays.";
        if (radius is null && closed.Count == 2 && closed[0][1] == closed[1][1])
            return $"Only the faces {closed[0]} and {closed[1]} are closed, so two walls stay with nothing between them: this is two parts and not one body.";

        var largest = new[] { sizes.Max(size => size.ToDouble()), Math.Abs(at.X), Math.Abs(at.Y), Math.Abs(at.Z) }.Max();
        var least = Math.Max(Smallest, SmallestPart * largest);
        if (hollow.Thickness < least)
            return Invariant($"The thickness {hollow.Thickness} mm is under the smallest wall of {least} mm.");
        if (hollow.Keep == HollowBodyCommand.Inside)
            return null;
        var wall = Rational.FromDouble(hollow.Thickness);
        for (var axis = 0; axis < 3; axis++)
        {
            var name = "xyz"[axis];
            var walls = radius is not null && axis < 2 ? 2 : closed.Count(face => face[1] == name);
            var space = (sizes[axis] - (wall * Rational.FromDouble(walls))).ToDouble();
            if (space < least)
                return Invariant($"The walls of {hollow.Thickness} mm leave no space along {name}: {space:0.######} mm, and the smallest space is {least} mm.");
        }

        return null;
    }

    private static KernelSolid Moved(KernelSolid solid, KernelProjection.Placement placed)
    {
        var still = KernelProjection.Placement.At(placed.Creator);
        return (placed with { Offset = still.Offset } == still ? solid : solid.Rotate(placed.X, placed.Y, placed.Z)).Translate(placed.Offset);
    }
}
