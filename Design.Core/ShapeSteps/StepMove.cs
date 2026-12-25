using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Core.Commands;
using Design.Kernel;

namespace Design.Core.ShapeSteps;

// The map of a Translate or of a Rotate, in exact numbers for the owned kernel and in doubles for the planes of the Document. ADR-0112
// item 5: the kernel reads the nine doubles of the turn exactly, as the backend takes them. The two forms stay apart: a zero that is added
// to a double can change its sign.
internal sealed class StepMove
{
    private readonly (double X, double Y, double Z) _offset;
    private readonly Rotation? _turn;
    private (Vector3R X, Vector3R Y, Vector3R Z)? _axes;

    public StepMove(TranslateCommand translate)
    {
        _offset = (translate.Dx, translate.Dy, translate.Dz);
        Placement = new BodyPlacement(1, 0, 0, 0, translate.Dx, translate.Dy, translate.Dz);
        Known = true;
    }

    public StepMove(RotateCommand rotate)
    {
        _turn = RotateCommandHandler.Turn(rotate);
        Placement = new BodyPlacement(rotate.Qw, rotate.Qx, rotate.Qy, rotate.Qz, 0, 0, 0);
        Known = _turn is not null;
    }

    // The move as a placement, with the numbers of the command.
    public BodyPlacement Placement { get; }

    // False for a Rotate whose quaternion gives no turn. Such a move changes no point.
    public bool Known { get; }

    public KernelSolid Apply(KernelSolid solid) => Known switch
    {
        false => solid,
        _ when _turn is null => solid.Translate(Offset),
        _ => solid.Rotate(Axes.X, Axes.Y, Axes.Z),
    };

    public Vector3R Point(Vector3R q) => Known && _turn is null ? q + Offset : Direction(q);

    public Vector3R Direction(Vector3R q)
    {
        if (_turn is null)
            return q;
        var (x, y, z) = Axes;
        return (x * q.X) + (y * q.Y) + (z * q.Z);
    }

    public (double X, double Y, double Z) Point(double x, double y, double z)
        => Known && _turn is null ? (x + _offset.X, y + _offset.Y, z + _offset.Z) : Direction(x, y, z);

    public (double X, double Y, double Z) Direction(double x, double y, double z) => _turn is { } turn ? turn.Apply(x, y, z) : (x, y, z);

    private Vector3R Offset => Vector3R.FromDoubles(_offset.X, _offset.Y, _offset.Z);

    private (Vector3R X, Vector3R Y, Vector3R Z) Axes
    {
        get
        {
            if (_axes is { } known)
                return known;
            var r = _turn!.Value;
            var axes = (Vector3R.FromDoubles(r.Xx, r.Xy, r.Xz), Vector3R.FromDoubles(r.Yx, r.Yy, r.Yz), Vector3R.FromDoubles(r.Zx, r.Zy, r.Zz));
            _axes = axes;
            return axes;
        }
    }
}
