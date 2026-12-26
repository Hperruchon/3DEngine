using Design.Contracts;
using Design.Core.Data;
using Design.Core.Features;
using Design.Core.ShapeSteps;
using Design.Core.Sketch;
using Design.Kernel;
using Design.Values;

namespace Design.Core.Wiring;

// The place and the sizes of a mounted plug in the project (ADR-0828 items 1 and 2). Out has the length of the map of the part, which is 1 but for the rounding of a turn.
internal sealed class PlugPlace
{
    private const double SameSize = 1e-9;

    private readonly KernelProjection.Placement _part;
    private readonly double[] _start;
    private readonly (int Axis, int Sign) _out;
    private readonly int _up;
    private readonly double _width;
    private readonly double _height;

    private PlugPlace(KernelProjection.Placement part, double[] start, (int Axis, int Sign) way, int up, double length, double width, double height)
        => (_part, _start, _out, _up, Length, _width, _height) = (part, start, way, up, length, width, height);

    public double Length { get; }

    // The place, or null when a number is missing, or when the body does not show the frame of its part.
    public static PlugPlace? Of(Document document, ElectricSheet sheet, SheetConnector connector, BodyRecord? body)
    {
        if (connector.Plug is not { Out: { } way, Up: { } up } plug || body is null || sheet.Parts.Shape.Count == 0)
            return null;
        double?[] numbers = [.. new[] { plug.X, plug.Y, plug.Z, plug.Length, plug.Width, plug.Height }.Select(number => sheet.OfConnector(connector, number))];
        if (numbers.Any(number => number is null) || PartFrame(document, body, sheet.Parts.Shape[0], sheet) is not { } part)
            return null;
        return new(part, [.. numbers[..3].Select(number => number!.Value)], Read(way), Read(up).Axis, numbers[3]!.Value, numbers[4]!.Value, numbers[5]!.Value);
    }

    // The box of the plug that moves out, from one distance of its start to another one. More makes the two other sides larger by this length at each side. Null: nothing is left.
    public KernelSolid? Swept(double from, double to, double more)
    {
        double[] size = [_width + (2 * more), _width + (2 * more), _width + (2 * more)];
        size[_out.Axis] = to - from;
        size[_up] = _height + (2 * more);
        if (size.Any(side => side <= 0))
            return null;
        double[] centre = [.. _start];
        centre[_out.Axis] += _out.Sign * (from + to) / 2;
        return KernelSolid.Box(Guid.Empty, Rational.FromDouble(size[0]), Rational.FromDouble(size[1]), Rational.FromDouble(size[2]))
            .Translate(Vector3R.FromDoubles(centre[0], centre[1], centre[2])).Rotate(_part.X, _part.Y, _part.Z).Translate(_part.Offset);
    }

    // How far a point is from the start of the plug, along its way out.
    public double Along(Vector3R point)
    {
        var way = Column(_part, _out.Axis);
        return _out.Sign * ((point - Start).Dot(way) / way.Dot(way)).ToDouble();
    }

    public (double X, double Y, double Z) Point(double along)
    {
        var way = Column(_part, _out.Axis) * Rational.FromDouble(_out.Sign * along);
        return (Start + way).ToDoubles();
    }

    // The place of a point in the plug: along its way out, across it, and up. It is in the sides of the plug when the two last numbers are at most half of the width and of the height.
    public (double Along, double Across, double Up, bool IsInSides) In((double X, double Y, double Z) point)
    {
        var from = Vector3R.FromDoubles(point.X, point.Y, point.Z);
        double On(int axis) => ((from - Start).Dot(Column(_part, axis)) / Column(_part, axis).Dot(Column(_part, axis))).ToDouble();
        var (across, up) = (On(3 - _out.Axis - _up), On(_up));
        return (Along(from), across, up, Math.Abs(across) <= _width / 2 && Math.Abs(up) <= _height / 2);
    }

    // The radius of the round space around the way.
    public double Radius => Design.Electric.RoundHole.PlugDiagonal(_width, _height) / 2;

    private Vector3R Start => _part.Point(Vector3R.FromDoubles(_start[0], _start[1], _start[2]));

    private static (int Axis, int Sign) Read(string way) => (way[1] - 'x', way[0] == '-' ? -1 : 1);

    private static Vector3R Column(KernelProjection.Placement map, int axis) => axis switch { 0 => map.X, 1 => map.Y, _ => map.Z };

    // The first form of the sheet makes the body, and the walk from the body back to it gives where the part is now. Another shape does not say how the part is turned.
    private static KernelProjection.Placement? PartFrame(Document document, BodyRecord body, SheetForm form, ElectricSheet sheet)
    {
        var graph = FeatureGraph.Of(document);
        var later = new Stack<ShapeStep>();
        var handle = body.Handle.Id;
        var step = graph.Step(handle);
        for (; step is { Operands: [var first, ..] }; step = graph.Step(first))
            later.Push(step);
        if (step is null || !IsForm(step, form, sheet))
            return null;

        KernelProjection.Placement? map = KernelProjection.Placement.At(step.Command);
        foreach (var next in later)
        {
            if (next.Chain == ChainPart.Ends)
                return null;
            // A cut, a union and a round edge keep the frame of their first body.
            map = next.Chain == ChainPart.Moves ? next.Moved(graph, map) : map;
        }

        map = KernelProjection.Compose(map, graph.Placement(handle));
        // A cylinder is drawn along Z. The turn of the steps of the part puts Z on X, then X on Y and Y on Z; for the axis Y it is the turn back.
        return (map, form.Axis) switch
        {
            (null, _) => null,
            (_, "x") => FromCentre(map with { X = map.Z, Y = map.X, Z = map.Y }),
            (_, "y") => FromCentre(map with { X = map.Y, Y = map.Z, Z = map.X }),
            _ => FromCentre(map),
        };

        KernelProjection.Placement FromCentre(KernelProjection.Placement turned)
            => turned with { Offset = turned.Offset - turned.Direction(Vector3R.FromDoubles(Number(form.X), Number(form.Y), Number(form.Z))) };
    }

    private static bool IsForm(ShapeStep step, SheetForm form, ElectricSheet sheet)
    {
        (string Name, double Size)[] sizes = form.Form == SheetForm.Box
            ? [("sizeX", Number(form.SizeX)), ("sizeY", Number(form.SizeY)), ("sizeZ", Number(form.SizeZ))]
            : [("radius", Number(form.Diameter) / 2), ("height", Number(form.Height))];
        return sheet.HasForm(form) && step.Sizes is { } drawn && drawn.Count == sizes.Length
            && sizes.All(size => drawn.TryGetValue(size.Name, out var side) && Math.Abs(side - size.Size) <= SameSize);
    }

    private static double Number(string? text) => ElectricSheet.Real(text) ?? 0;
}
