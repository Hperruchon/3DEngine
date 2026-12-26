using System.Numerics;
using Design.Contracts;
using Design.Contracts.Sketch;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Models;
using Client.Core.Sketching;

namespace Client.App;

// Row B2.10 (TASK-0677; screens.md 2.1 to 2.3): a rectangle or a circle in one gesture, with one finger or with the left button. The
// start of the drag is a corner of the rectangle or the centre of the circle, and its end gives the size. The drag holds the state of
// the client; one group of commands draws the shape at the end. A cancel (a second finger, Escape, a turn of the phone) draws nothing.
internal sealed class ShapeDrag
{
    // A shape smaller than this on the screen, in pixels, is a slip of the finger.
    public const double LeastPixels = 12;

    private const int CircleParts = 48;

    // Sketch is null on the empty sheet: the end of the drag then makes the sketch too.
    public sealed record Target(SketchToolKind Kind, DatumFrame Plane, Guid? Sketch);

    private Target? _target;
    private (double X, double Y) _press;
    private (double X, double Y) _size;
    private (double X, double Y) _from;
    private (double X, double Y) _to;

    public bool Apply(Intent intent, Target? shown, Camera camera, double width, double height,
        Func<Target, (double X, double Y), (double X, double Y), string?> draw, out string? text)
    {
        ArgumentNullException.ThrowIfNull(draw);
        text = null;
        // The phone turned: the start of the drag is no longer under the finger.
        if (_target is not null && _size != (width, height))
            _target = null;
        switch (intent)
        {
            case GizmoStartIntent { Handle: GizmoHandle.Draw } start:
                _target = null;
                if (shown is not null && SketchActions.Position(shown.Plane, camera, start.X, start.Y, width, height) is { } from)
                    (_target, _press, _size, _from, _to) = (shown, (start.X, start.Y), (width, height), from, from);
                return true;
            case GizmoMoveIntent motion when _target is { } moving:
                _to = End(moving, camera, motion.X, motion.Y, width, height);
                return true;
            case GizmoEndIntent end when _target is { } target:
                var to = End(target, camera, end.X, end.Y, width, height);
                _target = null;
                var (dx, dy) = (Math.Abs(end.X - _press.X), Math.Abs(end.Y - _press.Y));
                var small = target.Kind == SketchToolKind.Rectangle
                    ? Math.Min(dx, dy) < LeastPixels || to.X == _from.X || to.Y == _from.Y
                    : Math.Sqrt((dx * dx) + (dy * dy)) < LeastPixels || to == _from;
                text = small ? WindowTexts.Say("draw.small") : draw(target, _from, to);
                return true;
            case GizmoCancelIntent when _target is not null:
                _target = null;
                return true;
            // A tap gives no size, so it tells the gesture.
            case SelectIntent or SketchPointIntent when shown?.Kind == SketchToolKind.Rectangle:
                text = WindowTexts.Say("hint.rectangle");
                return true;
            default:
                return false;
        }
    }

    // The shape under the finger, with its size: « 120 × 80 » or « R 20 ».
    public SketchOverlay.Strokes? Preview(Camera camera, double width, double height)
    {
        if (_target is not { } target || _size != (width, height) || _to == _from)
            return null;
        List<(double X, double Y)> points;
        string label;
        if (target.Kind == SketchToolKind.Rectangle)
        {
            points = [_from, (_to.X, _from.Y), _to, (_from.X, _to.Y), _from];
            label = $"{SketchText.Number(Math.Abs(_to.X - _from.X))} × {SketchText.Number(Math.Abs(_to.Y - _from.Y))}";
        }
        else
        {
            var radius = _to.X - _from.X;
            points = [.. Enumerable.Range(0, CircleParts + 1).Select(part => part * Math.Tau / CircleParts)
                .Select(angle => (_from.X + (radius * Math.Cos(angle)), _from.Y + (radius * Math.Sin(angle))))];
            label = $"R {SketchText.Number(radius)}";
        }

        var (o, u, v) = (target.Plane.Origin, target.Plane.U, target.Plane.V);
        (double X, double Y, double Z) Place((double X, double Y) p)
            => (o.X + (u.X * p.X) + (v.X * p.Y), o.Y + (u.Y * p.X) + (v.Y * p.Y), o.Z + (u.Z * p.X) + (v.Z * p.Y));
        var lines = points.Zip(points.Skip(1))
            .Select(pair => SketchOverlay.Segment(camera, width, height, Place(pair.First), Place(pair.Second)))
            .OfType<(Vector2 A, Vector2 B)>().Select(part => new SketchOverlay.Stroke(part.A, part.B, SketchOverlay.Mark.Active)).ToList();
        if (lines.Count == 0)
            return null;
        // Over the shape: a finger hides what is under it.
        var (left, top) = (lines.Min(line => line.A.X), lines.Min(line => line.A.Y));
        return new SketchOverlay.Strokes(lines, [], [new SketchOverlay.Label(new Vector2(left, top - 32), label)], []);
    }

    // The end of the drag on the grid. For a circle it is the point at the right of the centre at the radius, and the radius has the
    // steps of the grid, so it is a round number.
    private (double X, double Y) End(Target target, Camera camera, double x, double y, double width, double height)
    {
        if (SketchActions.OnPlane(target.Plane, camera, x, y, width, height) is not { } found)
            return _to;
        var (at, step) = found;
        var (dx, dy) = (at.X - _from.X, at.Y - _from.Y);
        return target.Kind == SketchToolKind.Rectangle
            ? (step.Round(at.X), step.Round(at.Y))
            : (_from.X + step.Round(Math.Sqrt((dx * dx) + (dy * dy))), _from.Y);
    }
}
