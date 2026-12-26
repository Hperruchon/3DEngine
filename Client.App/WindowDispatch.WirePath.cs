using System.Globalization;
using System.Numerics;
using Client.App.Ui;
using Client.Core.Input;
using Client.Core.Picking;
using Design.Core;
using Design.Core.Queries;

namespace Client.App;

using Place = (double X, double Y, double Z);

// Row S5.15 (TASK-1690, sheet electronique.md 5): the path of a wire by hand. A tap adds a point, a drag moves one, and a long press opens its ring.
internal sealed partial class WindowDispatch
{
    // The wire keeps this distance to a side that the finger touched, so that the check does not see a contact.
    private const double Off = 1;

    private (DocumentSession Session, long Version)? _pathsAt;
    private Func<Guid, Vector4?> _screenBox = _ => null;
    private (int Point, Place At)? _wireDrag;

    // A press on a point of the path moves this point and does not turn the view.
    public Func<double, double, GizmoHandle?>? WireHit => _ui.Pieces.WiringTool is { Drawing: null } or { Travel: not null } ? null : (x, y) => WirePoint(x, y) is null ? null : GizmoHandle.Wire;

    // True: the intent is used.
    public bool TakeWire(Intent intent, bool held)
    {
        var pieces = _ui.Pieces;
        if (pieces.WiringTool.Drawing is not { } id || pieces.WiringTool.WireOf(id) is not { } wire)
            return false;
        // While the travel shows, a touch brings the machine back and changes nothing.
        if (pieces.WiringTool.Travel is not null && intent is SelectIntent or IsolateIntent or RingIntent)
        {
            pieces.WiringTool.Rest();
            return true;
        }

        switch (intent)
        {
            case GizmoStartIntent { Handle: GizmoHandle.Wire } start when WirePoint(start.X, start.Y) is { } point && PointsOf(wire) is { } now:
                (pieces.WiringTool.Point, _wireDrag) = (point, (point, PlaceOf(now[point])));
                return true;
            case GizmoMoveIntent move when _wireDrag is { } drag:
                _wireDrag = drag with { At = Beside(drag.At, move.X, move.Y) };
                return true;
            case GizmoEndIntent end when _wireDrag is { } drag:
                _wireDrag = null;
                MovePoint(wire, drag.Point, Beside(drag.At, end.X, end.Y));
                return true;
            case GizmoCancelIntent when _wireDrag is not null:
                _wireDrag = null;
                return true;
            case RingIntent ring:
                pieces.WiringTool.RingOnPoint = WirePoint(ring.X, ring.Y) is not null;
                if (!pieces.WiringTool.RingOnPoint)
                    return false;
                pieces.WiringTool.Point = WirePoint(ring.X, ring.Y);
                pieces.ToolRing.Open(ring.X, ring.Y);
                return true;
            case SelectIntent or IsolateIntent when !pieces.ToolRing.Shown:
                var (x, y) = intent is SelectIntent tap ? (tap.X, tap.Y) : (((IsolateIntent)intent).X, ((IsolateIntent)intent).Y);
                _line.Text = held ? AcceptHold.Text : null;
                if (!held)
                    TapWire(wire, x, y);
                return true;
            default:
                return false;
        }
    }

    private void TapWire(WiringTool.Wire wire, double x, double y)
    {
        var tool = _ui.Pieces.WiringTool;
        var hit = Pick(x, y);
        if (PointsOf(wire) is not { } points)
        {
            _line.Text = WindowTexts.Say(tool.Shown.Running ? "repeat.calculating" : "wiring.draw.no-plug");
            return;
        }

        var (bend, half) = SizesOf(wire);
        if (tool.Moving && tool.Point is { } moved)
        {
            tool.Moving = false;
            MovePoint(wire, moved, hit is { } on ? Above(on, half) : Beside(PlaceOf(points[moved]), x, y));
            return;
        }

        if (WirePoint(x, y) is { } point)
        {
            tool.Point = tool.Point == point ? null : point;
            return;
        }

        // The new points stand behind the point in the hand, or before the end of the wire.
        var at = tool.Point is { } last && last < points.Count ? last + 1 : Enumerable.Range(1, points.Count - 1).First(i => IsEnd(points, i) && i >= points.Count - 2);
        List<WirePointPlace> added = [];
        if (HoleUnder(x, y) is { } hole)
        {
            // shortcut: one bend radius before and behind each hole, so two near holes say « pas la place »; the person moves the points then.
            var way = WireMarks.Unit(WireMarks.Less(hole.Back, hole.Front));
            added = [PointAt(hole.Body, WireMarks.More(hole.Front, way, -bend)), PointAt(hole.Body, WireMarks.More(hole.Back, way, bend))];
            var before = PlaceOf(points[at - 1]);
            added.Sort((a, b) => WireMarks.Length(WireMarks.Less(PlaceOf(a), before)).CompareTo(WireMarks.Length(WireMarks.Less(PlaceOf(b), before))));
        }
        else if (hit is { } on)
        {
            added = [PointAt(on.Id, Above(on, half))];
        }
        else
        {
            _line.Text = WindowTexts.Say("wiring.draw.tap");
            return;
        }

        points.InsertRange(at, added);
        if (SendPath(wire, points))
            tool.Point = at + added.Count - 1;
    }

    // Row S5.15: « Attacher » and « Supprimer » of a point.
    private void Change(WirePointAction action)
    {
        var tool = _ui.Pieces.WiringTool;
        if (tool.Drawing is not { } id || tool.WireOf(id) is not { } wire || PointsOf(wire) is not { } points || action.Point >= points.Count)
            return;
        if (action.Remove)
        {
            points.RemoveAt(action.Point);
            tool.Point = null;
        }
        else
        {
            points[action.Point] = points[action.Point] with { Clamp = !points[action.Point].Clamp };
        }

        SendPath(wire, points);
    }

    private void MovePoint(WiringTool.Wire wire, int point, Place to)
    {
        if (PointsOf(wire) is not { } points || point >= points.Count)
            return;
        points[point] = points[point] with { X = to.X, Y = to.Y, Z = to.Z };
        SendPath(wire, points);
    }

    private bool SendPath(WiringTool.Wire wire, IReadOnlyList<WirePointPlace> points)
    {
        // When a part is no longer in the project, the first part of the wire holds its point.
        var text = points.Select(point =>
        {
            var body = LiveOf(point.BodyId) ?? _ui.Pieces.WiringTool.PartOf(wire.A)?.Body ?? point.BodyId;
            var (x, y, z) = MeshTap.ToBody(_scene.PlacementOf(body), PlaceOf(point));
            return string.Create(CultureInfo.InvariantCulture, $"{body}:{x:0.######}:{y:0.######}:{z:0.######}:{(point.Clamp ? "true" : "false")}");
        });
        Wire(new WirePathAction(wire.Id, string.Join('|', text)));
        if (_line.Text?.StartsWith(DiagnosticCodes.WiringPathInvalid, StringComparison.Ordinal) == true)
            _line.Text = WindowTexts.Say("wiring.draw.no-room");
        return _line.Text is null;
    }

    // The points of the path in the project. A wire with no path starts with its two ends: in the plug, and before it with the room of one bend. Null: a place is not known.
    private List<WirePointPlace>? PointsOf(WiringTool.Wire wire)
    {
        var tool = _ui.Pieces.WiringTool;
        if (tool.PathOf(wire) is { } path)
            return path.Points.Any(point => point.BodyMissing) ? null : [.. path.Points];
        if (wire.Ends is not [{ } a, { } b] || tool.PartOf(wire.A)?.Body is not { } bodyA || tool.PartOf(wire.B)?.Body is not { } bodyB)
            return null;
        var bend = SizesOf(wire).Bend;
        return [PointAt(bodyA, WireMarks.Of(a.Start)), Out(bodyA, a), Out(bodyB, b), PointAt(bodyB, WireMarks.Of(b.Start))];

        WirePointPlace Out(Guid body, PlugSpot plug)
        {
            var (start, tip) = (WireMarks.Of(plug.Start), WireMarks.Of(plug.Tip));
            return PointAt(body, WireMarks.More(tip, WireMarks.Unit(WireMarks.Less(tip, start)), bend));
        }
    }

    // The room of a bend and half of the wire, with a small reserve. They only place new points, and CheckWirePath gives the word.
    private (double Bend, double Half) SizesOf(WiringTool.Wire wire)
    {
        var values = _host.Session.Query<DataSheetsInfo>(new GetDataSheetsQuery()).GetAwaiter().GetResult().Result?.Sheets.FirstOrDefault(entry => entry.Sheet.Id == wire.SheetId)?.Values ?? [];
        double? Size(string key) => values.FirstOrDefault(value => value.Key == key) is { } value && double.TryParse(value.High ?? value.Value, CultureInfo.InvariantCulture, out var size) ? size : null;
        var thick = Size("outerDiameter") ?? 2;
        return ((_ui.Pieces.WiringTool.PathOf(wire)?.BendRadius ?? Size("bendRadius") ?? (10 * thick)) + Off, (thick / 2) + Off);
    }

    // The two first and the two last points in the plugs. They follow their part, so the finger does not take them.
    private static bool IsEnd(IReadOnlyList<WirePointPlace> points, int i)
        => (i < 2 && points[i].BodyId == points[0].BodyId) || (i >= points.Count - 2 && points[i].BodyId == points[^1].BodyId);

    private int? WirePoint(double x, double y)
    {
        var at = new Vector2((float)x, (float)y);
        return _ui.Pieces.WiringTool.Points.Where(mark => Vector2.Distance(mark.At, at) <= Theme.Finger / 2f).OrderBy(mark => Vector2.Distance(mark.At, at)).Select(mark => (int?)mark.Index).FirstOrDefault();
    }

    // The hole that a finger touches. A small hole takes the room of a finger, and a part before it hides it.
    private (Guid Body, Place Front, Place Back)? HoleUnder(double x, double y)
    {
        var (window, tap, best, near) = (_port.Extent, new Vector2((float)x, (float)y), ((Guid, Place, Place)?)null, float.MaxValue);
        foreach (var body in _scene.LiveBodies.Where(body => body.Visible && _screenBox(body.Id) is { } box && x >= box.X && x <= box.Z && y >= box.Y && y <= box.W))
        {
            if (_host.Session.Query<FacesInfo>(new GetFacesQuery { BodyId = body.Id }).GetAwaiter().GetResult().Result is not { } faces)
                continue;
            foreach (var (front, back, radius) in WireMarks.Holes(faces, Camera))
            {
                if (WireMarks.Pixel(Camera, window.width, window.height, front) is not { } at)
                    continue;
                var ray = Picker.RayThrough(Camera, at.X, at.Y, window.width, window.height);
                if (Pick(at.X, at.Y) is { } before && WireMarks.Dot(WireMarks.Less(before.Point, front), ray.Direction) < -Off)
                    continue;
                var rim = WireMarks.Pixel(Camera, window.width, window.height, WireMarks.More(front, Camera.Axes().Right, radius)) is { } edge ? Vector2.Distance(at, edge) : 0f;
                if (Vector2.Distance(at, tap) is var away && away <= MathF.Max(rim, Theme.Finger / 2f) && away < near)
                    (best, near) = ((body.Id, front, back), away);
            }
        }

        return best;
    }

    private static Place Above(PickHit hit, double half) => WireMarks.More(hit.Point, WireMarks.Unit(hit.Normal), half);

    // The place under the finger, as far from the eye as the point was.
    private Place Beside(Place point, double x, double y)
    {
        var (window, axes) = (_port.Extent, Camera.Axes());
        return Picker.OnPlane(Picker.RayThrough(Camera, x, y, window.width, window.height), point, axes.Right, axes.Up) is { } at
            ? WireMarks.More(WireMarks.More(point, axes.Right, at.X), axes.Up, at.Y) : point;
    }

    private static WirePointPlace PointAt(Guid body, Place at) => new(body, at.X, at.Y, at.Z, false, false);

    // A point of a path names the origin of its body, which stays when a step replaces the body.
    private Guid? LiveOf(Guid origin) => _scene.LiveBodies.FirstOrDefault(body => body.Id == origin || body.ShownId == origin)?.Id;

    private static Place PlaceOf(WirePointPlace point) => (point.X ?? 0, point.Y ?? 0, point.Z ?? 0);

    // The drawn wires of a frame, in pixels. A drag shows straight lines, and the project calculates the bends at its end.
    private void ShowPaths(WiringTool tool, long version)
    {
        if (!tool.Open)
        {
            (_pathsAt, WirePoses) = (null, null);
            return;
        }

        if (_pathsAt != (_host.Session, version))
        {
            _pathsAt = (_host.Session, version);
            tool.Paths = _host.Session.Query<WirePathsInfo>(new GetWirePathsQuery()).GetAwaiter().GetResult().Result?.Paths ?? [];
            ReadTravel(tool);
        }

        var travel = PoseWire(tool);
        if (tool.Drawing is null)
            _wireDrag = null;
        var (window, lines, marks) = (_port.Extent, new List<(Guid, IReadOnlyList<(Vector2, Vector2)>)>(), new List<WireMarks.Mark>());
        foreach (var path in tool.Paths.Where(path => !path.Points.Any(point => point.BodyMissing)))
        {
            var drawn = tool.Drawing is { } id && tool.WireOf(id) is { } wire && tool.PathOf(wire) == path;
            if (travel is not null)
            {
                lines.Add((path.WirePathId, WireMarks.Line(Camera, window.width, window.height, PosedPoints(tool, path, drawn ? travel : null), [])));
                continue;
            }

            var points = path.Points.Select(PlaceOf).ToList();
            var drag = drawn && _wireDrag is { } held && held.Point < points.Count;
            if (drag)
                points[_wireDrag!.Value.Point] = _wireDrag.Value.At;
            lines.Add((path.WirePathId, WireMarks.Line(Camera, window.width, window.height, points, drag ? [] : path.Bends)));
            if (drawn)
                marks.AddRange(Enumerable.Range(0, points.Count).Where(i => !IsEnd(path.Points, i) || path.PointIndex == i).Select(i => (i, At: WireMarks.Pixel(Camera, window.width, window.height, points[i])))
                    .Where(mark => mark.At is not null).Select(mark => new WireMarks.Mark(mark.i, mark.At!.Value, path.Points[mark.i].Clamp, path.PointIndex == mark.i)));
        }

        (tool.Lines, tool.Points) = (lines.ToDictionary(line => line.Item1, line => line.Item2), marks);
    }
}
