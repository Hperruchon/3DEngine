using Design.Mechanics.Motion;

namespace Design.Mechanics.Ground;

// One place of a shape: where it is in the world, the normal of its plane, and how far it is over this plane, in m.
internal readonly record struct ShapePlace(Vector3D Place, Vector3D Normal, double Gap);

// Where a corner, a ball or a rim touches its plane (docs/design/sheets/sol-chocs-marche.md, section 6.6). A round shape is a true circle: no flat side holds
// it. A rim that lies flat has no lowest point. It touches at some of its 64 spots, which turn with the part. The other shapes have the spot Lowest only.
internal sealed class GroundShapes(GroundPoint[] points)
{
    public const int Lowest = -1;
    public const int SpotCount = 64;

    // The spots, on a circle of radius 1. The angle of a step is 1/16 of a right angle: four times the half of it. A cosine would not be the same on each platform.
    private static readonly (double X, double Y)[] Circle = Spots();

    // For a rim: two axes across its own one, in the frame of its part.
    private readonly (Vector3D X, Vector3D Y)[] across = [.. points.Select(point =>
    {
        if (point.Axis is not { } axis)
            return default;
        var x = Side(axis);
        return (x, axis.Cross(x));
    })];

    public bool IsRim(int point) => points[point].Axis is not null;

    // An axis across a unit vector.
    public static Vector3D Side(Vector3D axis) => (Math.Abs(axis.X) < 0.6 ? new Vector3D(1, 0, 0) : new Vector3D(0, 1, 0)).Cross(axis).Unit();

    public ShapePlace At(int point, int spot, double time, BodyMotion[][] bodies)
    {
        var (shape, (floor, normal)) = (points[point], Plane(points[point].Plane, time, bodies));
        var body = bodies[shape.Of.Group][shape.Of.Part];
        var centre = body.Position + body.Turn * shape.Centre;
        if (shape.Axis is null)
            return new(centre - normal * shape.Radius, normal, normal.Dot(centre - floor) - shape.Radius);
        if (spot != Lowest)
        {
            var (x, y) = (Circle[spot].X * shape.Radius, Circle[spot].Y * shape.Radius);
            var place = centre + body.Turn * (across[point].X * x + across[point].Y * y);
            return new(place, normal, normal.Dot(place - floor));
        }
        var up = Up(shape, body, normal);
        var length = up.Length();
        // An axis along the normal has no lowest point. The centre is then the place, and the gap is still the right one.
        return new(length > 0 ? centre - up * (shape.Radius / length) : centre, normal, normal.Dot(centre - floor) - shape.Radius * length);
    }

    // Three spots of a rim that lies flat, with a load inside of them: the two spots on each side of the load, and the one opposite to them. The last list says
    // which part of the load each one carries. A load outside of the 64 spots is on the two nearest ones.
    public (int[] Spots, double[] Parts) Around(int point, Vector3D load, BodyMotion[][] bodies)
    {
        var (shape, body) = (points[point], bodies[points[point].Of.Group][points[point].Of.Part]);
        var arm = load - Centre(point, bodies);
        var (x, y) = (arm.Dot(body.Turn * across[point].X) / shape.Radius, arm.Dot(body.Turn * across[point].Y) / shape.Radius);
        var spot = 0;
        while (spot < SpotCount - 1 && !(Circle[spot].X * y - Circle[spot].Y * x >= 0 && x * Circle[spot + 1].Y - y * Circle[spot + 1].X > 0))
            spot++;
        int[] spots = [spot, (spot + 1) % SpotCount, (spot + SpotCount / 2) % SpotCount];
        var ((ax, ay), (bx, by), (cx, cy)) = (Circle[spots[0]], Circle[spots[1]], Circle[spots[2]]);
        var whole = (ax - cx) * (by - cy) - (ay - cy) * (bx - cx);
        var first = Math.Max(0, ((x - cx) * (by - cy) - (y - cy) * (bx - cx)) / whole);
        var second = Math.Max(0, ((ax - cx) * (y - cy) - (ay - cy) * (x - cx)) / whole);
        var third = Math.Max(0, 1 - first - second);
        return (spots, [first / (first + second + third), second / (first + second + third), third / (first + second + third)]);
    }

    // How much higher the highest point of a rim is than its lowest one, in m.
    public double Spread(int point, double time, BodyMotion[][] bodies)
    {
        var shape = points[point];
        return 2 * shape.Radius * Up(shape, bodies[shape.Of.Group][shape.Of.Part], Plane(shape.Plane, time, bodies).Normal).Length();
    }

    // The point of a rim that is opposite to its lowest point of another instant. Low goes from the centre to this lowest point, in the world.
    public ShapePlace Opposite(int point, Vector3D low, double time, BodyMotion[][] bodies)
    {
        var (shape, (floor, normal)) = (points[point], Plane(points[point].Plane, time, bodies));
        var body = bodies[shape.Of.Group][shape.Of.Part];
        var axis = body.Turn * shape.Axis!.Value;
        var place = body.Position + body.Turn * shape.Centre - (low - axis * low.Dot(axis)).Unit() * shape.Radius;
        return new(place, normal, normal.Dot(place - floor));
    }

    public Vector3D Centre(int point, BodyMotion[][] bodies)
    {
        var body = bodies[points[point].Of.Group][points[point].Of.Part];
        return body.Position + body.Turn * points[point].Centre;
    }

    // How fast the gap of a place grows, in m/s.
    public double Speed(int point, ShapePlace at, double time, BodyMotion[][] bodies)
    {
        var (of, plane) = (points[point].Of, points[point].Plane);
        var floor = plane.On is { } on ? SpeedAt(bodies[on.Group][on.Part], at.Place) : plane.Motion is { } motion ? SpeedAt(motion(time), at.Place) : default;
        return at.Normal.Dot(SpeedAt(bodies[of.Group][of.Part], at.Place) - floor);
    }

    public static Vector3D SpeedAt(BodyMotion body, Vector3D place) => body.Velocity + body.TurnRate.Cross(place - body.Position);

    // The part of the normal that is across the axis of a rim. Its length is the sine of the angle between the two.
    private static Vector3D Up(GroundPoint rim, BodyMotion body, Vector3D normal)
    {
        var axis = body.Turn * rim.Axis!.Value;
        return normal - axis * normal.Dot(axis);
    }

    // The largest acceleration that the gap of a point can have in a step that starts here, in m/s2 (GapWalk). Its gap is normal x (place - point of the plane).
    // The place, this point and the normal each have a limit. For a rim it is the limit of each of its places, so it holds for the lowest one. IsOnEdge: the
    // place is the one opposite to the place that touched. It moves on the rim, and its acceleration is below 20 x radius x that of the turn.
    public double GapLimit(int point, bool isOnEdge, double start, double time, BodyMotion[][] bodies, PathLimit[][] limits)
    {
        var (shape, (floor, _)) = (points[point], Plane(points[point].Plane, start, bodies));
        var part = limits[shape.Of.Group][shape.Of.Part];
        part = part.At(shape.Centre.Length() + (isOnEdge ? 20 : shape.Axis is null ? 0 : 1) * shape.Radius);
        var plane = shape.Plane.On is { } on ? limits[on.Group][on.Part] : shape.Plane.Motion is { } motion ? LimitOf(motion, start, time) : default;
        plane = plane.At(shape.Plane.Point.Length());
        var speed = part.Speed + plane.Speed;
        var distance = (Centre(point, bodies) - floor).Length() + shape.Radius + speed * time;
        return part.Acceleration + plane.Acceleration + plane.TurnAcceleration * distance + 2 * plane.Turn * speed;
    }

    // A floor gives its motion at each time, and no limit. It changes little by little, so two times the largest change between three instants is enough.
    private static PathLimit LimitOf(Func<double, BodyMotion> floor, double start, double time)
    {
        var (first, middle, last) = (floor(start), floor(start + time / 2), floor(start + time));
        double Most(Func<BodyMotion, Vector3D> of) => 2 * Math.Max(of(middle).Length(), Math.Max(of(first).Length(), of(last).Length()));
        double Change(Func<BodyMotion, Vector3D> of) => 4 * Math.Max((of(middle) - of(first)).Length(), (of(last) - of(middle)).Length()) / time;
        var turn = Most(body => body.TurnRate);
        return new(Most(body => body.Velocity), Change(body => body.Velocity), turn, Change(body => body.TurnRate) + turn * turn);
    }

    private static (Vector3D Point, Vector3D Normal) Plane(GroundPlane plane, double time, BodyMotion[][] bodies) =>
        (plane.On is { } on ? bodies[on.Group][on.Part] : plane.Motion?.Invoke(time)) is { } frame
            ? (frame.Position + frame.Turn * plane.Point, frame.Turn * plane.Normal) : (plane.Point, plane.Normal);

    private static (double X, double Y)[] Spots()
    {
        var (cosine, sine) = (0.0, 1.0);
        for (var half = 0; half < 4; half++)
            (cosine, sine) = (Math.Sqrt((1 + cosine) / 2), Math.Sqrt((1 - cosine) / 2));
        var spots = new (double X, double Y)[SpotCount];
        spots[0] = (1, 0);
        for (var i = 1; i < SpotCount; i++)
            spots[i] = (spots[i - 1].X * cosine - spots[i - 1].Y * sine, spots[i - 1].X * sine + spots[i - 1].Y * cosine);
        return spots;
    }
}
