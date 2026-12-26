using System.Buffers.Binary;
using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Kernel;

namespace Design.Core.Export;

// ADR-0048 (phase P8g, TASK-0157): the live bodies of a Document as one binary STL file. An STL file is
// presentation, as a tessellation is: it never enters a command, an event, the Document or the log
// (CLAUDE.md, determinism rule 6). The coordinates are in the length unit of the Document, the millimetre.
public static class StlExport
{
    // The 80 bytes of the header, padded with spaces.
    public const string Header = "3DEngine STL export, binary, millimetres";

    // Finding E121 of the codebase review of 2026-11-01 (TASK-0160): the file is one array of 84 + 50 bytes for each
    // triangle, so it holds at most this count. Up to TASK-0160 a larger count threw OverflowException.
    public static readonly int MaximumTriangles = (int)((Array.MaxLength - 84L) / 50);

    // The file of each live body in the order of its handle, or the error of a backend with no tessellation.
    public static (byte[]? Content, ErrorDetail? Error) Write(IDocumentView view, IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(view);
        // ADR-0279 item 5 (TASK-0619): a view of a read of the session, or a Document.
        var document = SectionView.Live(view);
        ArgumentNullException.ThrowIfNull(backend);
        if (backend.TryGet<ITessellationOps>() is not { } ops)
            return (null, new ErrorDetail(DiagnosticCodes.GeomCapMissing, "The backend does not implement ITessellationOps, so it gives no triangles for an STL file."));

        if (LogOrder.Bodies(document).Select(BodyFault).FirstOrDefault(error => error is not null) is { } faulted)
            return (null, faulted);

        List<(Guid Body, Tessellation Mesh)> meshes;
        try
        {
            meshes = document.Bodies
                .OrderBy(body => body.Handle.Id)
                // ADR-0191 item 7 (phase P11.0, TASK-0474): the triangles in the Document, with the placement of the body.
                .Select(body => (body.Handle.Id, Placements.Tessellate(ops, body)))
                .ToList();
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, new ErrorDetail(DiagnosticCodes.GeomNativeOp, $"The backend gave no triangles of a body: {ex.Message}"));
        }
        return Bytes(meshes);
    }

    // ADR-0197 items 3 and 4 (phase P14, TASK-0494): one part to print of the print export: the body, the name of its file, and
    // its bytes or the reason that the export refused it.
    public sealed record PrintPart(Guid BodyId, string File, byte[]? Content, int Triangles, ErrorDetail? Error);

    // ADR-0197 item 3: the file of one live body with the role print, after the check of its mesh (item 4).
    public static (byte[]? Content, int Triangles, ErrorDetail? Error) Part(IDocumentView view, IGeometryBackend backend, Guid bodyId)
    {
        ArgumentNullException.ThrowIfNull(view);
        // ADR-0279 item 5 (TASK-0619): a view of a read of the session, or a Document.
        var document = SectionView.Live(view);
        ArgumentNullException.ThrowIfNull(backend);
        if (document.Bodies.FirstOrDefault(body => body.Handle.Id == bodyId) is not { } record)
            return (null, 0, new ErrorDetail(DiagnosticCodes.GeomBodyNotFound, $"No live body with id '{bodyId}' exists in the Document."));
        if (record.RoleOrPrint != BodyRecord.Print)
            return (null, 0, new ErrorDetail(DiagnosticCodes.ExportNotPrint, $"The body '{bodyId}' has the role {record.RoleOrPrint}, and the print export writes a body with the role print only (ADR-0197 item 3)."));
        if (BodyFault(record) is { } faulted)
            return (null, 0, faulted);
        if (backend.TryGet<ITessellationOps>() is not { } ops)
            return (null, 0, new ErrorDetail(DiagnosticCodes.GeomCapMissing, "The backend does not implement ITessellationOps, so it gives no triangles for an STL file."));

        Tessellation mesh;
        try
        {
            mesh = Placements.Tessellate(ops, record);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return (null, 0, new ErrorDetail(DiagnosticCodes.GeomNativeOp, $"The backend gave no triangles of the body '{bodyId}': {ex.Message}"));
        }

        if (MeshFault(bodyId, mesh) is { } fault)
            return (null, 0, fault);
        var (content, error) = Bytes([(bodyId, mesh)]);
        return (content, content is null ? 0 : (content.Length - 84) / 50, error);
    }

    // ADR-0197 items 3 to 5: the file of each live body with the role print, in the order of the log. A part that fails gives its
    // reason, and the other parts keep their files (the answer Q4 A).
    public static IReadOnlyList<PrintPart> Print(IDocumentView view, IGeometryBackend backend)
    {
        ArgumentNullException.ThrowIfNull(view);
        // ADR-0279 item 5 (TASK-0619): a view of a read of the session, or a Document.
        var document = SectionView.Live(view);
        var parts = LogOrder.Bodies(document).Where(body => body.RoleOrPrint == BodyRecord.Print).ToList();
        // Finding E260 of the third codebase review of 2026-11-28 (TASK-0498): a name that is the identifier of a part is not
        // unique, because the file of a part with no plain name has the name of its identifier.
        var identifiers = parts.Select(body => body.Handle.Id.ToString("D"));
        var names = parts.Select(body => FileName(body.Name)).OfType<string>().Concat(identifiers)
            .GroupBy(name => name, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.Count() == 1).Select(group => group.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return [.. parts.Select(body =>
        {
            var file = (FileName(body.Name) is { } name && names.Contains(name) ? name : body.Handle.Id.ToString("D")) + ".stl";
            var (content, triangles, error) = Part(document, backend, body.Handle.Id);
            return new PrintPart(body.Handle.Id, file, content, triangles, error);
        })];
    }

    // ADR-0401 item 3 (P0.501, TASK-0807): a body with a fault keeps the triangles of an earlier state, so no file takes them.
    private static ErrorDetail? BodyFault(BodyRecord body)
        => body.Fault is { } fault
            ? new ErrorDetail(DiagnosticCodes.GeomBodyFaulted, $"The body '{body.Handle.Id}' has the fault {fault.Code}, so its triangles come from an earlier state and no file takes them.")
            : null;

    // ADR-0197 item 5: the name of a body as the name of a file, or null. The name has only letters and digits of ASCII, spaces,
    // dashes, underscores and dots, starts with a letter or a digit, and does not end with a dot or a space, so the file has the
    // same name on each platform. E260 (TASK-0498): a name whose part before the first dot is a reserved name of Windows, as CON
    // or COM1, with no regard to case, is not a file name, because Windows can take that file as a device.
    internal static string? FileName(string? name)
    {
        if (string.IsNullOrEmpty(name) || name.Length > 100 || !char.IsAsciiLetterOrDigit(name[0]) || name[^1] is '.' or ' ')
            return null;
        if (Reserved.Contains(name.Split('.')[0].TrimEnd(' ')))
            return null;
        return name.All(c => char.IsAsciiLetterOrDigit(c) || c is ' ' or '-' or '_' or '.') ? name : null;
    }

    internal static readonly HashSet<string> Reserved = new(
        new[] { "CON", "PRN", "AUX", "NUL" }.Concat(Enumerable.Range(0, 10).SelectMany(digit => new[] { $"COM{digit}", $"LPT{digit}" })),
        StringComparer.OrdinalIgnoreCase);

    // ADR-0197 item 4: the check of the mesh of a part, on the coordinates that the file holds, the floats of each vertex. A
    // triangle with two equal vertices or with an exact area of zero is degenerate. The mesh is closed and oriented when each
    // directed edge of a triangle is in no other triangle, and its reverse is in one triangle.
    internal static ErrorDetail? MeshFault(Guid body, Tessellation mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        (float X, float Y, float Z) Key(uint index)
            => ((float)mesh.Positions[index * 3], (float)mesh.Positions[(index * 3) + 1], (float)mesh.Positions[(index * 3) + 2]);
        static Vector3R Exact((float X, float Y, float Z) p) => Vector3R.FromDoubles(p.X, p.Y, p.Z);
        static bool Finite((float X, float Y, float Z) p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);

        var edges = new Dictionary<((float, float, float) From, (float, float, float) To), int>();
        var count = mesh.Indices.Length / 3;
        for (var t = 0; t < count; t++)
        {
            var (a, b, c) = (Key(mesh.Indices[3 * t]), Key(mesh.Indices[(3 * t) + 1]), Key(mesh.Indices[(3 * t) + 2]));

            // Finding E256 of the third codebase review of 2026-11-28 (TASK-0498): a coordinate that a float does not hold is
            // refused as the whole export refuses it (E121), before its conversion to a rational number throws.
            if (!Finite(a) || !Finite(b) || !Finite(c))
                return new ErrorDetail(DiagnosticCodes.ExportRange, $"The triangle {t} of the body '{body}' has a vertex that a float of an STL file does not hold; each coordinate must be finite and at most {float.MaxValue} mm in magnitude.");
            var (ea, eb, ec) = (Exact(a), Exact(b), Exact(c));
            if (a == b || b == c || c == a || (eb - ea).Cross(ec - ea).IsZero)
                return new ErrorDetail(DiagnosticCodes.ExportMeshDegenerate, $"The triangle {t} of the body '{body}' has no area in the floats of the STL file, so the print export does not write it (ADR-0197 item 4).");
            foreach (var edge in new[] { (a, b), (b, c), (c, a) })
                edges[edge] = edges.GetValueOrDefault(edge) + 1;
        }

        var open = count == 0 ? 1 : edges.Count(edge => edge.Value != 1 || edges.GetValueOrDefault((edge.Key.To, edge.Key.From)) != 1);
        return open == 0
            ? null
            : new ErrorDetail(DiagnosticCodes.ExportMeshOpen, $"The mesh of the body '{body}' is not closed and oriented: {open} directed edges of its {count} triangles are not in exactly one triangle with their reverse in one other, so the print export does not write it (ADR-0197 item 4).");
    }

    // The bytes of one STL file of the meshes, in their order.
    internal static (byte[]? Content, ErrorDetail? Error) Bytes(List<(Guid Body, Tessellation Mesh)> meshes)
    {
        var count = meshes.Sum(item => (long)(item.Mesh.Indices.Length / 3));
        if (count > MaximumTriangles)
            return (null, new ErrorDetail(DiagnosticCodes.ExportTooLarge, $"The live bodies have {count} triangles, and one STL file of the export holds at most {MaximumTriangles}."));

        var triangles = (int)count;
        var content = new byte[84 + (50 * triangles)];
        var header = Encoding.ASCII.GetBytes(Header.PadRight(80));
        header.CopyTo(content, 0);
        BinaryPrimitives.WriteUInt32LittleEndian(content.AsSpan(80), (uint)triangles);
        var at = 84;
        foreach (var (body, mesh) in meshes)
        {
            for (var t = 0; t + 2 < mesh.Indices.Length; t += 3)
            {
                var (a, b, c) = (Vertex(mesh, mesh.Indices[t]), Vertex(mesh, mesh.Indices[t + 1]), Vertex(mesh, mesh.Indices[t + 2]));
                var normal = Normal(a, b, c);

                // E121: a float of the file holds at most about 3.4e38, and ADR-0048 item 1 gives a unit normal. A
                // vertex out of that range, or a normal that is not finite, is refused, and no file is written.
                if (!IsFloat(a) || !IsFloat(b) || !IsFloat(c) || !IsFloat(normal))
                    return (null, new ErrorDetail(DiagnosticCodes.ExportRange, $"A triangle of the body '{body}' has a vertex or a normal that a float of an STL file does not hold; each coordinate must be finite and at most {float.MaxValue} mm in magnitude."));

                var span = content.AsSpan(at, 50);
                Floats(span, normal);
                Floats(span[12..], a);
                Floats(span[24..], b);
                Floats(span[36..], c);
                at += 50;
            }
        }

        return (content, null);
    }

    private static (double X, double Y, double Z) Vertex(Tessellation mesh, uint index)
        => (mesh.Positions[index * 3], mesh.Positions[(index * 3) + 1], mesh.Positions[(index * 3) + 2]);

    // The unit normal of the triangle by the right-hand rule, as the tessellation winds it counter-clockwise
    // from outside (ADR-0018 item 9); zero for a triangle with no area.
    private static (double X, double Y, double Z) Normal((double X, double Y, double Z) a, (double X, double Y, double Z) b, (double X, double Y, double Z) c)
    {
        var (ux, uy, uz) = (b.X - a.X, b.Y - a.Y, b.Z - a.Z);
        var (vx, vy, vz) = (c.X - a.X, c.Y - a.Y, c.Z - a.Z);
        var (nx, ny, nz) = ((uy * vz) - (uz * vy), (uz * vx) - (ux * vz), (ux * vy) - (uy * vx));
        var length = Math.Sqrt((nx * nx) + (ny * ny) + (nz * nz));
        return length > 0 ? (nx / length, ny / length, nz / length) : (0, 0, 0);
    }

    private static bool IsFloat((double X, double Y, double Z) value)
        => float.IsFinite((float)value.X) && float.IsFinite((float)value.Y) && float.IsFinite((float)value.Z);

    private static void Floats(Span<byte> span, (double X, double Y, double Z) value)
    {
        BinaryPrimitives.WriteSingleLittleEndian(span, (float)value.X);
        BinaryPrimitives.WriteSingleLittleEndian(span[4..], (float)value.Y);
        BinaryPrimitives.WriteSingleLittleEndian(span[8..], (float)value.Z);
    }
}
