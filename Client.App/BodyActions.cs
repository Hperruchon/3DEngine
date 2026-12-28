using Design.Contracts;
using Design.Contracts.Sketch;
using Design.Core;
using Design.Core.Commands;
using Design.Core.Features;
using Design.Core.Queries;
using Client.Core.Input;
using Client.Core.Picking;
using Client.App.Ui;

namespace Client.App;

// The selection of the desktop and the commands of a hide, a show all and a rename
// (ADR-0029 items 1, 5 and 6, TASK-0086), an undo and a redo (ADR-0031), and a new box and a
// move from the pad (ADR-0032), and a new distance of an extrude (ADR-0049). The selection is a
// state of the client (ADR-0007): one body or none. Each change of a body is a command of the
// session, the same command that an agent sends (ADR-0019 item 2), so the log records each one.
// The desktop calls this on its render loop, outside each commit.
internal sealed class BodyActions(DocumentSession session)
{
    private Guid? _selection;

    // The selected body, or null. A change of the body clears the selected face (ADR-0075 item 2).
    public Guid? Selection
    {
        get => _selection;
        private set
        {
            if (_selection != value)
                Face = null;
            // ADR-0101 item 5 (phase R17b, TASK-0315): a selection of another body, or of no body, ends the focus.
            if (value != Focus)
                Focus = null;
            _selection = value;
        }
    }

    // ADR-0101 item 1 (phase R17b, TASK-0315): the body of the focus, or null. It is a state of the client: no command, so the
    // log, Undo and the visibility of each body do not change. While a focus lasts, the selection is its body.
    public Guid? Focus { get; private set; }

    // ADR-0101 items 3 and 5: "Focus" starts a focus on the selected body, and "Focus" again, or the close mark, ends it. The
    // body stays selected.
    public void ToggleFocus() => Focus = Focus is null ? Selection : null;

    public void EndFocus() => Focus = null;

    private DatumReference? _face;

    // ADR-0075 item 2 (phase R12a, TASK-0236): the selected face of the selected body, by its name, or null. ADR-0077 item 3
    // (phase R12b, TASK-0245): a change of the face clears the selected edge.
    public DatumReference? Face
    {
        get => _face;
        private set
        {
            if (_face != value)
                Edge = null;
            _face = value;
        }
    }

    // ADR-0077 item 3: the selected edge of the selected face, by the pair of the names of its faces, or null.
    public (DatumReference First, DatumReference Second)? Edge { get; private set; }

    // Selects a body, or none. The row of a body in the panel gives the body, with no face.
    public void Select(Guid? body)
    {
        Selection = body;
        Face = null;
    }

    // Row B2.8 (TASK-0673, ADR-0309 item 1): the ring opens on a part, and that part is in the hand. A part that is already in the hand keeps
    // its face. Beside each part the ring gives the tools for no part, but a part that shows alone stays in the hand.
    public void TakeForRing(Guid? body)
    {
        if (body != Selection && (body is not null || Focus is null))
            Select(body);
    }

    // ADR-0309 item 4: shows this part alone. The same part again, or no part, gives the others back.
    public void Isolate(Guid? body)
    {
        if (body is null || body == Focus)
        {
            Focus = null;
            return;
        }

        Select(body);
        Focus = body;
    }

    // Applies an intent of the selection or of the visibility, with the pick of a point of the
    // window. It returns false for each other intent, which the host applies to the camera.
    // ADR-0077 item 3: edgeAt gives the edge of the selected face nearest a point of the window, at most 12 pixels away, or
    // null; a host with no edges gives none.
    public bool Apply(Intent intent, Func<double, double, PickHit?> pick, IReadOnlyList<LiveBody> live,
        Func<double, double, (DatumReference First, DatumReference Second)?>? edgeAt = null)
    {
        ArgumentNullException.ThrowIfNull(pick);
        ArgumentNullException.ThrowIfNull(live);

        switch (intent)
        {
            // ADR-0075 item 2: a tap on the selected body selects the face under the point, and a tap on another body or
            // on no body selects that body or none. A tap on a part of the body that GetFaceAt does not name, as a curved
            // side, gives the body again.
            case SelectIntent select:
            {
                // ADR-0077 item 3: near an edge of the selected face, the tap selects the edge and keeps the face. Finding
                // V117 of the codebase review of 2026-11-06 (e) (TASK-0252): the host asks for the edge before the pick, so
                // that a tap within 12 pixels of an edge on the silhouette, outside the body, selects the edge too; until
                // TASK-0252 such a tap missed the body and cleared the selection.
                if (Face is not null && edgeAt?.Invoke(select.X, select.Y) is { } edge)
                {
                    Edge = edge;
                    return true;
                }

                var hit = pick(select.X, select.Y);
                if (hit is { } on && on.Id == Selection)
                {
                    Edge = null;
                    Face = FaceAt(on);
                }
                // ADR-0101 item 7: inside a focus, a tap on no body goes up to the level of the body, and the focus stays.
                else if (hit is null && Focus is not null)
                    Face = null;
                else
                    Selection = hit?.Id;
                return true;
            }

            // The key Escape goes back from the edge to its face, and from the face to its body (ADR-0077 item 3).
            // ADR-0100 item 3 (phase R17a, TASK-0314): and from the body to the document. Until TASK-0314 Escape stopped at the
            // body.
            case CancelIntent { ByKey: true } when Edge is not null:
                Edge = null;
                return true;
            case CancelIntent { ByKey: true } when Face is not null:
                Face = null;
                return true;
            // ADR-0101 item 6 (phase R17b, TASK-0315): at the level of the body, Escape ends the focus first and keeps the body.
            case CancelIntent { ByKey: true } when Focus is not null:
                Focus = null;
                return true;
            case CancelIntent { ByKey: true } when Selection is not null:
                Selection = null;
                return true;

            case HideIntent hide:
                var target = hide.X is { } x && hide.Y is { } y ? pick(x, y)?.Id : Selection;
                if (target is { } body)
                    SetVisible(body, false, live);
                return true;

            case ShowAllIntent:
                ShowAll(live);
                return true;

            default:
                return false;
        }
    }

    // Shows each hidden live body, with one command for each.
    public void ShowAll(IReadOnlyList<LiveBody> live)
    {
        foreach (var body in live.Where(body => !body.Visible).ToArray())
            SetVisible(body.Id, true, live);
    }

    // A hidden body cannot stay selected, because the desktop does not draw it. ADR-0124 item 1 (phase R20b2, TASK-0351):
    // the selection goes to a neighbour in the order of the list (Neighbour). Until TASK-0351 it went to none, and the list
    // of the bodies came back over the model.
    public void SetVisible(Guid body, bool visible, IReadOnlyList<LiveBody> live)
    {
        ArgumentNullException.ThrowIfNull(live);
        var result = session.Apply(new SetBodyVisibilityCommand { BodyId = body, Visible = visible }).GetAwaiter().GetResult();
        Report(result);
        if (!visible && Selection == body && result.Status == CommandStatus.Applied)
            Selection = Neighbour(body, live);
    }

    // ADR-0124 item 1: the next visible body after this body in the order of the list, else the nearest visible body before
    // it, else none.
    internal static Guid? Neighbour(Guid body, IReadOnlyList<LiveBody> live)
    {
        var at = live.Select(entry => entry.Id).ToList().IndexOf(body);
        if (at < 0)
            return null;
        var after = live.Skip(at + 1).FirstOrDefault(entry => entry.Visible && entry.Id != body);
        return after?.Id ?? live.Take(at).LastOrDefault(entry => entry.Visible && entry.Id != body)?.Id;
    }

    public void Rename(Guid body, string name)
        => Report(session.Apply(new RenameBodyCommand { BodyId = body, NewName = name }).GetAwaiter().GetResult());

    // ADR-0031 item 11: an Undo or a Redo of the shared history. It returns null when the
    // session applied it, or the rejection for the line of the panel. Forget then drops a
    // selected body that the move removed.
    public string? Undo() => Rejection(session.Apply(new UndoCommand()).GetAwaiter().GetResult());

    public string? Redo() => Rejection(session.Apply(new RedoCommand()).GetAwaiter().GetResult());

    // ADR-0032 item 4: a box of the sizes of the pad. It returns null when the session applied
    // it, or the rejection for the pad.
    public string? CreateBox(double x, double y, double z)
        => Rejection(session.Apply(new CreateBoxCommand { SizeX = x, SizeY = y, SizeZ = z }).GetAwaiter().GetResult());

    // Phase K5b (ADR-0076, TASK-0244): a cylinder of the radius and the height of the pad. It returns null when the session
    // applied it, or the rejection for the pad.
    public string? CreateCylinder(double radius, double height)
        => Rejection(session.Apply(new CreateCylinderCommand { Radius = radius, Height = height }).GetAwaiter().GetResult());

    // Phase K5e (ADR-0089 item 5, TASK-0298): a cone, a sphere or a torus of the sizes of the pad. Each returns null when the
    // session applied it, or the rejection for the pad.
    public string? CreateCone(double radius, double height)
        => Rejection(session.Apply(new CreateConeCommand { Radius = radius, Height = height }).GetAwaiter().GetResult());

    public string? CreateSphere(double radius)
        => Rejection(session.Apply(new CreateSphereCommand { Radius = radius }).GetAwaiter().GetResult());

    public string? CreateTorus(double radius, double tubeRadius)
        => Rejection(session.Apply(new CreateTorusCommand { Radius = radius, TubeRadius = tubeRadius }).GetAwaiter().GetResult());

    // ADR-0032 item 4 (Q3 A): a move by the offsets of the pad. Translate consumes the body and
    // makes a new one, and the new body becomes the selection.
    public string? Move(Guid body, double dx, double dy, double dz)
    {
        var result = session.Apply(new TranslateCommand { BodyId = body, Dx = dx, Dy = dy, Dz = dz }).GetAwaiter().GetResult();
        if (result.Status == CommandStatus.Applied && result.Outputs.TryGet<Guid>("bodyId", out var moved))
            Follow(body, moved);
        return Rejection(result);
    }

    // V109 (TASK-0243): the result of GetFaces of the selected body, with its body and the geometry key of the body.
    // ADR-0077 (TASK-0245): the result holds the edges too, so the edges of the selected face need no other query.
    private (Guid Body, Guid Key, FacesInfo Info)? _kept;

    // The faces and the edges of the body, from the kept result when the key is the same.
    private FacesInfo? Info(Guid body, Guid? key)
    {
        if (key is not null && _kept is { } kept && kept.Body == body && kept.Key == key)
            return kept.Info;
        var info = session.Query<FacesInfo>(new GetFacesQuery { BodyId = body }).GetAwaiter().GetResult().Result;
        _kept = info is null || key is null ? null : (body, key.Value, info);
        return info;
    }

    // ADR-0082 item 1 (TASK-0254): each edge of the selected body, from the kept result when the key is the same.
    public IReadOnlyList<EdgeEntry> Edges(Guid? key = null)
        => Selection is { } body && Info(body, key) is { } info ? info.Edges : [];

    // ADR-0082 item 1: the distance of the extrude, kept with the body and its geometry key, so that a frame does not wait
    // for the serial section (V109); a key of null asks each time.
    private (Guid Body, Guid Key, double? Distance)? _keptDistance;

    public double? DistanceOf(Guid body, Guid? key)
    {
        if (key is not null && _keptDistance is { } kept && kept.Body == body && kept.Key == key)
            return kept.Distance;
        var distance = Distance(body);
        _keptDistance = key is null ? null : (body, key.Value, distance);
        return distance;
    }

    // ADR-0077 item 3: the edges of the selected face, each with the face as one of its two names.
    public IReadOnlyList<EdgeEntry> EdgesOfFace(Guid? key = null)
        => Selection is { } body && Face is { } face && Info(body, key) is { } info
            ? [.. info.Edges.Where(edge => edge.First == face || edge.Second == face)]
            : [];

    // ADR-0077 item 4: the entry of the selected edge, or null. A pair that the body no longer has clears the edge.
    public EdgeEntry? SelectedEdge(Guid? key = null)
    {
        if (Selection is not { } body || Edge is not { } edge || Info(body, key) is not { } info)
            return null;
        var entry = info.Edges.FirstOrDefault(candidate => (candidate.First, candidate.Second) == edge);
        if (entry is null)
            Edge = null;
        return entry;
    }

    // ADR-0075 item 3 (phase R12a, TASK-0236): the entry of GetFaces of the selected face, or null. A face whose name the
    // body no longer has, for example after a cut, or a body whose faces are not known, is no longer selected.
    // Finding V109 of the codebase review of 2026-11-06 (d) (TASK-0243): the query waits for the serial section, so a long
    // command of an agent stopped each frame while a face was selected. The entry is kept with the body, the face and the
    // geometry key of the body, and the query runs again only when one of them changes; a key of null asks each time.
    public FaceEntry? SelectedFace(Guid? key = null)
    {
        if (Selection is not { } body || Face is not { } face)
            return null;
        var entry = Info(body, key)?.Faces.FirstOrDefault(candidate => candidate.Reference == face);
        if (entry is null)
            Face = null;
        return entry;
    }

    // Row B2.5 (TASK-0674): « Réunir » consumes both bodies and makes one, which becomes the selection. The first body keeps the
    // material of a cut. It returns null when the session applied it, or the rejection for the line of the panel.
    public string? Join(Guid first, Guid second, JoinMode mode)
    {
        Command command = mode switch
        {
            JoinMode.Cut => new SubtractCommand { MinuendBodyId = first, SubtrahendBodyId = second },
            JoinMode.Common => new IntersectCommand { FirstBodyId = first, SecondBodyId = second },
            _ => new UnionCommand { FirstBodyId = first, SecondBodyId = second },
        };
        // ADR-0874 item 3 (row B18.1, TASK-1734): a union that does not keep a colour or a pattern says it in the same line.
        return Make(first, command, out var result)
            ?? (result.Diagnostics.FirstOrDefault(item => item.Code == DiagnosticCodes.LookDropped) is { } dropped ? ReasonTexts.Of(dropped.Code, dropped.Message) : null);
    }

    // Row B2.5: « Trou » at a point of a plane face. The point of a tap lies on the picture of the face, so it goes onto the plane of
    // the face before the command. A depth of 0 goes through the part.
    public string? Hole(Guid body, DatumReference face, (double X, double Y, double Z) point, double diameter, double depth)
    {
        if (Info(body, null)?.Faces.FirstOrDefault(candidate => candidate.Reference == face) is { Normal: { } n } entry)
        {
            var off = (((point.X - entry.Point.X) * n.X) + ((point.Y - entry.Point.Y) * n.Y) + ((point.Z - entry.Point.Z) * n.Z)) / ((n.X * n.X) + (n.Y * n.Y) + (n.Z * n.Z));
            point = (point.X - (off * n.X), point.Y - (off * n.Y), point.Z - (off * n.Z));
        }

        return Make(body, new HoleCommand
        {
            BodyId = body, FeatureId = face.FeatureId, Element = face.Element, ItemId = face.ItemId,
            X = point.X, Y = point.Y, Z = point.Z, Diameter = diameter, Depth = depth == 0 ? null : depth,
        });
    }

    // Row B2.6: the direction of the longest side of a face, in the frame of the body; zero for a face with no side. Segments
    // on one line are one side, so a notch does not cut it. The outline is in the world, so the turn of the placement is undone,
    // also for a quaternion that is not of length one.
    private static (double X, double Y, double Z) LongSide(IReadOnlyList<FaceSegment> outline, BodyPlacement at)
    {
        var sides = outline
            .Select(side => (side.Start, Along: Between(side.Start.X, side.Start.Y, side.Start.Z, side.End.X, side.End.Y, side.End.Z)))
            .ToList();
        var along = sides.Count == 0 ? default : sides
            .MaxBy(side => sides
                .Where(other => Parallel(side.Along, other.Along) && Parallel(side.Along, Between(side.Start.X, side.Start.Y, side.Start.Z, other.Start.X, other.Start.Y, other.Start.Z)))
                .Sum(other => Length(other.Along)))
            .Along;
        return InBody(along, at);

        static (double X, double Y, double Z) Between(double fromX, double fromY, double fromZ, double toX, double toY, double toZ) => (toX - fromX, toY - fromY, toZ - fromZ);
        static double Length((double X, double Y, double Z) of) => Math.Sqrt((of.X * of.X) + (of.Y * of.Y) + (of.Z * of.Z));
        static bool Parallel((double X, double Y, double Z) one, (double X, double Y, double Z) other)
            => Length(((one.Y * other.Z) - (one.Z * other.Y), (one.Z * other.X) - (one.X * other.Z), (one.X * other.Y) - (one.Y * other.X))) <= 1e-6 * Length(one) * Length(other);
    }

    // A direction of the world in the frame of a part.
    public static (double X, double Y, double Z) InBody((double X, double Y, double Z) along, BodyPlacement at)
    {
        var (u, v, w) = (-at.Qx, -at.Qy, -at.Qz);
        var twice = 2 / ((at.Qw * at.Qw) + (u * u) + (v * v) + (w * w));
        var (tx, ty, tz) = (twice * ((v * along.Z) - (w * along.Y)), twice * ((w * along.X) - (u * along.Z)), twice * ((u * along.Y) - (v * along.X)));
        return (along.X + (at.Qw * tx) + ((v * tz) - (w * ty)), along.Y + (at.Qw * ty) + ((w * tx) - (u * tz)), along.Z + (at.Qw * tz) + ((u * ty) - (v * tx)));
    }

    // Row B6.4: the way along the longest side of a flat face and the way across it, in the frame of the part; null for a face that is
    // curved or that has no side.
    public (DatumPoint Along, DatumPoint Across)? FaceWays(Guid body, DatumReference face, BodyPlacement at)
    {
        if (Info(body, null)?.Faces.FirstOrDefault(candidate => candidate.Reference == face) is not { Normal: { } up, Outline: { Count: > 0 } outline })
            return null;
        var along = LongSide(outline, at);
        return (new DatumPoint(along.X, along.Y, along.Z), Cross(InBody((up.X, up.Y, up.Z), at), along));
    }

    public static DatumPoint Cross((double X, double Y, double Z) a, (double X, double Y, double Z) b)
        => new((a.Y * b.Z) - (a.Z * b.Y), (a.Z * b.X) - (a.X * b.Z), (a.X * b.Y) - (a.Y * b.X));

    // Row B6.4: a new row of ribs or a change of one, with the count of its ribs and of those that are not whole.
    public (ErrorDetail? Refused, long Copies, int NotWhole) Repeat(Guid body, Command command)
    {
        var result = session.Apply(command).GetAwaiter().GetResult();
        if (result.Status != CommandStatus.Applied)
            return (result.Error, 0, 0);
        if (result.Outputs.TryGet<Guid>("bodyId", out var made))
            Follow(body, made);
        return (null, result.Outputs.TryGet<long>("copies", out var copies) ? copies : 0, RepeatTrial.CutRibs(result));
    }

    // Rows B4.4 and B3.4: the commands of a card, as one group. The selection goes to the part Made that they make.
    public ErrorDetail? Group(Guid body, IReadOnlyList<Command> commands, Guid? made)
    {
        var results = session.ApplyGroup(commands, null).GetAwaiter().GetResult().Results;
        if (results.FirstOrDefault(result => result.Status != CommandStatus.Applied) is { } refused)
            return refused.Error ?? new ErrorDetail("", "");
        if (made is { } next)
            Follow(body, next);
        return null;
    }

    private string? Make(Guid source, Command command) => Make(source, command, out _);

    private string? Make(Guid source, Command command, out CommandResult result)
    {
        result = session.Apply(command).GetAwaiter().GetResult();
        if (result.Status == CommandStatus.Applied && result.Outputs.TryGet<Guid>("bodyId", out var made))
            Follow(source, made);
        return Rejection(result);
    }

    // ADR-0202 item 2 (phase R27, TASK-0503): the new placement of a turn. PlaceBody keeps the handle of the body, so the selection
    // and the selected face stay.
    // Finding V247 (TASK-0558): the placement of the body in the session, the identity for a body that was never placed, or null
    // for a body that is not live.
    public BodyPlacement? PlacementOf(Guid body)
        => session.Query<BodyInfo>(new GetBodyInfoQuery { BodyId = body }).GetAwaiter().GetResult().Result is { } info ? info.Placement ?? BodyPlacement.Identity : null;

    public string? Place(Guid body, BodyPlacement placement)
        => Rejection(session.Apply(new PlaceBodyCommand
        {
            BodyId = body,
            Qw = placement.Qw, Qx = placement.Qx, Qy = placement.Qy, Qz = placement.Qz,
            Dx = placement.Dx, Dy = placement.Dy, Dz = placement.Dz,
        }).GetAwaiter().GetResult());

    // ADR-0202 item 4: the snap of the child by its face to the face under the hit on the parent, with one PlaceByConnectors. A
    // part of the parent that GetFaceAt does not name sends nothing.
    // ADR-0212 item 4 (phase R36, TASK-0520): a side on a mesh body gives the connector of its tap in place of a face.
    public string? Snap(Guid child, DatumReference? childFace, PickHit parent, MeshConnector? childMesh = null, MeshConnector? parentMesh = null)
    {
        DatumReference? parentFace = null;
        if (parentMesh is null && (parentFace = FaceAt(parent)) is null)
            return SnapArm.UnnamedFaceMessage;
        if (childFace is null && childMesh is null)
            return SnapArm.NoFaceMessage;
        return Rejection(session.Apply(new PlaceByConnectorsCommand
        {
            ParentBodyId = parent.Id,
            ParentFeatureId = parentFace?.FeatureId,
            ParentElement = parentFace?.Element,
            ParentItemId = parentFace?.ItemId,
            ParentMesh = parentMesh?.Mode,
            ParentX1 = parentMesh?.P1.X, ParentY1 = parentMesh?.P1.Y, ParentZ1 = parentMesh?.P1.Z,
            ParentX2 = parentMesh?.P2.X, ParentY2 = parentMesh?.P2.Y, ParentZ2 = parentMesh?.P2.Z,
            ParentX3 = parentMesh?.P3.X, ParentY3 = parentMesh?.P3.Y, ParentZ3 = parentMesh?.P3.Z,
            ChildBodyId = child,
            ChildFeatureId = childFace?.FeatureId,
            ChildElement = childFace?.Element,
            ChildItemId = childFace?.ItemId,
            ChildMesh = childMesh?.Mode,
            ChildX1 = childMesh?.P1.X, ChildY1 = childMesh?.P1.Y, ChildZ1 = childMesh?.P1.Z,
            ChildX2 = childMesh?.P2.X, ChildY2 = childMesh?.P2.Y, ChildZ2 = childMesh?.P2.Z,
            ChildX3 = childMesh?.P3.X, ChildY3 = childMesh?.P3.Y, ChildZ3 = childMesh?.P3.Z,
        }).GetAwaiter().GetResult());
    }

    // ADR-0212 item 5 (phase R36, TASK-0520): the joint of the tool "Joint": one AddJoint of the kind with two connectors of the
    // mode "rim". A pivot starts at the angle 0 and a slider at the distance 0, with no limits.
    public string? AddJoint(string kind, Guid child, MeshConnector childRim, Guid parent, MeshConnector parentRim)
    {
        ArgumentNullException.ThrowIfNull(childRim);
        ArgumentNullException.ThrowIfNull(parentRim);
        var pivot = JointKinds.Of(kind, @fixed: false, pivot: true, slider: false, planar: false, ball: false, turningSlide: false);
        return Rejection(session.Apply(new AddJointCommand
        {
            Kind = kind,
            ParentBodyId = parent,
            ParentMesh = parentRim.Mode,
            ParentX1 = parentRim.P1.X, ParentY1 = parentRim.P1.Y, ParentZ1 = parentRim.P1.Z,
            ParentX2 = parentRim.P2.X, ParentY2 = parentRim.P2.Y, ParentZ2 = parentRim.P2.Z,
            ParentX3 = parentRim.P3.X, ParentY3 = parentRim.P3.Y, ParentZ3 = parentRim.P3.Z,
            ChildBodyId = child,
            ChildMesh = childRim.Mode,
            ChildX1 = childRim.P1.X, ChildY1 = childRim.P1.Y, ChildZ1 = childRim.P1.Z,
            ChildX2 = childRim.P2.X, ChildY2 = childRim.P2.Y, ChildZ2 = childRim.P2.Z,
            ChildX3 = childRim.P3.X, ChildY3 = childRim.P3.Y, ChildZ3 = childRim.P3.Z,
            Cos = pivot ? 1 : null,
            Sin = pivot ? 0 : null,
            Distance = JointKinds.Of(kind, @fixed: (double?)null, pivot: null, slider: 0, planar: null, ball: null, turningSlide: null),
        }).GetAwaiter().GetResult());
    }

    // ADR-0228 item 4 (phase P11c1, TASK-0540): the joint as placed of the tool "Joint": one AddJoint of the kind with the option
    // asPlaced, the face or the rim of the parent, and no value; the engine keeps the child where it is.
    public string? AddJointAsPlaced(string kind, Guid child, Guid parent, DatumReference? parentFace, MeshConnector? parentRim)
        => Rejection(session.Apply(new AddJointCommand
        {
            Kind = kind,
            ParentBodyId = parent,
            ParentFeatureId = parentFace?.FeatureId,
            ParentElement = parentFace?.Element,
            ParentItemId = parentFace?.ItemId,
            ParentMesh = parentRim?.Mode,
            ParentX1 = parentRim?.P1.X, ParentY1 = parentRim?.P1.Y, ParentZ1 = parentRim?.P1.Z,
            ParentX2 = parentRim?.P2.X, ParentY2 = parentRim?.P2.Y, ParentZ2 = parentRim?.P2.Z,
            ParentX3 = parentRim?.P3.X, ParentY3 = parentRim?.P3.Y, ParentZ3 = parentRim?.P3.Z,
            ChildBodyId = child,
            AsPlaced = true,
        }).GetAwaiter().GetResult());

    // ADR-0233 item 3 (phase R38c, TASK-0545): the joint of "Face on face": one AddJoint of the kind "planar" with a face of the
    // child and a face of the parent, each a named face of a native body or the connector of a tap on a mesh body. The child moves
    // onto the face and keeps its place along it, as AddJoint gives a planar joint. Row S11.3: two parts of a sphere give a ball.
    public string? AddFaceOnFace(Guid child, DatumReference? childFace, MeshConnector? childMesh, Guid parent, DatumReference? parentFace, MeshConnector? parentMesh)
        => Rejection(session.Apply(new AddJointCommand
        {
            Kind = IsBall(child, childFace) && IsBall(parent, parentFace) ? Design.Contracts.Joints.JointRecord.Ball : Design.Contracts.Joints.JointRecord.Planar,
            ParentBodyId = parent,
            ParentFeatureId = parentFace?.FeatureId,
            ParentElement = parentFace?.Element,
            ParentItemId = parentFace?.ItemId,
            ParentMesh = parentMesh?.Mode,
            ParentX1 = parentMesh?.P1.X, ParentY1 = parentMesh?.P1.Y, ParentZ1 = parentMesh?.P1.Z,
            ParentX2 = parentMesh?.P2.X, ParentY2 = parentMesh?.P2.Y, ParentZ2 = parentMesh?.P2.Z,
            ParentX3 = parentMesh?.P3.X, ParentY3 = parentMesh?.P3.Y, ParentZ3 = parentMesh?.P3.Z,
            ChildBodyId = child,
            ChildFeatureId = childFace?.FeatureId,
            ChildElement = childFace?.Element,
            ChildItemId = childFace?.ItemId,
            ChildMesh = childMesh?.Mode,
            ChildX1 = childMesh?.P1.X, ChildY1 = childMesh?.P1.Y, ChildZ1 = childMesh?.P1.Z,
            ChildX2 = childMesh?.P2.X, ChildY2 = childMesh?.P2.Y, ChildZ2 = childMesh?.P2.Z,
            ChildX3 = childMesh?.P3.X, ChildY3 = childMesh?.P3.Y, ChildZ3 = childMesh?.P3.Z,
        }).GetAwaiter().GetResult());

    // ADR-0101 item 8 (phase R17b, TASK-0315): the new body of a move or a cut becomes the selection, and the focus goes to it
    // when the source was the body of the focus.
    private void Follow(Guid source, Guid made)
    {
        var focused = Focus == source;
        Selection = made;
        if (focused)
            Focus = made;
    }

    // The name of the face under a hit, from GetFaceAt (ADR-0053 item 1), or null. ADR-0228 item 4: the arm of "Joint" reads it.
    public DatumReference? FaceAt(PickHit hit)
        => session.Query<FaceInfo>(new GetFaceAtQuery
        {
            BodyId = hit.Id,
            X = hit.Point.X,
            Y = hit.Point.Y,
            Z = hit.Point.Z,
            Nx = hit.Normal.X,
            Ny = hit.Normal.Y,
            Nz = hit.Normal.Z,
        }).GetAwaiter().GetResult().Result?.Reference;

    // Row S11.3: the face under a tap of a joint: the plane face, or the part of a sphere, which takes a ball.
    public DatumReference? JointFaceAt(PickHit hit) => FaceAt(hit) ?? BallAt(hit);

    // The part of a sphere whose surface holds the point of the hit and whose radius goes along the normal there. A drawn triangle lies a
    // little inside its sphere, so the nearest sphere wins, at most a tenth of its radius away.
    private DatumReference? BallAt(PickHit hit)
    {
        double Off(FaceConnector face)
        {
            var (x, y, z) = (hit.Point.X - face.Point!.X, hit.Point.Y - face.Point.Y, hit.Point.Z - face.Point.Z);
            var length = Math.Sqrt((x * x) + (y * y) + (z * z));
            return Math.Abs((x * hit.Normal.X) + (y * hit.Normal.Y) + (z * hit.Normal.Z)) >= 0.9 * length ? Math.Abs(length - face.Radius!.Value) / face.Radius.Value : double.PositiveInfinity;
        }

        return Spheres(hit.Id).Select(face => (face.Reference, Off: Off(face))).Where(face => face.Off < 0.1).OrderBy(face => face.Off).Select(face => face.Reference).FirstOrDefault();
    }

    private IEnumerable<FaceConnector> Spheres(Guid body)
        => session.Query<ConnectorsInfo>(new GetConnectorsQuery { BodyId = body }).GetAwaiter().GetResult().Result?.Faces.Where(face => face is { Kind: ConnectorKind.Sphere, Point: not null, Radius: > 0 }) ?? [];

    private bool IsBall(Guid body, DatumReference? face) => face is not null && Spheres(body).Any(ball => ball.Reference == face);

    // Row B6.4: a face that GetFaceAt does not name, because it is curved.
    public bool IsCurved(PickHit hit) => session.Query<FaceInfo>(new GetFaceAtQuery
    {
        BodyId = hit.Id, X = hit.Point.X, Y = hit.Point.Y, Z = hit.Point.Z, Nx = hit.Normal.X, Ny = hit.Normal.Y, Nz = hit.Normal.Z,
    }).GetAwaiter().GetResult().Error?.Message.Contains("is curved", StringComparison.Ordinal) == true;

    // ADR-0049 items 7 and 8: the distance in effect of the extrude whose handle is the body, from
    // GetBodyInfo, or null for another body. A new distance from the pad: the body keeps its
    // handle, so the selection stays. Finding V111 (TASK-0243): this comment stood above FaceAt.
    public double? Distance(Guid body)
        => session.Query<BodyInfo>(new GetBodyInfoQuery { BodyId = body }).GetAwaiter().GetResult().Result?.Distance;

    // ADR-0129 item 3 (finding V177, TASK-0356): the caller can give the identifier of the command, for the text of its step.
    public string? SetDistance(Guid body, double distance, Guid? command = null)
        => Rejection(session.Apply(new SetExtrudeDistanceCommand { CommandId = command ?? Guid.NewGuid(), ExtrudeId = body, Distance = distance }).GetAwaiter().GetResult());

    // ADR-0245 item 7 (phase P12, TASK-0558): the name and the size in effect of the box or the cylinder of the feature, from
    // GetFeatures, or null for another feature.
    public (string Kind, IReadOnlyDictionary<string, double> Values)? Size(Guid feature)
        => session.Query<FeaturesInfo>(new GetFeaturesQuery()).GetAwaiter().GetResult().Result?.Features
            .FirstOrDefault(row => row.FeatureId == feature) is { Kind: PartSizes.Box or PartSizes.Cylinder or PartSizes.Cone or PartSizes.Sphere, Values: { } values } found ? (found.Kind, values) : null;

    // ADR-0245 item 7: the name of the box or the cylinder that made a face, or null. The kind of a feature never changes, so
    // the frame asks GetFeatures one time for each feature.
    public string? PrimitiveKind(Guid feature)
    {
        if (!_primitiveKinds.TryGetValue(feature, out var kind))
            _primitiveKinds[feature] = kind = Size(feature)?.Kind;
        return kind;
    }

    private readonly Dictionary<Guid, string?> _primitiveKinds = [];

    // ADR-0245 item 7: a new size from the pad, with the identifier of the command for the text of its step.
    public string? SetBoxSize(Guid box, double sizeX, double sizeY, double sizeZ, Guid? command = null)
        => SendWithLid(new SetBoxSizeCommand { CommandId = command ?? Guid.NewGuid(), BoxId = box, SizeX = sizeX, SizeY = sizeY, SizeZ = sizeZ });

    // Row B5.3: a lid on a hinge moves with its box, so its joint starts again after the new size. The two are one step of Undo, and Joined
    // gives the step of the size, all its commands and their group.
    public Action<Guid, IReadOnlyList<Guid>, Guid>? Joined { get; set; }

    private string? SendWithLid(SetBoxSizeCommand size)
    {
        var group = Guid.NewGuid();
        if (Followed(size.BoxId, group) is not { Count: > 0 } follow)
            return Rejection(session.Apply(size).GetAwaiter().GetResult());
        Joined?.Invoke(size.CommandId, [size.CommandId, .. follow.Select(command => command.CommandId)], group);
        return SendGroup([size with { GroupId = group }, .. follow]);
    }

    private IReadOnlyList<Command> Followed(Guid box, Guid group) => LidPlan.Read(session, box)?.Follow(group) ?? [];

    public string? SetCylinderSize(Guid cylinder, double radius, double height, Guid? command = null)
        => Rejection(session.Apply(new SetCylinderSizeCommand { CommandId = command ?? Guid.NewGuid(), CylinderId = cylinder, Radius = radius, Height = height }).GetAwaiter().GetResult());

    public string? SetConeSize(Guid cone, double radius, double height, Guid? command = null)
        => Rejection(session.Apply(new SetConeSizeCommand { CommandId = command ?? Guid.NewGuid(), ConeId = cone, Radius = radius, Height = height }).GetAwaiter().GetResult());

    public string? SetSphereSize(Guid sphere, double radius, Guid? command = null)
        => Rejection(session.Apply(new SetSphereSizeCommand { CommandId = command ?? Guid.NewGuid(), SphereId = sphere, Radius = radius }).GetAwaiter().GetResult());

    // ADR-0266 item 3 (phase R29, TASK-0582): the end of a drag of a face: the change of its value, and for a box or a cylinder a
    // PlaceBody of the body by half of the shift, as one group, which is one step of Undo. Only a body that is the primitive, or a
    // chain of Translate and Rotate of it, moves, and not when a tight joint holds it (FaceDrag.Commands). It returns null when the
    // change applied, or the rejection.
    public string? ResizeFace(FaceDrag.Target target, double next, Action<IReadOnlyList<Guid>, Guid?>? expect = null)
    {
        ArgumentNullException.ThrowIfNull(target);
        var (placement, held) = session.Read((document, _) => (
            document.Bodies.FirstOrDefault(body => body.Handle.Id == target.Body)?.Placement ?? BodyPlacement.Identity,
            document.Joints.Any(joint => joint.ChildBodyId == target.Body && joint.State == Design.Contracts.Joints.JointRecord.Tight))).GetAwaiter().GetResult();
        var group = Guid.NewGuid();
        var commands = FaceDrag.Commands(target, next, placement, !held && MovesOf(target.Body, target.Feature), group);
        if (commands is [SetBoxSizeCommand moved, _, ..])
            commands = [.. commands, .. Followed(moved.BoxId, group)];
        expect?.Invoke([.. commands.Select(command => command.CommandId)], commands.Count == 1 ? null : group);
        if (commands is [SetBoxSizeCommand size])
            return SendWithLid(size);
        if (commands.Count == 1)
            return Rejection(session.Apply(commands[0]).GetAwaiter().GetResult());
        var outcome = session.ApplyGroup(commands, null).GetAwaiter().GetResult();
        if (outcome.FailedIndex is null)
            return null;
        return outcome.Results.LastOrDefault() is { } failed ? Rejection(failed) : WindowTexts.Say("body.resize-nothing", target.Field);
    }

    // ADR-0266 item 3: true when the body is the feature, or a chain of Translate and Rotate of it, from GetFeatures.
    public bool MovesOf(Guid body, Guid feature)
    {
        var rows = session.Query<FeaturesInfo>(new GetFeaturesQuery()).GetAwaiter().GetResult().Result?.Features.ToDictionary(row => row.FeatureId) ?? [];
        var id = body;
        for (var step = 0; id != feature; step++)
        {
            if (step > rows.Count || !rows.TryGetValue(id, out var row) || row.Kind is not ("Translate" or "Rotate") || row.Inputs.Count == 0)
                return false;
            id = row.Inputs[0];
        }

        return true;
    }

    // ADR-0246 item 8 (phase P25, TASK-0559): the dependants of a live body, from GetBodyDependants, in the order of the query.
    public IReadOnlyList<DependantEntry> DependantsOf(Guid body)
        => session.Query<BodyDependantsInfo>(new GetBodyDependantsQuery { BodyId = body }).GetAwaiter().GetResult().Result?.Dependants ?? [];

    // ADR-0246 item 9: the joints that a group made; such a joint goes with its group (RemoveGroup).
    public IReadOnlySet<Guid> GroupJoints()
        => session.Read((document, _) => (IReadOnlySet<Guid>)document.Groups.SelectMany(group => group.Joints).ToHashSet()).GetAwaiter().GetResult();

    // ADR-0246 item 8: the joints that "Remove with its joints" removes: each joint of the dependants that no group made.
    public static IReadOnlyList<Guid> JointsOf(IReadOnlyList<DependantEntry> dependants, IReadOnlySet<Guid> groupJoints)
        => [.. dependants.Where(entry => entry.Kind == Dependants.Joint && !groupJoints.Contains(entry.Id)).Select(entry => entry.Id)];

    // ADR-0246 item 8: the removal of the body, or of its joints and the body as one group of commands, which is one step of undo
    // (DocumentSession.ApplyGroup). It returns null when the removal applied, or the rejection.
    // R45 run of 2026-12-17 (TASK-0561): the window gives the commands of the group and the group to the texts of the steps
    // before they apply (expectGroup, StepTexts.ExpectGroup), so the group is one step of Undo in the window too.
    public string? RemoveBody(Guid body, bool withJoints, Action<IReadOnlyList<Guid>, Guid>? expectGroup = null)
    {
        var joints = withJoints ? JointsOf(DependantsOf(body), GroupJoints()) : [];
        if (joints.Count == 0)
            return Rejection(session.Apply(new RemoveBodyCommand { BodyId = body }).GetAwaiter().GetResult());
        var group = Guid.NewGuid();
        var commands = joints.Select(joint => (Command)new RemoveJointCommand { JointId = joint, GroupId = group })
            .Append(new RemoveBodyCommand { BodyId = body, GroupId = group })
            .ToList();
        expectGroup?.Invoke([.. commands.Select(command => command.CommandId)], group);
        return SendGroup(commands) is { } refused ? refused.Length > 0 ? refused : WindowTexts.Say("body.remove-nothing", body) : null;
    }

    // One command of a question of the window (row B1.6), or its rejection.
    public string? Send(Command command) => Rejection(session.Apply(command).GetAwaiter().GetResult());

    // One group of commands, which is one step of undo; null when it applied, or its rejection, which is empty when no command ran.
    public string? SendGroup(IReadOnlyList<Command> commands)
    {
        var outcome = session.ApplyGroup(commands, null).GetAwaiter().GetResult();
        return outcome.FailedIndex is null ? null : outcome.Results.LastOrDefault() is { } failed ? Rejection(failed) : string.Empty;
    }

    // ADR-0246 item 9: the removal of one unresolved dependant by the command of its kind. A datum and a sketch have none.
    public string? RemoveDependant(DependantEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        Command? command = entry.Kind switch
        {
            Dependants.Joint => new RemoveJointCommand { JointId = entry.Id },
            Dependants.Group => new RemoveGroupCommand { BodyGroupId = entry.Id },
            Dependants.Requirement => new RemoveRequirementCommand { RequirementId = entry.Id },
            Dependants.SheetDimension when entry.SheetId is { } sheet => new RemoveSheetDimensionCommand { SheetId = sheet, DimensionId = entry.Id },
            _ => null,
        };
        return command is null
            ? WindowTexts.Say("body.no-remove", entry.Kind, entry.Id)
            : Rejection(session.Apply(command).GetAwaiter().GetResult());
    }

    // ADR-0246 item 9: the rows of the unresolved dependants of the last read. A new read starts off the frame when the count of
    // the log changes, as the read of the marks of the constraints (ConstraintSceneCache); until it ends, the last rows stay.
    public IReadOnlyList<UnresolvedRow> Unresolved(int? logCount)
    {
        if (_unresolvedRead is { IsCompleted: true } done)
        {
            if (done.IsCompletedSuccessfully)
                _unresolved = done.Result;
            _ = done.Exception;
            _unresolvedRead = null;
        }

        if (logCount is { } count && count != _unresolvedAsked && _unresolvedRead is null)
        {
            _unresolvedAsked = count;
            _unresolvedRead = Task.Run(async () =>
            {
                var entries = (await session.Query<BodyDependantsInfo>(new GetBodyDependantsQuery()).ConfigureAwait(false)).Result?.Dependants ?? [];
                if (entries.Count == 0)
                    return (IReadOnlyList<UnresolvedRow>)[];
                var groupJoints = await session.Read((document, _) => (IReadOnlySet<Guid>)document.Groups.SelectMany(group => group.Joints).ToHashSet()).ConfigureAwait(false);
                return DependantTexts.Rows(entries, groupJoints);
            });
        }

        return _unresolved;
    }

    private int? _unresolvedAsked;
    private Task<IReadOnlyList<UnresolvedRow>>? _unresolvedRead;
    private IReadOnlyList<UnresolvedRow> _unresolved = [];

    private static string? Rejection(CommandResult result)
    {
        Report(result);
        return result.Status == CommandStatus.Applied ? null : ReasonTexts.Line(result.Error);
    }

    // A selected body that left the session, for example one that an agent consumed, is no
    // longer selected.
    //
    // Finding V113 of the codebase review of 2026-11-06 (e) (TASK-0252): a rebuild that fails keeps the geometry key and
    // sets a fault, and GetFaces refuses a body with a fault. The kept entry of such a body is gone, so the next entry
    // comes from the query, which clears the face and the edge; until TASK-0252 the kept entry gave them until the body
    // changed again. ADR-0401 item 1: a body that a step made from such a body still has its faces.
    public void Forget(IReadOnlyList<LiveBody> live)
    {
        if (Selection is { } selected && !live.Any(body => body.Id == selected && body.Visible))
            Selection = null;
        if (_kept is { } kept && live.Any(body => body.Id == kept.Body && BodyFaults.Own(body.Fault) is not null))
            _kept = null;
    }

    private static void Report(CommandResult result)
    {
        if (result.Status != CommandStatus.Applied)
            Console.WriteLine($"[WARN] The command {result.CommandName} was not applied: {result.Error?.Code} {result.Error?.Message}");
    }
}
