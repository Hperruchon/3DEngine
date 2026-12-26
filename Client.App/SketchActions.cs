using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Queries;
using Client.Core.Models;
using Client.Core.Picking;
using Client.Core.Sketching;

namespace Client.App;

// The sketch tools of the desktop (ADR-0034, TASK-0101): the active sketch, the tool, and the
// commands of the session that the tool and the window of the sketch ask for. The active sketch,
// the tool and its selection are states of the client (ADR-0007); each change of a sketch is a
// command of the session, the same command that an agent sends (ADR-0019 item 2), so the log
// records each one. The desktop calls this on its render loop, outside each commit.
internal sealed class SketchActions(DocumentSession session) : ISketchEditor
{
    // The active sketch, or null when the intent layer is in the mode Scene.
    public Guid? Active { get; private set; }

    public SketchTool Tool { get; } = new();

    // The rejection of the last command, for the window of the sketch, or null.
    public string? Message { get; private set; }

    // ADR-0034 item 6: a new sketch on a datum becomes the active sketch. It gives the sketch, or
    // null when the session refused the command.
    public Guid? Create(Guid datum)
    {
        var result = Run(new CreateSketchCommand { DatumId = datum });
        if (result.Status != CommandStatus.Applied || !result.Outputs.TryGet<Guid>("sketchId", out var sketch))
            return null;
        Edit(sketch);
        return sketch;
    }

    // ADR-0053 item 6 (phase K0i, TASK-0171): a new sketch on the face of a body under a hit. GetFaceAt names the face;
    // a datum with the same reference and the frame of the face now takes the sketch, and else CreateDatum makes one.
    // It gives the new sketch and its frame, or null with the message of the refusal.
    public (Guid Sketch, DatumFrame Frame)? CreateOnFace(Guid body, (double X, double Y, double Z) point, (double X, double Y, double Z) normal)
    {
        Message = null;
        var face = session.Query<FaceInfo>(new GetFaceAtQuery { BodyId = body, X = point.X, Y = point.Y, Z = point.Z, Nx = normal.X, Ny = normal.Y, Nz = normal.Z })
            .GetAwaiter().GetResult();
        if (face.Result is not { } found)
        {
            Message = face.Error is { } error ? ReasonTexts.Line(error) : WindowTexts.Say("face-arm.not-read");
            return null;
        }

        var datum = found.DatumId;
        if (datum is null)
        {
            var created = Run(new CreateDatumCommand { FeatureId = found.Reference.FeatureId, Element = found.Reference.Element, ItemId = found.Reference.ItemId });
            if (created.Status != CommandStatus.Applied || !created.Outputs.TryGet<Guid>("datumId", out var id))
                return null;
            datum = id;
        }

        if (Create(datum.Value) is not { } sketch || Current() is not { } info || SketchOverlay.PlaneOf(info) is not { } frame)
            return null;
        return (sketch, frame);
    }

    public void Edit(Guid sketch)
    {
        Active = sketch;
        Lift = null;
        Reset();
    }

    public void Finish()
    {
        Active = null;
        Lift = null;
        Reset();
    }

    // ADR-0085 item 2 (TASK-0273): the move of the plane of the active sketch under the body that it makes, or null. Current
    // gives the sketch with the moved plane, so each pick uses the plane that the person sees.
    public SketchLift? Lift { get; set; }

    private void Reset()
    {
        Tool.Kind = SketchToolKind.Line;
        Tool.ClearSelection();
        Message = null;
    }

    // The record of the active sketch with the residual of each constraint, read now, so that two
    // taps of one frame each see the point of the other.
    public SketchInfo? Current()
        => Active is { } sketch && session.Query<SketchInfo>(new GetSketchQuery { SketchId = sketch }).GetAwaiter().GetResult().Result is { } info
            ? Lift?.Apply(info) ?? info
            : null;

    // ADR-0034 items 2 to 4: a sketch point intent at a pixel of a window of this size. The ray of
    // the pixel meets the plane of the datum, and the position is rounded to the step of the zoom.
    public void Tap(Camera camera, double x, double y, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(camera);
        if (Current() is not { } sketch || SketchOverlay.PlaneOf(sketch) is not { } datum || !(width > 0 && height > 0))
            return;

        Tool.Tap(x, y, Position(datum, camera, x, y, width, height), SketchOverlay.Picture(sketch, camera, width, height), this);
    }

    // ADR-0041 item 6 (phase R11b): the pixel of the point that a tap of the tool at this pixel would
    // take, for the mark of the overlay, or null for the tool Select and for no position.
    public System.Numerics.Vector2? Mark(Camera camera, double x, double y, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(camera);
        if (Tool.Kind is SketchToolKind.Select or SketchToolKind.Rectangle || Current() is not { } sketch || SketchOverlay.PlaneOf(sketch) is not { } datum || !(width > 0 && height > 0))
            return null;
        var picture = SketchOverlay.Picture(sketch, camera, width, height);
        return Tool.Target(x, y, Position(datum, camera, x, y, width, height), picture) is { } target
            ? SketchOverlay.Pixel(sketch, camera, width, height, target)
            : null;
    }

    // The rounded position of a pixel on the plane of the datum, or null. The step comes from the
    // millimetres between the positions of this pixel and of the next pixel to the right. ADR-0053 item 7: the plane goes
    // through the origin of the frame of the datum.
    internal static (double X, double Y)? Position(DatumFrame datum, Camera camera, double x, double y, double width, double height)
        => OnPlane(datum, camera, x, y, width, height) is { } found ? (found.Step.Round(found.At.X), found.Step.Round(found.At.Y)) : null;

    internal static ((double X, double Y) At, GridStep Step)? OnPlane(DatumFrame datum, Camera camera, double x, double y, double width, double height)
    {
        var (origin, u, v) = ((datum.Origin.X, datum.Origin.Y, datum.Origin.Z), (datum.U.X, datum.U.Y, datum.U.Z), (datum.V.X, datum.V.Y, datum.V.Z));
        if (Picker.OnPlane(Picker.RayThrough(camera, x, y, width, height), origin, u, v) is not { } at)
            return null;

        var step = Picker.OnPlane(Picker.RayThrough(camera, x + 1, y, width, height), origin, u, v) is { } next
            ? SketchGrid.Step(1 / Math.Sqrt((next.X - at.X) * (next.X - at.X) + (next.Y - at.Y) * (next.Y - at.Y)))
            : SketchGrid.Series[0];
        return ((at.X, at.Y), step);
    }

    // Row B2.10 (TASK-0677): a rectangle or a circle from one gesture, as one group of commands and one step of Undo. With no sketch it
    // makes one on the plane XY. The constraints of the size give the values that the person can type. expect gets the identifier of
    // each command before it goes. A refusal takes the whole group back. It gives the text of the refusal, or null.
    public string? Draw(SketchToolKind kind, Guid? onto, (double X, double Y) from, (double X, double Y) to, Action<Guid, Guid> expect)
    {
        ArgumentNullException.ThrowIfNull(expect);
        var group = Guid.NewGuid();
        var sent = 0;
        string? refused = null;
        Guid Send(Command command, string? output)
        {
            if (refused is not null)
                return default;
            var grouped = command with { GroupId = group };
            expect(grouped.CommandId, group);
            var result = Run(grouped);
            refused = Rejection(result);
            sent += refused is null ? 1 : 0;
            return output is null ? default : Output(result, output) ?? default;
        }

        var sketch = onto ?? Send(new CreateSketchCommand { DatumId = Datums.XY.Id }, "sketchId");
        Guid Point(double x, double y) => Send(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }, "pointId");
        void Constrain(string constraint, Guid item, double? value) => Send(new AddSketchConstraintCommand { SketchId = sketch, Kind = constraint, First = item, Value = value }, null);
        if (kind == SketchToolKind.Circle)
        {
            var centre = Point(from.X, from.Y);
            var circle = Send(new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = to.X - from.X }, "circleId");
            Constrain("radius", circle, to.X - from.X);
        }
        else
        {
            Guid[] corners = [Point(from.X, from.Y), Point(to.X, from.Y), Point(to.X, to.Y), Point(from.X, to.Y)];
            var sides = Enumerable.Range(0, 4)
                .Select(side => Send(new AddSketchLineCommand { SketchId = sketch, StartPointId = corners[side], EndPointId = corners[(side + 1) % 4] }, "lineId")).ToArray();
            for (var side = 0; side < 4; side++)
                Constrain(side % 2 == 0 ? "horizontal" : "vertical", sides[side], null);
            Constrain("distance", sides[0], Math.Abs(to.X - from.X));
            Constrain("distance", sides[1], Math.Abs(to.Y - from.Y));
        }

        if (refused is not null)
        {
            if (sent > 0)
                Run(new UndoCommand { GroupId = group });
            Message = refused;
            return refused;
        }

        if (Active != sketch)
            Edit(sketch);
        // The same tool stays in hand, and a centre that a tap gave before the drag goes.
        Tool.Kind = kind;
        return null;
    }

    // ADR-0034 item 7: the next point from the pad, and Close.
    public string? Next(double a, double b)
    {
        Message = null;
        if (Current() is { } sketch)
            Tool.Next(a, b, SketchOverlay.Picture(sketch), this);
        return Message;
    }

    public void Close() => Tool.Close(this);

    public Guid? AddPoint(double x, double y)
        => Output(Active is { } sketch ? Run(new AddSketchPointCommand { SketchId = sketch, X = x, Y = y }) : null, "pointId");

    public Guid? AddLine(Guid start, Guid end)
        => Output(Active is { } sketch ? Run(new AddSketchLineCommand { SketchId = sketch, StartPointId = start, EndPointId = end }) : null, "lineId");

    // Phase K2e (TASK-0122): the curves of the tools Circle and Arc.
    public Guid? AddCircle(Guid centre, double radius)
        => Output(Active is { } sketch ? Run(new AddSketchCircleCommand { SketchId = sketch, CenterPointId = centre, Radius = radius }) : null, "circleId");

    public Guid? AddArc(Guid centre, Guid start, Guid end)
        => Output(Active is { } sketch ? Run(new AddSketchArcCommand { SketchId = sketch, CenterPointId = centre, StartPointId = start, EndPointId = end }) : null, "arcId");

    // ADR-0034 item 8: a constraint of a kind on the items, in their order, with its values.
    public string? AddConstraint(string kind, IReadOnlyList<Guid> items, IReadOnlyList<double> values)
    {
        if (Active is not { } sketch || items.Count is < 1 or > 3)
            return null;
        return Rejection(Run(new AddSketchConstraintCommand
        {
            SketchId = sketch,
            Kind = kind,
            First = items[0],
            Second = items.Count > 1 ? items[1] : null,
            Third = items.Count > 2 ? items[2] : null,
            Value = values.Count > 0 ? values[0] : null,
            SecondValue = values.Count > 1 ? values[1] : null,
        }));
    }

    // ADR-0082 item 3 (TASK-0254): the value of a constraint of a sketch that is not active, from a chip on an edge of its
    // extrude. One command; the rebuild of the extrude follows in the engine.
    // ADR-0129 item 3 (finding V177, TASK-0356): the caller can give the identifier of the command, for the text of its step.
    public string? SetValueOf(Guid sketch, Guid constraint, double value, Guid? command = null)
        => Rejection(Run(new SetSketchConstraintValueCommand { CommandId = command ?? Guid.NewGuid(), SketchId = sketch, ConstraintId = constraint, Value = value }));

    public string? SetValue(Guid constraint, IReadOnlyList<double> values, Guid? command = null)
        => Active is { } sketch && values.Count > 0
            ? Rejection(Run(new SetSketchConstraintValueCommand { CommandId = command ?? Guid.NewGuid(), SketchId = sketch, ConstraintId = constraint, Value = values[0], SecondValue = values.Count > 1 ? values[1] : null }))
            : null;

    public string? MovePoint(Guid point, double x, double y)
        => Active is { } sketch ? Rejection(Run(new MoveSketchPointCommand { SketchId = sketch, PointId = point, X = x, Y = y })) : null;

    // ADR-0036 item 9: an extrude of the active sketch. A success ends the mode Sketch and gives
    // the new body; a rejection keeps the mode and gives the text for the pad.
    public (string? Rejection, Guid? Body) Extrude(double distance)
    {
        if (Active is not { } sketch)
            return (null, null);
        var result = Run(new ExtrudeCommand { SketchId = sketch, Distance = distance });
        if (Output(result, "bodyId") is not { } body)
            return (Rejection(result), null);
        Finish();
        return (null, body);
    }

    // Row B2.12 (TASK-0678): « Percer »: the hole of a circle of the sketch in the part that has the face of the sketch, as one group with
    // the end of the circle, so one Undo gives the circle back. The hole goes through the part. Expect gets the commands and their group
    // before they run. It gives the new body, or the reason in Message. A sketch with nothing left closes.
    public Guid? Drill(Guid circle, Action<IReadOnlyList<Guid>, Guid> expect)
    {
        ArgumentNullException.ThrowIfNull(expect);
        Message = null;
        // The record of the session, because Current may show the sketch at its lifted place.
        if (Active is not { } active || Ask<SketchInfo>(new GetSketchQuery { SketchId = active }) is not { Frame: { } frame } sketch
            || sketch.Circles.FirstOrDefault(item => item.Id == circle) is not { } round || sketch.Points.FirstOrDefault(point => point.Id == round.Center) is not { } centre)
            return null;
        if (MakesPart(active))
        {
            Message = WindowTexts.Say("sketch.already-part");
            return null;
        }

        var (o, u, v) = (frame.Origin, frame.U, frame.V);
        var (x, y, z) = (o.X + (centre.X * u.X) + (centre.Y * v.X), o.Y + (centre.X * u.Y) + (centre.Y * v.Y), o.Z + (centre.X * u.Z) + (centre.Y * v.Z));
        if (Ask<DatumRecord>(new GetDatumQuery { DatumId = sketch.DatumId }) is not { Fault: null } datum || PartWith(datum.Reference, x, y, z) is not { } part)
        {
            Message = WindowTexts.Say("sketch.no-part");
            return null;
        }

        var group = Guid.NewGuid();
        var hole = new HoleCommand
        {
            BodyId = part, FeatureId = datum.Reference.FeatureId, Element = datum.Reference.Element, ItemId = datum.Reference.ItemId,
            X = x, Y = y, Z = z, Diameter = 2 * round.Radius, GroupId = group,
        };
        // The centre leaves with the circle, unless another item uses it. The removal of a point removes each item on it.
        var shared = sketch.Circles.Any(item => item.Id != circle && item.Center == centre.Id) || sketch.Lines.Any(line => line.Start == centre.Id || line.End == centre.Id)
            || sketch.Arcs.Any(arc => arc.Center == centre.Id || arc.Start == centre.Id || arc.End == centre.Id);
        Command[] commands = [hole, new DeleteSketchItemCommand { SketchId = active, ItemId = shared ? circle : centre.Id, GroupId = group }];
        expect([.. commands.Select(command => command.CommandId)], group);
        var outcome = session.ApplyGroup(commands, null).GetAwaiter().GetResult();
        if (outcome.FailedIndex is not null)
        {
            Message = outcome.Results.LastOrDefault() is { } failed ? Text(failed) : WindowTexts.Say("sketch.no-part");
            return null;
        }

        Tool.ClearSelection();
        if (Ask<SketchInfo>(new GetSketchQuery { SketchId = active }) is { } left && left.Circles.Count + left.Lines.Count + left.Arcs.Count == 0)
            Finish();
        return hole.CommandId;
    }

    // The ring opens on a circle of the sketch: the circle becomes the selection, so « Percer » of the ring takes it. Elsewhere the
    // selection stays.
    public void TakeForRing(Camera camera, double x, double y, double width, double height)
    {
        ArgumentNullException.ThrowIfNull(camera);
        if (Current() is not { } sketch || !(width > 0 && height > 0))
            return;
        if (SketchTool.NearestCurve(x, y, SketchOverlay.Picture(sketch, camera, width, height)) is not { } near || !sketch.Circles.Any(circle => circle.Id == near))
            return;
        Tool.ClearSelection();
        Tool.Toggle(near);
    }

    // True when a feature in effect uses the sketch. A part that the person removed does not count.
    private bool MakesPart(Guid sketch)
    {
        var features = Ask<FeaturesInfo>(new GetFeaturesQuery())?.Features ?? [];
        return features.Any(feature => feature.Inputs.Contains(sketch) && feature.State != "removed"
            && !features.Any(other => other.FeatureId == feature.ConsumedBy && other.Kind == "RemoveBody"));
    }

    // The part that has the face, with the point in the plane of this face. A copy can have the same face at another place.
    private Guid? PartWith(DatumReference face, double x, double y, double z)
    {
        const double inPlane = 1e-6;
        foreach (var body in Ask<BodiesInfo>(new GetBodiesQuery())?.Bodies ?? [])
        {
            foreach (var entry in Ask<FacesInfo>(new GetFacesQuery { BodyId = body.BodyId })?.Faces ?? [])
            {
                if (entry.Reference == face && entry.Normal is { } n
                    && Math.Abs(((x - entry.Point.X) * n.X) + ((y - entry.Point.Y) * n.Y) + ((z - entry.Point.Z) * n.Z)) <= inPlane)
                    return body.BodyId;
            }
        }

        return null;
    }

    private T? Ask<T>(Query query)
        where T : class
        => session.Query<T>(query).GetAwaiter().GetResult().Result;

    // One command for each item. An item that an earlier delete removed with its point is gone
    // already, so its refusal is not shown.
    public void Delete(IReadOnlyList<Guid> items)
    {
        if (Active is not { } sketch)
            return;
        string? first = null;
        foreach (var item in items)
        {
            var result = Run(new DeleteSketchItemCommand { SketchId = sketch, ItemId = item });
            if (result.Status != CommandStatus.Applied && result.Error?.Code != DiagnosticCodes.SketchItemNotFound)
                first ??= Text(result);
        }

        Tool.ClearSelection();
        Message = first;
    }

    // ADR-0034 items 5 and 6: after the events of a frame, the tool keeps only the items of the
    // record, and the mode ends when the active sketch left the session.
    public void Follow(IReadOnlyCollection<SketchInfo> live)
    {
        ArgumentNullException.ThrowIfNull(live);
        if (Active is not { } active)
            return;
        if (live.FirstOrDefault(sketch => sketch.SketchId == active) is { } sketch)
            Tool.Forget(SketchOverlay.Picture(sketch));
        else
            Finish();
    }

    private CommandResult Run(Command command)
    {
        var result = session.Apply(command).GetAwaiter().GetResult();
        Message = result.Status == CommandStatus.Applied ? null : Text(result);
        if (Message is not null)
            Console.WriteLine($"[WARN] The command {result.CommandName} was not applied: {Message}");
        return result;
    }

    private static Guid? Output(CommandResult? result, string name)
        => result is { Status: CommandStatus.Applied } && result.Outputs.TryGet<Guid>(name, out var id) ? id : null;

    private static string? Rejection(CommandResult result) => result.Status == CommandStatus.Applied ? null : Text(result);

    private static string Text(CommandResult result) => ReasonTexts.Line(result.Error);
}
