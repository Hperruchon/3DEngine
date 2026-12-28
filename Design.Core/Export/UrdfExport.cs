using System.Globalization;
using System.Text;
using Design.Contracts;
using Design.Contracts.Geometry;
using Design.Contracts.Joints;
using Design.Core.Commands;
using Design.Core.Queries;
using Design.Kernel;

namespace Design.Core.Export;

// ADR-0211 (phase P22a, TASK-0518): the joints of a part as one URDF file (Unified Robot Description Format), for a free
// simulator that a person runs outside the engine (ADR-0211 item 1). The file is presentation, as an STL file is: it
// never enters a command, an event, the Document or the log. Each number comes from + - * / and sqrt, and each angle from
// MeasureCurve.Angle, so a replay gives the same bytes on each platform (ADR-0211 item 9, CLAUDE.md, determinism rule 1).
public static class UrdfExport
{
    // Item 3: the name of the empty link at the frame of the part.
    public const string Base = "base";

    // Item 6: the name of the file in the folder of the export, and the folder of the meshes next to it.
    public const string FileName = "robot.urdf";

    public const string MeshFolder = "meshes";

    // The file, and the body of each link with the role print, in the order of the file. Each such body has its mesh in
    // meshes/{id}.stl, which StlExport.Part writes (item 6).
    public sealed record UrdfFile(byte[] Content, IReadOnlyList<Guid> Meshes);

    // Item 2: each length of the file is in metres, and the mesh keeps the millimetres of the STL file.
    private const string MeshScale = "0.001 0.001 0.001";

    // The file of the joints of the Document, or the reason that the export refuses it.
    public static (UrdfFile? File, ErrorDetail? Error) Write(IDocumentView view)
    {
        ArgumentNullException.ThrowIfNull(view);
        // ADR-0279 item 5 (TASK-0619): a view of a read of the session, or a Document.
        var document = SectionView.Live(view);

        // Item 3: a link is a body that a joint holds, or the root of the tree of such a body. A loose joint holds nothing.
        var held = LogOrder.Bodies(document).Where(body => JointTree.HolderOf(document, body.Handle.Id) is not null).ToList();
        if (held.Count == 0)
            return (null, new ErrorDetail(DiagnosticCodes.ExportUrdfInvalid, "No tight joint holds a body of the Document, so the URDF export has no joint to write (ADR-0211 item 3)."));
        // ADR-0231 item 5 (phase P11c2, TASK-0543): a planar joint has no type of this export, so the export refuses it and does
        // not write it as another type.
        if (held.Select(body => JointTree.HolderOf(document, body.Handle.Id)!).FirstOrDefault(joint => JointKinds.Of(joint.Kind, @fixed: false, pivot: false, slider: false, planar: true, ball: true, turningSlide: true)) is { } other)
            return (null, new ErrorDetail(DiagnosticCodes.JointKindUnsupported, $"The joint '{other.Id}' is {other.Kind}, and the URDF export writes fixed, pivot and slider joints only (ADR-0231 item 5)."));
        // ADR-0237 item 6 (phase P11d2, TASK-0550): a link of URDF has one parent joint, so a body with several parents is refused.
        if (JointTree.SeveralParents(document, held.Select(body => body.Handle.Id)) is { } several)
            return (null, new ErrorDetail(DiagnosticCodes.JointParentsUnsupported, $"The body '{several}' has several parent joints, and a link of the URDF export has one parent joint (ADR-0237 item 6)."));
        var roots = new HashSet<Guid>();
        foreach (var body in held)
        {
            var seen = new HashSet<Guid>();
            var at = body.Handle.Id;
            while (seen.Add(at) && JointTree.HolderOf(document, at) is { } joint)
                at = joint.ParentBodyId;
            roots.Add(at);
        }

        var text = new StringBuilder();
        void Line(string line) => text.Append(line).Append('\n');
        Line("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
        Line("<!-- 3DEngine URDF export (ADR-0211): lengths in metres, angles in radians; each mesh is an STL file in millimetres. -->");
        Line("<robot name=\"part\">");
        // Item 7: MuJoCo takes the meshes from the folder, keeps each link as a body, and reads nothing else of this element.
        Line($"  <mujoco><compiler meshdir=\"{MeshFolder}/\" strippath=\"true\" fusestatic=\"false\"/></mujoco>");
        Line($"  <link name=\"{Base}\"/>");

        var meshes = new List<Guid>();
        foreach (var root in LogOrder.Bodies(document).Where(body => roots.Contains(body.Handle.Id)))
        {
            if (Link(text, root, BodyPlacement.Identity, meshes) is { } rootError)
                return (null, rootError);
            if (Joint(text, $"{Base}-{root.Handle.Id:D}", "fixed", Base, root.Handle.Id, Placements.Of(root), null) is { } placeError)
                return (null, placeError);
            foreach (var (child, _) in JointTree.Subtree(document, document.Joints, root.Handle.Id, Placements.Of(root)))
            {
                var joint = JointTree.HolderOf(document, child.Handle.Id)!;
                if (Link(text, child, InLink(joint), meshes) is { } linkError)
                    return (null, linkError);
                var parentInLink = JointTree.HolderOf(document, joint.ParentBodyId) is { } above ? InLink(above) : BodyPlacement.Identity;
                // Item 4: the value 0 of the file is the value of the joint in the Document, so a simulator starts at its pose.
                var origin = Placements.Compose(parentInLink, Placements.Compose(JointTree.Placement(joint.Parent.Frame), JointTree.Motion(joint.Kind, joint.Value)));
                if (Joint(text, joint.Id.ToString("D"), Type(joint), joint.ParentBodyId.ToString("D"), child.Handle.Id, origin, joint) is { } jointError)
                    return (null, jointError);
            }
        }

        Line("</robot>");
        return (new UrdfFile(new UTF8Encoding(false).GetBytes(text.ToString()), meshes), null);
    }

    // Item 4: the type of the joint in the file. A pivot with no limits turns with no end.
    private static string Type(JointRecord joint) => joint.Kind switch
    {
        JointRecord.Pivot => joint.Limits is null ? "continuous" : "revolute",
        JointRecord.Slider => "prismatic",
        JointRecord.Fixed => "fixed",
        _ => throw new InvalidOperationException($"The kind '{joint.Kind}' has no type of the export; Write refuses it first (ADR-0231 item 5)."),
    };

    // Item 4: the frame of a held body in its link. The link is the frame of the parent connector after the motion of the
    // joint, and the engine places the child at link · flip · frame(child connector)⁻¹ (JointTree.Child). The frame of a root
    // body is its link.
    private static BodyPlacement InLink(JointRecord joint)
        => Placements.Compose(JointTree.Flip, Placements.Inverse(JointTree.Placement(joint.Child.Frame)));

    // Item 5: the link of the body. The mesh of a body with the role print is the file of /export/stl?bodyId, whose triangles
    // have the placement of the body in the Document, so the origin of the mesh is the frame of the body in its link, after
    // the inverse of its placement. A body with another role gives a link with no mesh.
    private static ErrorDetail? Link(StringBuilder text, BodyRecord body, BodyPlacement inLink, List<Guid> meshes)
    {
        var id = body.Handle.Id.ToString("D");
        if (body.RoleOrPrint != BodyRecord.Print)
        {
            text.Append($"  <link name=\"{id}\"/>\n");
            return null;
        }

        if (Origin(Placements.Compose(inLink, Placements.Inverse(Placements.Of(body)))) is not { } origin)
            return Range(id);
        meshes.Add(body.Handle.Id);
        var geometry = $"{origin}<geometry><mesh filename=\"{MeshFolder}/{id}.stl\" scale=\"{MeshScale}\"/></geometry>";
        text.Append($"  <link name=\"{id}\">\n");
        text.Append($"    <visual>{geometry}</visual>\n");
        // Item 5: the same mesh for the collision, because a simulator can discard the visual element.
        text.Append($"    <collision>{geometry}</collision>\n");
        text.Append("  </link>\n");
        return null;
    }

    // Item 4: the joint from the link parent to the link of the body child, with its origin in the parent link, its axis and
    // its limits.
    private static ErrorDetail? Joint(StringBuilder text, string name, string type, string parent, Guid child, BodyPlacement origin, JointRecord? joint)
    {
        if (Origin(origin) is not { } place)
            return Range(name);
        text.Append($"  <joint name=\"{name}\" type=\"{type}\">\n");
        text.Append($"    <parent link=\"{parent}\"/>\n");
        text.Append($"    <child link=\"{child:D}\"/>\n");
        text.Append($"    {place}\n");
        if (type == "fixed")
        {
            text.Append("  </joint>\n");
            return null;
        }

        // Item 4: a pivot turns about the normal of the parent connector, the axis z of the link, and a slider moves along it.
        text.Append("    <axis xyz=\"0 0 1\"/>\n");
        if (type == "prismatic")
        {
            if (joint!.Limits is not { } distances)
                return new ErrorDetail(DiagnosticCodes.ExportUrdfInvalid, $"The slider '{name}' has no limits, and a prismatic joint of a URDF file needs them (ADR-0211 item 4). Set the limits of the joint.");
            // Item 4: the limits from the distance of the joint in the Document, the value 0 of the file.
            var (lower, upper) = (distances.Lower.Distance - joint.Value.Distance, distances.Upper.Distance - joint.Value.Distance);
            if (!double.IsFinite(lower) || !double.IsFinite(upper))
                return Range(name);
            text.Append($"    <limit lower=\"{Number(lower, 3)}\" upper=\"{Number(upper, 3)}\" effort=\"0\" velocity=\"0\"/>\n");
        }
        else if (type == "revolute")
        {
            var limits = joint!.Limits!;
            // Item 4: the lower limit is minus the counterclockwise turn from the lower value to the value of the joint, and the
            // upper limit is the counterclockwise turn from the value of the joint to the upper value, as JointTree.InLimits reads
            // the limits. So the value 0 of the file, the value in the Document, is in the limits.
            var (lower, upper) = (-Turn(limits.Lower, joint.Value), Turn(joint.Value, limits.Upper));
            if (!double.IsFinite(lower) || !double.IsFinite(upper))
                return Range(name);
            text.Append($"    <limit lower=\"{Number(lower, 0)}\" upper=\"{Number(upper, 0)}\" effort=\"0\" velocity=\"0\"/>\n");
        }

        text.Append("  </joint>\n");
        return null;
    }

    // Item 4: the counterclockwise turn in [0, 2π) from the value a to the value b. The turn back by a is exact, as in
    // JointTree.InLimits, and rounds once to doubles, so a turn that the engine reads as nearly whole does not become 0.
    private static double Turn(JointValue a, JointValue b)
    {
        var (ac, asin) = (Rational.FromDouble(a.Cos), Rational.FromDouble(a.Sin));
        var (bc, bsin) = (Rational.FromDouble(b.Cos), Rational.FromDouble(b.Sin));
        return MeasureCurve.Angle(((bc * ac) + (bsin * asin)).ToDouble(), ((bsin * ac) - (bc * asin)).ToDouble());
    }

    private static ErrorDetail Range(string name)
        => new(DiagnosticCodes.ExportUrdfInvalid, $"The placement or the limits of '{name}' give a number that is not finite or a turn of no length, so the URDF export does not write the file (ADR-0211 item 4).");

    // Item 4: the element origin of a placement: the offset in metres, and the roll, the pitch and the yaw of the turn, so that
    // the turn is Rz(yaw) · Ry(pitch) · Rx(roll). Null when the placement has no turn or a number that is not finite.
    internal static string? Origin(BodyPlacement placement)
    {
        if (Placements.Turn(placement) is not { } r || !double.IsFinite(placement.Dx) || !double.IsFinite(placement.Dy) || !double.IsFinite(placement.Dz))
            return null;
        var (roll, pitch, yaw) = Angles(r);
        return $"<origin xyz=\"{Number(placement.Dx, 3)} {Number(placement.Dy, 3)} {Number(placement.Dz, 3)}\" rpy=\"{Number(roll, 0)} {Number(pitch, 0)} {Number(yaw, 0)}\"/>";
    }

    // Item 4: below this square of the cosine of the pitch, the turn is a turn about z after a quarter turn about y, and the yaw
    // goes into the roll. The error of each branch near the limit is about 1e-8 radians.
    private const double Locked = 1e-16;

    // Item 4: the roll, the pitch and the yaw of the turn whose columns are the images X, Y and Z of the axes. With the matrix
    // m, the yaw is the angle of (m00, m10), the pitch the angle of (√(m00² + m10²), -m20), and the roll the angle of (m22, m21).
    internal static (double Roll, double Pitch, double Yaw) Angles(Rotation r)
    {
        var cosine = (r.Xx * r.Xx) + (r.Xy * r.Xy);
        var pitch = Signed(MeasureCurve.Angle(Math.Sqrt(cosine), -r.Xz));
        if (cosine < Locked)
            return (Signed(MeasureCurve.Angle(r.Yy, -r.Zy)), pitch, 0);
        return (Signed(MeasureCurve.Angle(r.Zz, r.Yz)), pitch, Signed(MeasureCurve.Angle(r.Xx, r.Xy)));
    }

    // An angle of [0, 2π] in (-π, π].
    private static double Signed(double angle) => angle > Math.PI ? angle - (2 * Math.PI) : angle;

    // Item 2: the number as a plain decimal text, with its decimal point moved left by shift places: 3 gives metres from
    // millimetres. The digits are the shortest text that gives the double back, so the move is exact, and the text has no
    // exponent, because a reader of URDF can refuse one.
    internal static string Number(double value, int shift)
    {
        if (value == 0)
            return "0";
        var text = value.ToString("R", CultureInfo.InvariantCulture);
        var negative = text[0] == '-';
        if (negative)
            text = text[1..];
        var exponent = 0;
        // The exponent of the text starts at its one letter.
        if (Array.FindIndex(text.ToCharArray(), char.IsAsciiLetter) is var at and >= 0)
        {
            exponent = int.Parse(text[(at + 1)..], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);
            text = text[..at];
        }

        var point = text.IndexOf('.', StringComparison.Ordinal);
        var digits = point < 0 ? text : text.Remove(point, 1);
        var whole = (point < 0 ? text.Length : point) + exponent - shift;
        var zeros = digits.Length - digits.TrimStart('0').Length;
        digits = digits.TrimStart('0').TrimEnd('0');
        whole -= zeros;
        var plain = whole <= 0
            ? "0." + new string('0', -whole) + digits
            : whole >= digits.Length ? digits + new string('0', whole - digits.Length) : digits[..whole] + "." + digits[whole..];
        return negative ? "-" + plain : plain;
    }
}
