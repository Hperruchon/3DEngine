using Engine.Contracts;
using Engine.Contracts.Geometry;
using Engine.Contracts.Handlers;
using Engine.Contracts.Schema;
using Engine.Core.Persistence;
using Engine.Kernel;

namespace Engine.Core.Commands;

// ADR-0198 (phase K23, TASK-0496): the hole command. The handler reads the plane of the face in the owned kernel, builds a
// tool of 64 plane facets on the axis of the hole (HoleTool), and subtracts it from the body in the backend and in the
// kernel. The tool is not a body of the Document. The handler needs IExtrudeOps and IBooleanOps, which exist, so
// Engine.Contracts does not change.
public sealed class HoleCommandHandler : ICommandHandler, ICommandEncoder
{
    public string CommandName => "Hole";
    public int SchemaVersion => 1;

    public IReadOnlyDictionary<string, FieldSchema> Parameters { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid", Required: true),
            ["featureId"] = new("guid", Required: true),
            ["element"] = new("string", Required: true),
            ["itemId"] = new("guid", Required: false),
            ["x"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["y"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["z"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["diameter"] = new("number", Required: true, Unit: UnitKinds.Length),
            ["depth"] = new("number", Required: false, Unit: UnitKinds.Length),
        };

    public IReadOnlyDictionary<string, FieldSchema> Outputs { get; } =
        new Dictionary<string, FieldSchema>
        {
            ["bodyId"] = new("guid"),
        };

    // ADR-0015 item 11: the parameters that Create reads.
    public IReadOnlyDictionary<string, object?> Encode(Command command)
    {
        var typed = (HoleCommand)command;
        return new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["bodyId"] = typed.BodyId,
            ["featureId"] = typed.FeatureId,
            ["element"] = typed.Element,
            ["itemId"] = typed.ItemId,
            ["x"] = typed.X,
            ["y"] = typed.Y,
            ["z"] = typed.Z,
            ["diameter"] = typed.Diameter,
            ["depth"] = typed.Depth,
        };
    }

    // Per ADR-0016.
    public Command Create(CommandInput input) => new HoleCommand
    {
        CommandId = input.CommandId,
        ExpectedDocumentVersion = input.ExpectedDocumentVersion,
        BodyId = (Guid)input.Parameters["bodyId"]!,
        FeatureId = (Guid)input.Parameters["featureId"]!,
        Element = (string)input.Parameters["element"]!,
        ItemId = input.Parameters.GetValueOrDefault("itemId") as Guid?,
        X = (double)input.Parameters["x"]!,
        Y = (double)input.Parameters["y"]!,
        Z = (double)input.Parameters["z"]!,
        Diameter = (double)input.Parameters["diameter"]!,
        Depth = input.Parameters.GetValueOrDefault("depth") as double?,
    };

    public Task<CommandHandlerResult> Handle(
        Command command,
        Document document,
        IGeometryBackend backend,
        CancellationToken ct)
    {
        var hole = (HoleCommand)command;

        // Item 2: the sizes and the point. A depth is optional; a depth that the command gives is a length above zero.
        if (!(double.IsFinite(hole.Diameter) && hole.Diameter > 0)
            || hole.Depth is { } depth && !(double.IsFinite(depth) && depth > 0)
            || !(double.IsFinite(hole.X) && double.IsFinite(hole.Y) && double.IsFinite(hole.Z)))
            return Failure(DiagnosticCodes.GeomInvalidParam, "Hole requires a diameter that is finite and greater than zero, a depth that is absent or finite and greater than zero, and a finite point.");

        // Item 2: the body must be live, a solid of the kernel, and with no fault. These checks come before the capability
        // check, so a bad reference has the same code on each backend.
        var operand = document.Bodies.FirstOrDefault(body => body.Handle.Id == hole.BodyId);
        if (operand is null)
            return Failure(DiagnosticCodes.GeomBodyNotFound, $"No body with id '{hole.BodyId}' exists in the Document.");
        if (operand.Kind == ImportStlCommandHandler.MeshKind)
            return Failure(DiagnosticCodes.MeshUnsupported, $"The body '{operand.Handle.Id}' is a mesh body of an STL file, which takes no part in a cut, as for a Subtract.");
        if (operand.Fault is { } fault)
            return Failure(DiagnosticCodes.GeomBodyFaulted, $"The body '{operand.Handle.Id}' has the fault {fault.Code}, so its solid comes from an earlier state and it takes no hole.");
        var (local, reason) = Features.KernelProjection.OfRecord(document, operand, local: true);
        if (local is null)
            return Failure(DiagnosticCodes.GeomFacesFailed, $"The owned kernel cannot build the body '{operand.Handle.Id}': {reason}");

        // Items 2 and 3: the face, the point on it, and the tool.
        var (shape, code, message) = HoleTool.Of(hole, local, Placements.Of(operand), check: true);
        if (shape is null)
            return Failure(code!, message!);

        var extrude = backend.TryGet<IExtrudeOps>();
        var boolean = backend.TryGet<IBooleanOps>();
        if (extrude is null || boolean is null)
            return Failure(DiagnosticCodes.GeomCapMissing, "Active backend does not implement IExtrudeOps and IBooleanOps; cannot make a hole.");

        // Item 5: the exact result of the owned kernel. A hole that removes the whole body leaves no solid.
        var result = Features.KernelProjection.Boolean(document.DocumentId, hole, local, HoleTool.Kernel(hole.CommandId, shape));
        if (result is null)
            return Failure(DiagnosticCodes.GeomNativeOp, $"The hole removes the whole body '{operand.Handle.Id}', so the owned kernel gives no solid.");

        // Item 5: the tool goes under a key of the step (ADR-0037 item 3), and the result under the handle of the command. The
        // body and the tool are in the frame of the body, so the result keeps the placement of the body.
        var handle = new BodyHandle(hole.CommandId);
        try
        {
            var tool = new BodyHandle(HoleTool.Key(handle.Id));
            extrude.Extrude(tool, HoleTool.Backend(shape));
            boolean.Subtract(handle, new BodyHandle(operand.GeometryKey), tool);
        }
        catch (Exception ex)
        {
            // The inputs and the capabilities are checked above, so a throw here is a fault of the backend.
            return Failure(DiagnosticCodes.GeomNativeOp, $"Geometry backend failed to make the hole: {ex.Message}");
        }

        var (datums, warnings) = GoneFaces(document, operand, handle.Id, result);
        return Task.FromResult(CommandHandlerResult.Success(
            new Outputs(new Dictionary<string, object?> { ["bodyId"] = handle.Id }),
            diagnostics: warnings,
            // Item 5: the result takes the name, the visibility, the placement and the role of the body, as a Subtract takes
            // those of the minuend (ADR-0028 item 5).
            createdBodies: [new BodyRecord(handle, "Solid", operand.Name, operand.Visible, Placement: operand.Placement, Role: operand.Role)],
            consumedBodies: [new BodyHandle(hole.BodyId)],
            changedDatums: datums));
    }

    // Item 5: a datum on a face of the body that the hole removes gets a fault, as after a Subtract (ADR-0059 item 3).
    private static (IReadOnlyList<Engine.Contracts.Sketch.DatumRecord> Datums, IReadOnlyList<Diagnostic> Warnings) GoneFaces(
        Document document, BodyRecord operand, Guid body, KernelSolid result)
    {
        var graph = Sketch.FeatureGraph.Of(document);
        var tags = Features.KernelProjection.Tags(result);
        var changed = new List<Engine.Contracts.Sketch.DatumRecord>();
        var warnings = new List<Diagnostic>();
        foreach (var datum in document.Datums.OrderBy(datum => graph.Order(datum.Id)))
        {
            var end = Features.KernelProjection.End(graph, datum.Reference.FeatureId).End;
            if (datum.Fault is not null || end != operand.Handle.Id || Sketch.FaceGone.Holds(tags, datum.Reference))
                continue;
            var fault = Sketch.FaceGone.Fault(datum, body);
            changed.Add(datum with { Fault = fault });
            warnings.Add(Sketch.FaceGone.Warning(datum, fault));
        }

        return (changed, warnings);
    }

    private static Task<CommandHandlerResult> Failure(string code, string message)
        => Task.FromResult(CommandHandlerResult.Failure(new ErrorDetail(code, message)));
}

// ADR-0198 items 3 and 4: the tool of a hole, from the solid of the body in its own frame. The command, the replay, the walk of
// the kernel and the rebuild call the same function, so each one gives the same tool. Each step on doubles uses + - * / and
// Math.Sqrt only, and each step on rationals is exact (CLAUDE.md, determinism rules 1 to 4).
internal static class HoleTool
{
    // Item 3: the largest distance of the point from the plane of the face, in millimetres, for the command only.
    public const double Tolerance = 1e-6;

    // The frame of the tool in the frame of the body: Top is the centre of the end outside the body, W the unit direction into
    // the body, U and V the axes of the circle, with (U, V, W) right-handed.
    public sealed record Shape(
        (double X, double Y, double Z) Top,
        (double X, double Y, double Z) U,
        (double X, double Y, double Z) V,
        (double X, double Y, double Z) W,
        double Radius,
        double Height);

    // A fixed random guid that names the step of the tool in the backend.
    private static readonly Guid ToolStep = new("9d2e7a41-6c3b-4f58-b0e7-15a8c4d93f26");

    // The key of the solid of the tool, for the step whose result has the key result.
    public static Guid Key(Guid result) => GeometryKeys.Derive(result, ToolStep);

    // Items 2 and 3: the shape of the tool, or the code and the message of the refusal. The point is in the Document, so it
    // goes into the frame of the body by the inverse of the placement of the body at the step. With check, the point must be
    // on the face: at most Tolerance from its plane, and in one of its pieces after the projection on the plane. A rebuild
    // has no check, so the hole follows a face that moves (item 6).
    public static (Shape? Shape, string? Code, string? Message) Of(HoleCommand hole, KernelSolid local, BodyPlacement placement, bool check)
    {
        ArgumentNullException.ThrowIfNull(hole);
        ArgumentNullException.ThrowIfNull(local);
        var tag = new FaceTag(hole.FeatureId, hole.Element, hole.ItemId);
        var pieces = local.Polygons.Where(polygon => polygon.Tag == tag).ToList();
        if (pieces.Count == 0)
            return (null, DiagnosticCodes.HoleFaceNotFound, $"The body '{hole.BodyId}' has no face '{tag}'.");
        var plane = pieces[0].Plane;
        if (pieces.Any(piece => piece.Plane != plane))
            return (null, DiagnosticCodes.HoleFaceCurved, $"The face '{tag}' of the body '{hole.BodyId}' is not one plane, and a hole starts on a plane face.");

        // The point in the frame of the body, read exactly, and its exact projection on the plane n · p = d.
        var (qx, qy, qz) = Placements.Moves(placement) ? Placements.Apply(Placements.Inverse(placement), hole.X, hole.Y, hole.Z) : (hole.X, hole.Y, hole.Z);
        var point = Vector3R.FromDoubles(qx, qy, qz);
        var n = plane.Normal;
        var off = n.Dot(point) - plane.Offset;
        var on = point - (n * (off / n.Dot(n)));
        if (check)
        {
            // The square of the distance is off² / (n · n), so the test needs no root.
            var tolerance = Rational.FromDouble(Tolerance);
            if (off * off > tolerance * tolerance * n.Dot(n))
                return (null, DiagnosticCodes.HolePointOffFace, $"The point ({hole.X}, {hole.Y}, {hole.Z}) is not on the plane of the face '{tag}' of the body '{hole.BodyId}'.");
            if (!pieces.Any(piece => Inside(piece, on)))
                return (null, DiagnosticCodes.HolePointOffFace, $"The point ({hole.X}, {hole.Y}, {hole.Z}) is on the plane of the face '{tag}' of the body '{hole.BodyId}', but not in the face.");
        }

        // Item 3: the outward unit normal of the face, as GetConnectors gives it, and two unit axes across it. U starts from the
        // axis of the Document with the smallest part of the normal, the first one of a tie.
        var normal = Queries.GetConnectorsQueryHandler.Unit(n);
        var (nx, ny, nz) = (normal.X, normal.Y, normal.Z);
        var (ax, ay, az) = Math.Abs(nx) <= Math.Abs(ny) && Math.Abs(nx) <= Math.Abs(nz) ? (1.0, 0.0, 0.0) : Math.Abs(ny) <= Math.Abs(nz) ? (0.0, 1.0, 0.0) : (0.0, 0.0, 1.0);
        var along = (ax * nx) + (ay * ny) + (az * nz);
        var (ux, uy, uz) = (ax - (along * nx), ay - (along * ny), az - (along * nz));
        var length = Math.Sqrt((ux * ux) + (uy * uy) + (uz * uz));
        (ux, uy, uz) = (ux / length, uy / length, uz / length);
        var (wx, wy, wz) = (-nx, -ny, -nz);
        var (vx, vy, vz) = ((wy * uz) - (wz * uy), (wz * ux) - (wx * uz), (wx * uy) - (wy * ux));

        // Item 3: the tool starts a margin of one eighth of the diameter outside the face, so its end is not on the plane of
        // the face. A blind hole goes to the depth below the face; a through hole goes a margin past the vertex of the body
        // that is farthest below the face.
        var (px, py, pz) = on.ToDoubles();
        var margin = hole.Diameter / 8;
        double inside;
        if (hole.Depth is { } depth)
        {
            inside = depth;
        }
        else
        {
            var deepest = 0.0;
            foreach (var vertex in local.Polygons.SelectMany(polygon => polygon.Vertices))
            {
                var (x, y, z) = vertex.ToDoubles();
                deepest = Math.Max(deepest, ((px - x) * nx) + ((py - y) * ny) + ((pz - z) * nz));
            }

            if (!(deepest > 0))
                return (null, DiagnosticCodes.HoleFaceNotFound, $"The body '{hole.BodyId}' has no volume below the face '{tag}'.");
            inside = deepest + margin;
        }

        var top = (px + (margin * nx), py + (margin * ny), pz + (margin * nz));
        return (new Shape(top, (ux, uy, uz), (vx, vy, vz), (wx, wy, wz), hole.Diameter / 2, margin + inside), null, null);
    }

    // Item 4: the tool in the owned kernel: the cylinder of ADR-0076 with the circle of 64 vertices, turned onto (U, V, W) and
    // moved to its centre, with the faces wall, bottom and top of the hole.
    public static KernelSolid Kernel(Guid hole, Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        var circle = CreateCylinderCommandHandler.Circle(shape.Radius).Select(p => (Rational.FromDouble(p.X), Rational.FromDouble(p.Y))).ToList();
        var half = shape.Height / 2;
        var (centreX, centreY, centreZ) = (shape.Top.X + (shape.W.X * half), shape.Top.Y + (shape.W.Y * half), shape.Top.Z + (shape.W.Z * half));
        return KernelSolid.Cylinder(hole, circle, Rational.FromDouble(shape.Height))
            .Rotate(Vector3R.FromDoubles(shape.U.X, shape.U.Y, shape.U.Z), Vector3R.FromDoubles(shape.V.X, shape.V.Y, shape.V.Z), Vector3R.FromDoubles(shape.W.X, shape.W.Y, shape.W.Z))
            .Translate(Vector3R.FromDoubles(centreX, centreY, centreZ))
            .Retagged(tag => tag.Element switch
            {
                "side" => tag with { Element = Wall },
                "+z" => tag with { Element = Bottom },
                _ => tag with { Element = "top" },
            });
    }

    // Item 4: the names of the faces that a hole gives to the body.
    public const string Wall = "wall";
    public const string Bottom = "bottom";

    // Item 4: the curve of the wall in the frame of the body, from the base at the top of the tool along its height, as the
    // walk of the kernel builds the tool.
    public static Drawing.SideCurve Curve(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        var half = shape.Height / 2;
        var centre = Vector3R.FromDoubles(shape.Top.X + (shape.W.X * half), shape.Top.Y + (shape.W.Y * half), shape.Top.Z + (shape.W.Z * half));
        var w = Vector3R.FromDoubles(shape.W.X, shape.W.Y, shape.W.Z);
        var height = Rational.FromDouble(shape.Height);
        return new Drawing.SideCurve(Drawing.SideCurveKind.Cylinder, centre - (w * (height / (Rational)2)), w * height, Rational.FromDouble(shape.Radius));
    }

    // Item 4: the tool in the backend, the same prism from the top along W.
    public static ExtrudeParameters Backend(Shape shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        return new ExtrudeParameters(CreateCylinderCommandHandler.Circle(shape.Radius), shape.Height, shape.Top, shape.U, shape.V, shape.W);
    }

    // True when the point p of the plane of the convex piece is in it or on its border.
    private static bool Inside(KernelPolygon piece, Vector3R p)
    {
        var (positive, negative) = (false, false);
        var vertices = piece.Vertices;
        for (var i = 0; i < vertices.Count; i++)
        {
            var side = (vertices[(i + 1) % vertices.Count] - vertices[i]).Cross(p - vertices[i]).Dot(piece.Plane.Normal).Sign;
            positive |= side > 0;
            negative |= side < 0;
            if (positive && negative)
                return false;
        }

        return true;
    }
}
