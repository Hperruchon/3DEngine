using Design.Core.Queries;
using Design.Core.Sketch;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// ADR-0304 item 2 (row B3.2, TASK-0666): the section of a cut across a square edge. X and Y are the distances from the edge along its two faces,
// in mm, so the matter is where both are above zero. SquareEdge makes the solid of the cut from it and reads the law of the edge with it.
internal abstract class CutSection(double size, string element)
{
    // A smaller cut has corners that the numbers of the backend and of a STEP file cannot keep apart.
    public const double LeastSize = 0.001;

    // The item of the sides that the cut leaves on the body.
    public static readonly Guid Cut = new("4c1f0e6b-93d2-4a57-8e0b-6a7d25c3f918");

    // The part of the size that must stay on each face beside the cut, so a face never ends exactly at the cut.
    protected static readonly Rational Room = Rational.One + new Rational(1, 1 << 20);

    // A tool goes this part of the size outside the body, so none of its faces is on a face of the body.
    private const int MarginPart = 64;

    // The distance from the edge at which the cut meets each of the two faces.
    public double Size => size;

    // The element of the face that the cut leaves on the body.
    public string Element => element;

    public Rational Margin { get; } = Rational.FromDouble(size / MarginPart);

    // A little more than the size: the room that the law asks for.
    public Rational Wide { get; } = Rational.FromDouble(size) * Room;

    // True when the room of the cut counts the true circle of a hole and not its facets. An open applies each step again, so the law of a step that
    // files hold never becomes stricter.
    public abstract bool CountsCircles { get; }

    // The corners of the tool, counter-clockwise, with the margin outside the body.
    public abstract IReadOnlyList<ProfileVertex> Tool { get; }

    // The corners of a cut that is a little wider, with no margin. Two cuts are apart when these are.
    public abstract IReadOnlyList<ProfileVertex> Around { get; }

    // The parts of the plane that another face must not enter. Each is a list of half planes A + B X + C Y >= 0.
    public abstract IReadOnlyList<IReadOnlyList<(Rational A, Rational B, Rational C)>> Regions { get; }

    // True when a point of such a part is in the cut or its margin, with the distance more around them.
    public virtual bool Takes(Rational x, Rational y, Rational more) => true;

    protected static ProfileVertex Corner(Rational x, Rational y) => new(x, y, Guid.Empty);
}

// ADR-0301 item 6: the triangle of the size beside the edge.
internal sealed class FlatSection(double size) : CutSection(size, "chamfer")
{
    private readonly Rational _size = Rational.FromDouble(size);

    // The files since v0.672 hold chamfers beside a hole that the test of the circle refuses.
    public override bool CountsCircles => false;

    public override IReadOnlyList<ProfileVertex> Tool => [Corner(-Margin, -Margin), new(_size + Margin, -Margin, Cut), Corner(-Margin, _size + Margin)];

    public override IReadOnlyList<ProfileVertex> Around => [Corner(Rational.Zero, Rational.Zero), Corner(Wide, Rational.Zero), Corner(Rational.Zero, Wide)];

    // The tool itself, whose slope goes on outside the two faces, and the margin behind the cut, between the two faces only: a face can end just
    // after the size.
    public override IReadOnlyList<IReadOnlyList<(Rational A, Rational B, Rational C)>> Regions =>
    [
        [(Margin, 1, 0), (Margin, 0, 1), (_size, -1, -1)],
        [(Margin, 1, 0), (Margin, 0, 1), (Wide, -1, 0), (Wide, 0, -1), (_size + Margin, -1, -1)],
    ];
}

// ADR-0304 items 3 and 4: the corner of the square of the radius outside the quarter of a circle that touches the two faces. The quarter has 16
// chords, with each corner on the circle, as each curve of ADR-0040 item 2.
internal sealed class RoundSection : CutSection
{
    public const string Name = "round";

    private readonly Rational _radius;

    // The corners of the chords, from the face First to the face Second.
    private readonly List<(Rational X, Rational Y)> _arc;

    public RoundSection(double radius) : base(radius, Name)
    {
        _radius = Rational.FromDouble(radius);

        // The half from the face Second to the middle, and its mirror: the shape is then the same when the names of the two faces change their order.
        var half = SketchProfile.Turn((radius, radius), (0, radius), (radius, 0)).Take(9).Select(p => (X: Rational.FromDouble(p.X), Y: Rational.FromDouble(p.Y))).ToList();
        _arc = [.. half.Take(8).Select(p => (p.Y, p.X)), (half[8].X, half[8].X), .. half.Take(8).Reverse()];
    }

    public Rational Radius => _radius;

    public IReadOnlyList<(Rational X, Rational Y)> Arc => _arc;

    public override bool CountsCircles => true;

    // The tool ends at the radius outside the body too, so a wall on the face after the round keeps its foot.
    public override IReadOnlyList<ProfileVertex> Tool =>
    [
        Corner(-Margin, _radius), Corner(-Margin, -Margin), Corner(_radius, -Margin),
        .. _arc.SkipLast(1).Select(p => new ProfileVertex(p.X, p.Y, Cut)), Corner(_arc[^1].X, _arc[^1].Y),
    ];

    public override IReadOnlyList<ProfileVertex> Around => [Corner(Rational.Zero, Rational.Zero), .. _arc.Select(p => Corner(p.X * Room, p.Y * Room))];

    public override IReadOnlyList<IReadOnlyList<(Rational A, Rational B, Rational C)>> Regions => [[(Margin, 1, 0), (Margin, 0, 1), (Wide, -1, 0), (Wide, 0, -1)]];

    // The matter inside the circle stays. The distance from the axis is largest at a corner of a flat part, so the corners decide it.
    public override bool Takes(Rational x, Rational y, Rational more)
    {
        var inner = _radius - Margin - more;
        return inner.Sign <= 0 || ((_radius - x) * (_radius - x)) + ((_radius - y) * (_radius - y)) > inner * inner;
    }

    // The same test for the ball of a corner, with the distances from its three faces.
    public bool Takes(Rational x, Rational y, Rational z, Rational more)
    {
        var inner = _radius - Margin - more;
        return inner.Sign <= 0 || ((_radius - x) * (_radius - x)) + ((_radius - y) * (_radius - y)) + ((_radius - z) * (_radius - z)) > inner * inner;
    }
}
