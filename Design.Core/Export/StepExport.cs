using System.Globalization;
using System.Text;
using Design.Contracts;
using Design.Core.Commands;
using Design.Core.Drawing;
using Design.Core.Features;
using Design.Kernel;

namespace Design.Core.Export;

// ADR-0070 (phase K6a, TASK-0200): the live bodies of a Document as one STEP file of AP214, from the B-Rep of the owned
// kernel (ADR-0058). Each face is a PLANE with its loops, each edge is a LINE between two VERTEX_POINT, and each closed
// shell is a MANIFOLD_SOLID_BREP, or a BREP_WITH_VOIDS with the voids inside it (phase K6b, TASK-0201). A STEP file is presentation, as an STL file is: it never enters a command, an event,
// the Document or the log. The text is the same bytes on each platform: an exact vertex leaves the kernel with one
// rounding to the nearest double, a direction uses + - * / and sqrt only, and each number has the shortest form that
// reads back to the same double, in the invariant culture (CLAUDE.md, determinism rules 1 and 6).
public static class StepExport
{
    // Item 1: the schema of the file, AP214 (ISO 10303-214), and the text of FILE_DESCRIPTION.
    public const string Schema = "AUTOMOTIVE_DESIGN { 1 0 10303 214 1 1 1 1 }";

    public const string Description = "3DEngine STEP export, planar faces, millimetres";

    // ADR-0270 item 4 (phase K6e, TASK-0587): the text of FILE_DESCRIPTION of a file with at least one cylindrical face. A file
    // with none keeps Description, so its bytes do not change.
    public const string CylindricalDescription = "3DEngine STEP export, planar and cylindrical faces, millimetres";

    // Item 2: the file of each live body in the order of its handle, or E-EXPORT-BODY-FAILED for the first body that the
    // owned kernel does not give as closed planar shells.
    public static (byte[]? Content, ErrorDetail? Error) Write(IDocumentView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        // ADR-0279 item 5 (TASK-0619): a view of a read of the session, or a Document.
        var document = SectionView.Live(view);
        return Write(document, document.Bodies.OrderBy(body => body.Handle.Id));
    }

    // ADR-0817 item 2 (row B7.6, TASK-1647): the file of some bodies, for the file of each part to make.
    internal static (byte[]? Content, ErrorDetail? Error) Write(Document document, IEnumerable<BodyRecord> bodies)
    {
        var solids = new List<(Guid Body, string? Name, Brep Brep)>();
        var curves = new Dictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>>();
        var colours = new Dictionary<Guid, string>();
        foreach (var record in bodies)
        {
            // ADR-0083 item 4 (TASK-0258): a mesh body is exported as STL only.
            if (!record.HasExactSolid())
                return (null, new ErrorDetail(DiagnosticCodes.MeshUnsupported,
                    $"The body '{record.Handle.Id}' is {record.MeshName()}, which the STEP export does not write; export it as STL (ADR-0083 item 4)."));
            var (solid, reason) = KernelProjection.OfRecord(document, record);
            if (solid is null)
                return Refused(record.Handle.Id, reason!);
            Brep brep;
            try
            {
                brep = Brep.Of(solid);
            }
            catch (InvalidOperationException ex)
            {
                return Refused(record.Handle.Id, ex.Message);
            }

            // ADR-0269 item 1 (phase K6d, TASK-0586): the solid has the name of its body. ADR-0270 item 1 (phase K6e, TASK-0587):
            // the curves of its design give its rings.
            solids.Add((record.Handle.Id, record.Name, brep));
            curves[record.Handle.Id] = KernelProjection.Curves(document, record.Handle.Id);
            // ADR-0898 (row B18.5): the saved colour, own or of the source. The colour of a material and of a view is not in the file.
            if (LookResults.Of(document, record).Look?.Colour is { } colour)
                colours[record.Handle.Id] = colour;
        }

        return Write(solids, curves, colours);
    }

    // ADR-0898: true when a body has a texture, which the file does not hold.
    public static bool LeavesTexture(IDocumentView view)
    {
        var document = SectionView.Live(view);
        return document.Bodies.Any(body => LookResults.Of(document, body).Look?.Texture is not null);
    }

    // Items 1 to 3: the file of B-Reps of the kernel, each one under the identifier of its body.
    public static (byte[]? Content, ErrorDetail? Error) Write(IReadOnlyList<(Guid Body, Brep Brep)> solids)
    {
        ArgumentNullException.ThrowIfNull(solids);
        return Write([.. solids.Select(solid => (solid.Body, (string?)null, solid.Brep))]);
    }

    // ADR-0269 item 1 (phase K6d, TASK-0586): the file of B-Reps of the kernel, each one under the name of its body, or under the
    // identifier of its body for a body with no name.
    public static (byte[]? Content, ErrorDetail? Error) Write(IReadOnlyList<(Guid Body, string? Name, Brep Brep)> solids)
        => Write(solids, new Dictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>>());

    // ADR-0270 item 1: the file with the curves of the design of each body, so a ring of a cylinder is one cylindrical face.
    internal static (byte[]? Content, ErrorDetail? Error) Write(IReadOnlyList<(Guid Body, string? Name, Brep Brep)> solids, IReadOnlyDictionary<Guid, IReadOnlyDictionary<FaceTag, SideCurve>> curves, IReadOnlyDictionary<Guid, string>? colours = null)
    {
        ArgumentNullException.ThrowIfNull(solids);
        ArgumentNullException.ThrowIfNull(curves);
        var planned = new List<(Guid Body, string? Name, Brep Brep, IReadOnlyList<Solid> Solids)>();
        foreach (var (body, name, brep) in solids)
        {
            var (plan, reason, joined) = Plan(brep);
            if (plan is null)
                return Refused(body, reason!);
            planned.Add((body, name, joined, plan));
        }

        var file = new Writer();

        // The context of the product and of the representation: the millimetre, the radian, the steradian, and one global
        // uncertainty of length (docs/limits.md, "The geometry": one global length value).
        var application = file.Add("APPLICATION_CONTEXT('automotive design')");
        file.Add($"APPLICATION_PROTOCOL_DEFINITION('international standard','automotive_design',2000,{Ref(application)})");
        var productContext = file.Add($"PRODUCT_CONTEXT('',{Ref(application)},'mechanical')");
        var definitionContext = file.Add($"PRODUCT_DEFINITION_CONTEXT('part definition',{Ref(application)},'design')");
        var product = file.Add($"PRODUCT('document','document','',({Ref(productContext)}))");
        file.Add($"PRODUCT_RELATED_PRODUCT_CATEGORY('part',$,({Ref(product)}))");
        var formation = file.Add($"PRODUCT_DEFINITION_FORMATION('','',{Ref(product)})");
        var definition = file.Add($"PRODUCT_DEFINITION('design','',{Ref(formation)},{Ref(definitionContext)})");
        var shape = file.Add($"PRODUCT_DEFINITION_SHAPE('','',{Ref(definition)})");
        var length = file.Add("(LENGTH_UNIT()NAMED_UNIT(*)SI_UNIT(.MILLI.,.METRE.))");
        var angle = file.Add("(NAMED_UNIT(*)PLANE_ANGLE_UNIT()SI_UNIT($,.RADIAN.))");
        var solidAngle = file.Add("(NAMED_UNIT(*)SI_UNIT($,.STERADIAN.)SOLID_ANGLE_UNIT())");
        var uncertainty = file.Add($"UNCERTAINTY_MEASURE_WITH_UNIT(LENGTH_MEASURE(1.E-07),{Ref(length)},'distance_accuracy_value','confusion accuracy')");
        var context = file.Add($"(GEOMETRIC_REPRESENTATION_CONTEXT(3)GLOBAL_UNCERTAINTY_ASSIGNED_CONTEXT(({Ref(uncertainty)}))GLOBAL_UNIT_ASSIGNED_CONTEXT(({Ref(length)},{Ref(angle)},{Ref(solidAngle)}))REPRESENTATION_CONTEXT('',''))");
        var origin = file.Add("CARTESIAN_POINT('',(0.,0.,0.))");
        var z = file.Add("DIRECTION('',(0.,0.,1.))");
        var x = file.Add("DIRECTION('',(1.,0.,0.))");
        var placement = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(origin)},{Ref(z)},{Ref(x)})");

        var items = new List<int> { placement };
        var coloured = new List<(int Solid, string Colour)>();
        foreach (var (body, name, brep, plan) in planned)
        {
            var solidsOfBody = Body(file, body, name, brep, plan, curves.TryGetValue(body, out var bodyCurves) ? bodyCurves : new Dictionary<FaceTag, SideCurve>());
            items.AddRange(solidsOfBody);
            if (colours is not null && colours.TryGetValue(body, out var colour))
                coloured.AddRange(solidsOfBody.Select(solid => (solid, colour)));
        }

        var representation = file.Add($"ADVANCED_BREP_SHAPE_REPRESENTATION('',({string.Join(',', items.Select(Ref))}),{Ref(context)})");
        file.Add($"SHAPE_DEFINITION_REPRESENTATION({Ref(shape)},{Ref(representation)})");
        Colour(file, coloured, context);

        var text = new StringBuilder()
            .Append("ISO-10303-21;\n")
            .Append("HEADER;\n")
            .Append("FILE_DESCRIPTION(('").Append(file.Data.Contains("CYLINDRICAL_SURFACE(", StringComparison.Ordinal) ? CylindricalDescription : Description).Append("'),'2;1');\n")
            .Append("FILE_NAME('','',(''),(''),'3DEngine','3DEngine','');\n")
            .Append("FILE_SCHEMA(('").Append(Schema).Append("'));\n")
            .Append("ENDSEC;\n")
            .Append("DATA;\n")
            .Append(file.Data)
            .Append("ENDSEC;\n")
            .Append("END-ISO-10303-21;\n")
            .ToString();
        return (Encoding.ASCII.GetBytes(text), null);
    }

    // ADR-0898 item 1: one styled item for each coloured solid, all in one representation. With no colour, nothing is added.
    private static void Colour(Writer file, IReadOnlyList<(int Solid, string Colour)> coloured, int context)
    {
        if (coloured.Count == 0)
            return;
        var styled = new List<int>();
        foreach (var (solid, colour) in coloured)
        {
            var parts = Enumerable.Range(0, 3).Select(i => (int.Parse(colour.AsSpan(1 + (2 * i), 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture) / 255.0).ToString("F9", CultureInfo.InvariantCulture));
            var rgb = file.Add($"COLOUR_RGB('',{string.Join(',', parts)})");
            var fillColour = file.Add($"FILL_AREA_STYLE_COLOUR('',{Ref(rgb)})");
            var fill = file.Add($"FILL_AREA_STYLE('',({Ref(fillColour)}))");
            var area = file.Add($"SURFACE_STYLE_FILL_AREA({Ref(fill)})");
            var side = file.Add($"SURFACE_SIDE_STYLE('',({Ref(area)}))");
            var usage = file.Add($"SURFACE_STYLE_USAGE(.BOTH.,{Ref(side)})");
            var style = file.Add($"PRESENTATION_STYLE_ASSIGNMENT(({Ref(usage)}))");
            styled.Add(file.Add($"STYLED_ITEM('',({Ref(style)}),{Ref(solid)})"));
        }

        file.Add($"MECHANICAL_DESIGN_GEOMETRIC_PRESENTATION_REPRESENTATION('',({string.Join(',', styled.Select(Ref))}),{Ref(context)})");
    }

    // Item 1: a real of ISO 10303-21: the shortest text that reads back to the same double, with a point in the mantissa
    // and the exponent of .NET. The format of .NET Core 3.0 and later is managed code, so the text does not depend on the
    // platform; the invariant culture keeps the point.
    public static string Real(double value)
    {
        if (!double.IsFinite(value))
            throw new ArgumentOutOfRangeException(nameof(value), value, "A real of a STEP file is finite.");
        if (value == 0)
            return "0.";
        var text = value.ToString("R", CultureInfo.InvariantCulture);
        // The format R of a finite double holds no letter other than the exponent, so the first letter is the exponent.
        // A search for a letter keeps the diagnostics scanner free of a constant severity (T137, TASK-0192).
        var e = text.AsSpan().IndexOfAnyInRange('A', 'Z');
        var (mantissa, exponent) = e < 0 ? (text, "") : (text[..e], text[e..]);
        return mantissa.Contains('.', StringComparison.Ordinal) ? mantissa + exponent : mantissa + "." + exponent;
    }

    // ADR-0269 item 2: the text of a string of ISO 10303-21, with no quotes around it. A printable ASCII character stays, an
    // apostrophe and a reverse solidus are doubled, and each run of other characters is one directive \X2\ (four hexadecimal
    // digits for each character of the basic plane) or \X4\ (eight digits for each code point above it), ended by \X0\. So
    // each name gives the same ASCII bytes on each platform.
    public static string Text(string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        var text = new StringBuilder();
        string? open = null;
        foreach (var rune in value.EnumerateRunes())
        {
            var code = rune.Value;
            if (code is >= 0x20 and <= 0x7E)
            {
                if (open is not null)
                {
                    text.Append(@"\X0\");
                    open = null;
                }

                text.Append(code switch { '\'' => "''", '\\' => @"\\", _ => ((char)code).ToString() });
                continue;
            }

            var wide = code > 0xFFFF ? @"\X4\" : @"\X2\";
            if (open != wide)
            {
                if (open is not null)
                    text.Append(@"\X0\");
                text.Append(wide);
                open = wide;
            }

            text.Append(code.ToString(code > 0xFFFF ? "X8" : "X4", CultureInfo.InvariantCulture));
        }

        if (open is not null)
            text.Append(@"\X0\");
        return text.ToString();
    }

    private static (byte[]? Content, ErrorDetail? Error) Refused(Guid body, string reason)
        => (null, new ErrorDetail(DiagnosticCodes.ExportBodyFailed, $"The STEP export does not write the body '{body}': {reason}"));

    // Item 2: one solid of the file: the index of its outer shell, and the indices of the voids inside it.
    private sealed record Solid(int Outer, IReadOnlyList<int> Voids);

    // Sixteen steps of a double at the largest coordinate of the body.
    private const double JoinTolerance = 16.0 / (1L << 52);

    // The directions of the ray of item 2, in their order. Each one has integer parts that no box of the engine shares, so
    // the first ray seldom meets an edge or a vertex; a ray that does goes to the next direction.
    internal static readonly Vector3R[] Rays =
    [
        new(7, 3, 2), new(-5, 11, 3), new(3, -2, 13), new(-11, -7, 5), new(2, 13, -17), new(19, -3, -7), new(-13, 5, -11), new(1, -17, 19),
    ];

    // Items 2 and 3: the solids of a B-Rep that the file can hold, or the reason that it cannot. The B-Rep is closed, each
    // coordinate is finite as a double, each shell has a volume, and each void is inside an outer shell. A shell with a
    // positive volume is an outer shell; a shell with a negative volume is a void, and it belongs to the smallest outer
    // shell that holds its first vertex, so a void inside a solid inside a void belongs to the inner solid.
    private static (IReadOnlyList<Solid>? Solids, string? Reason, Brep Brep) Plan(Brep brep)
    {
        // Finding E145 of the codebase review of 2026-11-06 (TASK-0197): an edge of four faces gave the reason "not closed".
        if (!brep.Valid)
            return (null, brep.Edges.Any(edge => edge.Faces.Count > 2)
                ? "an edge of its B-Rep has more than two faces."
                : "its B-Rep in the owned kernel is not closed.", brep);

        // Finding E146 (TASK-0197): two vertices that differ by less than the precision of a double became one point of
        // the file, so a sliver of the kernel was a solid of zero thickness.
        // ADR-0304 item 10: the cuts of a turned body leave such vertices, so the file joins them when the solid stays the same.
        var points = new HashSet<(double, double, double)>();
        var (file, size) = (brep, 0.0);
        foreach (var vertex in brep.Vertices)
        {
            var (vx, vy, vz) = vertex.ToDoubles();
            if (!double.IsFinite(vx) || !double.IsFinite(vy) || !double.IsFinite(vz))
                return (null, "a vertex has a coordinate that a double does not hold.", brep);
            points.Add((vx, vy, vz));
            size = Math.Max(size, Math.Max(Math.Abs(vx), Math.Max(Math.Abs(vy), Math.Abs(vz))));
        }

        if (points.Count < brep.Vertices.Count)
        {
            if (brep.Joined(size * JoinTolerance) is not { } joined)
                return (null, "two vertices of its B-Rep round to one point of a double, so the file would hold an edge of no length.", brep);
            file = joined;
        }

        // Finding E143 (TASK-0197), Q1 A: a face that holds an edge of other faces inside it touches the solid along that
        // edge, and a reader of ISO 10303-42 refuses such a shell. Each edge has one coedge in each direction there, so
        // the test of Valid does not see it.
        // ADR-0304 item 10: a body with balls has thousands of facets. Rounding keeps the order, so a midpoint whose rounded value is outside
        // the rounded box of a face is outside that face, and it needs no exact test.
        var half = new Rational(1, 2);
        var boxes = brep.Faces.Select(face => Box(face.Loops.SelectMany(loop => loop.Vertices).Select(v => brep.Vertices[v].ToDoubles()))).ToArray();
        foreach (var edge in brep.Edges)
        {
            var (a, b) = (brep.Vertices[edge.From], brep.Vertices[edge.To]);
            var (mx, my, mz) = ((a + b) * half).ToDoubles();
            for (var f = 0; f < brep.Faces.Count; f++)
            {
                var (low, high) = boxes[f];
                if (mx < low.X || mx > high.X || my < low.Y || my > high.Y || mz < low.Z || mz > high.Z)
                    continue;
                var plane = brep.Faces[f].Plane;
                if (edge.Faces.Contains(f) || !(plane.Normal.Dot(a) - plane.Offset).IsZero || !(plane.Normal.Dot(b) - plane.Offset).IsZero)
                    continue;
                if (InFace(brep, brep.Faces[f], (a + b) * half) == true)
                    return (null, "an edge of its B-Rep lies inside a face that does not hold it, so the solid is pinched along that edge.", brep);
            }
        }

        var volumes = brep.Shells.Select(shell => Volume(brep, shell)).ToList();
        if (volumes.Any(volume => volume.IsZero))
            return (null, "a shell of its B-Rep has no volume.", brep);
        var outers = Enumerable.Range(0, brep.Shells.Count).Where(s => volumes[s].Sign > 0).ToList();
        var voids = outers.ToDictionary(s => s, _ => new List<int>());
        foreach (var hollow in Enumerable.Range(0, brep.Shells.Count).Where(s => volumes[s].Sign < 0))
        {
            var point = brep.Vertices[brep.Faces[brep.Shells[hollow][0]].Loops[0].Vertices[0]];
            int? owner = null;
            foreach (var outer in outers)
            {
                switch (Inside(brep, brep.Shells[outer], point))
                {
                    case null:
                        return (null, "no ray of the test of a void passes clear of the edges of a shell.", brep);
                    case true when owner is null || volumes[outer] < volumes[owner.Value]:
                        owner = outer;
                        break;
                }
            }

            if (owner is null)
                return (null, "a void of its B-Rep is inside no outer shell.", brep);
            voids[owner.Value].Add(hollow);
        }

        return ([.. outers.Select(outer => new Solid(outer, voids[outer]))], null, file);
    }

    private static ((double X, double Y, double Z) Low, (double X, double Y, double Z) High) Box(IEnumerable<(double X, double Y, double Z)> points)
    {
        var (low, high) = ((X: double.PositiveInfinity, Y: double.PositiveInfinity, Z: double.PositiveInfinity), (X: double.NegativeInfinity, Y: double.NegativeInfinity, Z: double.NegativeInfinity));
        foreach (var p in points)
        {
            low = (Math.Min(low.X, p.X), Math.Min(low.Y, p.Y), Math.Min(low.Z, p.Z));
            high = (Math.Max(high.X, p.X), Math.Max(high.Y, p.Y), Math.Max(high.Z, p.Z));
        }

        return (low, high);
    }

    // Item 2: true when the point is inside the closed shell, by the parity of the faces that a ray from the point crosses.
    // Each test is exact. A ray that meets an edge or a vertex, or that lies in the plane of a face, goes to the next
    // direction; null when each direction does, or when the point is on a face of the shell.
    internal static bool? Inside(Brep brep, IReadOnlyList<int> shell, Vector3R point)
    {
        foreach (var direction in Rays)
        {
            if (Crossings(brep, shell, point, direction) is { } count)
                return count % 2 == 1;
        }

        return null;
    }

    internal static int? Crossings(Brep brep, IReadOnlyList<int> shell, Vector3R point, Vector3R direction)
    {
        var count = 0;
        foreach (var f in shell)
        {
            var face = brep.Faces[f];
            var along = face.Plane.Normal.Dot(direction);
            var height = face.Plane.Offset - face.Plane.Normal.Dot(point);
            if (along.IsZero)
            {
                if (height.IsZero)
                    return null;
                continue;
            }

            // Finding E152 of the codebase review of 2026-11-06 (b) (TASK-0224): a point on the plane of a face gave t = 0
            // for each direction, so the test of the next direction could not pass. When the point is outside that face,
            // the ray leaves the plane at once and never meets the face; only a point on the face itself has no answer.
            if (height.IsZero)
            {
                if (InFace(brep, face, point) == false)
                    continue;
                return null;
            }

            var t = height / along;
            if (t.Sign < 0)
                continue;
            switch (InFace(brep, face, point + (direction * t)))
            {
                case null:
                    return null;
                case true:
                    count++;
                    break;
            }
        }

        return count;
    }

    // True when a point of the plane of the face is inside the face, false when it is outside, and null when it is on a
    // loop. The axis of the largest part of the normal drops out, and the parity of all the loops gives the holes.
    private static bool? InFace(Brep brep, BrepFace face, Vector3R q)
    {
        static Rational Abs(Rational r) => r.Sign < 0 ? -r : r;
        var n = face.Plane.Normal;
        var drop = Abs(n.X) >= Abs(n.Y) && Abs(n.X) >= Abs(n.Z) ? 0 : Abs(n.Y) >= Abs(n.Z) ? 1 : 2;
        (Rational U, Rational V) P(Vector3R p) => drop switch { 0 => (p.Y, p.Z), 1 => (p.Z, p.X), _ => (p.X, p.Y) };
        var point = P(q);
        var inside = false;
        foreach (var loop in face.Loops)
        {
            for (var i = 0; i < loop.Vertices.Count; i++)
            {
                var (a, b) = (P(brep.Vertices[loop.Vertices[i]]), P(brep.Vertices[loop.Vertices[(i + 1) % loop.Vertices.Count]]));
                var cross = ((b.U - a.U) * (point.V - a.V)) - ((b.V - a.V) * (point.U - a.U));
                if (cross.IsZero
                    && (a.U <= point.U || b.U <= point.U) && (a.U >= point.U || b.U >= point.U)
                    && (a.V <= point.V || b.V <= point.V) && (a.V >= point.V || b.V >= point.V))
                    return null;
                if ((a.V > point.V) == (b.V > point.V))
                    continue;
                var x = a.U + ((b.U - a.U) * (point.V - a.V) / (b.V - a.V));
                if (x > point.U)
                    inside = !inside;
            }
        }

        return inside;
    }

    // The volume of a shell times six, by the divergence theorem: each face gives a point of its plane dot the sum of the
    // cross products of its loops. A hole turns the other way, so its part is negative. An outer shell has a positive
    // volume, because each face turns counter-clockwise seen from outside; a void has a negative one.
    internal static Rational Volume(Brep brep, IReadOnlyList<int> shell)
    {
        var sum = Rational.Zero;
        foreach (var f in shell)
        {
            var face = brep.Faces[f];
            var area = new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero);
            foreach (var loop in face.Loops)
            {
                for (var i = 0; i < loop.Vertices.Count; i++)
                    area += brep.Vertices[loop.Vertices[i]].Cross(brep.Vertices[loop.Vertices[(i + 1) % loop.Vertices.Count]]);
            }
            sum += brep.Vertices[face.Loops[0].Vertices[0]].Dot(area);
        }

        return sum;
    }

    // Item 2: the entities of one body, from the leaves up, so each reference names an earlier instance. The result is the
    // list of its solids, one for each outer shell. ADR-0270 (phase K6e, TASK-0587): each ring of StepRings is one face on a
    // CYLINDRICAL_SURFACE between two CIRCLE edges, and its facets, their edges and the vertices of its boundary are not written;
    // a body with no ring gives the same entities as before K6e.
    private static List<int> Body(Writer file, Guid body, string? label, Brep brep, IReadOnlyList<Solid> solids, IReadOnlyDictionary<FaceTag, SideCurve> curves)
    {
        // Item 2: the faces of a void turn, so that its CLOSED_SHELL points out of the void, and the ORIENTED_CLOSED_SHELL
        // with .F. turns it back, as ISO 10303-42 gives BREP_WITH_VOIDS.
        var turned = solids.SelectMany(solid => solid.Voids).SelectMany(v => brep.Shells[v]).ToHashSet();
        var rings = StepRings.Of(brep, curves, turned);
        var ringOf = new Dictionary<int, int>();
        for (var r = 0; r < rings.Count; r++)
        {
            foreach (var f in rings[r].Faces)
                ringOf[f] = r;
        }

        // ADR-0271 (phase K6f, TASK-0588): each band of StepRings is one face on a CYLINDRICAL_SURFACE between two arcs of a CIRCLE
        // and two lines; the vertices inside its arcs are not written. ADR-0304 item 10: a band can also be the ball of a corner, between three arcs.
        var bands = StepRings.Bands(brep, curves, turned);
        var bandOf = new Dictionary<int, int>();
        for (var b = 0; b < bands.Count; b++)
        {
            foreach (var f in bands[b].Faces)
                bandOf[f] = b;
        }

        var arcEdges = new HashSet<(int, int)>();
        foreach (var run in bands.SelectMany(band => band.Runs).Where(run => run.Arc))
        {
            for (var i = 0; i + 1 < run.Vertices.Count; i++)
                arcEdges.Add(run.Vertices[i] < run.Vertices[i + 1] ? (run.Vertices[i], run.Vertices[i + 1]) : (run.Vertices[i + 1], run.Vertices[i]));
        }

        var gone = rings.SelectMany(ring => ring.Boundaries).SelectMany(loop => loop.Vertices).ToHashSet();
        var movedTo = bands.SelectMany(band => band.Moved).ToDictionary(pair => pair.Key, pair => pair.Value);
        gone.UnionWith(bands.SelectMany(band => band.Runs).Where(run => run.Arc).SelectMany(run => run.Vertices.Skip(1).SkipLast(1)));
        foreach (var ball in bands.Where(band => band.Curve.Kind == SideCurveKind.Sphere))
            gone.UnionWith(ball.Faces.SelectMany(f => brep.Faces[f].Loops[0].Vertices).Except(ball.Runs.Select(run => run.Vertices[0])));
        var points = new Dictionary<int, int>();
        var vertices = new Dictionary<int, int>();
        for (var v = 0; v < brep.Vertices.Count; v++)
        {
            if (gone.Contains(v))
                continue;
            points[v] = file.Add($"CARTESIAN_POINT('',{Triple(movedTo.TryGetValue(v, out var place) ? place : brep.Vertices[v].ToDoubles())})");
        }

        foreach (var (v, point) in points)
            vertices[v] = file.Add($"VERTEX_POINT('',{Ref(point)})");

        var edges = new List<int>();
        var edgeOf = new Dictionary<(int From, int To), int>();
        foreach (var edge in brep.Edges)
        {
            if (edge.Faces.Any(ringOf.ContainsKey) || arcEdges.Contains((edge.From, edge.To))
                || (edge.Faces.Count == 2 && bandOf.TryGetValue(edge.Faces[0], out var b0) && bandOf.TryGetValue(edge.Faces[1], out var b1) && b0 == b1))
                continue;
            var direction = file.Add($"DIRECTION('',{Triple(Unit(brep.Vertices[edge.To] - brep.Vertices[edge.From]))})");
            var vector = file.Add($"VECTOR('',{Ref(direction)},1.)");
            var line = file.Add($"LINE('',{Ref(points[edge.From])},{Ref(vector)})");
            edgeOf[(edge.From, edge.To)] = edges.Count;
            edges.Add(file.Add($"EDGE_CURVE('',{Ref(vertices[edge.From])},{Ref(vertices[edge.To])},{Ref(line)},.T.)"));
        }

        // ADR-0270 item 3: the circle of each boundary loop, with its centre on the axis, its first direction to the first vertex
        // of the loop, and its turn counter-clockwise about the axis. Sense is true when the loop of the other face turns the
        // same way as the circle, so that face uses the edge as it is and the ring uses it the other way.
        var circles = new Dictionary<(int Face, int Loop), (int Edge, bool Sense)>();
        foreach (var ring in rings)
        {
            var axisLength = ring.Curve.Axis.Dot(ring.Curve.Axis);
            var axis = Unit(ring.Curve.Axis);
            var radius = ring.Curve.Radius.ToDouble();
            foreach (var loop in ring.Boundaries)
            {
                var first = brep.Vertices[loop.Vertices[0]];
                var centre = StepRings.Centre(ring.Curve, StepRings.Along(ring.Curve, first, axisLength));
                var reference = Unit(first - centre);
                var (cx, cy, cz) = centre.ToDoubles();
                var onCircle = (cx + (radius * reference.X), cy + (radius * reference.Y), cz + (radius * reference.Z));
                var vertex = file.Add($"VERTEX_POINT('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(onCircle)})"))})");
                var axisDirection = file.Add($"DIRECTION('',{Triple(axis)})");
                var referenceDirection = file.Add($"DIRECTION('',{Triple(reference)})");
                var frame = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple((cx, cy, cz))})"))},{Ref(axisDirection)},{Ref(referenceDirection)})");
                var circle = file.Add($"CIRCLE('',{Ref(frame)},{Real(radius)})");
                var edge = file.Add($"EDGE_CURVE('',{Ref(vertex)},{Ref(vertex)},{Ref(circle)},.T.)");
                var turn = new Vector3R(Rational.Zero, Rational.Zero, Rational.Zero);
                for (var i = 0; i < loop.Vertices.Count; i++)
                    turn += (brep.Vertices[loop.Vertices[i]] - centre).Cross(brep.Vertices[loop.Vertices[(i + 1) % loop.Vertices.Count]] - centre);
                circles[(loop.Face, loop.Loop)] = (edge, turn.Dot(ring.Curve.Axis).Sign > 0);
            }
        }

        // ADR-0271 item 3: the arc of each side of a band, from its first vertex to its last in the turn of the facets, on a circle
        // with its centre on the axis and its first direction to the first vertex. The other face uses it the other way. ADR-0304 item 10: two cylinders that meet in a mitre share
        // one ellipse, and a ball has the arcs of its cylinders. The key is the first two vertices of the arc in the turn of the face that uses it.
        var arcs = new Dictionary<(int, int), (int Edge, string Sense, int Count)>();
        foreach (var band in bands.Where(band => band.Curve.Kind == SideCurveKind.Cylinder))
        {
            var axisLength = band.Curve.Axis.Dot(band.Curve.Axis);
            var axis = Unit(band.Curve.Axis);
            var radius = band.Curve.Radius.ToDouble();
            foreach (var run in band.Runs.Where(run => run.Arc && !arcs.ContainsKey((run.Vertices[0], run.Vertices[1]))))
            {
                if (run.Mitre is { } mitre)
                {
                    var normal = file.Add($"DIRECTION('',{Triple(Unit(mitre.Normal))})");
                    var along = file.Add($"DIRECTION('',{Triple(Unit(mitre.Long))})");
                    var frameOfMitre = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(mitre.Centre.ToDoubles())})"))},{Ref(normal)},{Ref(along)})");
                    var ellipse = file.Add($"ELLIPSE('',{Ref(frameOfMitre)},{Real(radius * Math.Sqrt(2))},{Real(radius)})");
                    Keep(run, ellipse, (brep.Vertices[run.Vertices[0]] - mitre.Centre).Cross(brep.Vertices[run.Vertices[1]] - mitre.Centre).Dot(mitre.Normal).Sign > 0);
                    continue;
                }

                var first = brep.Vertices[run.Vertices[0]];
                var centre = StepRings.Centre(band.Curve, StepRings.Along(band.Curve, first, axisLength));
                var axisDirection = file.Add($"DIRECTION('',{Triple(axis)})");
                var referenceDirection = file.Add($"DIRECTION('',{Triple(band.Moved.TryGetValue(run.Vertices[0], out var place) ? Toward(place, centre) : Unit(first - centre))})");
                var frame = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(centre.ToDoubles())})"))},{Ref(axisDirection)},{Ref(referenceDirection)})");
                var circle = file.Add($"CIRCLE('',{Ref(frame)},{Real(radius)})");
                var counter = (brep.Vertices[run.Vertices[1]] - centre).Cross(brep.Vertices[run.Vertices[0]] - centre).Dot(band.Curve.Axis).Sign < 0;
                Keep(run, circle, counter);
            }
        }

        void Keep(StepRings.Run run, int curve, bool counter)
        {
            var edge = file.Add($"EDGE_CURVE('',{Ref(vertices[run.Vertices[0]])},{Ref(vertices[run.Vertices[^1]])},{Ref(curve)},{(counter ? ".T." : ".F.")})");
            arcs[(run.Vertices[0], run.Vertices[1])] = (edge, ".T.", run.Vertices.Count);
            arcs[(run.Vertices[^1], run.Vertices[^2])] = (edge, ".F.", run.Vertices.Count);
        }

        var faces = new Dictionary<int, int>();
        for (var f = 0; f < brep.Faces.Count; f++)
        {
            var face = brep.Faces[f];
            if (ringOf.TryGetValue(f, out var r))
            {
                if (rings[r].Faces[0] == f)
                    faces[f] = Cylinder(file, brep, rings[r], circles);
                continue;
            }

            if (bandOf.TryGetValue(f, out var bandIndex))
            {
                if (bands[bandIndex].Faces[0] == f)
                    faces[f] = Partial(file, brep, bands[bandIndex], arcs, edges, edgeOf);
                continue;
            }

            var turn = turned.Contains(f);
            var bounds = new List<int>();
            for (var l = 0; l < face.Loops.Count; l++)
            {
                var kept = face.Loops[l];
                var uses = new List<int>();
                if (circles.TryGetValue((f, l), out var circle))
                {
                    uses.Add(file.Add($"ORIENTED_EDGE('',*,*,{Ref(circle.Edge)},{(circle.Sense ? ".T." : ".F.")})"));
                }
                else
                {
                    var loop = turn ? (IReadOnlyList<int>)[.. kept.Vertices.Reverse()] : kept.Vertices;
                    var shift = 0;
                    while (gone.Contains(loop[shift]))
                        shift++;
                    if (shift > 0)
                        loop = [.. loop.Skip(shift), .. loop.Take(shift)];
                    for (var i = 0; i < loop.Count; i++)
                    {
                        if (arcs.TryGetValue((loop[i], loop[(i + 1) % loop.Count]), out var arc))
                        {
                            uses.Add(file.Add($"ORIENTED_EDGE('',*,*,{Ref(arc.Edge)},{arc.Sense})"));
                            i += arc.Count - 2;
                            continue;
                        }

                        var (a, b) = (loop[i], loop[(i + 1) % loop.Count]);
                        var edge = edges[edgeOf[a < b ? (a, b) : (b, a)]];
                        uses.Add(file.Add($"ORIENTED_EDGE('',*,*,{Ref(edge)},{(a < b ? ".T." : ".F.")})"));
                    }
                }

                var edgeLoop = file.Add($"EDGE_LOOP('',({string.Join(',', uses.Select(Ref))}))");
                bounds.Add(file.Add($"{(kept.Outer ? "FACE_OUTER_BOUND" : "FACE_BOUND")}('',{Ref(edgeLoop)},.T.)"));
            }

            // The plane: its normal points out of the solid, or out of the void for a face of a void, and its first axis is
            // the first side of the outer loop, which lies in the plane exactly. ADR-0270: a loop that is a circle has no side,
            // so the first axis is any direction of the plane at a right angle to the normal.
            var normal = turn ? -face.Plane.Normal : face.Plane.Normal;
            var axisOfPlane = file.Add($"DIRECTION('',{Triple(Unit(normal))})");
            int frameOfPlane;
            if (circles.ContainsKey((f, 0)))
            {
                var (origin, inPlane) = CircleFrame(brep, f, rings);
                frameOfPlane = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(origin)})"))},{Ref(axisOfPlane)},{Ref(file.Add($"DIRECTION('',{Triple(inPlane)})"))})");
            }
            else
            {
                var outer = turn ? (IReadOnlyList<int>)[.. face.Loops[0].Vertices.Reverse()] : face.Loops[0].Vertices;
                var keep = 0;
                while (gone.Contains(outer[keep]))
                    keep++;
                if (keep > 0)
                    outer = [.. outer.Skip(keep), .. outer.Take(keep)];
                var reference = file.Add($"DIRECTION('',{Triple(Unit(brep.Vertices[outer[1]] - brep.Vertices[outer[0]]))})");
                frameOfPlane = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(points[outer[0]])},{Ref(axisOfPlane)},{Ref(reference)})");
            }

            var plane = file.Add($"PLANE('',{Ref(frameOfPlane)})");
            faces[f] = file.Add($"ADVANCED_FACE('',({string.Join(',', bounds.Select(Ref))}),{Ref(plane)},.T.)");
        }

        var name = string.IsNullOrEmpty(label) ? body.ToString("D", CultureInfo.InvariantCulture) : Text(label);
        int Closed(int shell) => file.Add($"CLOSED_SHELL('',({string.Join(',', brep.Shells[shell].Where(faces.ContainsKey).Select(f => Ref(faces[f])))}))");
        return [.. solids.Select(solid =>
        {
            var closed = Closed(solid.Outer);
            if (solid.Voids.Count == 0)
                return file.Add($"MANIFOLD_SOLID_BREP('{name}',{Ref(closed)})");
            var voids = solid.Voids.Select(v => file.Add($"ORIENTED_CLOSED_SHELL('',*,{Ref(Closed(v))},.F.)")).ToList();
            return file.Add($"BREP_WITH_VOIDS('{name}',{Ref(closed)},({string.Join(',', voids.Select(Ref))}))");
        })];
    }

    // ADR-0270 item 3: the face of a ring: a CYLINDRICAL_SURFACE on the axis of the curve, with its first direction to the first
    // vertex of the first boundary, bounded by the two circles. The ring uses each circle the other way from the face that
    // shares it. Its sense is true when the facets point away from the axis (a shaft), and false when they point to it (a hole).
    private static int Cylinder(Writer file, Brep brep, StepRings.Ring ring, IReadOnlyDictionary<(int Face, int Loop), (int Edge, bool Sense)> circles)
    {
        var axisLength = ring.Curve.Axis.Dot(ring.Curve.Axis);
        var first = brep.Vertices[ring.Boundaries[0].Vertices[0]];
        var centre = StepRings.Centre(ring.Curve, StepRings.Along(ring.Curve, first, axisLength));
        var axis = file.Add($"DIRECTION('',{Triple(Unit(ring.Curve.Axis))})");
        var reference = file.Add($"DIRECTION('',{Triple(Unit(first - centre))})");
        var frame = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(ring.Curve.Base.ToDoubles())})"))},{Ref(axis)},{Ref(reference)})");
        var surface = file.Add($"CYLINDRICAL_SURFACE('',{Ref(frame)},{Real(ring.Curve.Radius.ToDouble())})");
        var bounds = new List<int>();
        foreach (var loop in ring.Boundaries)
        {
            var (edge, sense) = circles[(loop.Face, loop.Loop)];
            var use = file.Add($"ORIENTED_EDGE('',*,*,{Ref(edge)},{(sense ? ".F." : ".T.")})");
            bounds.Add(file.Add($"FACE_BOUND('',{Ref(file.Add($"EDGE_LOOP('',({Ref(use)}))"))},.T.)"));
        }

        var facet = brep.Faces[ring.Faces[0]];
        var corner = brep.Vertices[facet.Loops[0].Vertices[0]];
        var outward = facet.Plane.Normal.Dot(corner - StepRings.Centre(ring.Curve, StepRings.Along(ring.Curve, corner, axisLength))).Sign > 0;
        return file.Add($"ADVANCED_FACE('',({string.Join(',', bounds.Select(Ref))}),{Ref(surface)},{(outward ? ".T." : ".F.")})");
    }

    // ADR-0271 item 3: the face of a band: a CYLINDRICAL_SURFACE on the axis of the curve, bounded by one loop in the turn of the
    // facets: each arc as it is, and each line as the facet beside it uses it. Its sense is true when the facets point away from
    // the axis.
    private static int Partial(Writer file, Brep brep, StepRings.Band band, IReadOnlyDictionary<(int, int), (int Edge, string Sense, int Count)> arcs, IReadOnlyList<int> edges, IReadOnlyDictionary<(int From, int To), int> edgeOf)
    {
        if (band.Curve.Kind == SideCurveKind.Sphere)
            return Ball(file, brep, band, arcs);
        var axisLength = band.Curve.Axis.Dot(band.Curve.Axis);
        var first = brep.Vertices[band.Runs[0].Vertices[0]];
        var centre = StepRings.Centre(band.Curve, StepRings.Along(band.Curve, first, axisLength));
        var axis = file.Add($"DIRECTION('',{Triple(Unit(band.Curve.Axis))})");
        var reference = file.Add($"DIRECTION('',{Triple(band.Moved.TryGetValue(band.Runs[0].Vertices[0], out var place) ? Toward(place, centre) : Unit(first - centre))})");
        var frame = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(band.Curve.Base.ToDoubles())})"))},{Ref(axis)},{Ref(reference)})");
        var surface = file.Add($"CYLINDRICAL_SURFACE('',{Ref(frame)},{Real(band.Curve.Radius.ToDouble())})");
        var uses = new List<int>();
        foreach (var run in band.Runs)
        {
            if (run.Arc)
            {
                var (edge, sense, _) = arcs[(run.Vertices[0], run.Vertices[1])];
                uses.Add(file.Add($"ORIENTED_EDGE('',*,*,{Ref(edge)},{sense})"));
                continue;
            }

            var (a, b) = (run.Vertices[0], run.Vertices[1]);
            uses.Add(file.Add($"ORIENTED_EDGE('',*,*,{Ref(edges[edgeOf[a < b ? (a, b) : (b, a)]])},{(a < b ? ".T." : ".F.")})"));
        }

        var bound = file.Add($"FACE_OUTER_BOUND('',{Ref(file.Add($"EDGE_LOOP('',({string.Join(',', uses.Select(Ref))}))"))},.T.)");
        var facet = brep.Faces[band.Faces[0]];
        var corner = brep.Vertices[facet.Loops[0].Vertices[0]];
        var outward = facet.Plane.Normal.Dot(corner - StepRings.Centre(band.Curve, StepRings.Along(band.Curve, corner, axisLength))).Sign > 0;
        return file.Add($"ADVANCED_FACE('',({Ref(bound)}),{Ref(surface)},{(outward ? ".T." : ".F.")})");
    }

    // ADR-0304 item 10: the face of the ball of a corner: a SPHERICAL_SURFACE between the arcs of its three cylinders. Its first direction goes to the
    // middle of the face and its axis is at a right angle to it, so no pole and no seam of the surface is on the face.
    private static int Ball(Writer file, Brep brep, StepRings.Band ball, IReadOnlyDictionary<(int, int), (int Edge, string Sense, int Count)> arcs)
    {
        var centre = ball.Curve.Base;
        Vector3R[] corners = [.. ball.Runs.Select(run => brep.Vertices[run.Vertices[0]] - centre)];
        var axis = file.Add($"DIRECTION('',{Triple(Unit(corners[0] - corners[1]))})");
        var reference = file.Add($"DIRECTION('',{Triple(Unit(corners[0] + corners[1] + corners[2]))})");
        var frame = file.Add($"AXIS2_PLACEMENT_3D('',{Ref(file.Add($"CARTESIAN_POINT('',{Triple(centre.ToDoubles())})"))},{Ref(axis)},{Ref(reference)})");
        var surface = file.Add($"SPHERICAL_SURFACE('',{Ref(frame)},{Real(ball.Curve.Radius.ToDouble())})");
        var uses = ball.Runs.Select(run => arcs[(run.Vertices[0], run.Vertices[1])]).Select(arc => file.Add($"ORIENTED_EDGE('',*,*,{Ref(arc.Edge)},{arc.Sense})")).ToList();
        var bound = file.Add($"FACE_OUTER_BOUND('',{Ref(file.Add($"EDGE_LOOP('',({string.Join(',', uses.Select(Ref))}))"))},.T.)");
        var facet = brep.Faces[ball.Faces[0]];
        var outward = facet.Plane.Normal.Dot(brep.Vertices[facet.Loops[0].Vertices[0]] - centre).Sign > 0;
        return file.Add($"ADVANCED_FACE('',({Ref(bound)}),{Ref(surface)},{(outward ? ".T." : ".F.")})");
    }

    // ADR-0270 item 3: the origin and the first direction of a plane whose outer loop is a circle: the centre of the circle, and the
    // direction to the first vertex of its loop.
    private static ((double X, double Y, double Z) Origin, (double X, double Y, double Z) Direction) CircleFrame(Brep brep, int face, IReadOnlyList<StepRings.Ring> rings)
    {
        foreach (var ring in rings)
        {
            foreach (var loop in ring.Boundaries.Where(loop => loop.Face == face && loop.Loop == 0))
            {
                var first = brep.Vertices[loop.Vertices[0]];
                var centre = StepRings.Centre(ring.Curve, StepRings.Along(ring.Curve, first, ring.Curve.Axis.Dot(ring.Curve.Axis)));
                return (centre.ToDoubles(), Unit(first - centre));
            }
        }

        throw new InvalidOperationException("The outer loop of the face is no circle of a ring.");
    }

    // The unit vector of an exact vector that is not zero: the exact vector over its largest component, so each part is
    // at most 1 in magnitude before its rounding, then over its length.
    private static (double X, double Y, double Z) Unit(Vector3R v)
    {
        static Rational Abs(Rational r) => r.Sign < 0 ? -r : r;
        var largest = Abs(v.X);
        if (Abs(v.Y) > largest)
            largest = Abs(v.Y);
        if (Abs(v.Z) > largest)
            largest = Abs(v.Z);
        var (x, y, z) = ((v.X / largest).ToDouble(), (v.Y / largest).ToDouble(), (v.Z / largest).ToDouble());
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        return (x / length, y / length, z / length);
    }

    // ADR-0272 item 1: the unit direction from the centre to a moved vertex, in doubles.
    private static (double X, double Y, double Z) Toward((double X, double Y, double Z) place, Vector3R centre)
    {
        var (cx, cy, cz) = centre.ToDoubles();
        var (x, y, z) = (place.X - cx, place.Y - cy, place.Z - cz);
        var length = Math.Sqrt((x * x) + (y * y) + (z * z));
        return (x / length, y / length, z / length);
    }

    private static string Triple((double X, double Y, double Z) value) => $"({Real(value.X)},{Real(value.Y)},{Real(value.Z)})";

    private static string Ref(int id) => "#" + id.ToString(CultureInfo.InvariantCulture);

    // The instances of the section DATA, one on each line, numbered from 1 in the order of their addition.
    private sealed class Writer
    {
        private readonly StringBuilder _data = new();
        private int _next = 1;

        public string Data => _data.ToString();

        public int Add(string entity)
        {
            var id = _next++;
            _data.Append(Ref(id)).Append('=').Append(entity).Append(";\n");
            return id;
        }
    }
}
